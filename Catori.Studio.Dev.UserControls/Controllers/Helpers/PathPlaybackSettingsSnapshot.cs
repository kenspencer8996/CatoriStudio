using Catori.Studio.Dev.Data.Data;

namespace Catori.Studio.Dev.UserControls.Controllers.Helpers;

/// <summary>Loads each path's production settings once per Studio playback run.</summary>
internal sealed class PathPlaybackSettingsSnapshot
{
    private readonly PathProductionSettingsService _service;
    private readonly Dictionary<long, PathProductionSettings> _settings = new();

    public PathPlaybackSettingsSnapshot(string? databasePath = null)
    {
        _service = new PathProductionSettingsService(databasePath);
    }

    public PathProductionSettings Get(long pathId)
    {
        if (!_settings.TryGetValue(pathId, out var settings))
        {
            settings = _service.Get(pathId);
            _settings.Add(pathId, settings);
        }
        return settings;
    }

    public void Save(PathProductionSettings settings)
    {
        _service.Save(settings);
        _settings[settings.SourceLayoutItemId] = settings;
    }
}
