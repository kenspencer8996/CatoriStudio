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
        var model = WorldPathTargetSelector.SelectedItem as WorldModelInstance;
        model ??= Models.Items.FirstOrDefault(item => item.InstanceId == SelectedPath?.TargetInstanceId);
        WorldKeyframeActionColumn.ItemsSource = WorldModelActionCatalog.Actions(model?.ModelPath)
            .Concat(SelectedPath?.Keyframes.Select(frame => frame.Action) ?? Enumerable.Empty<ControlAction>()).Distinct().ToArray();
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
