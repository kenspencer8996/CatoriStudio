using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Services;
using RoomDesignerSharpDX.Services;

namespace RoomDesignerSharpDX.Views;

public partial class StudioRoomSharpDXUC
{
    private SceneInspection inspection = null!;
    private string inspectionMode = "";
    private Point contextStart;

    private void InitializeInspection()
    {
        var visuals = (GroupModel3D)FindResource("RoomInspectionVisuals");
        inspection = new SceneInspection(RoomViewport.Viewport, (LineGeometryModel3D)visuals.Children[0], (LineGeometryModel3D)visuals.Children[1]);
        RoomViewport.AddObject(visuals);
        inspection.Changed += () => RoomDistanceText.Text = inspection.DistanceText;
        Models.SelectionChanged += ModelInspectionSelectionChanged;
        Components.SelectionChanged += ComponentInspectionSelectionChanged;
        Models.Changed += RefreshInspection;
        Components.Changed += RefreshInspection;
    }

    private void EditorInspectionSelectionChanged()
    {
        if (Editor.SelectedModel is not null)
        {
            NativeWorldEditor?.Models.Select(null);
            Models.Select(null);
            Components.Select(null);
        }
        UpdateSelection();
    }

    private void ModelInspectionSelectionChanged()
    {
        if (Models.Selected is not null)
        {
            Editor.Select(null);
            Components.Select(null);
        }
        RefreshInspection();
    }

    private void ComponentInspectionSelectionChanged()
    {
        if (Components.Selected is not null)
        {
            Editor.Select(null);
            Models.Select(null);
        }
        RefreshInspection();
    }

    private Rect3D InspectionBounds => Components.Selected is { } component ? Components.GetControl(component.Id).WorldBounds
        : Models.Selected is { } model ? Models.GetControl(model.Id).MotionBounds : Editor.SelectedBounds;

    private void RefreshInspection()
    {
        if (inspection is null)
        {
            return;
        }
        var bounds = InspectionBounds;
        inspection.ShowBounds(IsEditing && RoomShowSize.IsChecked == true ? bounds : Rect3D.Empty);
        RoomSizeText.Text = bounds.IsEmpty ? "Select an object to see its size."
            : $"World size — X: {bounds.SizeX:0.###}  Y: {bounds.SizeY:0.###}  Z: {bounds.SizeZ:0.###} scene units";
        var position = Components.Selected is { } component ? new Point3D(component.X, component.Y, component.Z)
            : Models.Selected is { } model ? new Point3D(model.X, model.Y, model.Z) : Editor.SelectedPosition;
        RoomPositionX.Text = position.X.ToString(CultureInfo.CurrentCulture);
        RoomPositionY.Text = position.Y.ToString(CultureInfo.CurrentCulture);
        RoomPositionZ.Text = position.Z.ToString(CultureInfo.CurrentCulture);
    }

    private bool InspectionDown(MouseButtonEventArgs e)
    {
        if (!IsEditing || Navigation.IsInside)
        {
            return false;
        }
        string mode = RoomGestureSelector.SelectedValue as string ?? "Move";
        if (mode is not ("Pan" or "Measure"))
        {
            inspectionMode = "";
            return false;
        }
        Interaction.Cancel();
        var pointer = e.GetPosition(RoomViewport.Viewport);
        if (mode == "Pan")
        {
            inspection.BeginPan(pointer);
            RoomViewport.CaptureMouse();
        }
        else
        {
            if (inspectionMode != mode)
            {
                inspection.BeginMeasurement();
            }
            inspection.Measure(pointer);
        }
        inspectionMode = mode;
        e.Handled = true;
        return true;
    }

    private bool InspectionMove(MouseEventArgs e)
    {
        if (!IsEditing || Navigation.IsInside || (RoomGestureSelector.SelectedValue as string) != "Pan" || inspectionMode != "Pan" || e.LeftButton != MouseButtonState.Pressed)
        {
            return false;
        }
        inspection.Pan(e.GetPosition(RoomViewport.Viewport));
        e.Handled = true;
        return true;
    }

    private void RoomApplyPosition_Click(object sender, RoutedEventArgs e)
    {
        if (!IsEditing || Navigation.IsInside)
        {
            return;
        }
        if (!double.TryParse(RoomPositionX.Text, out double x) || !double.TryParse(RoomPositionY.Text, out double y)
            || !double.TryParse(RoomPositionZ.Text, out double z) || !double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(z))
        {
            ModelStatusText.Text = "Enter finite X, Y and Z coordinates.";
            return;
        }
        if (Components.Selected is { } component)
        {
            component.X = x;
            component.Y = y;
            component.Z = z;
        }
        else if (Models.Selected is { } model)
        {
            Models.Stop(model.Id);
            model.X = x;
            model.Y = y;
            model.Z = z;
        }
        else
        {
            SharpDXRoomChildPosition.Move(Editor, new Point3D(x, y, z));
        }
        RefreshInspection();
    }

    private void RoomShowSize_Changed(object sender, RoutedEventArgs e)
    {
        RefreshInspection();
    }

    private void RoomCopyDistance_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(RoomDistanceText.Text);
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            ModelStatusText.Text = "Clipboard is busy. Select the distance text and press Ctrl+C, or try again.";
        }
    }

    private void Room_RightDown(object sender, MouseButtonEventArgs e)
    {
        contextStart = e.GetPosition(RoomViewport.Viewport);
    }

    private void Room_RightUp(object sender, MouseButtonEventArgs e)
    {
        if (!IsEditing || e.Handled || Navigation.IsInside || Interaction.IsDrawing || (e.GetPosition(RoomViewport.Viewport) - contextStart).Length > 4)
        {
            return;
        }
        var pointer = e.GetPosition(RoomViewport.Viewport);
        if (UsesWorldEditing && NativeWorldEditor is { } native)
        {
            var nearest = RoomViewport.Viewport.FindHits(pointer).OrderBy(hit => hit.Distance).FirstOrDefault();
            if (native.Models.FindHit(nearest?.ModelHit) is not null)
            {
                return;
            }
            native.Models.Select(null);
        }
        if (!ComponentInteraction.Begin(pointer, true))
        {
            Components.Select(null);
            Models.Select(null);
            Interaction.MouseDown(pointer, true, 1);
            Interaction.EndDrag();
        }
        ComponentInteraction.Cancel();
        if (Components.Selected is null && Models.Selected is null && Editor.SelectedModel is null)
        {
            return;
        }
        var menu = (ContextMenu)FindResource("RoomObjectMenu");
        e.Handled = true;
        menu.PlacementTarget = RoomViewport;
        Dispatcher.BeginInvoke(() => menu.IsOpen = true, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void RoomPosition_Click(object sender, RoutedEventArgs e)
    {
        RefreshInspection();
        RoomPositionX.Focus();
        RoomPositionX.SelectAll();
    }

    private void RoomSize_Click(object sender, RoutedEventArgs e)
    {
        RoomShowSize.IsChecked = true;
        RefreshInspection();
    }

    private void RoomDelete_Click(object sender, RoutedEventArgs e)
    {
        Navigation.ClearInput();
        Room_LostCapture(this, null!);
        RoomViewport.ReleaseMouseCapture();
        RoomViewport.Viewport.StopSpin();
        if (Components.Selected is { } component)
        {
            Components.Remove(component.Id);
        }
        else if (Models.Selected is { } model)
        {
            Models.Remove(model.Id);
        }
        else
        {
            Editor.RemoveSelected();
        }
    }
}


