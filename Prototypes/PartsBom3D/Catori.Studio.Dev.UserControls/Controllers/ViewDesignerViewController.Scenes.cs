using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.ViewModels;
using Catori.Studio.Dev.UserControls.Views;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Views;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private ViewSceneRepository? _sceneRepository;
    private ViewSceneViewModel? _activeScene;
    private bool _updatingSceneSelection;
    private bool _scenesLoaded;
    long _lastRouteId;
    int _lastSceneId;
    public ViewDesignerViewController(ViewDesignerView view, long lastRouteId,string lastSceneId)
    {
        _view = view;
        _sceneRepository = new ViewSceneRepository();
        _lastRouteId = lastRouteId;
        _lastSceneId = Convert.ToInt32(lastSceneId);
        _view.SceneTabs.SelectionChanged += (_, _) => SelectScene();
    }
    private void LoadViewScenes(ViewModel location)
    {
        _sceneRepository ??= new ViewSceneRepository();
        RefreshRouteChoices();
        long? routeId = _lastRouteId > 0 ? _lastRouteId : CurrentDesignerSettings.LastRouteId;
        _selectedRoute = _routeChoices.FirstOrDefault(route => route.RouteId == routeId);
        long? sceneId = _lastSceneId > 0 ? _lastSceneId : CurrentDesignerSettings.LastSceneId;
        ApplyRouteScenes(GetRouteScenes(_selectedRoute), sceneId);
        _view.SetRouteChoices(_routeChoices, _selectedRoute);
        _scenesLoaded = true;
    }
    internal void SelectScene()
    {
        if (_updatingSceneSelection || _view.SceneTabs.SelectedItem is not ViewSceneViewModel next
            || next.LayoutSceneId == _activeScene?.LayoutSceneId)
        {
            return;
        }
        _updatingSceneSelection = true;
        var previous = _activeScene;
        if (IsKeyframePanelOpen)
        {
            RestoreSceneTab(previous);
            _updatingSceneSelection = false;
            return;
        }
        try
        {
            if (!SaveBeforeSceneChange())
            {
                RestoreSceneTab(previous);
                return;
            }
            ActivateScene(next);
            _layoutsceneid = next.LayoutSceneId;
        }
        catch (Exception exception)
        {
            if (previous is not null)
            {
                try
                {
                    ActivateScene(previous);
                }
                catch (Exception restoreError)
                {
                    System.Diagnostics.Debug.WriteLine(restoreError);
                }
            }
            RestoreSceneTab(previous);
            StudioMessageBox.Show($"The scene could not be opened.\n\n{exception.Message}", "Open Scene",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _updatingSceneSelection = false;
        }
    }

    internal void TransitionToSceneForPlayback(long sceneId, FrameworkElement? arrivingControl = null)
    {
        long? sourceSceneId = _activeScene?.LayoutSceneId;
        bool paused = player.IsPlaybackPaused;
        _view.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_activeScene?.LayoutSceneId != sourceSceneId || sceneId == sourceSceneId)
            {
                return;
            }
            var next = _view.SceneTabs.Items.OfType<ViewSceneViewModel>()
                .FirstOrDefault(scene => scene.LayoutSceneId == sceneId);
            if (next == null)
            {
                StudioMessageBox.Show($"Scene {sceneId} is not available in this route.", "Scene Playback");
                return;
            }
            var occupied = _view.DesignCanvas.Children.OfType<CatoriUCLibrary.Views.Airliner3D.Airplane3DUC>()
                .Concat(player._productionSession.Handles.Select(handle => handle.Host.Content)
                    .OfType<CatoriUCLibrary.Views.Airliner3D.Airplane3DUC>()).Distinct()
                .Where(plane => plane.BoardedPilot is not null || plane.BoardedPassenger is not null).ToList();
            var travelers = occupied.Select(plane => (Plane: plane, LeftEngine: plane.LeftEngineRunning, RightEngine: plane.RightEngineRunning, People: plane.TakeBoardedPeople())).ToList();
            _view.SceneTabs.SelectedItem = next;
            if (_activeScene?.LayoutSceneId == sceneId)
            {
                var arrivals = _view.DesignCanvas.Children.OfType<CatoriUCLibrary.Views.Airliner3D.Airplane3DUC>().ToList();
                foreach (var flight in travelers)
                {
                    string? sourceName = (flight.Plane.Tag as SceneGeometryViewModel)?.ItemName;
                    var matching = arrivals.Where(plane => (plane.Tag as SceneGeometryViewModel)?.ItemName == sourceName).ToList();
                    var target = matching.Count == 1 ? matching[0] : arrivals.Count == 1 ? arrivals[0] : null;
                    foreach (var person in flight.People)
                    {
                        Catori.Studio.Dev.UserControls.Objects.StudioSceneTravelerTransfer.Place(person, _view.DesignCanvas, new Point(100, 100));
                        target?.TryBoardPerson(person, requestDeparture: false);
                    }
                }
                player.RunPathAnimations(sceneGeometrys, startSceneEntry: true, startPaused: paused,
                    continuationName: (arrivingControl?.Tag as SceneGeometryViewModel)?.ItemName,
                    continuationType: arrivingControl?.GetType().Name);
            }
            else
            {
                foreach (var flight in travelers)
                {
                    flight.Plane.StopEngine(1);
                    flight.Plane.StopEngine(2);
                    foreach (var person in flight.People)
                    {
                        flight.Plane.TryBoardPerson(person, requestDeparture: false);
                    }
                    if (flight.LeftEngine)
                    {
                        flight.Plane.StartEngine(1);
                    }
                    if (flight.RightEngine)
                    {
                        flight.Plane.StartEngine(2);
                    }
                }
            }
        }));
    }

    private void RestoreSceneTab(ViewSceneViewModel? scene)
    {
        bool updating = _updatingSceneSelection;
        _updatingSceneSelection = true;
        _view.SceneTabs.SelectedItem = scene;
        _updatingSceneSelection = updating;
    }

    private bool SaveBeforeSceneChange()
    {
        return SaveBeforeLeavingScene("switching scenes");
    }

    private bool SaveBeforeLeavingScene(string action)
    {
        if (!_isDirty)
        {
            return true;
        }
        if (IsWorldView)
        {
            return SaveChanges();
        }
        if (_view.Scene3DPreview.Visibility == Visibility.Visible)
        {
            return SaveChanges();
        }
        if (_activeScene?.Ordinal == 0)
        {
            var result = StudioMessageBox.Show(
                $"Save pending edits before {action}?\n\nAdditions, deletions, and some settings are saved immediately. " +
                "Choose OK to save pending edits and continue, or Cancel to stay in this scene.",
                "Unsaved Scene Changes", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (result != MessageBoxResult.OK)
            {
                return false;
            }
            else
                return true;
        }
        return SaveChanges();
    }
    private void ActivateScene(ViewSceneViewModel scene)
    {
        if (IsWorldView)
        {
            ActivateWorldStage(scene);
            return;
        }
        // Read before clearing the canvas, so a database failure preserves the current scene.
        viewDesignerRepository.GetSceneGeometrys(_locationId, scene.LayoutSceneId);
        player.StopWatchingKeyframes();
        player._productionSession.Clear();
        _layoutsceneid = scene.LayoutSceneId;
        SetSceneGeometry(null);
        _lastDrawableLayoutItem = null;
        _robotDragStates.Clear();
        _airplaneDragStates.Clear();
        _view.PartSelectorControl.Visibility = Visibility.Collapsed;
        _view.LayoutComponentSelectorControl.Visibility = Visibility.Collapsed;
        _activeScene = scene;
        _view.DesignCanvas.IsEnabled = true;
        _view.SaveLayoutButton.IsEnabled = true;
        _view.ChangeSceneImageButton.IsEnabled = true;
        _view.IncludeSceneInGenerationCheckBox.IsEnabled = true;
        _view.IncludeSceneInGenerationCheckBox.IsChecked = scene.IsActive;
        _view.model.BackgroundImagePath = scene.UseUserControl ? string.Empty : ResolveSceneImage(scene.BackgroundImagePath);
        bool has3DPreview = _view.Scene3DPreview.ShowScene(scene.UseUserControl ? scene.UserControlXamlPath : string.Empty, scene.SceneModelPath, scene.SceneModelYUp, scene.Scene3DJson);
        _view.ConfigureScene3DTools(has3DPreview,
            _view.SceneTabs.Items.OfType<ViewSceneViewModel>().Where(candidate => candidate.LayoutSceneId != scene.LayoutSceneId && candidate.IsActive).Select(candidate => candidate.ToEntity()));
        _view.SceneUserControlPlaceholder.Visibility = scene.UseUserControl && !has3DPreview ? Visibility.Visible : Visibility.Collapsed;
        _view.SceneUserControlSourceText.Text = scene.UserControlXamlPath;
        _view.ChangeSceneImageButton.IsEnabled = !scene.UseUserControl;
        LoadGeometrySettings(_locationId);
        _view.RefreshPathRail();
        _view.RefreshPartAssignmentIndicators();
        _view.SceneImagePathText.Text = scene.UseUserControl ? "User control: " + scene.UserControlXamlPath : scene.BackgroundImagePath;
        CurrentDesignerSettings.LastSceneId = scene.LayoutSceneId;
        SaveDesignerSettings();
    }

    private string ResolveSceneImage(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path))
        {
            return path;
        }
        string relativeToDatabase = Path.Combine(Path.GetDirectoryName(path)!, path);
        return File.Exists(relativeToDatabase) ? relativeToDatabase : path;
    }

    internal void ShowScenesList()
    {
        if (_locationId <= 0 || _sceneRepository is null)
        {
            StudioMessageBox.Show("Open a location before managing scenes.", "Add Scene");
            return;
        }
        if (!SaveBeforeSceneChange())
        {
            return;
        }
        try
        {
            var dialog = new ViewScenesListView(_locationId, _layoutsceneid)
            {
                Owner = Window.GetWindow(_view)
            };
            dialog.ShowDialog();
            if (dialog.HasChanges)
            {
                var scenes = GetRouteScenes(_selectedRoute);
                long? preferredSceneId = scenes.Any(scene => scene.LayoutSceneId == dialog.LastEditedSceneId)
                    ? dialog.LastEditedSceneId : _activeScene?.LayoutSceneId;
                ApplyRouteScenes(scenes, preferredSceneId);
            }
        }
        catch (Exception exception)
        {
            StudioMessageBox.Show(exception.Message, "Layout Scenes", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
    internal void SetSceneGenerationEnabled(bool enabled)
    {
        if (_activeScene is null || _sceneRepository is null)
        {
            return;
        }
        try
        {
            ViewSceneEntity entity = _activeScene.ToEntity();
            entity.IsActive = enabled;
            _sceneRepository.Update(entity);
            // AddScene can activate a separate instance from the tab's ItemsSource.
            _activeScene.IsActive = enabled;
            foreach (var tabScene in _view.SceneTabs.Items.OfType<ViewSceneViewModel>())
            {
                if (tabScene.LayoutSceneId == _activeScene.LayoutSceneId)
                {
                    tabScene.IsActive = enabled;
                }
            }
            _view.SceneTabs.Items.Refresh();
        }
        catch (Exception exception)
        {
            _view.IncludeSceneInGenerationCheckBox.IsChecked = _activeScene.IsActive;
            StudioMessageBox.Show(exception.Message, "Scene Generation", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    internal void ChangeSceneImage()
    {
        if (_activeScene is null || _sceneRepository is null)
        {
            StudioMessageBox.Show("Open a location and select a scene first.", "Scene Image");
            return;
        }
        string? image = SelectSceneImage();
        if (image is null)
        {
            return;
        }
        try
        {
            ValidateSceneImage(image);
            ViewSceneEntity entity = new ViewSceneEntity
            {
                LayoutSceneId = _activeScene.LayoutSceneId,
                ViewId = _activeScene.ViewId,
                SceneName = _activeScene.SceneName,
                BackgroundImagePath = image,
                Ordinal = _activeScene.Ordinal,
                IsActive = _activeScene.IsActive
            };
            _layoutsceneid = entity.LayoutSceneId;
            _sceneRepository.UpdateImage(entity, image);
            _view.model.BackgroundImagePath = image;
            _view.SceneImagePathText.Text = image;
        }
        catch (Exception exception)
        {
            StudioMessageBox.Show(exception.Message, "Scene Image", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string? SelectSceneImage()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select scene background",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff",
            CheckFileExists = true
        };
        return dialog.ShowDialog(Window.GetWindow(_view)) == true ? dialog.FileName : null;
    }

    private static void ValidateSceneImage(string path)
    {
        if (!File.Exists(path))
        {
            throw new InvalidOperationException("Select an existing image file for this scene.");
        }
        using var stream = File.OpenRead(path);
        BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
    }

   
   

    internal void GenerateViewCode()
    {
        SaveView();
    }
}





