using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    private WorldPathPointDrag pointDrag = null!;
    private string? displayedAutoAxis;
    private bool TryBeginPathEdit(Point pointer, bool preferKeyframe)
    {
        if (drawingPath)
        {
            return TryPathMouseDown(pointer);
        }
        if (SelectedPath is { } path && !preferKeyframe)
        {
            var point = pointDrag.HitTest(path, pointer, WorldPathPointsGrid.SelectedItem as WorldPathPoint);
            if (point is not null)
            {
                double pointDistance = pointDrag.HitDistance(point.Position, pointer);
                double frameDistance = keyframeEditing.HitTest(path, pointer)
                    .Select(frame => pointDrag.HitDistance(WorldPathMetrics.PositionAtPercent(path, frame.PositionPercent), pointer))
                    .DefaultIfEmpty(double.PositiveInfinity).Min();
                if (pointDistance <= frameDistance + 0.75)
                {
                    return TryPathMouseDown(pointer);
                }
            }
        }
        return TryBeginKeyframeDrag(pointer) || TryPathMouseDown(pointer);
    }

    private bool TryPathMouseDown(Point pointer)
    {
        if (SelectedPath is not { } path)
        {
            return false;
        }
        if (drawingPath)
        {
            try
            {
                double height = DrawingHeight();
                bool added = WorldSurfacePathDrawing.AddPoint(path, Models, EditorViewer.Viewport, pointer, height);
                if (!added)
                {
                    WorldStatusText.Text = "No valid intersection with the drawing plane. Move the pointer onto the scene and try again.";
                }
                else
                {
                    UpdateDrawingStatus(true);
                }
            }
            catch (Exception exception)
            {
                WorldStatusText.Text = exception.Message;
            }
            return true;
        }
        var nearest = pointDrag.HitTest(path, pointer, WorldPathPointsGrid.SelectedItem as WorldPathPoint);
        if (nearest is null)
        {
            if (wholePathDrag.Begin(path, pointer, WorldPathPointAxisSelector.SelectedValue as string == "Z"))
            {
                Playback.Stop();
                EditorViewer.CaptureMouse();
                return true;
            }
            return false;
        }
        Playback.Stop();
        WorldPathPointsGrid.SelectedItem = nearest;
        if (pointDrag.Begin(nearest, pointer, WorldPathPointAxisSelector.SelectedValue as string ?? "Auto"))
        {
            UpdateAutoPathMode();
            EditorViewer.CaptureMouse();
        }
        else
        {
            WorldStatusText.Text = "Unable to intersect the editing plane. Rotate the camera and try again.";
        }
        return true;
    }
    private bool MovePathPoint(Point pointer, bool pressed)
    {
        if (!pressed)
        {
            return false;
        }
        if (wholePathDrag.IsDragging)
        {
            wholePathDrag.Move(pointer);
            return true;
        }
        if (!pointDrag.IsDragging)
        {
            return false;
        }
        pointDrag.Move(pointer);
        return true;
    }

    private void EndPathPointDrag()
    {
        pointDrag?.End();
        UpdateAutoPathMode();
    }

    private void PathCamera_Changed(object? sender, RoutedEventArgs e)
    {
        UpdateAutoPathMode();
    }

    private void PathCamera_Rendering(object? sender, EventArgs e)
    {
        if (drawingPath)
        {
            UpdateDrawingStatus();
            return;
        }
        if (IsEditing && SelectedPath is not null && WorldPathPointAxisSelector.SelectedValue as string == "Auto")
        {
            string axis = pointDrag.IsDragging ? pointDrag.EffectiveAxis
                : WorldPathPointDrag.ResolveAxis("Auto", EditorViewer.Viewport.Camera?.LookDirection ?? new Vector3D());
            if (axis != displayedAutoAxis)
            {
                UpdateAutoPathMode();
            }
        }
    }

    private string? displayedDrawingAxis;

    private void UpdateDrawingStatus(bool force = false)
    {
        string axis = WorldPathPointDrag.ResolveAxis("Auto", EditorViewer.Viewport.Camera?.LookDirection ?? new Vector3D());
        if (force || axis != displayedDrawingAxis)
        {
            displayedDrawingAxis = axis;
            WorldStatusText.Text = axis != "XY"
                ? "Drawing: side view — click along a vertical plane through the last point; right-click to finish."
                : "Drawing: ground plane — click at the drawing height; right-click to finish.";
        }
    }

    private void PathPointAxis_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateAutoPathMode();
    }

    private void UpdateAutoPathMode()
    {
        if (pointDrag is null || WorldStatusText is null || !IsEditing || SelectedPath is null
            || WorldPathPointAxisSelector.SelectedValue as string != "Auto" || drawingPath || (ActionZones?.IsDrawing ?? false))
        {
            return;
        }
        string axis = pointDrag.IsDragging ? pointDrag.EffectiveAxis
            : WorldPathPointDrag.ResolveAxis("Auto", EditorViewer.Viewport.Camera?.LookDirection ?? new Vector3D());
        displayedAutoAxis = axis;
        WorldStatusText.Text = "Auto — " + axis + " editing plane";
    }

    private void World_RightMouseDown(object sender, MouseButtonEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) { contextStart = new Point(double.NegativeInfinity,double.NegativeInfinity); return; }
        contextStart = e.GetPosition(EditorViewer.Viewport);
        if (IsEditing && drawingPath)
        {
            contextStart = new Point(double.NegativeInfinity, double.NegativeInfinity);
            WorldFinishPath_Click(sender, e);
            e.Handled = true;
        }
        else if (IsEditing && TryOpenKeyframeMenu(e.GetPosition(EditorViewer.Viewport)))
        {
            e.Handled = true;
        }
    }
}
