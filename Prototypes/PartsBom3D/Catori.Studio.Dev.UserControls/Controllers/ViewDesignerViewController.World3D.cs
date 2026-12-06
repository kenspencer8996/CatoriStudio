using System.Windows;
using ViewDesignerTool.Objects.Data;
using ModelDesignerSharpDX.Services;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.ViewModels;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private long loadedWorldViewId = -1;
    private bool worldEventsAttached;
    private string legacyWorldDocument = WorldSceneState.Empty;
    private long? legacyWorldSceneId;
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
            legacyWorldDocument = WorldSceneState.Capture(_view.World3D);
            var stages = (_sceneRepository ??= new ViewSceneRepository()).GetForView(_locationId).ToList();
            legacyWorldSceneId = stages.Any(stage => WorldSceneState.HasLegacyImport(stage.Scene3DJson)) ? null
                : stages.Where(stage => string.IsNullOrWhiteSpace(stage.UserControlXamlPath) && string.IsNullOrWhiteSpace(stage.Scene3DJson)).OrderBy(stage => stage.Ordinal).FirstOrDefault()?.LayoutSceneId;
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
                _view.World3D.PartsChanged += MarkDirty;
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
    public bool OpenExistingRoomTools()
    {
        if (_view.World3DHost.Visibility != Visibility.Visible)
        {
            return true;
        }
        if (_activeScene is not { LayoutSceneId: > 0 } scene)
        {
            _view.SceneImagePathText.Text = "Select a scene before opening Room Designer tools.";
            return false;
        }
        try
        {
            string path = SceneUserControlSource.ResolvePath("StudioRoomSharpDXUC.xaml");
            string definition = WorldSceneState.Capture(_view.World3D, scene.Scene3DJson);
            if (!_view.Scene3DPreview.ShowScene(path, scene.SceneModelPath, scene.SceneModelYUp, definition))
            {
                throw new InvalidOperationException("The existing Room Designer could not be opened.");
            }
            _view.World3D.CloseToolPanels();
            _view.World3D.Playback.Stop();
            scene.Scene3DJson = definition;
            scene.UserControlXamlPath = path;
            scene.UseUserControl = true;

            _view.World3DHost.Visibility = Visibility.Collapsed;
            _view.ConfigureScene3DTools(true, _view.SceneTabs.Items.OfType<ViewSceneViewModel>()
                .Where(candidate => candidate.LayoutSceneId != scene.LayoutSceneId && candidate.IsActive)
                .Select(candidate => candidate.ToEntity()));
            MarkDirty();
            return true;
        }
        catch (Exception exception)
        {
            _view.SceneImagePathText.Text = "Room Designer: " + exception.Message;
            return false;
        }
    }
    private void SaveWorldForView()
    {
        if (_activeScene is { LayoutSceneId: > 0 } scene)
        {
            string json = WorldSceneState.Capture(_view.World3D, scene.Scene3DJson);
            (_sceneRepository ??= new ViewSceneRepository()).Save3DDefinition(scene.LayoutSceneId, _locationId, json);
            scene.Scene3DJson = json;
            return;
        }
        string paths = _view.World3D.SavePathsAndActionZones();
        var rows = _view.World3D.Models.Items.Select(model => ViewWorldModelMapping.ToEntity(model, _locationId)).ToList();
        new ViewWorldModelRepository().Save(_locationId, rows);
        new ViewWorldPathRepository().Save(_locationId, paths);
        _location.View.WorldPathsJson = paths;
        _location.View.WorldModels = rows;
        legacyWorldDocument = WorldSceneState.Capture(_view.World3D);
    }
    private void ActivateWorldStage(ViewSceneViewModel scene)
    {
        LoadWorldForView();
        bool loading = _isLoading;
        _isLoading = true;
        try
        {
            _view.World3D.CloseToolPanels();
            _view.World3D.Playback.Stop();
            bool roomScene = _view.Scene3DPreview.ShowScene(scene.UseUserControl ? scene.UserControlXamlPath : string.Empty, scene.SceneModelPath, scene.SceneModelYUp, scene.Scene3DJson);
            if (scene.UseUserControl && !roomScene)
            {
                throw new InvalidOperationException("The configured 3D scene control could not be loaded: " + scene.UserControlXamlPath);
            }
            if (!roomScene)
            {
                string definition = scene.Scene3DJson;
                if (string.IsNullOrWhiteSpace(definition) && scene.LayoutSceneId == legacyWorldSceneId)
                {
                    definition = WorldSceneState.MarkLegacyImport(legacyWorldDocument);
                    scene.Scene3DJson = definition;
                }
                WorldSceneState.Load(_view.World3D, definition);
            }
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
            MarkClean();
        }
        finally
        {
            _isLoading = loading;
        }
    }
    private void ClearWorldStage()
    {
        _view.Scene3DPreview.ShowScene(string.Empty);
        WorldSceneState.Load(_view.World3D, legacyWorldDocument);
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
