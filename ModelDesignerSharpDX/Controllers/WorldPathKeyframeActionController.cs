using System.Collections.ObjectModel;
using System.Windows;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldPathKeyframeActionController
{
    public ObservableCollection<string> Actions
    {
        get;
    } = new();
    public void Refresh(ModelWorldSharpDXUC world, WorldPathDefinition? path, WorldPathKeyframe? selected)
    {
        Guid host = path?.ActionTargetInstanceId ?? Guid.Empty;
        world.WorldKeyframeTargetColumn.ItemsSource = host == Guid.Empty ? world.Models.Items : world.Models.Items.Where(item => item.InstanceId == host).ToArray();
        Guid target = host != Guid.Empty ? host : selected?.TargetInstanceId ?? Guid.Empty;
        var model = world.Models.Items.FirstOrDefault(item => item.InstanceId == target);
        model ??= world.WorldPathTargetSelector.SelectedItem as WorldModelInstance;
        model ??= world.Models.Items.FirstOrDefault(item => item.InstanceId == path?.TargetInstanceId);
        var available = WorldModelActionCatalog.Actions(model is null ? null : world.Models.GetControl(model.InstanceId)).Distinct().ToArray();
        if (Actions.SequenceEqual(available))
        {
            return;
        }
        Actions.Clear();
        foreach (string action in available)
        {
            Actions.Add(action);
        }
    }
    public void ShowParameters(ModelWorldSharpDXUC world, bool visible)
    {
        world.WorldKeyframeParametersColumn.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
    }
}
