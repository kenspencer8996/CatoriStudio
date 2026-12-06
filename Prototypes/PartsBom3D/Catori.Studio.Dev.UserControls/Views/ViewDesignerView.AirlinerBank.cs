using CatoriUCLibrary.Views.Airliner3D;
using Catori.Studio.Dev.UserControls.Objects;
using System.Windows;
using System.Windows.Controls;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private void RefreshAirlinerBankMenu(ContextMenu menu)
    {
        RefreshAirlinerSettingsMenu(menu);
        var bankMenu = menu.Items.OfType<MenuItem>().Single(entry => entry.Name == "ComponentAirlinerBankMenuItem");
        bankMenu.Visibility = menu.PlacementTarget is Airplane3DUC ? Visibility.Visible : Visibility.Collapsed;
        if (menu.PlacementTarget is not Airplane3DUC { Tag: SceneGeometryViewModel item })
        {
            return;
        }
        double bank = AirlinerScenePresentation.ParseBank(item.ControlProperties?.GetProperty("AirlinerBankDegrees"));
        foreach (MenuItem entry in bankMenu.Items)
        {
            entry.IsChecked = AirlinerScenePresentation.ParseBank(entry.Tag as string) == bank;
        }
    }

    private void AirlinerBank_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Parent: MenuItem { Parent: ContextMenu menu } } entry
            && menu.PlacementTarget is Airplane3DUC { Tag: SceneGeometryViewModel item } airplane)
        {
            _controller.SetAirliner3DBank(item, airplane, AirlinerScenePresentation.ParseBank(entry.Tag as string));
        }
    }
}
