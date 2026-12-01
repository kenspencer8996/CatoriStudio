using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private double sceneViewScale = 1;
    private int zoomRevision;

    private void InitializeSceneZoom()
    {
        SceneToolbarZoomSelector.ItemsSource = new[] { "Fit", "25%", "50%", "75%", "100%", "125%", "150%", "200%", "300%", "400%" };
        SceneToolbarZoomSelector.SelectedItem = "Fit";
    }

    private void SceneZoom_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateSceneZoom();
    }

    private void SceneZoom_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.ViewportWidthChange != 0 || e.ViewportHeightChange != 0)
        {
            UpdateSceneZoom();
        }
    }

    private void SceneZoom_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateSceneZoom();
    }

    private void SceneZoom_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
        {
            return;
        }
        var choices = SceneToolbarZoomSelector.Items.Cast<string>().Where(value => value != "Fit").ToList();
        string? next = e.Delta > 0
            ? choices.FirstOrDefault(value => ParseSceneZoom(value) > sceneViewScale + .001)
            : choices.LastOrDefault(value => ParseSceneZoom(value) < sceneViewScale - .001);
        if (next != null)
        {
            SceneToolbarZoomSelector.SelectedItem = next;
        }
        e.Handled = true;
    }

    private static double ParseSceneZoom(string value)
    {
        return double.Parse(value.TrimEnd('%'), CultureInfo.InvariantCulture) / 100;
    }

    private void UpdateSceneZoom()
    {
        if (ContainerSceneHost.Content is not FrameworkElement scene || SceneToolbarZoomSelector.SelectedItem is not string zoom
            || !double.IsFinite(scene.Width) || !double.IsFinite(scene.Height) || scene.Width <= 0 || scene.Height <= 0)
        {
            return;
        }
        bool fit = zoom == "Fit";
        double width = Math.Max(1, ContainerSceneScrollViewer.ActualWidth - 1);
        double height = Math.Max(1, ContainerSceneScrollViewer.ActualHeight - 1);
        double scale = fit ? Math.Min(width / scene.Width, height / scene.Height) : ParseSceneZoom(zoom);
        double centerX = ContainerSceneScrollViewer.ScrollableWidth > 0
            ? (ContainerSceneScrollViewer.HorizontalOffset + ContainerSceneScrollViewer.ViewportWidth / 2) / sceneViewScale : scene.Width / 2;
        double centerY = ContainerSceneScrollViewer.ScrollableHeight > 0
            ? (ContainerSceneScrollViewer.VerticalOffset + ContainerSceneScrollViewer.ViewportHeight / 2) / sceneViewScale : scene.Height / 2;
        if (Math.Abs(ContainerSceneViewbox.Width - scene.Width * scale) < .01
            && Math.Abs(ContainerSceneViewbox.Height - scene.Height * scale) < .01)
        {
            return;
        }
        sceneViewScale = scale;
        // Scale the host only. Canvas dimensions, geometry and mouse positions stay in scene coordinates.
        ContainerSceneViewbox.Width = scene.Width * scale;
        ContainerSceneViewbox.Height = scene.Height * scale;
        int revision = ++zoomRevision;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (revision != zoomRevision || !IsVisible)
            {
                return;
            }
            ContainerSceneScrollViewer.ScrollToHorizontalOffset(fit ? 0 : centerX * scale - ContainerSceneScrollViewer.ViewportWidth / 2);
            ContainerSceneScrollViewer.ScrollToVerticalOffset(fit ? 0 : centerY * scale - ContainerSceneScrollViewer.ViewportHeight / 2);
        }));
    }
}
