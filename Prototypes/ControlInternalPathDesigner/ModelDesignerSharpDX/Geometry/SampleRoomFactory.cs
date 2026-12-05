using System.Numerics;
using HelixToolkit.Maths;
using HelixToolkit.Wpf.SharpDX;

namespace ModelDesignerSharpDX.Geometry;

public static class SampleRoomFactory
{
    public static GroupModel3D Create()
    {
        var room = new GroupModel3D { Name = "SampleRoom" };
        var floor = Material(0.55f, 0.39f, 0.24f);
        var wall = Material(0.79f, 0.83f, 0.86f);
        var wood = Material(0.38f, 0.19f, 0.09f);
        var blue = Material(0.12f, 0.45f, 0.72f);
        var orange = Material(0.95f, 0.4f, 0.12f);
        var green = Material(0.2f, 0.65f, 0.4f);
        room.Children.Add(PrimitiveGeometry.Box("Floor", new Vector3(0, 0, -0.1f), 8.32f, 6.32f, 0.2f, floor));
        // Back wall split into piers and a header leaves a real 1.6 x 2.35 doorway.
        room.Children.Add(PrimitiveGeometry.Box("BackLeft", new Vector3(-2.4f, 3.08f, 1.7f), 3.2f, 0.16f, 3.4f, wall));
        room.Children.Add(PrimitiveGeometry.Box("BackRight", new Vector3(2.4f, 3.08f, 1.7f), 3.2f, 0.16f, 3.4f, wall));
        room.Children.Add(PrimitiveGeometry.Box("DoorHeader", new Vector3(0, 3.08f, 2.875f), 1.6f, 0.16f, 1.05f, wall));
        room.Children.Add(PrimitiveGeometry.Box("LeftWall", new Vector3(-4.08f, 0, 1.7f), 0.16f, 6.32f, 3.4f, wall));
        room.Children.Add(PrimitiveGeometry.Box("RightWall", new Vector3(4.08f, 0, 1.7f), 0.16f, 6.32f, 3.4f, wall));
        room.Children.Add(CreateTable(wood));
        room.Children.Add(CreateShelf(wood));
        room.Children.Add(PrimitiveGeometry.Box("TableBlueBox", new Vector3(-1.3f, -0.4f, 1.02f), 0.4f, 0.4f, 0.4f, blue));
        room.Children.Add(PrimitiveGeometry.Sphere("TableOrangeSphere", new Vector3(-0.65f, -0.4f, 1.07f), 0.25f, orange));
        room.Children.Add(PrimitiveGeometry.Box("FloorGreenCrate", new Vector3(1.7f, -1.4f, 0.35f), 0.7f, 0.7f, 0.7f, green));
        room.Children.Add(PrimitiveGeometry.Box("ShelfBlueBox", new Vector3(-2.7f, 2.55f, 1.32f), 0.35f, 0.3f, 0.35f, blue));
        return room;
    }

    private static GroupModel3D CreateTable(PhongMaterial wood)
    {
        var table = new GroupModel3D { Name = "Table" };
        table.Children.Add(PrimitiveGeometry.Box("TableTop", new Vector3(-1.1f, -0.4f, 0.77f), 2, 1.1f, 0.1f, wood));
        int leg = 0;
        foreach (float x in new[] { -1.9f, -0.3f })
        {
            foreach (float y in new[] { -0.8f, 0f })
            {
                table.Children.Add(PrimitiveGeometry.Box($"TableLeg{++leg}", new Vector3(x, y, 0.36f), 0.12f, 0.12f, 0.72f, wood));
            }
        }
        return table;
    }

    private static GroupModel3D CreateShelf(PhongMaterial wood)
    {
        var shelf = new GroupModel3D { Name = "Shelf" };
        shelf.Children.Add(PrimitiveGeometry.Box("ShelfLeft", new Vector3(-3.4f, 2.55f, 1), 0.1f, 0.6f, 2, wood));
        shelf.Children.Add(PrimitiveGeometry.Box("ShelfRight", new Vector3(-1.6f, 2.55f, 1), 0.1f, 0.6f, 2, wood));
        int board = 0;
        foreach (float z in new[] { 0.15f, 0.65f, 1.1f, 1.95f })
        {
            shelf.Children.Add(PrimitiveGeometry.Box($"ShelfBoard{++board}", new Vector3(-2.5f, 2.55f, z), 1.8f, 0.6f, 0.09f, wood));
        }
        return shelf;
    }

    private static PhongMaterial Material(float red, float green, float blue)
    {
        return new PhongMaterial
        {
            DiffuseColor = new Color4(red, green, blue, 1),
            AmbientColor = new Color4(red * 0.3f, green * 0.3f, blue * 0.3f, 1)
        };
    }
}
