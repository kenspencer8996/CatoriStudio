using Catori.Studio.Dev.Data.Repositories;
using Catori.Studio.Dev.UserControls.ViewModels;
using System.Windows;
using ViewDesignerUserControls.Views;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private List<RouteViewModel> _routeChoices = new();
    private RouteViewModel? _selectedRoute;

    internal void RefreshRouteChoices()
    {
        if (_locationId <= 0)
        {
            _view.SetRouteChoices(_routeChoices, _selectedRoute);
            return;
        }
        try
        {
            _routeChoices = new RouteRepository().GetByViewId(_locationId)
                .Select(entity => new RouteViewModel(entity)).OrderBy(route => route.RouteName).ToList();
            _selectedRoute = _routeChoices.FirstOrDefault(route => route.RouteId == _selectedRoute?.RouteId);
            _view.SetRouteChoices(_routeChoices, _selectedRoute);
        }
        catch (Exception exception)
        {
            StudioMessageBox.Show(exception.Message, "Load Routes", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    internal bool SelectRoute(RouteViewModel? route)
    {
        if (_sceneRepository == null || _locationId <= 0)
        {
            return false;
        }
        try
        {
            var scenes = GetRouteScenes(route);
            if (!SaveBeforeSceneChange())
            {
                _view.SetRouteChoices(_routeChoices, _selectedRoute);
                return false;
            }
            ApplyRouteScenes(scenes, _activeScene?.LayoutSceneId);
            _selectedRoute = route;
            CurrentDesignerSettings.LastRouteId = route?.RouteId;
            SaveDesignerSettings();
            _view.SetRouteChoices(_routeChoices, _selectedRoute);
            return true;
        }
        catch (Exception exception)
        {
            _view.SetRouteChoices(_routeChoices, _selectedRoute);
            StudioMessageBox.Show($"The route could not be opened.\n\n{exception.Message}", "Open Route",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    private List<ViewSceneViewModel> GetRouteScenes(RouteViewModel? route)
    {
        var entities = route == null
            ? _sceneRepository!.GetForView(_locationId)
            : _sceneRepository!.GetByRouteId(route.RouteId);
        return entities.Where(scene => scene.ViewId == _locationId)
            .Select(scene => new ViewSceneViewModel(scene)).ToList();
    }

    private void ApplyRouteScenes(List<ViewSceneViewModel> scenes, long? preferredSceneId)
    {
        var selected = scenes.FirstOrDefault(scene => scene.LayoutSceneId == preferredSceneId)
            ?? scenes.FirstOrDefault();
        _updatingSceneSelection = true;
        try
        {
            if (selected != null)
            {
                ActivateScene(selected);
            }
            else
            {
                ClearRouteScene();
            }
            _view.SceneTabs.ItemsSource = scenes;
            _view.SceneTabs.SelectedItem = selected;
        }
        finally
        {
            _updatingSceneSelection = false;
        }
    }

    private void ClearRouteScene()
    {
        if (IsWorldView)
        {
            ClearWorldStage();
            return;
        }
        _isLoading = true;
        try
        {
            CancelDrawingSession();
            player._productionSession.Clear();
            SetSceneGeometry(null);
            _lastDrawableLayoutItem = null;
            _robotDragStates.Clear();
            _airplaneDragStates.Clear();
            ClearAllRenderedVisuals(includeRobots: true);
            if (sceneGeometrys != null)
            {
                foreach (var item in sceneGeometrys)
                {
                    item.PropertyChanged -= OnLayoutItemPropertyChanged;
                }
                sceneGeometrys.Clear();
            }
            _activeScene = null;
            _view.PartSelectorControl.Visibility = Visibility.Collapsed;
            _view.LayoutComponentSelectorControl.Visibility = Visibility.Collapsed;
            _view.model.BackgroundImagePath = string.Empty;
            _view.TotalLayoutItemsLabel.Content = 0;
            _view.IncludeSceneInGenerationCheckBox.IsEnabled = false;
            _view.IncludeSceneInGenerationCheckBox.IsChecked = false;
            _view.SceneImagePathText.Text = "No scenes linked to this route. Choose another route or All scenes.";
            _view.DesignCanvas.IsEnabled = false;
            _view.SaveLayoutButton.IsEnabled = false;
            _view.ChangeSceneImageButton.IsEnabled = false;
            _view.RefreshPathRail();
            _view.RefreshPartAssignmentIndicators();
            MarkClean();
        }
        finally
        {
            _isLoading = false;
        }
    }
}

