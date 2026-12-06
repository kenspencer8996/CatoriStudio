using System.Windows;
using System.Windows.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    public bool TryHandleScenePathInput(System.Windows.Input.MouseButtonEventArgs e)
    {
        if (!IsEditing)
        {
            return false;
        }
        if (InspectionMouseDown(e))
        {
            return true;
        }
        if (TryBeginPathEdit(e.GetPosition(EditorViewer.Viewport), (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0))
        {
            e.Handled = true;
            return true;
        }
        return false;
    }
    private void RefreshActionChoices()
    {
        if (WorldKeyframeActionColumn is null)
        {
            return;
        }
        Guid host = SelectedPath?.ActionTargetInstanceId ?? Guid.Empty;
        WorldKeyframeTargetColumn.ItemsSource = host == Guid.Empty ? Models.Items : Models.Items.Where(item => item.InstanceId == host).ToArray();
        var frameTarget = (WorldPathKeyframesGrid.SelectedItem as WorldPathKeyframe)?.TargetInstanceId ?? Guid.Empty;
        var model = Models.Items.FirstOrDefault(item => item.InstanceId == frameTarget);
        model ??= Models.Items.FirstOrDefault(item => item.InstanceId == host);
        model ??= WorldPathTargetSelector.SelectedItem as WorldModelInstance;
        model ??= Models.Items.FirstOrDefault(item => item.InstanceId == SelectedPath?.TargetInstanceId);
        WorldKeyframeActionColumn.ItemsSource = WorldModelActionCatalog.Actions(model is null ? null : Models.GetControl(model.InstanceId))

            .Concat(SelectedPath?.Keyframes.Select(frame => frame.Action) ?? Enumerable.Empty<string>()).Distinct().ToArray();
    }
    private void WorldKeyframe_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        RefreshActionChoices();
    }
    private void WorldTargetAction_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        RefreshActionChoices();
    }
    private void AddWorldKiosk_Click(object sender, RoutedEventArgs e)
    {
        Playback.Stop();
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance { Name = "Kiosk", ModelPath = Controls.Kiosk.Kiosk3D.AssetReference, SourceYUp = false }, 6);
    }
}
