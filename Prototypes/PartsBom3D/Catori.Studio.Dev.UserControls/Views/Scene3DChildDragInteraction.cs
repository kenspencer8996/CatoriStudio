using Room3DSceneUC = RoomDesignerSharpDX.Views.StudioRoomSharpDXUC;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CatoriUCLibrary.Views;
using CatoriUCLibrary.Views.Room3D;

namespace ViewDesignerUserControls.Views;

public sealed class Scene3DChildDragInteraction
{
    private readonly ComboBox selector;
    private Point start;
    private RoomChildModel? candidate;
    public Room3DSceneUC? Scene { get; set; }

    public Scene3DChildDragInteraction(ComboBox selector)
    {
        this.selector = selector;
    }

    public void ItemDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is ComboBoxItem { DataContext: RoomChildModel model })
        {
            selector.SetCurrentValue(ComboBox.SelectedItemProperty, model);
            candidate = model;
            start = e.GetPosition(selector);
            // Keep the popup item available until a drag starts or the user releases.
            e.Handled = true;
        }
    }

    public void SelectorDown(MouseButtonEventArgs e)
    {
        if (!selector.IsDropDownOpen && selector.SelectedItem is RoomChildModel model)
        {
            candidate = model;
            start = e.GetPosition(selector);
        }
    }

    public void Move(MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            candidate = null;
            return;
        }
        if (candidate is null || Scene is null)
        {
            return;
        }
        Point point = e.GetPosition(selector);
        if (Math.Abs(point.X - start.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(point.Y - start.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }
        var payload = new DataObject();
        payload.SetData(RoomChildDragData.Format, new RoomChildDragData(Scene.Editor, candidate.Id));
        candidate = null;
        selector.SetCurrentValue(ComboBox.IsDropDownOpenProperty, false);
        DragDrop.DoDragDrop(selector, payload, DragDropEffects.Move);
        e.Handled = true;
    }

    public void ItemUp(MouseButtonEventArgs e)
    {
        candidate = null;
        selector.SetCurrentValue(ComboBox.IsDropDownOpenProperty, false);
        e.Handled = true;
    }
}

