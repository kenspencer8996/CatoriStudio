using System.Windows;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.ViewModels;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private long loadedWorldViewId = -1;
    private bool worldEventsAttached;
    private bool IsWorldView => _location?.WorldType == ViewWorldType.ThreeDimensional;

    internal bool TryPlayWorldPaths(bool all)
    {
        if (_view.ActiveWorld3D is null)
        {
            return false;
        }
        try
        {
            var world = _view.ActiveWorld3D!;
            if (all)
            {
                world.Playback.PlayAll(world.Paths.Items);
            }
            else
            {
                var path = world.SelectedWorldPath ?? throw new InvalidOperationException("Create or select a 3D path first.");
                world.Playback.Play(path);
            }
        }
        catch (Exception exception)
        {
            _view.SceneImagePathText.Text = "3D playback: " + exception.Message;
        }
        return true;
    }
    private void LoadWorldForView()
    {
        if (!IsWorldView)
        {
            _view.World3DHost.Visibility = Visibility.Collapsed;
            return;
        }
        if (loadedWorldViewId == _locationId)
        {
            return;
        }
        var rows = new ViewWorldModelRepository().GetForView(_locationId);
        _isLoading = true;
        try
        {
            _view.World3D.Models.Load(rows.Select(ViewWorldModelMapping.ToInstance));
            WorldPathKeyframeBinding.Configure(_view.World3D);
            _view.World3D.LoadPaths(_location.View.WorldPathsJson);
            _location.View.WorldModels = rows;
            _view.World3D.IsEditing = true;
            _view.World3DHost.Visibility = Visibility.Visible;
            _view.Scene3DPreview.Visibility = Visibility.Collapsed;
            _view.SceneUserControlPlaceholder.Visibility = Visibility.Collapsed;
            _view.SaveLayoutButton.IsEnabled = true;
            _view.ConfigureScene3DTools(true, Array.Empty<ViewSceneEntity>());
            loadedWorldViewId = _locationId;
            if (!worldEventsAttached)
            {
                _view.World3D.Models.Changed += MarkDirty;
                _view.World3D.Paths.Changed += MarkDirty;
                _view.World3D.ActionZonesChanged += MarkDirty;
                _view.World3D.Playback.Changed += _view.RefreshPlaybackDiagnostics;
                if (Window.GetWindow(_view) is Window window)
                {
                    window.Closed += (_, _) => _view.World3D.Dispose();
                }
                worldEventsAttached = true;
            }
        }
        finally
        {
            _isLoading = false;
        }
    }
    private void SaveWorldForView()
    {
        string paths = _view.World3D.SavePathsAndActionZones();
        var rows = _view.World3D.Models.Items.Select(model => ViewWorldModelMapping.ToEntity(model, _locationId)).ToList();
        new ViewWorldModelRepository().Save(_locationId, rows);
        new ViewWorldPathRepository().Save(_locationId, paths);
        _location.View.WorldPathsJson = paths;
        _location.View.WorldModels = rows;
    }
    private void ActivateWorldStage(ViewSceneViewModel scene)
    {
        _view.World3D.CloseToolPanels();
        _view.World3D.Playback.Stop();
        bool roomScene = _view.Scene3DPreview.ShowScene(scene.UseUserControl ? scene.UserControlXamlPath : string.Empty, scene.SceneModelPath, scene.SceneModelYUp, scene.Scene3DJson);
        _view.World3DHost.Visibility = roomScene ? Visibility.Collapsed : Visibility.Visible;
        _view.SceneUserControlPlaceholder.Visibility = scene.UseUserControl && !roomScene ? Visibility.Visible : Visibility.Collapsed;
        _view.SceneUserControlSourceText.Text = scene.UserControlXamlPath;
        _view.ConfigureScene3DTools(true, _view.SceneTabs.Items.OfType<ViewSceneViewModel>().Where(candidate => candidate.LayoutSceneId != scene.LayoutSceneId && candidate.IsActive).Select(candidate => candidate.ToEntity()));
        _activeScene = scene;
        _layoutsceneid = scene.LayoutSceneId;
        _view.SaveLayoutButton.IsEnabled = true;
        _view.ChangeSceneImageButton.IsEnabled = false;
        _view.IncludeSceneInGenerationCheckBox.IsEnabled = true;
        _view.IncludeSceneInGenerationCheckBox.IsChecked = scene.IsActive;
        _view.SceneImagePathText.Text = "3D world · " + _location.ViewName + " · Stage: " + scene.SceneName;
        CurrentDesignerSettings.LastSceneId = scene.LayoutSceneId;
        SaveDesignerSettings();
    }
    private void ClearWorldStage()
    {
        _view.Scene3DPreview.ShowScene(string.Empty);
        _view.World3DHost.Visibility = Visibility.Visible;
        _view.SceneUserControlPlaceholder.Visibility = Visibility.Collapsed;
        _view.ConfigureScene3DTools(true, Array.Empty<ViewSceneEntity>());
        _activeScene = null;
        _layoutsceneid = 0;
        _view.SaveLayoutButton.IsEnabled = true;
        _view.ChangeSceneImageButton.IsEnabled = false;
        _view.IncludeSceneInGenerationCheckBox.IsEnabled = false;
        _view.IncludeSceneInGenerationCheckBox.IsChecked = false;
        _view.SceneImagePathText.Text = "3D world · " + _location.ViewName + " · No stages linked to this route";
    }
}
