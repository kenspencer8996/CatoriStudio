using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Services;

namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    private SceneInspection inspection = null!;
    private Point contextStart;
    private bool startingPlayback;
    private string inspectionMode = "";

    private void InitializeInspection()
    {
        var visuals = (GroupModel3D)FindResource("WorldInspectionVisuals");
        inspection = new SceneInspection(EditorViewer.Viewport, (LineGeometryModel3D)visuals.Children[0], (LineGeometryModel3D)visuals.Children[1]);
        EditorViewer.AddObject(visuals);
        inspection.Changed += () => WorldDistanceText.Text = inspection.DistanceText;
    }

    public void SetPanMode(bool enabled)
    {
        EndPathPointDrag();
        wholePathDrag.End();
        Interaction.End();
        inspection.EndPan();
        if (EditorViewer.IsMouseCaptured)
        {
            EditorViewer.ReleaseMouseCapture();
        }
        WorldGestureComboBox.SelectedValue = enabled ? "Pan" : "Move";
    }

    private void StopForModelEdit()
    {
        if (!startingPlayback)
        {
            Playback.Stop();
        }
    }

    private bool InspectionMouseDown(MouseButtonEventArgs e)
    {
        if (!IsEditing)
        {
            return false;
        }
        string mode = WorldGestureComboBox.SelectedValue as string ?? "Move";
        if (mode is not ("Pan" or "Measure"))
        {
            inspectionMode = "";
            return false;
        }
        var point = e.GetPosition(EditorViewer.Viewport);
        if (mode == "Pan")
        {
            inspection.BeginPan(point);
            EditorViewer.CaptureMouse();
        }
        else
        {
            if (inspectionMode != mode)
            {
                inspection.BeginMeasurement();
            }
            inspection.Measure(point);
        }
        inspectionMode = mode;
        e.Handled = true;
        return true;
    }

    private bool InspectionMouseMove(MouseEventArgs e)
    {
        if ((WorldGestureComboBox.SelectedValue as string) != "Pan" || inspectionMode != "Pan" || e.LeftButton != MouseButtonState.Pressed)
        {
            return false;
        }
        inspection.Pan(e.GetPosition(EditorViewer.Viewport));
        e.Handled = true;
        return true;
    }

    private void UpdateSizeDisplay(Rect3D bounds)
    {
        if (inspection is null)
        {
            return;
        }
        inspection.ShowBounds(WorldShowSizeCheckBox.IsChecked == true ? bounds : Rect3D.Empty);
        WorldSizeText.Text = bounds.IsEmpty ? "Select an object to see its size."
            : $"World size — X: {bounds.SizeX:0.###}  Y: {bounds.SizeY:0.###}  Z: {bounds.SizeZ:0.###} scene units";
    }

    private void ShowSize_Changed(object sender, RoutedEventArgs e)
    {
        if (inspection is not null)
        {
            UpdateHandles();
        }
    }

    private void CopyDistance_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(WorldDistanceText.Text);
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            WorldStatusText.Text = "Clipboard is busy. Select the distance text and press Ctrl+C, or try again.";
        }
    }

    private void World_RightMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!IsEditing || e.Handled || (e.GetPosition(EditorViewer.Viewport) - contextStart).Length > 4)
        {
            return;
        }
        var pointer = e.GetPosition(EditorViewer.Viewport);
        Dispatcher.BeginInvoke(() => ShowContextMenu(pointer), System.Windows.Threading.DispatcherPriority.Input);
    }

    public void ShowContextMenu(Point pointer)
    {
        if (!AllowModelManipulation)
        {
            return;
        }
        var selected = EditorViewer.Viewport.FindHits(pointer).OrderBy(hit => hit.Distance)
            .Select(hit => Models.FindHit(hit.ModelHit)).FirstOrDefault(model => model is not null);
        if (selected is null)
        {
            return;
        }
        Models.Select(selected);
        var menu = (ContextMenu)FindResource("WorldObjectMenu");
        menu.Items.OfType<MenuItem>().Single(item => item.Name == "WorldAddOwnedPath").Visibility = Models.GetControl(selected.InstanceId).Children.OfType<IWorldPathProvider>().Any()
            ? Visibility.Visible : Visibility.Collapsed;
        Buildings.UpdateMenu(menu);
        Streets.UpdateMenu(menu);
        menu.PlacementTarget = EditorViewer;
        menu.IsOpen = true;
    }

    private void ContextMove_Click(object sender, RoutedEventArgs e)
    {
        WorldGestureComboBox.SelectedIndex = 0;
        WorldAxisComboBox.SelectedValue = ((MenuItem)sender).Tag;
    }

    private void ContextSize_Click(object sender, RoutedEventArgs e)
    {
        WorldShowSizeCheckBox.IsChecked = true;
        UpdateHandles();
    }

    private void ContextFit_Click(object sender, RoutedEventArgs e)
    {
        if (Models.Selected is { } selected)
        {
            EditorViewer.FitBounds(Models.GetControl(selected.InstanceId).WorldBounds);
        }
    }
}
