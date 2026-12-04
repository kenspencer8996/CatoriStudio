using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using HelixToolkit.SharpDX.Assimp;
using HelixToolkit.Wpf.SharpDX;

namespace ModelDesignerSharpDX.Services;

public sealed class ImportedGlbModel : IDisposable
{
    public HelixToolkitScene Scene { get; }
    public SceneNodeGroupModel3D Model { get; } = new();
    public Rect3D Bounds { get; }
    public int NodeCount { get; }
    public int AnimationCount => Scene.Animations?.Count ?? 0;

    public ImportedGlbModel(HelixToolkitScene scene)
    {
        Scene = scene;
        scene.Root.UpdateAllTransformMatrix();
        if (!scene.Root.TryGetBound(out var bounds))
        {
            throw new InvalidOperationException("The GLB contains no bounded geometry.");
        }
        Bounds = new Rect3D(bounds.Minimum.X, bounds.Minimum.Y, bounds.Minimum.Z,
            bounds.Maximum.X - bounds.Minimum.X, bounds.Maximum.Y - bounds.Minimum.Y, bounds.Maximum.Z - bounds.Minimum.Z);
        NodeCount = scene.Root.Traverse().Count();
        Model.AddNode(scene.Root);
    }

    public void Dispose()
    {
        Model.Dispose();
    }
}
