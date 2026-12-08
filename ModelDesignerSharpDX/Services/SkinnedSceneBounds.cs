using System.Numerics;
using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using HelixToolkit.SharpDX.Model.Scene;

namespace ModelDesignerSharpDX.Services;

public static class SkinnedSceneBounds
{
    public static Rect3D Measure(ImportedGlbModel model, IEffectsManager effects)
    {
        var bounds = Rect3D.Empty;
        foreach (var mesh in model.Scene.Root.Traverse().OfType<MeshNode>())
        {
            if (mesh is BoneSkinMeshNode skinned)
            {
                // Read positions produced by HelixToolkit's GPU skinning; do not reskin on the CPU.
                var positions = skinned.TryGetSkinnedVertices(effects);
                if (positions is null)
                {
                    continue;
                }
                foreach (var position in positions)
                {
                    var world = Vector3.Transform(position, mesh.TotalModelMatrix);
                    if (float.IsFinite(world.X) && float.IsFinite(world.Y) && float.IsFinite(world.Z))
                    {
                        bounds.Union(new Point3D(world.X, world.Y, world.Z));
                    }
                }
            }
            else
            {
                var world = mesh.BoundsWithTransform;
                bounds.Union(new Point3D(world.Minimum.X, world.Minimum.Y, world.Minimum.Z));
                bounds.Union(new Point3D(world.Maximum.X, world.Maximum.Y, world.Maximum.Z));
            }
        }
        if (bounds.IsEmpty)
        {
            throw new InvalidOperationException("The renderer has not produced bounded skinned geometry yet.");
        }
        return bounds;
    }
}
