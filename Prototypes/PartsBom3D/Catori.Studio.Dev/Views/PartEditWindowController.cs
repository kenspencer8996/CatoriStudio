using System.Globalization;
using System.Text.Json;
using System.Windows.Media.Media3D;
using CatoriInterfaces.Parts;
using Catori.Studio.Dev.Data.Data;
using Microsoft.Win32;
using ModelDesignerSharpDX.Parts;
using ModelDesignerSharpDX.Services;
namespace ViewDesignerTool.Views;
public sealed class PartEditWindowController
{
    private readonly PartEditWindow view;
    private readonly BomPart part;
    private readonly BomPart original;
    private readonly ProductBomDesignerService service;
    public PartEditWindowController(PartEditWindow view, BomPart part, ProductBomDesignerService service)
    {
        this.view = view;
        original = part;
        this.part = new BomPart { PartId = part.PartId, PartKey = part.PartKey, PartName = part.PartName, Description = part.Description, ImagePath = part.ImagePath, UnitOfMeasure = part.UnitOfMeasure, CostPerUnit = part.CostPerUnit, IsMeasured = part.IsMeasured, Visual3DJson = part.Visual3DJson, Assembly3DJson = part.Assembly3DJson };
        this.service = service;
        view.PartNameInput.Text = part.PartName;
        view.PartDescriptionInput.Text = part.Description;
        view.PartUnitInput.Text = part.UnitOfMeasure;
        view.PartCostInput.Text = part.CostPerUnit.ToString(CultureInfo.CurrentCulture);
        view.PartThumbnailInput.Text = part.ImagePath ?? "";
        view.PartMeasuredCheck.IsChecked = part.IsMeasured;
        var visual = string.IsNullOrWhiteSpace(part.Visual3DJson) ? new Part3DVisual() : JsonSerializer.Deserialize(part.Visual3DJson, Part3DJsonContext.Default.Part3DVisual)!;
        view.PartModelInput.Text = visual.ModelPath;
        view.PartSourceYUpCheck.IsChecked = visual.SourceYUp;
        view.PartLengthInput.Text = visual.LengthFeet.ToString(CultureInfo.CurrentCulture);
        view.PartWidthInput.Text = visual.WidthFeet.ToString(CultureInfo.CurrentCulture);
        view.PartHeightInput.Text = visual.HeightFeet.ToString(CultureInfo.CurrentCulture);
    }
    public void BrowseThumbnail()
    {
        var dialog = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp" };
        if (dialog.ShowDialog(view) == true)
        {
            view.PartThumbnailInput.Text = dialog.FileName;
        }
    }
    public void BrowseModel()
    {
        var dialog = new OpenFileDialog { Filter = "3D models|*.obj;*.glb" };
        if (dialog.ShowDialog(view) == true)
        {
            view.PartModelInput.Text = StudioModelLibrary.Import(dialog.FileName);
            Preview();
        }
    }
    private Part3DVisual? ReadVisual()
    {
        if (string.IsNullOrWhiteSpace(view.PartModelInput.Text))
        {
            return null;
        }
        return new Part3DVisual
        {
            ModelPath = view.PartModelInput.Text.Trim(),
            SourceYUp = view.PartSourceYUpCheck.IsChecked == true,
            LengthFeet = double.Parse(view.PartLengthInput.Text, CultureInfo.CurrentCulture),
            WidthFeet = double.Parse(view.PartWidthInput.Text, CultureInfo.CurrentCulture),
            HeightFeet = double.Parse(view.PartHeightInput.Text, CultureInfo.CurrentCulture)
        };
    }
    public void Preview()
    {
        var visual = ReadVisual() ?? throw new ArgumentException("Choose a 3D model to preview.");
        var recipe = new Part3DRecipe { Name = string.IsNullOrWhiteSpace(view.PartNameInput.Text) ? "Part preview" : view.PartNameInput.Text, Visual = visual };
        var program = new Part3DProgram { Recipes = new() { recipe } };
        var models = Part3DInstances.Prepare(program, recipe.PartKey, new Point3D());
        view.PartVisualPreview.Models.Load(models);
        view.PartVisualPreview.FitWorld();
        view.PartEditorStatus.Text = $"Physical size: {visual.LengthFeet} × {visual.WidthFeet} × {visual.HeightFeet} feet.";
    }
    public void Save()
    {
        var visual = ReadVisual();
        if (visual is not null)
        {
            Preview();
        }
        part.PartName = view.PartNameInput.Text.Trim();
        part.Description = view.PartDescriptionInput.Text;
        part.UnitOfMeasure = view.PartUnitInput.Text.Trim();
        part.CostPerUnit = decimal.Parse(view.PartCostInput.Text, CultureInfo.CurrentCulture);
        part.IsMeasured = view.PartMeasuredCheck.IsChecked == true;
        part.ImagePath = string.IsNullOrWhiteSpace(view.PartThumbnailInput.Text) ? null : view.PartThumbnailInput.Text;
        part.Visual3DJson = visual is null ? "" : JsonSerializer.Serialize(visual, Part3DJsonContext.Default.Part3DVisual);
        service.SavePart(part);
        original.PartId = part.PartId;
        original.PartKey = part.PartKey;
        original.PartName = part.PartName;
        original.Description = part.Description;
        original.ImagePath = part.ImagePath;
        original.UnitOfMeasure = part.UnitOfMeasure;
        original.CostPerUnit = part.CostPerUnit;
        original.IsMeasured = part.IsMeasured;
        original.Visual3DJson = part.Visual3DJson;
        original.Assembly3DJson = part.Assembly3DJson;
        view.DialogResult = true;
    }
    public void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException or OverflowException or System.IO.IOException or JsonException or Microsoft.Data.Sqlite.SqliteException)
        {
            view.PartEditorStatus.Text = error.Message;
        }
    }
}
