using System.Windows;
using System.Windows.Input;
using ModelDesignerSharpDX.Controllers;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    public WorldPathInteractionController PathInteractions
    {
        get;
        private set;
    } = null!;
    public WorldOwnedPathController OwnedPaths
    {
        get;
        private set;
    } = null!;
    public WorldArrangementController Arrangement
    {
        get;
        private set;
    } = null!;
    private void AddOwnedPath_Click(object sender, RoutedEventArgs e)
    {
        OwnedPaths.AddSelected();
    }
    private void ArrangeObjects_Click(object sender, RoutedEventArgs e)
    {
        Arrangement.Apply((string)((System.Windows.Controls.MenuItem)sender).Tag);
    }
    private void SaveObjectGroup_Click(object sender, RoutedEventArgs e)
    {
        Arrangement.Save();
    }
    private void OpenObjectGroup_Click(object sender, RoutedEventArgs e)
    {
        Arrangement.Open();
    }
    internal HelixToolkit.Wpf.SharpDX.Viewport3DX ActiveViewport => EditorViewer.Viewport;
    private void DetachBuildingChild_Click(object sender, RoutedEventArgs e)
    {
        if (Models.Selected is { } child)
        {
            Models.DetachFromBuilding(child.InstanceId);
        }
    }
    public void EndObjectGesture()
    {
        World_MouseUp(this, null!);
        EditorViewer.Viewport.StopSpin();
    }
    public WorldObjectSelectionController ObjectSelection
    {
        get;
        private set;
    } = null!;
    public bool HandleObjectClipboardKey(KeyEventArgs e)
    {
        if (!e.Handled && IsEditing && e.Key == Key.Delete && !ModelDesignerSharpDX.Services.SceneDeleteInput.IsEditingText())
        {
            var grid = ModelDesignerSharpDX.Services.SceneDeleteInput.FocusedAncestor<System.Windows.Controls.DataGrid>();
            if (ReferenceEquals(grid, WorldPathPointsGrid) || ReferenceEquals(grid, WorldPathKeyframesGrid) || WorldPathSelector.IsKeyboardFocusWithin)
            {
                EndObjectGesture();
                Playback.Stop();
                if (ReferenceEquals(grid, WorldPathPointsGrid))
                {
                    WorldDeletePoint_Click(this, e);
                }
                else if (ReferenceEquals(grid, WorldPathKeyframesGrid))
                {
                    WorldDeleteKeyframe_Click(this, e);
                }
                else
                {
                    WorldDeletePath_Click(this, e);
                }
                e.Handled = true;
                return true;
            }
        }
        return ObjectSelection.KeyDown(e);
    }
    private void CopyWorldObjects_Click(object sender, RoutedEventArgs e)
    {
        ObjectSelection.Copy();
    }
    private void PasteWorldObjects_Click(object sender, RoutedEventArgs e)
    {
        ObjectSelection.Paste();
    }
}

