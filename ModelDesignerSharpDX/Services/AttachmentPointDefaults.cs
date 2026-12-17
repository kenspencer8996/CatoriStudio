using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

// Reuses the existing per-asset default convention without modifying source model files.
public static class AttachmentPointDefaults
{
    public static string? DirectoryOverride { get; set; }
    private static string DirectoryPath => DirectoryOverride ?? Path.Combine(CatoriInterfaces.CatoriDataPaths.Root, "AttachmentPointDefaults");

    private static string Key(string assetReference)
    {
        if (string.IsNullOrWhiteSpace(assetReference))
        {
            throw new ArgumentException("An asset reference is required.");
        }
        return (Path.IsPathRooted(assetReference) ? Path.GetFullPath(assetReference) : assetReference).ToUpperInvariant();
    }

    private static string Filename(string assetReference)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Key(assetReference))));
        return Path.Combine(DirectoryPath, hash + ".attachments.json");
    }

    public static void Save(string assetReference, IEnumerable<AttachmentPointDefinition> points)
    {
        string filename = Filename(assetReference);
        var definition = new AttachmentPointAssetDefault
        {
            AssetReference = assetReference,
            Points = AttachmentPointDocument.Copy(points).ToList()
        };
        string json = JsonSerializer.Serialize(definition, AttachmentPointJsonContext.Default.AttachmentPointAssetDefault);
        Directory.CreateDirectory(DirectoryPath);
        string temporary = filename + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, json, Encoding.UTF8);
            File.Move(temporary, filename, true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    public static AttachmentPointCollection Read(string assetReference)
    {
        string filename = Filename(assetReference);
        if (!File.Exists(filename))
        {
            return new AttachmentPointCollection();
        }
        var definition = JsonSerializer.Deserialize(File.ReadAllText(filename), AttachmentPointJsonContext.Default.AttachmentPointAssetDefault)
            ?? throw new JsonException("The attachment point default is empty.");
        if (definition.Version != 1 || Key(definition.AssetReference) != Key(assetReference) || definition.Points is null)
        {
            throw new ArgumentException("Unsupported attachment defaults or mismatched asset reference.");
        }
        return AttachmentPointDocument.Copy(definition.Points);
    }

    public static void ApplyToNew(WorldModelInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        if (instance.AttachmentPoints.Count == 0)
        {
            instance.AttachmentPoints = AttachmentPointDocument.Copy(Read(instance.ModelPath), true);
        }
    }
}
