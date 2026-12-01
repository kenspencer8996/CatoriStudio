using System.Text.Json;
using System.IO;

namespace ViewDesignerUserControls.Objects;

public sealed class StudioDesignerSettings
{
    public int SchemaVersion { get; set; } = 1;
    public long CodeGenerationVersion { get; set; }
    public Dictionary<long, StudioViewDesignerSettings> Views { get; set; } = [];
}

public sealed class StudioViewDesignerSettings
{
    public long? LastRouteId { get; set; }
    public long? LastSceneId { get; set; }
    public long? LastLayoutItemId { get; set; }
    public string? LastLayoutItemName { get; set; }
    public Dictionary<long, int> SelectedPathIndexes { get; set; } = [];
}

public static class StudioDesignerSettingsStore
{
    private static readonly string SettingsFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Catori.Studio.Dev");
    private static readonly string SettingsFile = Path.Combine(SettingsFolder, "designer.settings.json");
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static event Action<long>? CodeGenerationVersionChanged;

    public static StudioDesignerSettings Load()
    {
        try
        {
            return File.Exists(SettingsFile)
                ? JsonSerializer.Deserialize<StudioDesignerSettings>(ViewSettingsMigration.RenameKeys(File.ReadAllText(SettingsFile)), Options) ?? new()
                : new();
        }
        catch (Exception)
        {
            return new();
        }
    }

    public static void Save(StudioDesignerSettings settings)
    {
        Directory.CreateDirectory(SettingsFolder);
        string temporaryFile = SettingsFile + ".tmp";
        File.WriteAllText(temporaryFile, JsonSerializer.Serialize(settings, Options));
        File.Move(temporaryFile, SettingsFile, true);
    }

    public static void SaveCodeGenerationVersion(
        StudioDesignerSettings settings,
        long version)
    {
        settings.CodeGenerationVersion = version;
        Save(settings);
        CodeGenerationVersionChanged?.Invoke(version);
    }
}

