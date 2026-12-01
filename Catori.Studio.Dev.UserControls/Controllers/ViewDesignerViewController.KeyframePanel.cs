using System.Windows;
using System.Windows.Controls;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.Views;
using CatoriShared.Keyframes;
using CatoriUCLibrary.Views.Airliner3D;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private KeyframePanelWindow? _keyframePanel;
    private StudioRotationLabelPlacement? _rotationLabelPlacement;
    internal bool IsKeyframePanelOpen => _keyframePanel is not null;

    internal void CloseKeyframePanel()
    {
        _keyframePanel?.Close();
    }

    internal void ShowKeyframePanel()
    {
        _view.ShowKeyframePanelMessage(string.Empty);
        if (_keyframePanel is not null)
        {
            if (_keyframePanel.WindowState == WindowState.Minimized)
            {
                _keyframePanel.WindowState = WindowState.Normal;
            }
            _keyframePanel.Show();
            _keyframePanel.Activate();
            return;
        }
        if (!player.IsPlaybackPaused)
        {
            _view.ShowKeyframePanelMessage("To open the Keyframe Panel: select the airplane path, click Play, click Pause at the desired position, then right-click that path and choose Show Keyframe Panel.");
            return;
        }
        var handle = player.GetPausedHandle(_selectedGeometry?.ItemName);
        if (handle is null)
        {
            _view.ShowKeyframePanelMessage("The selected path has no paused 3D airliner. Right-click the path currently carrying the paused airplane, then open the Keyframe Panel.");
            return;
        }
        if (handle.Host.Content is not Airplane3DUC airplane)
        {
            _view.ShowKeyframePanelMessage("Right-click the active paused airplane's path to open its Keyframe Panel.");
            return;
        }
        if (KeyframeViewName is not string viewName || KeyframeSceneName is not string sceneName)
        {
            _view.ShowKeyframePanelMessage("Select a Studio view and scene before opening the Keyframe Panel.");
            return;
        }
        if (airplane.Tag is not ViewDesignerUserControls.ViewModels.SceneGeometryViewModel control
            || string.IsNullOrWhiteSpace(control.ItemName))
        {
            _view.ShowKeyframePanelMessage("This paused airplane has no named Studio control. The Keyframe Panel needs a placed, named 3D Airliner control so saved actions can target it.");
            return;
        }
        try
        {
            string path = handle.AnimationName;
            double distance = handle.CurrentDistance;
            long? sceneId = _activeScene?.LayoutSceneId;
            string file = SceneKeyframeStore.FileName(viewName, sceneName);
            var document = new KeyframePropertiesDocument(file, path, distance, "scene-control:" + control.SceneGeometryId, control.ItemName);
            double roll = airplane.PreviewRoll;
            double pitch = airplane.PreviewPitch;
            double heading = airplane.PreviewHeading;
            airplane.BeginRotationPreview();
            _view.DesignerSceneScrollViewer.ApplyTemplate();
            var viewport = _view.DesignerSceneScrollViewer.Template.FindName("PART_ScrollContentPresenter", _view.DesignerSceneScrollViewer) as FrameworkElement
                ?? _view.DesignerSceneScrollViewer;
            _rotationLabelPlacement = new StudioRotationLabelPlacement(airplane, viewport, _view.ToolbarBorder);
            _keyframePanel = new KeyframePanelWindow(airplane, path, distance, !document.IsNewFrame, () =>
            {
                if (_activeScene?.LayoutSceneId != sceneId || !player.IsPlaybackPaused || player.GetPausedHandle(path) != handle
                    || Math.Abs(handle.CurrentDistance - distance) > KeyframePropertiesDocument.DistanceTolerance)
                {
                    throw new InvalidOperationException("The paused scene or path changed. Cancel and reopen the panel.");
                }
                KeyframeRotationActions.Apply(document.Frame, "scene-control:" + control.SceneGeometryId, airplane, roll, pitch, heading, control.ItemName);
                document.Save();
                _view.ShowKeyframeMarkersCheckBox.IsChecked = true;
                _markerDefinitionFile = null;
                RefreshKeyframeMarkers();
            });
            _keyframePanel.Owner = Window.GetWindow(_view);
            _keyframePanel.Closed += (_, _) =>
            {
                _rotationLabelPlacement?.Dispose();
                _rotationLabelPlacement = null;
                _keyframePanel = null;
                _view.SceneTabs.IsEnabled = true;
                _view.LayoutItemsComboBox.IsEnabled = true;
                _view.RefreshPlaybackDiagnostics();
            };
            _view.SceneTabs.IsEnabled = false;
            _view.LayoutItemsComboBox.IsEnabled = false;
            _view.RefreshPlaybackDiagnostics();
            _keyframePanel.Show();
        }
        catch (Exception exception)
        {
            _rotationLabelPlacement?.Dispose();
            _rotationLabelPlacement = null;
            airplane.EndRotationPreview(false);
            CloseKeyframePanel();
            _view.ShowKeyframePanelMessage(exception.Message);
        }
    }
}
