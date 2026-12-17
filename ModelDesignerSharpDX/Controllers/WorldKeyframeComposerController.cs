using System.Collections.ObjectModel;
using System.Globalization;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class WorldKeyframeComposerController
{
    private readonly ObservableCollection<string> actions = new();
    private Guid? pathId;
    private bool updating;
    private readonly WorldControlKeyframeViewController frames = new();

    public void Refresh(ModelWorldSharpDXUC world, WorldPathDefinition? path)
    {
        if (updating)
        {
            return;
        }
        updating = true;
        try
        {
            var targets = world.WorldSelectedKeyframeTarget;
            if (!ReferenceEquals(targets.ItemsSource, world.WorldPathTargetSelector.ItemsSource))
            {
                targets.ItemsSource = world.WorldPathTargetSelector.ItemsSource;
            }
            var selected = targets.SelectedItem as WorldModelInstance;
            if (pathId != path?.PathId || selected is not null && !world.Models.Items.Contains(selected))
            {
                pathId = path?.PathId;
                Guid id = path?.TargetInstanceId is Guid moving && moving != Guid.Empty ? moving : path?.EffectiveActionTargetInstanceId ?? Guid.Empty;
                targets.SelectedItem = world.Models.Items.FirstOrDefault(model => model.InstanceId == id);
            }
            selected = targets.SelectedItem as WorldModelInstance;
            if (!frames.Bind(world, path, selected?.InstanceId ?? Guid.Empty))
            {
                targets.SelectedItem = world.Models.Items.FirstOrDefault(model => model.InstanceId == frames.TargetId);
                return;
            }
            var available = WorldModelActionCatalog.Actions(selected is null ? null : world.Models.GetControl(selected.InstanceId));
            world.WorldSelectedKeyframeAction.ItemsSource = actions;
            if (!actions.SequenceEqual(available))
            {
                actions.Clear();
                foreach (var action in available)
                {
                    actions.Add(action);
                }
            }
            world.WorldSelectedKeyframeAction.SelectedItem ??= actions.FirstOrDefault();
            RefreshStartPaths(world, path);
        }
        finally
        {
            updating = false;
        }
    }

    public void Add(ModelWorldSharpDXUC world, WorldPathDefinition? path)
    {
        if (path is null || world.WorldSelectedKeyframeTarget.SelectedItem is not WorldModelInstance target
            || !world.Models.Items.Contains(target) || world.WorldSelectedKeyframeAction.SelectedItem is not string action)
        {
            world.WorldStatusText.Text = "Choose a path, keyframe target and keyframe action first.";
            return;
        }
        if (!WorldModelActionCatalog.Actions(world.Models.GetControl(target.InstanceId)).Contains(action))
        {
            world.WorldStatusText.Text = "Choose an action supported by the selected keyframe target.";
            return;
        }
        if (!double.TryParse(world.WorldNewKeyframePercentTextBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double percent)
            || !double.IsFinite(percent) || percent < 0 || percent > 100)
        {
            world.WorldStatusText.Text = "Enter a Travel % from 0 to 100 before adding the keyframe.";
            return;
        }
        var frame = new WorldPathKeyframe { TargetInstanceId = target.InstanceId, Action = action, PositionPercent = percent };
        if (action == WorldPathStartAction.Name)
        {
            WorldPathDefinition next = world.WorldStartPathSelector.SelectedItem as WorldPathDefinition;
            //if (world.WorldStartPathSelector.SelectedItem is not WorldPathDefinition next || next.TargetInstanceId != target.InstanceId || next.PathId == path.PathId)
            //{
            //    world.WorldStatusText.Text = "Choose a path assigned to another control before adding Start path.";
            //    return;
            //}
            frame.StartPathId = next.PathId;
        }
        path.Keyframes.Add(frame);
        world.WorldPathKeyframesGrid.SelectedItem = frame;
        world.WorldStatusText.Text = "Added " + action + " for " + target.Name + " at " + percent.ToString("0.##", CultureInfo.CurrentCulture) + "% of travel. Edit its value and duration in the new row.";
    }

    public void RefreshStartPaths(ModelWorldSharpDXUC world, WorldPathDefinition? path)
    {
        bool starting = world.WorldSelectedKeyframeAction.SelectedItem as string == WorldPathStartAction.Name;
        world.WorldStartPathPanel.Visibility = starting ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        var selectedId = (world.WorldStartPathSelector.SelectedItem as WorldPathDefinition)?.PathId;
        var target = world.WorldSelectedKeyframeTarget.SelectedItem as WorldModelInstance;
        //var choices = world.Paths.Items.Where(item => item.PathId != path?.PathId && item.TargetInstanceId == target?.InstanceId
        //    && target is not null && target.InstanceId != path?.TargetInstanceId).ToArray();
        var choices = world.Paths.Items.Where(item => item.PathId != path?.PathId) ;
          
        world.WorldStartPathSelector.ItemsSource = choices;
        world.WorldStartPathSelector.SelectedItem = choices.FirstOrDefault(item => item.PathId == selectedId) ?? choices.FirstOrDefault();
        world.WorldKeyframeStartPathColumn.ItemsSource = world.Paths.Items;
    }

    public bool SelectFrame(ModelWorldSharpDXUC world, WorldPathDefinition path, WorldPathKeyframe frame)
    {
        if (!path.Keyframes.Contains(frame))
        {
            return false;
        }
        Guid id = frame.TargetInstanceId == Guid.Empty ? path.EffectiveActionTargetInstanceId : frame.TargetInstanceId;
        var target = world.Models.Items.FirstOrDefault(model => model.InstanceId == id);
        if (target is null)
        {
            return false;
        }
        world.WorldSelectedKeyframeTarget.SelectedItem = target;
        Refresh(world, path);
        if (frames.TargetId != id)
        {
            return false;
        }
        world.WorldPathKeyframesGrid.SelectedItem = frame;
        return true;
    }
}
