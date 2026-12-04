using System.IO;
using HelixToolkit.SharpDX.Assimp;

namespace ModelDesignerSharpDX.Services;

public static class GlbModelLoader
{
    public static ImportedGlbModel Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("GLB file was not found.", path);
        }
        if (!string.Equals(Path.GetExtension(path), ".glb", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Select a binary glTF (.glb) file.", nameof(path));
        }
        if (CatoriInterfaces.CatoriDataPaths.Root == CatoriInterfaces.CatoriDataPaths.StudioRoot)
        {
            path = StudioModelLibrary.Import(path);
        }
        using var importer = new Importer();
        var scene = importer.Load(path) ?? throw new InvalidOperationException("GLB import failed: " + importer.ErrorCode);
        try
        {
            // Keep the complete imported hierarchy, materials, skin and authored transforms.
            return new ImportedGlbModel(scene);
        }
        catch
        {
            scene.Root.Dispose();
            throw;
        }
    }
}
