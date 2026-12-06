using Catori.Studio.Dev.UserControls.ViewModels;
using System.ComponentModel;
using System.IO;
using System.Windows.Media.Imaging;

namespace Catori.Studio.Dev.UserControls.Views.RouteScene;

public sealed class RouteSceneThumbnail : INotifyPropertyChanged
{
    public RouteSceneThumbnail(ViewSceneViewModel scene, double x, double y, string caption)
    {
        Scene = scene;
        X = x;
        Y = y;
        Caption = caption;
        if (!File.Exists(scene.BackgroundImagePath))
        {
            return;
        }
        try
        {
            using var stream = File.OpenRead(scene.BackgroundImagePath);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 200;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            Thumbnail = bitmap;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.IO.FileFormatException)
        {
            Thumbnail = null;
        }
    }

    public ViewSceneViewModel Scene { get; }
    public double X { get; private set; }
    public double Y { get; private set; }
    public string Caption { get; }
    public BitmapImage? Thumbnail { get; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public void MoveTo(double x, double y)
    {
        X = x;
        Y = y;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(X)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Y)));
    }
}


