using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Catori.Studio.Dev.Data.Entities;
using CatoriUCLibrary.Objects.PersonItems;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class PlacementSizePreview : UserControl
{
    private BitmapImage? bitmap;
    private BitmapImage? placedBitmap;
    public static readonly DependencyProperty SideBySideProperty = DependencyProperty.Register(nameof(SideBySide), typeof(bool), typeof(PlacementSizePreview), new PropertyMetadata(false, SizesChanged));
    public bool SideBySide
    {
        get => (bool)GetValue(SideBySideProperty);
        set => SetValue(SideBySideProperty, value);
    }
    public static readonly DependencyProperty ImagePathProperty = DependencyProperty.Register(nameof(ImagePath), typeof(string), typeof(PlacementSizePreview), new PropertyMetadata("", ImageChanged));
    public static readonly DependencyProperty ShelfWidthTextProperty = DependencyProperty.Register(nameof(ShelfWidthText), typeof(string), typeof(PlacementSizePreview), new PropertyMetadata("", SizesChanged));
    public static readonly DependencyProperty ShelfHeightTextProperty = DependencyProperty.Register(nameof(ShelfHeightText), typeof(string), typeof(PlacementSizePreview), new PropertyMetadata("", SizesChanged));
    public static readonly DependencyProperty PlacedWidthTextProperty = DependencyProperty.Register(nameof(PlacedWidthText), typeof(string), typeof(PlacementSizePreview), new PropertyMetadata("", SizesChanged));
    public static readonly DependencyProperty PlacedHeightTextProperty = DependencyProperty.Register(nameof(PlacedHeightText), typeof(string), typeof(PlacementSizePreview), new PropertyMetadata("", SizesChanged));
    public string ImagePath
    {
        get => (string)GetValue(ImagePathProperty);
        set => SetValue(ImagePathProperty, value);
    }
    public static readonly DependencyProperty PlacedImagePathProperty = DependencyProperty.Register(nameof(PlacedImagePath), typeof(string), typeof(PlacementSizePreview), new PropertyMetadata("", ImageChanged));
    public string PlacedImagePath
    {
        get => (string)GetValue(PlacedImagePathProperty);
        set => SetValue(PlacedImagePathProperty, value);
    }
    public string ShelfWidthText
    {
        get => (string)GetValue(ShelfWidthTextProperty);
        set => SetValue(ShelfWidthTextProperty, value);
    }
    public string ShelfHeightText
    {
        get => (string)GetValue(ShelfHeightTextProperty);
        set => SetValue(ShelfHeightTextProperty, value);
    }
    public string PlacedWidthText
    {
        get => (string)GetValue(PlacedWidthTextProperty);
        set => SetValue(PlacedWidthTextProperty, value);
    }
    public string PlacedHeightText
    {
        get => (string)GetValue(PlacedHeightTextProperty);
        set => SetValue(PlacedHeightTextProperty, value);
    }
    public PlacementSizePreview()
    {
        InitializeComponent();
        SizeChanged += (_, _) => UpdatePreview();
    }
    private static void ImageChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        ((PlacementSizePreview)sender).ReloadImage();
    }
    private static void SizesChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        ((PlacementSizePreview)sender).UpdatePreview();
    }
    public void ReloadImage()
    {
        bitmap = null;
        placedBitmap = null;
        UpdatePreview();
    }
    private void UpdatePreview()
    {
        if (ShelfSizePreviewImage == null)
        {
            return;
        }
        try
        {
            if (bitmap == null)
            {
                if (string.IsNullOrWhiteSpace(ImagePath))
                {
                    return;
                }
                using var stream = new FileStream(ImagePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
            }
            placedBitmap ??= string.IsNullOrWhiteSpace(PlacedImagePath) ? bitmap : LoadBitmap(PlacedImagePath);
            var placedNatural = new Size(placedBitmap.PixelWidth, placedBitmap.PixelHeight);
            double sw = PlaceableItemSizes.Read(ShelfWidthText);
            double sh = PlaceableItemSizes.Read(ShelfHeightText);
            double pw = PlaceableItemSizes.Read(PlacedWidthText);
            double ph = PlaceableItemSizes.Read(PlacedHeightText);
            var natural = new Size(bitmap.PixelWidth, bitmap.PixelHeight);
            Size shelf = ItemDisplaySizing.Fit(natural, sw, sh);
            if (sw == 0 && sh == 0)
            {
                shelf = ItemDisplaySizing.Fit(natural, 0, 80);
            }
            Size placed = ItemDisplaySizing.Fit(placedNatural, pw, ph);
            if (pw == 0 && ph == 0)
            {
                placed = ItemDisplaySizing.Fit(placedNatural, shelf.Width, shelf.Height);
            }
            double available = Math.Max(100, (SideBySide ? ActualWidth / 2 : ActualWidth) - 12);
            double scale = Math.Min(1, Math.Min(available / Math.Max(shelf.Width, placed.Width), 140 / Math.Max(shelf.Height, placed.Height)));
            ShelfSizePreviewImage.Source = bitmap;
            PlacedSizePreviewImage.Source = placedBitmap;
            ShelfSizePreviewImage.Width = shelf.Width * scale;
            ShelfSizePreviewImage.Height = shelf.Height * scale;
            PlacedSizePreviewImage.Width = placed.Width * scale;
            PlacedSizePreviewImage.Height = placed.Height * scale;
            PreviewSourceInfo.Text = $"Image: {bitmap.PixelWidth} × {bitmap.PixelHeight} px. Aspect ratio {natural.Width / natural.Height:0.###}:1.";
            if (!string.IsNullOrWhiteSpace(PlacedImagePath))
            {
                PreviewSourceInfo.Text += $" Placed image: {placedBitmap.PixelWidth} x {placedBitmap.PixelHeight} px.";
            }
            ShelfSizePreviewInfo.Text = $"{shelf.Width:0.##} × {shelf.Height:0.##} px" + (sw == 0 && sh == 0 ? " (automatic example)" : "");
            PlacedSizePreviewInfo.Text = $"{placed.Width:0.##} × {placed.Height:0.##} px" + (pw == 0 && ph == 0 ? " (automatic example)" : "");
            SizePreviewError.Text = "";
        }
        catch (Exception exception)
        {
            ShelfSizePreviewImage.Source = null;
            PlacedSizePreviewImage.Source = null;
            SizePreviewError.Text = "Preview unavailable: " + exception.Message;
        }
    }
    private static BitmapImage LoadBitmap(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

}
