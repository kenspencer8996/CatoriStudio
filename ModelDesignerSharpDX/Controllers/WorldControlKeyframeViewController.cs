using System.Windows.Controls;
using System.Windows.Data;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class WorldControlKeyframeViewController
{
    private WorldPathDefinition? path;
    private ListCollectionView? view;
    private Guid defaultTarget;
    public Guid TargetId { get; private set; }

    public bool Bind(ModelWorldSharpDXUC world, WorldPathDefinition? definition, Guid target)
    {
        Guid fallback = definition?.EffectiveActionTargetInstanceId ?? Guid.Empty;
        if (ReferenceEquals(path, definition) && TargetId == target && defaultTarget == fallback)
        {
            return true;
        }
        var grid = world.WorldPathKeyframesGrid;
        if (view is { IsEditingItem: true } && (!grid.CommitEdit(DataGridEditingUnit.Cell, true) || !grid.CommitEdit(DataGridEditingUnit.Row, true)))
        {
            world.WorldStatusText.Text = "Finish correcting the keyframe row before switching controls.";
            return false;
        }
        if (!ReferenceEquals(path, definition))
        {
            path = definition;
            view = path is null ? null : new ListCollectionView(path.Keyframes);
            if (view is not null)
            {
                view.LiveFilteringProperties.Add(nameof(WorldPathKeyframe.TargetInstanceId));
                view.IsLiveFiltering = true;
            }
        }
        TargetId = target;
        defaultTarget = fallback;
        if (view is not null)
        {
            view.Filter = item => item is WorldPathKeyframe frame && target != Guid.Empty
                && (frame.TargetInstanceId == Guid.Empty ? fallback : frame.TargetInstanceId) == target;
        }
        if (!ReferenceEquals(grid.ItemsSource, view))
        {
            grid.ItemsSource = view;
        }
        return true;
    }
}
