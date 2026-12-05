using System.Windows;
using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Views;
namespace CommunityDesigner.Services;
public static class CommunitySpacingCollisionCheck
{
    public static void Validate(CommunitySceneSnapshot source, ModelWorldSharpDXUC preview)
    {
        var models = preview.Models.Items.Where(m => m.ParentInstanceId == Guid.Empty).ToArray();
        for (int i = 0; i < models.Length; i++)
        {
            foreach (var other in models.Skip(i + 1))
            {
                var a = preview.Models.GetControl(models[i].InstanceId).WorldBounds;
                var b = preview.Models.GetControl(other.InstanceId).WorldBounds;
                if (Overlap(a, b) && !Overlap(source.Geometry[models[i].InstanceId].Bounds, source.Geometry[other.InstanceId].Bounds))
                {
                    throw new ArgumentException($"Spacing would overlap {models[i].Name} and {other.Name}. Use wider positions or move the affected lot/model first.");
                }
            }
        }
    }
    private static bool Overlap(Rect3D a, Rect3D b)
    {
        return Math.Min(a.X + a.SizeX, b.X + b.SizeX) - Math.Max(a.X, b.X) > .1 && Math.Min(a.Y + a.SizeY, b.Y + b.SizeY) - Math.Max(a.Y, b.Y) > .1;
    }
}
