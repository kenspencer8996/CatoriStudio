using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunitySpacingAxes
{
    public static double[] Read(CommunitySceneSnapshot scene, bool rows)
    {
        var result = new List<double>();
        foreach (var model in SceneWorldDocument.ReadModels(scene.Document).Where(m => StreetDocument.IsStreet(m.ModelPath)))
        {
            var block = StreetDocument.Read(model.ModelPath);
            if (block.LayoutRole == "Outside" || block.Streets.Count != 1 || block.Streets[0].Curved)
            {
                continue;
            }
            var points = block.Streets[0].Centerline.Points;
            var transform = scene.Geometry[model.InstanceId].Transform;
            var a = transform.Transform(points[0].Position);
            var b = transform.Transform(points[^1].Position);
            if (Math.Abs(a.Z - b.Z) < .01 && (rows ? Math.Abs(a.Y - b.Y) < .01 : Math.Abs(a.X - b.X) < .01))
            {
                result.Add(rows ? (a.Y + b.Y) / 2 : (a.X + b.X) / 2);
            }
        }
        return result.GroupBy(p => Math.Round(p, 4)).Select(g => g.First()).Order().ToArray();
    }
}
