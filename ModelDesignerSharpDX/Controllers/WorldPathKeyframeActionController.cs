using System.Collections.ObjectModel;
using System.Windows;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldPathKeyframeActionController
{
    public WorldKeyframeComposerController Composer { get; } = new();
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
        world.WorldKeyframeTargetColumn.ItemsSource = world.Models.Items;
        Guid target = path?.EffectiveActionTargetInstanceId ?? Guid.Empty;
        var model = world.Models.Items.FirstOrDefault(item => item.InstanceId == target);
        model ??= world.WorldPathTargetSelector.SelectedItem is WorldModelInstance choice
            ? world.Models.Items.FirstOrDefault(item => item.InstanceId == choice.InstanceId) : null;
        model ??= world.Models.Items.FirstOrDefault(item => item.InstanceId == path?.TargetInstanceId);
        var available = WorldModelActionCatalog.Actions(model is null ? null : world.Models.GetControl(model.InstanceId)).Distinct().ToArray();
        world.WorldAvailableActionSelector.ItemsSource = Actions;
        if (!Actions.SequenceEqual(available))
        {
            Actions.Clear();
            foreach (string action in available)
            {
                Actions.Add(action);
            }
        }
        world.WorldAvailableActionSelector.SelectedItem ??= Actions.FirstOrDefault();
        Composer.Refresh(world, path);
    }
    public void Add(ModelWorldSharpDXUC world, WorldPathDefinition? path)
    {
        if (path is null)
        {
            world.WorldStatusText.Text = "Select a path before adding an action keyframe.";
            return;
        }
        Guid target = path.EffectiveActionTargetInstanceId;
        var model = world.Models.Items.FirstOrDefault(item => item.InstanceId == target);
        var available = WorldModelActionCatalog.Actions(model is null ? null : world.Models.GetControl(target));
        if (available.Count == 0)
        {
            world.WorldStatusText.Text = "Assign an animatable target before adding keyframes.";
            return;
        }
        string action = world.WorldAvailableActionSelector.SelectedItem as string ?? available[0];
        if (!available.Contains(action))
        {
            world.WorldStatusText.Text = "Choose an action supported by the current model.";
            return;
        }
        if (action == WorldPathStartAction.Name)
        {
            world.WorldSelectedKeyframeTarget.SelectedItem = model;
            world.WorldSelectedKeyframeAction.SelectedItem = action;
            Composer.RefreshStartPaths(world, path);
            world.WorldStatusText.Text = "Choose Path to start and Travel %, then click Add keyframe.";
            return;
        }
        var frame = new WorldPathKeyframe { Action = action, TargetInstanceId = target };
        path.Keyframes.Add(frame);
        Composer.SelectFrame(world, path, frame);
        world.WorldStatusText.Text = "Added " + action + " for " + model!.Name + ". Set its path position, value in Angle, and Seconds in the keyframe row.";
    }
    public void ShowParameters(ModelWorldSharpDXUC world, bool visible)
    {
        world.WorldKeyframeParametersColumn.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
    }
}
