using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class WorldArrangement
{
    public static void Apply(ModelWorld world, IEnumerable<Guid> selected, string axis, string operation)
    {
        var ids = selected.ToHashSet();
        var models = world.Items.Where(m => ids.Contains(m.InstanceId) && !HasSelectedParent(world, m, ids)).ToArray();
        if (models.Length < (operation == "Distribute" ? 3 : 2))
        {
            throw new ArgumentException(operation == "Distribute" ? "Select at least three objects." : "Select at least two objects.");
        }
        double Start(Rect3D b) => axis == "X" ? b.X : axis == "Y" ? b.Y : b.Z;
        double Size(Rect3D b) => axis == "X" ? b.SizeX : axis == "Y" ? b.SizeY : b.SizeZ;
        var entries = models.Select(m => (Model: m, Bounds: world.GetControl(m.InstanceId).WorldBounds)).ToArray();
        if (operation == "Distribute")
        {
            entries = entries.OrderBy(e => Start(e.Bounds)).ToArray();
            double start = Start(entries[0].Bounds);
            double end = Start(entries[^1].Bounds) + Size(entries[^1].Bounds);
            double gap = (end - start - entries.Sum(e => Size(e.Bounds))) / (entries.Length - 1);
            double next = start + Size(entries[0].Bounds) + gap;
            for (int i = 1; i < entries.Length - 1; i++)
            {
                Translate(world, entries[i].Model, axis, next - Start(entries[i].Bounds));
                next += Size(entries[i].Bounds) + gap;
            }
        }
        else
        {
            double Anchor(Rect3D b) => Start(b) + (operation == "Max" ? Size(b) : operation == "Center" ? Size(b) / 2 : 0);
            double target = Anchor(entries[0].Bounds);
            foreach (var entry in entries.Skip(1))
            {
                Translate(world, entry.Model, axis, target - Anchor(entry.Bounds));
            }
        }
    }
    private static bool HasSelectedParent(ModelWorld world, WorldModelInstance model, HashSet<Guid> ids)
    {
        while (model.ParentInstanceId != Guid.Empty)
        {
            if (ids.Contains(model.ParentInstanceId))
            {
                return true;
            }
            model = world.Items.Single(m => m.InstanceId == model.ParentInstanceId);
        }
        return false;
    }
    private static void Translate(ModelWorld world, WorldModelInstance model, string axis, double distance)
    {
        var inverse = world.GetControl(model.InstanceId).AttachmentFrame;
        inverse.Invert();
        var delta = inverse.Transform(axis == "X" ? new Vector3D(distance, 0, 0) : axis == "Y" ? new Vector3D(0, distance, 0) : new Vector3D(0, 0, distance));
        model.X += delta.X;
        model.Y += delta.Y;
        model.Z += delta.Z;
    }
}
