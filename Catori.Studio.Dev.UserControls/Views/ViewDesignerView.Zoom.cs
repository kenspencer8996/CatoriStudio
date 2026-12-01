using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private double sceneViewScale = 1;
    private int zoomRevision;

    private void InitializeDesignerZoom()
    {
        DesignerZoomSelector.ItemsSource = new[] { "Fit", "25%", "50%", "75%", "100%", "125%", "150%", "200%", "300%", "400%" };
        DesignerZoomSelector.SelectedItem = "Fit";
    }

    private void DesignerZoom_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateDesignerZoom();
    }

    private void DesignerZoom_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.ViewportWidthChange != 0 || e.ViewportHeightChange != 0)
        {
            UpdateDesignerZoom();
        }
    }

    private void DesignerZoom_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateDesignerZoom();
    }

    private void DesignerZoom_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
        {
            return;
        }
        var choices = DesignerZoomSelector.Items.Cast<string>().Where(value => value != "Fit").ToList();
        string? next = e.Delta > 0
            ? choices.FirstOrDefault(value => ParseDesignerZoom(value) > sceneViewScale + .001)
            : choices.LastOrDefault(value => ParseDesignerZoom(value) < sceneViewScale - .001);
        if (next != null)
        {
            DesignerZoomSelector.SelectedItem = next;
        }
        e.Handled = true;
    }

    private static double ParseDesignerZoom(string value)
    {
        return double.Parse(value.TrimEnd('%'), CultureInfo.InvariantCulture) / 100;
    }

    private void UpdateDesignerZoom()
    {
        FrameworkElement scene = DesignCanvas;
        if (DesignerZoomSelector.SelectedItem is not string zoom
            || !double.IsFinite(scene.Width) || !double.IsFinite(scene.Height) || scene.Width <= 0 || scene.Height <= 0)
        {
            return;
        }
        bool fit = zoom == "Fit";
        double width = Math.Max(1, DesignerSceneScrollViewer.ActualWidth - 1);
        double height = Math.Max(1, DesignerSceneScrollViewer.ActualHeight - 1);
        double scale = fit ? Math.Min(width / scene.Width, height / scene.Height) : ParseDesignerZoom(zoom);
        double centerX = DesignerSceneScrollViewer.ScrollableWidth > 0
            ? (DesignerSceneScrollViewer.HorizontalOffset + DesignerSceneScrollViewer.ViewportWidth / 2) / sceneViewScale : scene.Width / 2;
        double centerY = DesignerSceneScrollViewer.ScrollableHeight > 0
            ? (DesignerSceneScrollViewer.VerticalOffset + DesignerSceneScrollViewer.ViewportHeight / 2) / sceneViewScale : scene.Height / 2;
        if (Math.Abs(DesignerSceneViewbox.Width - scene.Width * scale) < .01
            && Math.Abs(DesignerSceneViewbox.Height - scene.Height * scale) < .01)
        {
            return;
        }
        sceneViewScale = scale;
        // Scale the host only. Canvas dimensions, geometry and mouse positions stay in scene coordinates.
        DesignerSceneViewbox.Width = scene.Width * scale;
        DesignerSceneViewbox.Height = scene.Height * scale;
        int revision = ++zoomRevision;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (revision != zoomRevision || !IsVisible)
            {
                return;
            }
            DesignerSceneScrollViewer.ScrollToHorizontalOffset(fit ? 0 : centerX * scale - DesignerSceneScrollViewer.ViewportWidth / 2);
            DesignerSceneScrollViewer.ScrollToVerticalOffset(fit ? 0 : centerY * scale - DesignerSceneScrollViewer.ViewportHeight / 2);
        }));
    }
}
