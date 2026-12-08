using CatoriShared.AnimationHelpers;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathPreviewController
{
    public static void Configure(ModelWorldSharpDXUC world)
    {
        world.WorldPathTargetLabel.Text = "Traveler: preview sample (incoming model during scene playback)";
        world.WorldPathTargetSelector.IsEnabled = false;
        world.WorldKeyframeTargetColumn.Visibility = System.Windows.Visibility.Collapsed;
        var menu = (System.Windows.Controls.ContextMenu)world.Resources["WorldObjectMenu"];
        foreach (var item in menu.Items.OfType<System.Windows.Controls.MenuItem>())
        {
            if (item.Name is "WorldControlInternalPaths" or "WorldRestoreInternalDefault")
            {
                item.Visibility = System.Windows.Visibility.Collapsed;
            }
        }

        world.Playback.KeyframeRunnerFactory = path =>
        {
            var runner = new PathKeyframeRunner(path.Keyframes.Select(frame => new PathKeyframeTrigger(frame.PositionPercent, _ =>
            {
                world.ExecuteKeyframeAction(frame.TargetInstanceId == Guid.Empty ? path.ActionTargetInstanceId : frame.TargetInstanceId, frame.Json);
                return Task.CompletedTask;
            })));
            return percent => runner.Advance(percent, 0, false, world);
        };
    }
}
