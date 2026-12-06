using CatoriUCLibrary.Views.Airliner3D;
using Catori.Studio.Dev.UserControls.Objects;
using CatoriUCLibrary.Views;
using Catori.Studio.Dev.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private void ComponentFacingMenu_Opened(object sender, RoutedEventArgs e)
    {
        if (sender is not ContextMenu menu)
        {
            return;
        }
        RefreshAirlinerBankMenu(menu);
        var facing = menu.Items.OfType<MenuItem>()
            .Single(item => item.Name == "ComponentPlaneFacingMenuItem");
        facing.Visibility = menu.PlacementTarget is AirplaneUC or Airplane3DUC ? Visibility.Visible : Visibility.Collapsed;
        if (menu.PlacementTarget is Airplane3DUC { Tag: SceneGeometryViewModel item })
        {
            bool right = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.IsFacingRight ?? false;
            ((MenuItem)facing.Items[0]).IsChecked = !right;
            ((MenuItem)facing.Items[1]).IsChecked = right;
        }
        if (menu.PlacementTarget is AirplaneUC airplane)
        {
            ((MenuItem)facing.Items[0]).IsChecked = !airplane.IsFacingRight;
            ((MenuItem)facing.Items[1]).IsChecked = airplane.IsFacingRight;
        }
    }

    private void ComponentPlaneFaceLeft_Click(object sender, RoutedEventArgs e)
    {
        SetComponentPlaneFacing(sender, false);
    }

    private void ComponentPlaneFaceRight_Click(object sender, RoutedEventArgs e)
    {
        SetComponentPlaneFacing(sender, true);
    }

    private void SetComponentPlaneFacing(object sender, bool facingRight)
    {
        if (sender is MenuItem { Parent: MenuItem { Parent: ContextMenu airlinerMenu } }
            && airlinerMenu.PlacementTarget is Airplane3DUC { Tag: SceneGeometryViewModel airlinerItem } airliner)
        {
            _controller.SetAirliner3DFacing(airlinerItem, airliner, facingRight);
            return;
        }
        if (sender is MenuItem { Parent: MenuItem { Parent: ContextMenu menu } }
            && menu.PlacementTarget is AirplaneUC { Tag: SceneGeometryViewModel item } airplane)
        {
            _controller.SetAirplaneFacing(item, airplane, facingRight);
        }
    }
}
