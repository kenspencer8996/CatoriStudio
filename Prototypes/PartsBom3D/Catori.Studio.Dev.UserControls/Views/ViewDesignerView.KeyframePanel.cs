using System.Windows;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    internal bool IsKeyframePanelOpen => _controller.IsKeyframePanelOpen;

    private static bool IsRotationAxisSource(DependencyObject? source)
    {
        bool axis = false;
        while (source is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D)
        {
            if (source is FrameworkElement { Tag: string tag } && tag is "Roll" or "Pitch" or "Heading")
            {
                axis = true;
            }
            if (source is CatoriUCLibrary.Views.Airliner3D.Airplane3DUC airplane)
            {
                return axis && airplane.IsRotationPreviewActive;
            }
            source = System.Windows.Media.VisualTreeHelper.GetParent(source);
        }
        return false;
    }

    internal void ShowKeyframePanelMessage(string message)
    {
        KeyframePanelMessageText.Text = message;
        KeyframePanelMessageText.Visibility = string.IsNullOrWhiteSpace(message)
            ? Visibility.Collapsed : Visibility.Visible;
        if (!string.IsNullOrWhiteSpace(message))
        {
            ViewDesignerUserControls.Objects.StudioStatusService.Report(message, "Keyframe Panel");
        }
    }

    private void ShowKeyframePanel_Click(object sender, RoutedEventArgs e)
    {
        _controller.ShowKeyframePanel();
    }
}
