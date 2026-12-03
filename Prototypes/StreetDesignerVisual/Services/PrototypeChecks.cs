using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Services;
using StreetDesignerVisual.Views;
namespace StreetDesignerVisual.Services;
public static class PrototypeChecks
{
    public static int Run()
    {
        var results = new List<string>();
        StreetNetworkWindow? view = null;
        try
        {
            foreach (var item in StreetToolboxCatalog.Items)
            {
                Check(Application.GetResourceStream(new Uri("/StreetDesignerVisual;component" + item.Icon, UriKind.Relative)) is not null, "PNG resource: " + item.Label, results);
                var block = StreetPresets.Create(item.Preset);
                StreetValidation.Validate(block);
                Check(block.Streets.Count > 0, "Supported preset: " + item.Preset, results);
            }
            view = new StreetNetworkWindow();
            var first = view.Controller.Place("Straight street", new Point3D(10, 20, 0));
            var second = view.Controller.Place("Straight street", new Point3D(400, 20, 0));
            Check(first.InstanceId != second.InstanceId, "Repeated placements have independent instance IDs", results);
            var a = StreetDocument.Read(first.ModelPath);
            var b = StreetDocument.Read(second.ModelPath);
            Check(a.Id != b.Id && a.Streets[0].Id != b.Streets[0].Id, "Repeated placements have independent definition IDs", results);
            Check(view.NetworkSurface.Models.Selected == second, "Placed component is selected", results);
            var paths = view.NetworkSurface.Paths.Items.Where(p => p.StreetInstanceId == first.InstanceId).ToArray();
            Check(paths.Any(p => p.Name.Contains("lane", StringComparison.OrdinalIgnoreCase)), "Vehicle routes generated", results);
            Check(paths.Any(p => p.Name.Contains("sidewalk", StringComparison.OrdinalIgnoreCase)), "Pedestrian routes generated", results);
            var before = paths[0].Points[0].Position;
            first.X += 25;
            Check(Math.Abs(paths[0].Points[0].X - before.X - 25) < 0.001, "Existing transform synchronizes owned paths", results);
            Check(second.X == 400, "Moving one component leaves another unchanged", results);
            var intersection = view.Controller.Place("Intersection", new Point3D(-300, 200, 0));
            Check(StreetDocument.Read(intersection.ModelPath).Streets.Count == 4, "Intersection remains a single selectable component with four arms", results);
            results.Add("PASS: Initial toolbox and placement checks completed.");
            File.WriteAllLines("prototype-checks.log", results);
            return 0;
        }
        catch (Exception error)
        {
            results.Add(error.ToString());
            File.WriteAllLines("prototype-checks.log", results);
            return 1;
        }
        finally
        {
            view?.NetworkSurface.Dispose();
        }
    }
    private static void Check(bool condition, string name, List<string> results)
    {
        if (!condition)
        {
            throw new InvalidOperationException("FAIL: " + name);
        }
        results.Add("PASS: " + name);
    }
}
