using System.Windows;
using System.Windows.Controls;
using Catori.Studio.Dev.UserControls.Objects;
using CatoriUCLibrary.Views.Airliner3D;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private void RefreshAirlinerSettingsMenu(ContextMenu menu)
    {
        var settings = menu
            .Items.OfType<MenuItem>()
            .Single(entry => entry.Name == "ComponentAirlinerSettingsMenuItem");
        settings.Visibility =
            menu.PlacementTarget is Airplane3DUC ? Visibility.Visible : Visibility.Collapsed;
        if (menu.PlacementTarget is not Airplane3DUC { Tag: SceneGeometryViewModel item } airplane)
        {
            return;
        }
        foreach (MenuItem entry in settings.Items)
        {
            string key = (string)entry.Tag;
            entry.IsChecked = key == "ShowRotationalAxis" ? airplane.ShowRotationalAxis : AirlinerScenePresentation.ParseSetting(
                item.ControlProperties?.GetProperty(key),
                key != "InitialLandingGearRetracted"
            );
        }
    }

    private void AirlinerSetting_Click(object sender, RoutedEventArgs e)
    {
        if (
            sender is MenuItem { Parent: MenuItem { Parent: ContextMenu menu } } entry
            && menu.PlacementTarget is Airplane3DUC { Tag: SceneGeometryViewModel item } airplane
        )
        {
            _controller.SetAirliner3DSetting(item, airplane, (string)entry.Tag, entry.IsChecked);
        }
    }
}
