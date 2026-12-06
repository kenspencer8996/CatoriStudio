using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Catori.Studio.Dev.Data.Entities;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    internal void AdjustContainerFrame(string handle, double dx, double dy)
    {
        if (selectedChildFrameId != 0)
        {
            AdjustChildFrame(handle, dx, dy);
            return;
        }
        if (selectedContainerFrame == null || drawingContainer != null || _isDrawingEnabled)
        {
            return;
        }
        var frame = _view.SelectedSceneContainerHighlight;
        double x = Canvas.GetLeft(frame);
        double y = Canvas.GetTop(frame);
        if (handle == "Move")
        {
            var move = new RotateTransform(selectedContainerFrame.RotationDegrees).Transform(new Point(dx, dy));
            Canvas.SetLeft(frame, x + move.X);
            Canvas.SetTop(frame, y + move.Y);
            return;
        }
        // DragDelta is in the rotated frame's local coordinate system.
        double left = handle.EndsWith("Left") ? Math.Min(dx, frame.Width - 2) : 0;
        double top = handle.StartsWith("Top") ? Math.Min(dy, frame.Height - 2) : 0;
        double width = handle.EndsWith("Right") ? Math.Max(2, frame.Width + dx) : frame.Width - left;
        double height = handle.StartsWith("Bottom") ? Math.Max(2, frame.Height + dy) : frame.Height - top;
        var rotation = new RotateTransform(selectedContainerFrame.RotationDegrees);
        Point centerShift = rotation.Transform(new Point(left + (width - frame.Width) / 2, top + (height - frame.Height) / 2));
        Canvas.SetLeft(frame, x + centerShift.X - (width - frame.Width) / 2);
        Canvas.SetTop(frame, y + centerShift.Y - (height - frame.Height) / 2);
        frame.Width = width;
        frame.Height = height;
    }

    internal void SaveContainerFrame(bool canceled)
    {
        if (selectedChildFrameId != 0)
        {
            SaveChildFrame(canceled);
            return;
        }
        var container = selectedContainerFrame;
        if (container == null)
        {
            return;
        }
        if (canceled || drawingContainer != null || _isDrawingEnabled)
        {
            HighlightSceneContainer(container);
            return;
        }
        string original = container.LocationJSON;
        try
        {
            RequireContainerScene(container.SceneId);
            if (!SaveBeforeSceneChange())
            {
                HighlightSceneContainer(container);
                return;
            }
            var frame = _view.SelectedSceneContainerHighlight;
            container.LocationJSON = JsonSerializer.Serialize(new SceneContainerLocation
            {
                X = Canvas.GetLeft(frame),
                Y = Canvas.GetTop(frame),
                Width = frame.Width,
                Height = frame.Height,
                RotationDegrees = container.RotationDegrees
            });
            ContainerRepository.Save(container);
            LoadSceneGeometry(_locationId);
            sceneContainerEditor?.ResumeAfterDrawing(container, "Container frame saved. Children retain their sizes and relative positions.");
        }
        catch (Exception exception)
        {
            container.LocationJSON = original;
            HighlightSceneContainer(container);
            sceneContainerEditor?.SetDrawingInstruction("Frame was not saved: " + exception.Message);
        }
    }
}
