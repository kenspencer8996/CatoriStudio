using System.IO;
using CommunityDesigner.Views;
namespace CommunityDesigner.Services;
public static class CommunityFeatureCheckRunner
{
    public static int Run()
    {
        var results = new List<string>();
        var view = new CommunityDesignerWindow();
        try
        {
            view.Show();
            view.UpdateLayout();
            view.Controller.Files.Restore(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Acceptance", "User-saved-network.json")));
            string before = view.Controller.Files.Capture();
            var create = new CreateCommunityDialog(view);
            create.Show();
            create.UpdateLayout();
            bool ready = create.Controller.Preview is not null;
            string status = create.GenerationStatus.Text;
            string after = view.Controller.Files.Capture();
            if (before != after)
            {
                var original = System.Text.Json.Nodes.JsonNode.Parse(before)!.AsObject();
                var updated = System.Text.Json.Nodes.JsonNode.Parse(after)!.AsObject();
                foreach (var item in original.Where(p => !System.Text.Json.Nodes.JsonNode.DeepEquals(p.Value, updated[p.Key])))
                {
                    results.Add("Preview altered source field: " + item.Key + " before=" + item.Value?.ToJsonString() + " after=" + updated[item.Key]?.ToJsonString());
                }
                throw new InvalidOperationException("Initial preview changed source: " + string.Join("; ", results));
            }
            create.Close();
            if (!ready)
            {
                throw new InvalidOperationException("Initial community preview failed: " + status);
            }
            CommunityFinishingChecks.Run(view, results);
            File.WriteAllLines("community-feature-checks.log", results);
            return 0;
        }
        catch (Exception error)
        {
            results.Add(error.ToString());
            File.WriteAllLines("community-feature-checks.log", results);
            return 1;
        }
        finally
        {
            view.Close();
        }
    }
}
