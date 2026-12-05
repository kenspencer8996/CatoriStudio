using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CommunityDesigner.Views;
namespace CommunityDesigner.Controllers;
/// <summary>Gives native component transforms priority until the Paths panel is explicitly opened.</summary>
public sealed class CommunityInputController
{
    private readonly CommunityDesignerWindow view;
    private readonly CommunityDesignerController controller;
    private bool transforming;
    public CommunityInputController(CommunityDesignerWindow view, CommunityDesignerController controller)
    {
        this.view = view;
        this.controller = controller;
    }
    public bool CanTransform => view.CommunitySurface.FindName("WorldPathsPanel") is FrameworkElement panel && panel.Visibility != Visibility.Visible;
    public void Begin(MouseButtonEventArgs e)
    {
        if (controller.Buildings.PlaceFromClick(e) || controller.EdgeStreets.PlaceFromClick(e))
        {
            return;
        }
        if (e.ChangedButton != MouseButton.Left || !view.CommunitySurface.Designer.Viewport.IsMouseOver || !CanTransform)
        {
            return;
        }
        var gesture = view.CommunitySurface.FindName("WorldGestureComboBox") as ComboBox;
        var axis = view.CommunitySurface.FindName("WorldAxisComboBox") as ComboBox;
        if (view.CommunitySurface.Interaction.Begin(e.GetPosition(view.CommunitySurface.Designer.Viewport), gesture?.SelectedValue as string ?? "Move", axis?.SelectedValue as string ?? "XY"))
        {
            transforming = true;
            view.CommunitySurface.CaptureMouse();
            view.CommunitySurface.Focus();
            e.Handled = true;
        }
    }
    public void Move(MouseEventArgs e)
    {
        if (transforming && e.LeftButton == MouseButtonState.Pressed)
        {
            view.CommunitySurface.Interaction.Move(e.GetPosition(view.CommunitySurface.Designer.Viewport));
            e.Handled = true;
        }
    }
    public void End(MouseButtonEventArgs e)
    {
        if (!transforming)
        {
            return;
        }
        bool moved = view.CommunitySurface.Interaction.HasMoved;
        Cancel();
        if (moved && controller.Connections.Enabled && view.CommunitySurface.Interaction.Mode == "Move")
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
        view.CommunitySurface.Interaction.End();
        if (view.CommunitySurface.IsMouseCaptured)
        {
            view.CommunitySurface.ReleaseMouseCapture();
        }
    }
}
