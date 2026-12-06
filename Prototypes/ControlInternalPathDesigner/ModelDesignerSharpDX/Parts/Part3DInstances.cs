using System.Windows.Media.Media3D;
using CatoriInterfaces.Parts;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Parts;
public static class Part3DInstances
{
    public static List<WorldModelInstance> Prepare(Part3DProgram program, Guid partKey, Point3D position, Guid? rootId = null)
    {
        Part3DDocuments.Validate(program);
        var result = new List<WorldModelInstance>();
        Add(program, partKey, rootId ?? Guid.NewGuid(), Guid.Empty, position, null, result, 0);
        return result;
    }
    private static void Add(Part3DProgram program, Guid key, Guid rootId, Guid parentId, Point3D position, Part3DPlacement? placement, List<WorldModelInstance> result, int depth)
    {
        if (depth > 100 || result.Count >= 10000)
        {
            throw new ArgumentException("Assembly exceeds 100 levels or 10,000 occurrences.");
        }
        var recipe = program.Recipes.Single(recipe => recipe.PartKey == key);
        var visual = recipe.Visual ?? throw new ArgumentException("Choose a 3D visual for part '" + recipe.Name + "'.");
        if (recipe.IsMeasured)
        {
            throw new ArgumentException("Measured material uses a quantity balance, rather than a physical occurrence.");
        }
        var model = new WorldModelInstance
        {
            InstanceId = parentId == Guid.Empty ? rootId : Guid.NewGuid(),
            Name = WorldControlPathNames.Prefix(recipe.Name) + "_" + Guid.NewGuid().ToString("N")[..8],
            ModelPath = visual.ModelPath,
            SourceYUp = visual.SourceYUp,
            PartKey = key,
            PartRootInstanceId = rootId,
            PartInstanceKey = Guid.NewGuid(),
            X = position.X,
            Y = position.Y,
            Z = position.Z,
            RotationX = placement?.RotationX ?? 0,
            RotationY = placement?.RotationY ?? 0,
            RotationZ = placement?.RotationZ ?? 0,
            ParentInstanceId = parentId
        };
        using (var probe = new ModelInstanceControl(model))
        {
            var bounds = probe.LocalBounds;
            if (bounds.IsEmpty || bounds.SizeX <= .000001 || bounds.SizeY <= .000001 || bounds.SizeZ <= .000001)
            {
                throw new ArgumentException("Part models require non-zero bounds in all three dimensions.");
            }
            model.X -= probe.Pivot.X;
            model.Y -= probe.Pivot.Y;
            model.Z -= probe.Pivot.Z;
            model.ScaleX = visual.LengthFeet / bounds.SizeX;
            model.ScaleY = visual.WidthFeet / bounds.SizeY;
            model.ScaleZ = visual.HeightFeet / bounds.SizeZ;
        }
        if (parentId != Guid.Empty)
        {
            var parent = result.Single(item => item.InstanceId == parentId);
            model.AttachmentTransform = ReferenceFrame(parent);
        }
        result.Add(model);
        foreach (var child in recipe.Placements)
        {
            Add(program, child.ChildPartKey, rootId, model.InstanceId, new Point3D(child.X, child.Y, child.Z), child, result, depth + 1);
        }
    }
    public static double[] ReferenceFrame(WorldModelInstance parent)
    {
        var reference = Matrix3D.Identity;
        reference.Scale(new Vector3D(1 / parent.ScaleX, 1 / parent.ScaleY, 1 / parent.ScaleZ));
        using var probe = new ModelInstanceControl(parent);
        reference.Translate(new Vector3D(probe.Pivot.X, probe.Pivot.Y, probe.Pivot.Z));
        return WorldAttachment.Write(reference);
    }
    public static void AttachAt(ModelWorld world, WorldModelInstance child, Guid parentId, Point3D position)
    {
        var parent = world.GetControl(parentId).Definition;
        if (child.InstanceId == parentId)
        {
            throw new ArgumentException("An object cannot carry itself.");
        }
        child.X = position.X - world.GetControl(child.InstanceId).Pivot.X;
        child.Y = position.Y - world.GetControl(child.InstanceId).Pivot.Y;
        child.Z = position.Z - world.GetControl(child.InstanceId).Pivot.Z;
        child.AttachmentTransform = ReferenceFrame(parent);
        world.Attach(child.InstanceId, parentId, false);
    }
}
