using System.IO;
using System.Text.Json;
using CatoriUCLibrary.Objects.Economy;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class MasterGameConfigurationStore
{
    public static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Catori.Studio.Dev", "master.game.json");
    public static MasterGameConfiguration Load()
    {
        var config = MasterGameConfiguration.Load(FilePath);
        if (!File.Exists(FilePath))
        {
            Save(config);
        }
        return config;
    }
    public static void Save(MasterGameConfiguration config)
    {
        if (config.DefaultBalance < 0 || decimal.Round(config.DefaultBalance, 2) != config.DefaultBalance || string.IsNullOrWhiteSpace(config.GameId))
        {
            throw new ArgumentException("Enter a non-negative starting balance with at most two decimal places.");
        }
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, FilePath, true);
    }
}
