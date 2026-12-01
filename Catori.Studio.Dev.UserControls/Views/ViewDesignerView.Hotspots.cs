using System.Windows;
using System.Windows.Controls;
using ViewDesignerUserControls.ViewModels;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private void HotspotCanvasMenu_Opened(object sender, RoutedEventArgs e)
    {
        SelectSceneHotspotMenuItem.ItemsSource = _controller.SceneHotspots;
        SelectSceneHotspotMenuItem.IsEnabled = _controller.SceneHotspots.Count > 0;
        bool selected = LayoutItemsComboBox.SelectedItem is SceneGeometryViewModel { MajorItemType: "Hotspot" };
        EditSceneHotspotMenuItem.IsEnabled = selected;
        DeleteSceneHotspotMenuItem.IsEnabled = selected;
    }

    private void NewSceneHotspot_Click(object sender, RoutedEventArgs e)
    {
        _controller.NewHotspot();
    }

    private void SelectSceneHotspot_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: SceneGeometryViewModel hotspot })
        {
            _controller.SelectHotspot(hotspot);
        }
        e.Handled = true;
    }

    private void EditSceneHotspot_Click(object sender, RoutedEventArgs e)
    {
        if (LayoutItemsComboBox.SelectedItem is SceneGeometryViewModel hotspot)
        {
            EditSceneHotspotMenuItem.DataContext = hotspot;
            LayoutItemProperties_Click(EditSceneHotspotMenuItem, e);
        }
    }

    private void DeleteSceneHotspot_Click(object sender, RoutedEventArgs e)
    {
        _controller.DeleteSelectedHotspot();
    }
}
