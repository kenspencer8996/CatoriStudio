using System.Numerics;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Geometry;

public static class SimpleCarGeometry
{
    public static GroupModel3D Create(SceneComponentDefinition data)
    {
        var group = new GroupModel3D();
        double w = data.Width;
        double d = data.Depth;
        double h = data.Height;
        var body = data.Variant == "Red" ? ComponentMesh.Material(0.76f, 0.08f, 0.07f) : data.Variant == "White" ? ComponentMesh.Material(0.9f, 0.91f, 0.92f) : ComponentMesh.Material(0.08f, 0.29f, 0.7f);
        var rubber = ComponentMesh.Material(0.045f, 0.05f, 0.06f);
        var glass = ComponentMesh.Material(0.2f, 0.36f, 0.46f);
        var chrome = ComponentMesh.Material(0.65f, 0.7f, 0.74f);
        ComponentMesh.Box(group, "CarBody", 0, 0, h * 0.37, w, d, h * 0.36, body);
        ComponentMesh.Box(group, "Cabin", 0, d * 0.02, h * 0.73, w * 0.84, d * 0.49, h * 0.46, body);
        ComponentMesh.Box(group, "Windshield", 0, -d * 0.23, h * 0.76, w * 0.75, d * 0.015, h * 0.29, glass);
        ComponentMesh.Box(group, "RearWindow", 0, d * 0.27, h * 0.76, w * 0.75, d * 0.015, h * 0.29, glass);
        int part = 0;
        foreach (double side in new[] { -1d, 1d })
        {
            foreach (double axle in new[] { -0.32, 0.32 })
            {
                double x = side * w * 0.48;
                var a = new Vector3((float)(x - w * 0.07), (float)(axle * d), (float)(h * 0.19));
                var b = new Vector3((float)(x + w * 0.07), a.Y, a.Z);
                ComponentMesh.Cylinder(group, "Wheel" + part, a, b, h * 0.19, rubber);
                ComponentMesh.Cylinder(group, "Hub" + part++, new Vector3((float)(side * w * 0.558), a.Y, a.Z), new Vector3((float)(side * w * 0.563), a.Y, a.Z), h * 0.1, chrome);
            }
            ComponentMesh.Box(group, "SideWindow" + part, side * w * 0.425, d * 0.02, h * 0.77, w * 0.015, d * 0.39, h * 0.26, glass);
            ComponentMesh.Box(group, "DoorPillar" + part, side * w * 0.438, d * 0.02, h * 0.77, w * 0.012, d * 0.025, h * 0.29, body);
            ComponentMesh.Box(group, "DoorHandle" + part, side * w * 0.51, d * 0.12, h * 0.51, w * 0.015, d * 0.06, h * 0.025, chrome);
            ComponentMesh.Box(group, "Headlight" + part, side * w * 0.33, -d * 0.505, h * 0.43, w * 0.2, d * 0.015, h * 0.13, ComponentMesh.Material(1, 0.95f, 0.7f));
            ComponentMesh.Box(group, "TailLight" + part, side * w * 0.33, d * 0.505, h * 0.43, w * 0.2, d * 0.015, h * 0.11, ComponentMesh.Material(0.8f, 0.04f, 0.03f));
        }
        ComponentMesh.Box(group, "FrontBumper", 0, -d * 0.51, h * 0.27, w * 0.9, d * 0.025, h * 0.07, chrome);
        ComponentMesh.Box(group, "RearBumper", 0, d * 0.51, h * 0.27, w * 0.9, d * 0.025, h * 0.07, chrome);
        return group;
    }
}
