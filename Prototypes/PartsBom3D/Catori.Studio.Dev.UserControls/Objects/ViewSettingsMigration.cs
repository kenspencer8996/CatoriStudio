using System.Text.Json.Nodes;

namespace ViewDesignerUserControls.Objects;

public static class ViewSettingsMigration
{
    public static string RenameKeys(string json)
    {
        var root = JsonNode.Parse(json);
        if (root == null)
        {
            return json;
        }
        RenameNode(root);
        return root.ToJsonString();
    }

    private static void RenameNode(JsonNode node)
    {
        if (node is JsonObject properties)
        {
            foreach (var property in properties.ToList())
            {
                string name = property.Key.Replace("Location", "View", StringComparison.Ordinal);
                if (name != property.Key)
                {
                    properties.Remove(property.Key);
                    if (!properties.ContainsKey(name))
                    {
                        properties[name] = property.Value;
                    }
                }
                if (property.Value != null)
                {
                    RenameNode(property.Value);
                }
            }
        }
        else if (node is JsonArray items)
        {
            foreach (var item in items)
            {
                if (item != null)
                {
                    RenameNode(item);
                }
            }
        }
    }
}
