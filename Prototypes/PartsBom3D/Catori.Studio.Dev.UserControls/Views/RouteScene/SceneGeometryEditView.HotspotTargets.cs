using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Catori.Studio.Dev.Data.Entities;

namespace ViewDesignerUserControls.Views;

public partial class SceneGeometryEditView
{
    private void HotspotAction_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (HotspotSceneTargetComboBox != null && HotspotTargetTextBox != null)
        {
            if (!_loadingHotspotAction)
            {
                HotspotTargetTextBox.Clear();
            }
            UpdateHotspotTargetControl();
        }
    }

    private void UpdateHotspotTargetControl()
    {
        bool changeScene = HotspotActionComboBox.SelectedItem?.ToString() == "ChangeScene";
        HotspotSceneTargetComboBox.Visibility = changeScene ? Visibility.Visible : Visibility.Collapsed;
        bool changeView = HotspotActionComboBox.SelectedItem?.ToString() == "ChangeView";
        HotspotViewTargetComboBox.Visibility = changeView ? Visibility.Visible : Visibility.Collapsed;
        HotspotTargetTextBox.Visibility = changeScene || changeView ? Visibility.Collapsed : Visibility.Visible;
        if (changeView)
        {
            HotspotViewTargetComboBox.SelectedItem = FindHotspotTargetView(HotspotTargetTextBox.Text.Trim());
        }
        if (changeScene)
        {
            string target = HotspotTargetTextBox.Text.Trim();
            var scene = HotspotSceneTargetComboBox.Items.Cast<ViewSceneEntity>().FirstOrDefault(scene =>
                scene.LayoutSceneId.ToString(CultureInfo.InvariantCulture) == target
                || string.Equals(scene.SceneName, target, StringComparison.OrdinalIgnoreCase));
            HotspotSceneTargetComboBox.SelectedItem = scene;
        }
    }

    private void HotspotSceneTarget_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (HotspotSceneTargetComboBox.SelectedItem is ViewSceneEntity scene)
        {
            HotspotTargetTextBox.Text = scene.LayoutSceneId.ToString(CultureInfo.InvariantCulture);
        }
    }
    private ViewEntity? FindHotspotTargetView(string? target)
    {
        return HotspotViewTargetComboBox.Items.Cast<ViewEntity>().FirstOrDefault(view =>
            string.Equals(view.ViewName, target, StringComparison.OrdinalIgnoreCase)
            || string.Equals(view.ViewName + "View", target, StringComparison.OrdinalIgnoreCase)
            || string.Equals("CatoriApp.Game.Views." + view.ViewName + "." + view.ViewName + "View", target, StringComparison.OrdinalIgnoreCase));
    }

    private void HotspotViewTarget_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (HotspotViewTargetComboBox.SelectedItem is ViewEntity view)
        {
            HotspotTargetTextBox.Text = view.ViewName;
        }
    }
}
