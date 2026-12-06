using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.UserControls.Objects;
using Microsoft.Data.Sqlite;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ViewDesignerTool.Objects.Data;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private long selectedChildFrameId;
    private Point childFrameOrigin;

    private long CopyContainerFeature(long sceneId, long containerId, long childId)
    {
        RequireContainerScene(sceneId);
        if (!SaveBeforeSceneChange())
        {
            throw new InvalidOperationException("Save the scene before copying.");
        }
        long id = new SceneFeatureCopyService(viewDesignerRepository.DatabasePath).Copy(_locationId, sceneId, containerId, childId);
        LoadSceneGeometry(_locationId);
        return id;
    }

    private void SetContainerResizeHandles(bool visible)
    {
        var visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        _view.ContainerTopLeftHandle.Visibility = visibility;
        _view.ContainerTopRightHandle.Visibility = visibility;
        _view.ContainerBottomLeftHandle.Visibility = visibility;
        _view.ContainerBottomRightHandle.Visibility = visibility;
        _view.ContainerMoveHandle.ToolTip = visible ? "Move container and children" : "Move shelf and its contents";
    }

    private void SelectContainerChildFrame(long id)
    {
        var item = sceneGeometrys.Single(candidate => candidate.SceneGeometryId == id);
        _view.LayoutItemsComboBox.SelectedItem = item;
        SetSceneGeometry(item);
        selectedChildFrameId = id;
        selectedContainerFrame = null;
        var frame = _view.SelectedSceneContainerHighlight;
        var bounds = item.CurrentPoints.Count > 0
            ? new Rect(new Point(item.CurrentPoints.Min(point => point.X), item.CurrentPoints.Min(point => point.Y)), new Point(item.CurrentPoints.Max(point => point.X), item.CurrentPoints.Max(point => point.Y)))
            : new Rect(item.X, item.Y, Math.Max(2, item.Width), Math.Max(2, item.Height));
        childFrameOrigin = bounds.TopLeft;
        Canvas.SetLeft(frame, bounds.X);
        Canvas.SetTop(frame, bounds.Y);
        frame.Width = Math.Max(2, bounds.Width);
        frame.Height = Math.Max(2, bounds.Height);
        frame.RenderTransform = Transform.Identity;
        frame.Visibility = Visibility.Visible;
        SetContainerResizeHandles(false);
    }

    private void AdjustChildFrame(string handle, double dx, double dy)
    {
        if (handle != "Move" || drawingContainer != null || _isDrawingEnabled)
        {
            return;
        }
        var frame = _view.SelectedSceneContainerHighlight;
        Canvas.SetLeft(frame, Canvas.GetLeft(frame) + dx);
        Canvas.SetTop(frame, Canvas.GetTop(frame) + dy);
    }

    private void SaveChildFrame(bool canceled)
    {
        long id = selectedChildFrameId;
        try
        {
            if (canceled || drawingContainer != null || _isDrawingEnabled)
            {
                return;
            }
            if (_activeScene == null || !SaveBeforeSceneChange())
            {
                throw new InvalidOperationException("Save the scene before moving a shelf.");
            }
            long sceneId = _activeScene.LayoutSceneId;
            var frame = _view.SelectedSceneContainerHighlight;
            double dx = Canvas.GetLeft(frame) - childFrameOrigin.X;
            double dy = Canvas.GetTop(frame) - childFrameOrigin.Y;
            var scene = viewDesignerRepository.GetSceneGeometrys(_locationId, sceneId);
            ChildShelfTranslation.Apply(scene.Single(item => item.SceneGeometryId == id), scene, dx, dy);
            string connection = new SqliteConnectionStringBuilder { DataSource = viewDesignerRepository.DatabasePath }.ToString();
            new SceneGeometrySaveService(connection).SaveScene(_locationId, sceneId, scene);
            LoadSceneGeometry(_locationId);
            sceneContainerEditor?.SetDrawingInstruction("Shelf and contents moved. Shape and size retained.");
        }
        catch (Exception exception)
        {
            sceneContainerEditor?.SetDrawingInstruction("Shelf was not moved: " + exception.Message);
        }
        finally
        {
            SelectContainerChildFrame(id);
        }
    }
}
