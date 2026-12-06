using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StreetDesignerVisual.Views;
namespace StreetDesignerVisual.Controllers;
/// <summary>Gives native component transforms priority until the Paths panel is explicitly opened.</summary>
public sealed class StreetNetworkInputController
{
    private readonly StreetNetworkWindow view;
    private readonly StreetNetworkController controller;
    private bool transforming;
    public StreetNetworkInputController(StreetNetworkWindow view, StreetNetworkController controller)
    {
        this.view = view;
        this.controller = controller;
    }
    public bool CanTransform => view.NetworkSurface.FindName("WorldPathsPanel") is FrameworkElement panel && panel.Visibility != Visibility.Visible;
    public void Begin(MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || !view.NetworkSurface.Designer.Viewport.IsMouseOver || !CanTransform)
        {
            return;
        }
        var gesture = view.NetworkSurface.FindName("WorldGestureComboBox") as ComboBox;
        var axis = view.NetworkSurface.FindName("WorldAxisComboBox") as ComboBox;
        if (view.NetworkSurface.Interaction.Begin(e.GetPosition(view.NetworkSurface.Designer.Viewport), gesture?.SelectedValue as string ?? "Move", axis?.SelectedValue as string ?? "XY"))
        {
            transforming = true;
            view.NetworkSurface.CaptureMouse();
            view.NetworkSurface.Focus();
            e.Handled = true;
        }
    }
    public void Move(MouseEventArgs e)
    {
        if (transforming && e.LeftButton == MouseButtonState.Pressed)
        {
            view.NetworkSurface.Interaction.Move(e.GetPosition(view.NetworkSurface.Designer.Viewport));
            e.Handled = true;
        }
    }
    public void End(MouseButtonEventArgs e)
    {
        if (!transforming)
        {
            return;
        }
        bool moved = view.NetworkSurface.Interaction.HasMoved;
        Cancel();
        if (moved && controller.Connections.Enabled && view.NetworkSurface.Interaction.Mode == "Move")
        {
            controller.SnapSelected();
        }
        e.Handled = true;
    }
    public void Cancel()
    {
        if (!transforming)
        {
            return;
        }
        transforming = false;
        view.NetworkSurface.Interaction.End();
        if (view.NetworkSurface.IsMouseCaptured)
        {
            view.NetworkSurface.ReleaseMouseCapture();
        }
    }
}
