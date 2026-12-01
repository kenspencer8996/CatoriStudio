using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;
namespace Catori.Studio.Dev.Views.VisualDesigners;
public sealed class OutfitBuilderSettingsStore
{
    private static string LastSessionPath => Path.Combine(Path.GetDirectoryName(SettingsPath)!, "last-outfit.json");
    public string? ReadLastSession()
    {
        try
        {
            return File.Exists(LastSessionPath)
                ? JsonSerializer.Deserialize<string>(File.ReadAllText(LastSessionPath))
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
    public void SaveSession(string path, OutfitBuilderSession session, BitmapSource dressed)
    {
        string folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(folder);
        session.DressedImagePath = Path.Combine(folder, "outfit-source.png");
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(dressed));
        using (var stream = File.Create(session.DressedImagePath))
        {
            encoder.Save(stream);
        }
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(session, AvatarProject.JsonOptions));
        File.Move(path + ".tmp", path, true);
        Directory.CreateDirectory(Path.GetDirectoryName(LastSessionPath)!);
        File.WriteAllText(LastSessionPath, JsonSerializer.Serialize(Path.GetFullPath(path)));
    }
    public OutfitBuilderSession LoadSession(string path)
    {
        return JsonSerializer.Deserialize<OutfitBuilderSession>(File.ReadAllText(path), AvatarProject.JsonOptions)
            ?? throw new InvalidDataException("The saved outfit settings are empty.");
    }
    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CatoriStudio", "OutfitBuilder", "last-template.json");
    public string? ReadLastTemplate()
    {
        try
        {
            return File.Exists(SettingsPath)
                ? JsonSerializer.Deserialize<string>(File.ReadAllText(SettingsPath))
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
    public void RememberTemplate(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(Path.GetFullPath(path)));
    }
}
