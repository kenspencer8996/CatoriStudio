using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Geometry;

public static class CounterGeometry
{
    public static GroupModel3D Create(SceneComponentDefinition data)
    {
        var group = new GroupModel3D();
        double w = data.Width;
        double d = data.Depth;
        double h = data.Height;
        var baseMaterial = data.Variant == "Kitchen" ? ComponentMesh.Material(0.55f, 0.33f, 0.16f) : ComponentMesh.Material(0.7f, 0.75f, 0.78f);
        var top = data.Variant == "Kitchen" ? ComponentMesh.Material(0.2f, 0.22f, 0.24f) : ComponentMesh.Material(0.15f, 0.23f, 0.34f);
        var trim = ComponentMesh.Material(0.58f, 0.62f, 0.67f);
        ComponentMesh.Box(group, "CounterPlinth", 0, 0.025 * d, h * 0.05, w * 0.94, d * 0.87, h * 0.1, top);
        ComponentMesh.Box(group, "CounterBase", 0, 0, h * 0.5, w * 0.97, d * 0.94, h * 0.84, baseMaterial);
        ComponentMesh.Box(group, "CounterTop", 0, 0, h * 0.97, w, d, h * 0.06, top);
        int doors = Math.Max(2, (int)Math.Round(w / 0.6));
        for (int index = 0; index < doors; index++)
        {
            double x = -w * 0.48 + (index + 0.5) * w * 0.96 / doors;
            ComponentMesh.Box(group, "CabinetDoor" + index, x, -d * 0.478, h * 0.51, w * 0.94 / doors, d * 0.015, h * 0.75, baseMaterial);
            ComponentMesh.Box(group, "CabinetHandle" + index, x, -d * 0.493, h * 0.79, Math.Min(0.15, w / doors * 0.5), d * 0.02, h * 0.025, trim);
        }
        if (data.Variant == "Airport")
        {
            ComponentMesh.Box(group, "CheckInFrontPanel", 0, d * 0.49, h * 0.55, w * 0.85, d * 0.025, h * 0.45, ComponentMesh.Material(0.06f, 0.4f, 0.72f));
            ComponentMesh.Box(group, "RaisedPassengerLedge", 0, d * 0.38, h * 1.15, w, d * 0.26, h * 0.06, top);
            ComponentMesh.Box(group, "LedgeSupport", 0, d * 0.44, h * 1.05, w * 0.95, d * 0.07, h * 0.2, trim);
        }
        return group;
    }
}
