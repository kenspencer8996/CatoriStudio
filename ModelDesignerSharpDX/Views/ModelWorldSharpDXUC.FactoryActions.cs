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
    public ModelDesignerSharpDX.Controllers.WorldPathKeyframeActionController KeyframeActions
    {
        get;
    } = new();
    private void RefreshActionChoices()
    {
        if (WorldKeyframeActionColumn is null)
        {
            return;
        }
        KeyframeActions.Refresh(this, SelectedPath, WorldPathKeyframesGrid.SelectedItem as WorldPathKeyframe);
    }
    private void WorldKeyframeParameters_Changed(object sender, RoutedEventArgs e)
    {
        KeyframeActions.ShowParameters(this, WorldShowKeyframeParametersCheck.IsChecked == true);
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
