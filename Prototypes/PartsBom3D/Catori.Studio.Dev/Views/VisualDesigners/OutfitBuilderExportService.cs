using CatoriInterfaces.AvatarOutfits;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Catori.Studio.Dev.Views.VisualDesigners;
public sealed class OutfitBuilderExportService
{
    public static string? RuntimePartName(string name)
    {
        return name switch
        {
            "Body" or "Torso" => "Body",
            "LeftUpperArm" or "UpperArmLeft" => "LeftUpperArm",
            "RightUpperArm" or "UpperArmRight" => "RightUpperArm",
            "LeftLowerArm" or "LeftForearm" or "LowerArmLeft" => "LeftForearm",
            "RightLowerArm" or "RightForearm" or "LowerArmRight" => "RightForearm",
            "LeftUpperLeg" or "LeftThigh" => "LeftThigh",
            "RightUpperLeg" or "RightThigh" => "RightThigh",
            "LeftLowerLeg" => "LeftLowerLeg",
            "RightLowerLeg" => "RightLowerLeg",
            _ => null,
        };
    }
    public BitmapSource Align(BitmapSource image, int width, int height, double scale, double x, double y)
    {
        if (!double.IsFinite(scale) || scale <= 0 || !double.IsFinite(x) || !double.IsFinite(y))
        {
            throw new ArgumentException("Alignment must have a positive scale and finite coordinates.");
        }
        var drawing = new DrawingVisual();
        using (DrawingContext context = drawing.RenderOpen())
        {
            context.DrawImage(image, new Rect(x, y, image.PixelWidth * scale, image.PixelHeight * scale));
        }
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        bitmap.Freeze();
        return bitmap;
    }
    public string Extract(OutfitBuilderTemplate template, BitmapSource aligned, string folder)
    {
        OutfitBuilderPart[] selected = template.Parts.Where(p => p.Included && RuntimePartName(p.Name) != null).ToArray();
        if (selected.Length == 0)
        {
            throw new InvalidDataException("Select at least one clothing part. Head is not a clothing layer.");
        }
        Directory.CreateDirectory(folder);
        string alignedPath = Path.Combine(folder, "aligned.png");
        SaveImage(aligned, alignedPath);
        var project = new AvatarProject
        {
            Name = "Outfit cleanup",
            VisualObjectType = "Avatar",
            SourceImagePath = alignedPath,
            SourceImagePaths = [alignedPath],
            ExportFolder = Path.Combine(folder, "parts"),
        };
        var extractor = new AvatarPartExtractionService();
        Directory.CreateDirectory(project.ExportFolder);
        foreach (OutfitBuilderPart row in selected)
        {
            AvatarPartDefinition part = JsonSerializer.Deserialize<AvatarPartDefinition>(JsonSerializer.Serialize(row.Definition, AvatarProject.JsonOptions), AvatarProject.JsonOptions)!;
            part.SourceImagePath = alignedPath;
            ExtractedAvatarPart result = extractor.Extract(aligned, part)
                ?? throw new InvalidDataException($"{row.Name} is outside the aligned image.");
            part.CleanedImagePath = Path.Combine(project.ExportFolder, row.Name + ".png");
            part.IsComplete = true;
            AvatarPartDefinition original = row.OriginalDefinition;
            int left = Math.Min(original.OriginalX, result.X);
            int top = Math.Min(original.OriginalY, result.Y);
            int right = Math.Max(original.OriginalX + original.Width, result.X + result.Bitmap.PixelWidth);
            int bottom = Math.Max(original.OriginalY + original.Height, result.Y + result.Bitmap.PixelHeight);
            part.OriginalX = left;
            part.OriginalY = top;
            part.Width = right - left;
            part.Height = bottom - top;
            BitmapSource framed = FrameCrop(result, part);
            // Keep the complete edited mask, including artwork outside the original rig frame.
            part.SelectionShape = AvatarSelectionShape.Rectangle;
            part.SelectionRotationDegrees = 0;
            part.Polygon = [new(left, top), new(right, bottom)];
            SaveImage(framed, part.CleanedImagePath);
            project.Parts[row.Name] = part;
        }
        project.EnsureParts([]);
        string path = Path.Combine(folder, "outfit.visualparts.json");
        project.Save(path);
        template.Project.Save(Path.Combine(folder, "template.visualparts.json"));
        File.Copy(template.DefinitionPath, Path.Combine(folder, "template-original.json"), true);
        return path;
    }
    public void SavePackage(string projectPath, string folder, string name, string slot, string id)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(slot))
        {
            throw new InvalidDataException("Enter an outfit name and garment slot (for example Outfit, Top, Bottom, or Shoes).");
        }
        AvatarProject project = AvatarProject.Load(projectPath);
        AvatarProject template = AvatarProject.Load(Path.Combine(Path.GetDirectoryName(projectPath)!, "template.visualparts.json"));
        var garment = new AvatarGarment { GarmentId = id, Name = name, Slot = slot.Trim(), ThumbnailImage = "thumbnail.png" };
        var images = new Dictionary<string, BitmapSource>();
        foreach (AvatarPartDefinition part in project.Parts.Values.OrderBy(p => p.ZOrder))
        {
            string? runtimeName = RuntimePartName(part.Name);
            if (runtimeName == null)
            {
                continue;
            }
            BitmapSource image = OutfitBuilderTemplateLoader.LoadBitmap(part.CleanedImagePath);
            AvatarPartDefinition original = template.Parts[part.Name];
            if (original.Width <= 0 || original.Height <= 0)
            {
                throw new InvalidDataException($"{part.Name} has an invalid original rig size.");
            }
            string filename = runtimeName + ".png";
            if (!images.TryAdd(filename, image))
            {
                throw new InvalidDataException($"More than one template part maps to {runtimeName}.");
            }
            garment.Layers.Add(new AvatarClothingLayer
            {
                PartName = runtimeName,
                ImagePath = filename,
                LayerOrder = original.ZOrder,
                WidthRatio = (double)image.PixelWidth / original.Width,
                HeightRatio = (double)image.PixelHeight / original.Height,
                OffsetXRatio = (double)(part.OriginalX - original.OriginalX) / original.Width,
                OffsetYRatio = (double)(part.OriginalY - original.OriginalY) / original.Height,
            });
        }
        if (images.Count == 0)
        {
            throw new InvalidDataException("No clothing parts were extracted.");
        }
        // Prepare all images and validate before creating a package.
        Directory.CreateDirectory(folder);
        foreach (var pair in images)
        {
            SaveImage(pair.Value, Path.Combine(folder, pair.Key));
        }
        BitmapSource thumbnail = OutfitBuilderTemplateLoader.LoadBitmap(project.SourceImagePath);
        SaveImage(Fit(thumbnail, Math.Max(1, (int)(thumbnail.PixelWidth * Math.Min(1, 256d / thumbnail.PixelHeight))), Math.Min(256, thumbnail.PixelHeight)), Path.Combine(folder, "thumbnail.png"));
        File.WriteAllText(Path.Combine(folder, "garment.json"), JsonSerializer.Serialize(garment, AvatarProject.JsonOptions));
        var outfit = new AvatarOutfit { OutfitId = id, Name = garment.Name, ThumbnailImage = garment.ThumbnailImage, Garments = [garment] };
        File.WriteAllText(Path.Combine(folder, "outfit.json"), JsonSerializer.Serialize(new[] { outfit }, AvatarProject.JsonOptions));
        File.Copy(Path.Combine(Path.GetDirectoryName(projectPath)!, "template.visualparts.json"), Path.Combine(folder, "template.visualparts.json"), true);
        File.Copy(Path.Combine(Path.GetDirectoryName(projectPath)!, "template-original.json"), Path.Combine(folder, "template-original.json"), true);
    }
    private static BitmapSource FrameCrop(ExtractedAvatarPart crop, AvatarPartDefinition original)
    {
        if (original.Width < 1 || original.Height < 1)
        {
            throw new InvalidDataException("The original part frame has no area.");
        }
        var drawing = new DrawingVisual();
        using (DrawingContext context = drawing.RenderOpen())
        {
            context.DrawImage(crop.Bitmap, new Rect(crop.X - original.OriginalX, crop.Y - original.OriginalY, crop.Bitmap.PixelWidth, crop.Bitmap.PixelHeight));
        }
        var bitmap = new RenderTargetBitmap(original.Width, original.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        bitmap.Freeze();
        return bitmap;
    }
    private static BitmapSource Fit(BitmapSource image, int width, int height)
    {
        var drawing = new DrawingVisual();
        using (DrawingContext context = drawing.RenderOpen())
        {
            context.DrawImage(image, new Rect(0, 0, width, height));
        }
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        bitmap.Freeze();
        return bitmap;
    }
    private static void SaveImage(BitmapSource image, string path)
    {
        using FileStream stream = File.Create(path);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        encoder.Save(stream);
    }
}
