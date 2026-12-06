using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.Data.Repositories;
using Catori.Studio.Dev.UserControls.Views;
using Catori.Studio.Dev.UserControls.Objects;
using ViewDesignerUserControls.ViewModels;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private SceneContainerEntity? selectedContainerFrame;
    private SceneContainerWindow? sceneContainerEditor;
    private SceneContainerEntity? drawingContainer;
    private readonly ContainerBoundsDrawingGesture containerBoundsGesture = new();
    private SceneContainerWindow? containerDrawingManager;
    private SceneContainerEntity? drawingChildContainer;
    private List<SceneContainerEntity> sceneContainers = [];

    private SceneContainerRepository ContainerRepository => new(viewDesignerRepository.DatabasePath);

    internal void OpenSceneContainers()
    {
        if (sceneContainerEditor != null)
        {
            sceneContainerEditor.Activate();
            return;
        }
        if (_activeScene == null || !SaveBeforeSceneChange())
        {
            return;
        }
        long sceneId = _activeScene.LayoutSceneId;
        SceneContainerWindow? window = null;
        window = new SceneContainerWindow(sceneId,
            () => ContainerRepository.GetByScene(sceneId), () => sceneGeometrys.ToList(),
            (container, draw) =>
            {
                RequireContainerScene(sceneId);
                if (draw)
                {
                    CancelDrawingSession();
                    HighlightSceneContainer(null);
                    drawingContainer = container;
                    containerDrawingManager = window;
                    containerBoundsGesture.Reset();
                    _view.Cursor = Cursors.Cross;
                    _view.DesignCanvas.Cursor = Cursors.Cross;
                }
                else
                {
                    if (!SaveBeforeSceneChange())
                    {
                        throw new InvalidOperationException("Save the scene before moving a container.");
                    }
                    ContainerRepository.Save(container);
                    LoadSceneGeometry(_locationId);
                }
            },
            (container, name, majorType, itemType) =>
            {
                RequireContainerScene(sceneId);
                if (!Regex.IsMatch(name, "^[A-Za-z_][A-Za-z0-9_]*$"))
                {
                    throw new ArgumentException("The child name must start with a letter or underscore, followed by letters, digits or underscores. For example: Shelf2 or SecondShelf.");
                }
                if (sceneGeometrys.Any(item => item.ItemName == name && item.SceneGeometryId != window?.EditingGeometryId))
                {
                    throw new ArgumentException($"A geometry item named '{name}' already exists in this scene. Select it to edit it, or choose another name.");
                }
                var existing = sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == window?.EditingGeometryId);
                var child = existing ?? new SceneGeometryViewModel
                {
                    ItemName = name,
                    MajorItemType = majorType,
                    ItemType = itemType,
                    SceneId = sceneId,
                    SceneContainerId = container.SceneContainerId,
                    ViewId = _locationId,
                    X = container.X,
                    Y = container.Y,
                    IsVisible = true,
                    Color = "Transparent"
                };
                child.Notes = window?.ChildDescription ?? child.Notes;
                child.ItemName = name;
                child.MajorItemType = majorType;
                child.ItemType = itemType;
                child.SceneContainerId = container.SceneContainerId;
                if (existing == null)
                {
                    child.SceneGeometryId = viewDesignerRepository.InsertSceneGeometry(child.ToEntity());
                    sceneGeometrys.Add(child);
                }
                _view.LayoutItemsComboBox.SelectedItem = child;
                SetSceneGeometry(child);
                StartDrawing(child);
                containerDrawingManager = window;
                drawingChildContainer = container;
                MarkDirty();
            },
            (id, parent) =>
            {
                RequireContainerScene(sceneId);
                if (!SaveBeforeSceneChange())
                {
                    throw new InvalidOperationException("Save the scene before changing a parent.");
                }
                ContainerRepository.Reparent(id, parent);
                LoadSceneGeometry(_locationId);
            },
            (id, children) =>
            {
                RequireContainerScene(sceneId);
                if (!SaveBeforeSceneChange())
                {
                    throw new InvalidOperationException("Save the scene before deleting a container.");
                }
                ContainerRepository.Delete(id, children);
                LoadSceneGeometry(_locationId);
            },
            id => SelectContainerChildFrame(id), HighlightSceneContainer, RotateContainerChild)
        {
            Owner = Window.GetWindow(_view)
        };
        window.ConfigureDrawingToolbar(
            (id, shape) => DrawContainerToolbarGeometry(sceneId, id, shape, window),
            (id, shape) => ChangeContainerDrawingGeometry(sceneId, id, shape, window));
        window.ConfigureCopying((containerId, childId) => CopyContainerFeature(sceneId, containerId, childId));
        window.ConfigurePropertySaving(edited => SaveContainerChildProperties(sceneId, edited));
        sceneContainerEditor = window;
        window.Closed += (_, _) => sceneContainerEditor = null;
        window.AttachScene(_view.DesignCanvas,
            id =>
            {
                RequireContainerScene(sceneId);
                DeleteComponent(sceneGeometrys.Single(item => item.SceneGeometryId == id));
            },
            () =>
            {
                CancelDrawingSession();
                CancelContainerDrawing();
                containerDrawingManager = null;
                drawingChildContainer = null;
                _view.Cursor = Cursors.Arrow;
                Mouse.OverrideCursor = null;
            });
        bool restoreLayoutLabels = _showLayoutLabels;
        SetLayoutLabelsVisible(false);
        window.Closed += (_, _) => SetLayoutLabelsVisible(restoreLayoutLabels);
        window.Show();
    }

    private void HighlightSceneContainer(SceneContainerEntity? container)
    {
        selectedChildFrameId = 0;
        SetContainerResizeHandles(true);
        selectedContainerFrame = container;
        var rectangle = _view.SelectedSceneContainerHighlight;
        rectangle.Visibility = container == null ? Visibility.Collapsed : Visibility.Visible;
        if (container == null)
        {
            return;
        }
        System.Windows.Controls.Canvas.SetLeft(rectangle, container.X);
        System.Windows.Controls.Canvas.SetTop(rectangle, container.Y);
        rectangle.Width = container.Width;
        rectangle.Height = container.Height;
        rectangle.RenderTransformOrigin = new Point(.5, .5);
        rectangle.RenderTransform = new System.Windows.Media.RotateTransform(container.RotationDegrees);
    }

    private void RequireContainerScene(long sceneId)
    {
        if (_activeScene?.LayoutSceneId != sceneId)
        {
            throw new InvalidOperationException("Return to the container's scene before editing it.");
        }
    }

    private void RefreshSceneContainers()
    {
        sceneContainers = _activeScene == null ? [] : ContainerRepository.GetByScene(_activeScene.LayoutSceneId);
        _view.SceneContainerOverlays.ItemsSource = sceneContainers;
    }

    private void CancelContainerDrawing()
    {
        drawingContainer = null;
        containerBoundsGesture.Reset();
        _view.DesignCanvas.ClearValue(System.Windows.FrameworkElement.CursorProperty);
        _view.ContainerDrawingPreview.Visibility = Visibility.Collapsed;
        if (_view.DesignCanvas.IsMouseCaptured)
        {
            _view.DesignCanvas.ReleaseMouseCapture();
        }
    }

    private bool ContainerMouseDown(MouseButtonEventArgs e)
    {
        if (drawingContainer == null)
        {
            return false;
        }
        containerBoundsGesture.Begin(e.GetPosition(_view.DesignCanvas));
        _view.ContainerDrawingPreview.Visibility = Visibility.Visible;
        ContainerMouseMove(e);
        _view.DesignCanvas.CaptureMouse();
        e.Handled = true;
        return true;
    }

    private bool ContainerMouseMove(MouseEventArgs e)
    {
        if (drawingContainer == null)
        {
            return false;
        }
        if (containerBoundsGesture.Update(e.GetPosition(_view.DesignCanvas)) is Rect bounds)
        {
            System.Windows.Controls.Canvas.SetLeft(_view.ContainerDrawingPreview, bounds.X);
            System.Windows.Controls.Canvas.SetTop(_view.ContainerDrawingPreview, bounds.Y);
            _view.ContainerDrawingPreview.Width = bounds.Width;
            _view.ContainerDrawingPreview.Height = bounds.Height;
        }
        e.Handled = true;
        return true;
    }

    private bool ContainerMouseUp(MouseButtonEventArgs e)
    {
        if (drawingContainer == null)
        {
            return false;
        }
        e.Handled = true;
        // Hiding the popup can deliver its release to the scene before a scene press.
        if (containerBoundsGesture.Start == null)
        {
            return true;
        }
        ContainerMouseMove(e);
        _view.DesignCanvas.ReleaseMouseCapture();
        if (containerBoundsGesture.Complete(e.GetPosition(_view.DesignCanvas)) is not Rect bounds)
        {
            containerDrawingManager?.SetDrawingInstruction("Click the opposite corner, or drag across the container. Right-click cancels.");
            return true;
        }
        _view.ContainerDrawingPreview.Visibility = Visibility.Collapsed;
        var item = drawingContainer;
        drawingContainer = null;
        _view.Cursor = Cursors.Arrow;
        _view.DesignCanvas.ClearValue(System.Windows.FrameworkElement.CursorProperty);
        try
        {
            RequireContainerScene(item.SceneId);
            item.LocationJSON = JsonSerializer.Serialize(new SceneContainerLocation
            {
                X = bounds.X,
                Y = bounds.Y,
                Width = bounds.Width,
                Height = bounds.Height,
                RotationDegrees = item.RotationDegrees
            });
            ContainerRepository.Save(item);
            LoadSceneGeometry(_locationId);
            ReturnContainerManager(item, $"Saved {item.Name}. You can now add its shelves.");
        }
        catch (Exception exception)
        {
            ReturnContainerManager(item, "Container was not saved: " + exception.Message);
        }
        return true;
    }

    private void ReturnContainerManager(SceneContainerEntity item, string message)
    {
        _view.Cursor = Cursors.Arrow;
        Mouse.OverrideCursor = null;
        var manager = containerDrawingManager;
        containerDrawingManager = null;
        if (manager != null)
        {
            manager.ResumeAfterDrawing(item, message);
        }
    }

    private Point ClampToContainer(Point point)
    {
        if (_selectedGeometry?.SceneContainerId is not long id || _activeScene == null)
        {
            return point;
        }
        var parent = sceneContainers.Single(item => item.SceneContainerId == id);
        var transform = new System.Windows.Media.RotateTransform(parent.RotationDegrees, parent.X + parent.Width / 2, parent.Y + parent.Height / 2);
        Point local = transform.Inverse.Transform(point);
        Point clamped = new(Math.Clamp(local.X, parent.X, parent.X + parent.Width), Math.Clamp(local.Y, parent.Y, parent.Y + parent.Height));
        return transform.Transform(clamped);
    }
}





