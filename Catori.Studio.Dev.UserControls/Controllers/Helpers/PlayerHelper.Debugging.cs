using CatoriApp.Game.Objects.AnimationOnPath;

namespace Catori.Studio.Dev.UserControls.Controllers.Helpers;

public partial class PlayerHelper
{
    internal bool HasPlayback => _productionSession.HasPlayback;
    internal bool IsPlaybackPaused => _productionSession.IsPaused;
    internal PathAnimationHandle? DebugHandle => _productionSession.ActiveHandle
        ?? _productionSession.Handles.LastOrDefault(handle => handle.CurrentDistance > 0);

    internal PathAnimationHandle? GetPausedHandle(string? pathName)
    {
        var paused = _productionSession.Handles.LastOrDefault(handle => handle.IsPaused
            && string.Equals(handle.AnimationName, pathName, StringComparison.Ordinal)
            && handle.Host.Content is CatoriUCLibrary.Views.Airliner3D.Airplane3DUC);
        if (paused is not null)
        {
            return paused;
        }
        var path = _designerViewController.sceneGeometrys.FirstOrDefault(item =>
            string.Equals(item.ItemName, pathName, StringComparison.Ordinal));
        var airplane = path is null ? null : FindAirplaneForPath(path);
        return airplane is CatoriUCLibrary.Views.Airliner3D.Airplane3DUC
            ? _productionSession.Handles.LastOrDefault(handle => handle.IsPaused
                && ReferenceEquals(handle.Host.Content, airplane))
            : null;
    }

    internal void PausePlayback()
    {
        _productionSession.Pause();
    }

    internal void ResumePlayback()
    {
        if (_view.IsKeyframePanelOpen)
        {
            return;
        }
        _productionSession.Resume();
    }

    internal void StepPlayback(double distance)
    {
        if (_view.IsKeyframePanelOpen)
        {
            return;
        }
        _productionSession.StepForward(distance);
    }
}
