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
    private bool refreshing;
    public void Refresh(ModelWorldSharpDXUC world, WorldPathDefinition? path, WorldPathKeyframe? selected)
    {
        if (refreshing) return;
        refreshing = true;
        try { RefreshCore(world,path,selected); } finally { refreshing=false; }
    }
    private void RefreshCore(ModelWorldSharpDXUC world, WorldPathDefinition? path, WorldPathKeyframe? selected)
    {
        if (path is not null)
        foreach (var frame in path.Keyframes)
        {
            Guid id = frame.TargetInstanceId != Guid.Empty ? frame.TargetInstanceId : path.EffectiveActionTargetInstanceId;
            var targetModel = world.Models.Items.FirstOrDefault(m => m.InstanceId == id);
            var choices = WorldModelActionCatalog.Actions(targetModel is null ? null : world.Models.GetControl(id)).Distinct().ToArray();
            bool changedTarget = frame.AvailableActionsTarget != Guid.Empty && frame.AvailableActionsTarget != id;
            frame.AvailableActionsTarget = id;
            if (!frame.AvailableActions.SequenceEqual(choices)) frame.AvailableActions = choices;
            if (changedTarget && choices.Length > 0 && !choices.Contains(frame.Action)) frame.Action = choices[0];
        }
        Guid host = path?.ActionTargetInstanceId ?? Guid.Empty;
        world.WorldKeyframeTargetColumn.ItemsSource = world.Models.Items;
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
