using System.Numerics;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Geometry;

public static class ShelfGeometry
{
    public static double Surface(SceneComponentDefinition data, int level)
    {
        if (level < 0 || level >= data.Levels)
        {
            throw new ArgumentOutOfRangeException(nameof(level));
        }
        return data.Height * (0.08 + 0.88 * level / (data.Levels - 1));
    }

    public static GroupModel3D Create(SceneComponentDefinition data)
    {
        var group = new GroupModel3D();
        double w = data.Width;
        double d = data.Depth;
        double h = data.Height;
        bool industrial = data.Variant == "Industrial";
        var frame = industrial ? ComponentMesh.Material(0.16f, 0.24f, 0.3f) : ComponentMesh.Material(0.47f, 0.26f, 0.11f);
        var board = industrial ? ComponentMesh.Material(0.67f, 0.7f, 0.72f) : ComponentMesh.Material(0.67f, 0.44f, 0.22f);
        if (industrial)
        {
            int post = 0;
            foreach (double x in new[] { -w * 0.47, w * 0.47 })
            {
                foreach (double y in new[] { -d * 0.43, d * 0.43 })
                {
                    ComponentMesh.Box(group, "SteelUpright" + post++, x, y, h / 2, w * 0.035, d * 0.09, h, frame);
                }
            }
            ComponentMesh.Cylinder(group, "RearBraceA", new Vector3((float)(-w * 0.47), (float)(d * 0.43), (float)(h * 0.1)), new Vector3((float)(w * 0.47), (float)(d * 0.43), (float)(h * 0.9)), Math.Min(w, d) * 0.018, frame);
            ComponentMesh.Cylinder(group, "RearBraceB", new Vector3((float)(w * 0.47), (float)(d * 0.43), (float)(h * 0.1)), new Vector3((float)(-w * 0.47), (float)(d * 0.43), (float)(h * 0.9)), Math.Min(w, d) * 0.018, frame);
        }
        else
        {
            ComponentMesh.Box(group, "WoodLeftPanel", -w * 0.48, 0, h / 2, w * 0.04, d, h, frame);
            ComponentMesh.Box(group, "WoodRightPanel", w * 0.48, 0, h / 2, w * 0.04, d, h, frame);
            ComponentMesh.Box(group, "WoodBackPanel", 0, d * 0.48, h / 2, w, d * 0.04, h, frame);
        }
        for (int level = 0; level < data.Levels; level++)
        {
            double top = Surface(data, level);
            ComponentMesh.Box(group, "ShelfDeck" + level, 0, 0, top - h * 0.012, w * 0.94, d * 0.94, h * 0.024, board);
            if (industrial)
            {
                ComponentMesh.Box(group, "SteelFrontRail" + level, 0, -d * 0.44, top - h * 0.028, w * 0.94, d * 0.045, h * 0.05, frame);
            }
        }
        return group;
    }
}
