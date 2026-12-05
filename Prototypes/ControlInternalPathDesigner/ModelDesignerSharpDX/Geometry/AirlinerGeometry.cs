
using System.Linq;
using System.Numerics;
using HelixToolkit;
using HelixToolkit.SharpDX;

using WpfMesh = System.Windows.Media.Media3D.MeshGeometry3D;
using DxMesh = HelixToolkit.SharpDX.MeshGeometry3D;

namespace ModelDesignerSharpDX.Geometry;

public static class AirlinerGeometry
{
    private static readonly AirlinerMeshes meshes = new();

    public static DxMesh Fuselage { get; } = Convert(meshes.Fuselage);
    public static DxMesh Cockpit { get; } = Convert(meshes.Cockpit);
    public static DxMesh PassengerWindows { get; } = Convert(meshes.PassengerWindows);
    public static DxMesh Wings { get; } = Convert(meshes.Wings);
    public static DxMesh Tail { get; } = Convert(meshes.Tail);
    public static DxMesh Fin { get; } = Convert(meshes.Fin);
    public static DxMesh Rudder { get; } = Convert(meshes.Rudder);
    public static DxMesh Engines { get; } = Convert(meshes.Engines);
    public static DxMesh Spinners { get; } = Convert(meshes.Spinners);
    public static DxMesh Propeller { get; } = Convert(meshes.Propeller);

    public static DxMesh LeftFlap { get; } = Convert(AirlinerMeshes.CreateFlap(1));
    public static DxMesh RightFlap { get; } = Convert(AirlinerMeshes.CreateFlap(-1));

    public static DxMesh LeftMainGear { get; } = Convert(AirlinerMeshes.CreateGearStrut(-7, -18));
    public static DxMesh LeftMainWheel { get; } = Convert(AirlinerMeshes.CreateGearWheel(-7, -18));

    public static DxMesh RightMainGear { get; } = Convert(AirlinerMeshes.CreateGearStrut(-7, 18));
    public static DxMesh RightMainWheel { get; } = Convert(AirlinerMeshes.CreateGearWheel(-7, 18));

    public static DxMesh NoseGear { get; } = Convert(AirlinerMeshes.CreateGearStrut(45, 0));
    public static DxMesh NoseWheel { get; } = Convert(AirlinerMeshes.CreateGearWheel(45, 0));

    private static DxMesh Convert(WpfMesh mesh)
    {
        var result = new DxMesh
        {
            Positions = new Vector3Collection(
                mesh.Positions.Select(p =>
                    new Vector3((float)p.X, (float)p.Y, (float)p.Z))),

            Indices = new IntCollection(mesh.TriangleIndices),

            TextureCoordinates = new Vector2Collection(
                mesh.TextureCoordinates.Select(p =>
                    new Vector2((float)p.X, (float)p.Y)))
        };

        if (mesh.Normals.Count == mesh.Positions.Count)
        {
            result.Normals = new Vector3Collection(
                mesh.Normals.Select(n =>
                    new Vector3((float)n.X, (float)n.Y, (float)n.Z)));
        }
        else
        {
            result.UpdateNormals();
        }

        return result;
    }
}
