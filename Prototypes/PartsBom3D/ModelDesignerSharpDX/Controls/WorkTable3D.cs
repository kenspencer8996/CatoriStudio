
using HelixToolkit.Geometry;
using HelixToolkit.Maths;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using SharpDX;
using SharpDX.Direct3D11;
using System;
using System.Numerics;
using System.Windows.Media;
using MediaColor = System.Windows.Media.Color;

namespace ModelDesignerSharpDX.Controls;

public sealed class WorkTable3D : GroupModel3D
{
    public const string AssetReference = "builtin:worktable";

    public const float TableLength = 6f;
    public const float TableWidth = 3f;
    public const float TableHeight = 3f;

    private const float TopThickness = 0.18f;
    private const float LegSize = 0.20f;
    private const float ShelfHeight = 0.65f;

    public WorkTable3D()
    {
        var topMaterial = CreateMaterial(
            MediaColor.FromRgb(150, 105, 65));

        var frameMaterial = CreateMaterial(
            MediaColor.FromRgb(85, 95, 105));

        var shelfMaterial = CreateMaterial(
            MediaColor.FromRgb(115, 125, 135));

        // Tabletop
        AddBox(
            0, 0, TableHeight - TopThickness / 2,
            TableLength, TableWidth, TopThickness,
            topMaterial);

        // Four legs
        float legX = TableLength / 2 - LegSize / 2 - 0.12f;
        float legY = TableWidth / 2 - LegSize / 2 - 0.12f;
        float legHeight = TableHeight - TopThickness;

        foreach (float x in new[] { -legX, legX })
        {
            foreach (float y in new[] { -legY, legY })
            {
                AddBox(
                    x, y, legHeight / 2,
                    LegSize, LegSize, legHeight,
                    frameMaterial);
            }
        }

        // Lower storage shelf
        AddBox(
            0, 0, ShelfHeight,
            TableLength - 0.45f,
            TableWidth - 0.45f,
            0.12f,
            shelfMaterial);
    }

    private void AddBox(
        float x, float y, float z,
        float length, float width, float height,
        PhongMaterial material)
    {
        var builder = new MeshBuilder();

        builder.AddBox(
            new Vector3(x, y, z),
            length, width, height);

        var mesh = builder.ToMeshGeometry3D();

        Children.Add(new MeshGeometryModel3D
        {
            Geometry = mesh,
            Material = material,
            CullMode = CullMode.None
        });
    }

    private static PhongMaterial CreateMaterial(MediaColor color)
    {
        return new PhongMaterial
        {
            DiffuseColor = new Color4(
                color.R / 255f,
                color.G / 255f,
                color.B / 255f,
                1f)
        };
    }
}
