using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathDefaults
{
    private static readonly Dictionary<string, string> registered = new(StringComparer.OrdinalIgnoreCase);
    public static string? DirectoryOverride
    {
        get;
        set;
    }
    private static string DirectoryPath => DirectoryOverride ?? Path.Combine(CatoriInterfaces.CatoriDataPaths.Root, "ControlInternalPathDefaults");
    private static string Key(string assetReference)
    {
        if (string.IsNullOrWhiteSpace(assetReference))
        {
            throw new ArgumentException("An asset reference is required.");
        }
        return Path.IsPathRooted(assetReference) ? Path.GetFullPath(assetReference).ToUpperInvariant() : assetReference;
    }
    private static string Filename(string assetReference)
    {
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Key(assetReference).ToUpperInvariant())));
        return Path.Combine(DirectoryPath, hash + ".internalpaths.json");
    }
    public static void Register(string assetReference, string json)
    {
        var definition = ControlInternalPathPersistence.Read(json);
        definition.Control.ModelPath = assetReference;
        registered[Key(assetReference)] = ControlInternalPathPersistence.Write(definition);
    }
    public static ControlInternalPathDefinition? Read(string assetReference)
    {
        if (registered.TryGetValue(Key(assetReference), out string? json))
        {
            return ControlInternalPathPersistence.Read(json);
        }
        string filename = Filename(assetReference);
        if (!File.Exists(filename))
        {
            return null;
        }
        var saved = JsonSerializer.Deserialize(File.ReadAllText(filename), ControlInternalPathJsonContext.Default.ControlInternalPathAssetDefault)
            ?? throw new ArgumentException("Invalid asset default.");
        if (!string.Equals(Key(saved.AssetReference), Key(assetReference), StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The saved default has a different asset reference.");
        }
        ControlInternalPathPersistence.Validate(saved.Definition);
        return ControlInternalPathDocument.Clone(saved.Definition);
    }
    public static void Save(string assetReference, ControlInternalPathDefinition source)
    {
        var definition = ControlInternalPathDocument.Clone(source);
        definition.Control.ModelPath = assetReference;
        definition.Control.InternalPathDefinitionJson = "";
        ControlInternalPathPersistence.Validate(definition);
        if (definition.Sequences.Count == 0)
        {
            throw new ArgumentException("Add a sequence and movement steps before saving an asset default. Pauses and actions are saved with the sequence.");
        }
        foreach (var sequence in definition.Sequences)
        {
            _ = ControlInternalPathCompiler.Compile(definition, sequence.SequenceId, Guid.NewGuid(), Guid.NewGuid());
        }
        string filename = Filename(assetReference);
        Directory.CreateDirectory(Path.GetDirectoryName(filename)!);
        string temporary = filename + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(new ControlInternalPathAssetDefault { AssetReference = assetReference, Definition = definition }, ControlInternalPathJsonContext.Default.ControlInternalPathAssetDefault));
            File.Move(temporary, filename, true);
            Register(assetReference, ControlInternalPathPersistence.Write(definition));
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }
    public static ControlInternalPathDefinition? CreateFor(WorldModelInstance instance)
    {
        var definition = Read(instance.ModelPath);
        if (definition is null)
        {
            return null;
        }
        definition.Control.Name = instance.Name;
        definition.Control.ModelPath = instance.ModelPath;
        var names = definition.Paths.Where(path => !path.AutoNameFromControl).Select(path => path.Name).ToList();
        foreach (var path in definition.Paths.Where(path => path.AutoNameFromControl))
        {
            path.Name = WorldControlPathNames.Next(instance.Name, names);
            names.Add(path.Name);
        }
        return definition;
    }
    public static void ApplyToNew(WorldModelInstance instance)
    {
        if (string.IsNullOrWhiteSpace(instance.InternalPathDefinitionJson) && CreateFor(instance) is { } definition)
        {
            instance.InternalPathDefinitionJson = ControlInternalPathPersistence.Write(definition);
        }
    }
    public static void Restore(WorldModelInstance instance)
    {
        var definition = CreateFor(instance) ?? throw new InvalidOperationException("This asset has no saved default internal path.");
        instance.InternalPathDefinitionJson = ControlInternalPathPersistence.Write(definition);
    }
    public static void ClearRegistered()
    {
        registered.Clear();
    }
}

