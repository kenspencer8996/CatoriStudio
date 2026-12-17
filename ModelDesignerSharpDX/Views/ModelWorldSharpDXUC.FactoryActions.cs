using System.Windows;
using System.Windows.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    public bool TryBeginObjectHandle(Point pointer)
    {
        if (!IsEditing || !AllowModelManipulation || !Interaction.BeginHandle(pointer,WorldAxisComboBox.SelectedValue as string ?? "XY")) return false;
        Playback.Stop();EditorViewer.CaptureMouse();return true;
    }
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
        if (!drawingPath && e.ChangedButton == System.Windows.Input.MouseButton.Left
            && ObjectSelection.TrySelect(e.GetPosition(EditorViewer.Viewport), System.Windows.Input.Keyboard.Modifiers))
        {
            e.Handled = true;
            return true;
        }
        if (TryBeginObjectHandle(e.GetPosition(EditorViewer.Viewport))) { e.Handled=true;return true; }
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
    private void WorldAddAvailableAction_Click(object sender, RoutedEventArgs e)
    {
        KeyframeActions.Add(this, SelectedPath);
    }
    private void WorldKeyframeComposerTarget_Changed(object sender, SelectionChangedEventArgs e)
    {
        KeyframeActions.Composer.Refresh(this, SelectedPath);
    }
    private void WorldKeyframeComposerAction_Changed(object sender, SelectionChangedEventArgs e)
    {
        KeyframeActions.Composer.RefreshStartPaths(this, SelectedPath);
    }
    private void WorldAddComposedKeyframe_Click(object sender, RoutedEventArgs e)
    {
        KeyframeActions.Composer.Add(this, SelectedPath);
    }
    private void AddWorldKiosk_Click(object sender, RoutedEventArgs e)
    {
        Playback.Stop();
        new ModelDesignerSharpDX.Controllers.WorldWidgetPlacementController(this).Add(new WorldModelInstance { Name = "Kiosk", ModelPath = Controls.Kiosk.Kiosk3D.AssetReference, SourceYUp = false }, 6);
    }
}
