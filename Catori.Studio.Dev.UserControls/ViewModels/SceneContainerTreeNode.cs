using Catori.Studio.Dev.Data.Entities;
using System.Text.Json;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.ViewModels;

public sealed class SceneContainerTreeNode
{
    public string Label { get; set; } = "";
    public SceneContainerEntity? Container { get; set; }
    public SceneGeometryViewModel? Geometry { get; set; }
    public bool IsProduct { get; set; }
    public bool IsMaster { get; set; }
    public List<SceneContainerTreeNode> Children { get; set; } = [];

    public static List<SceneContainerTreeNode> Build(IEnumerable<SceneContainerEntity> containers, IEnumerable<SceneGeometryViewModel> geometry)
    {
        var items = geometry.ToList();
        var byId = items.ToDictionary(item => item.SceneGeometryId);
        var contents = new Dictionary<long, PlaceableItemCollection>();
        foreach (var item in items.Where(item => item.MajorItemType is "Shelf" or "Table" or "Rack"))
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(item.ItemDataJson)
                    && JsonSerializer.Deserialize<PlaceableItemCollection>(item.ItemDataJson) is { } collection)
                {
                    contents[item.SceneGeometryId] = collection;
                }
            }
            catch (JsonException)
            {
                // Invalid contents must not prevent the rest of the scene tree from opening.
            }
        }
        var productIds = contents.SelectMany(pair => (pair.Value.GeneratedSceneItemIds ?? [])
            .Where(id => id != pair.Key && byId.ContainsKey(id))).ToHashSet();
        var editableItems = items.Where(item => !productIds.Contains(item.SceneGeometryId)).ToList();
        var roots = containers.Select(container => new SceneContainerTreeNode
        {
            Label = container.Name,
            Container = container,
            Children = editableItems.Where(item => item.SceneContainerId == container.SceneContainerId)
                .Select(item => BuildGeometryNode(item, contents, byId)).ToList()
        }).ToList();
        roots.AddRange(editableItems.Where(item => item.SceneContainerId == null)
            .Select(item => BuildGeometryNode(item, contents, byId)));
        return roots;
    }

    private static SceneContainerTreeNode BuildGeometryNode(SceneGeometryViewModel item,
        IReadOnlyDictionary<long, PlaceableItemCollection> contents, IReadOnlyDictionary<long, SceneGeometryViewModel> byId)
    {
        var node = new SceneContainerTreeNode { Label = item.ItemName, Geometry = item };
        if (!contents.TryGetValue(item.SceneGeometryId, out var collection))
        {
            return node;
        }
        node.Children = (collection.GeneratedSceneItemIds ?? []).Distinct()
            .Where(id => id != item.SceneGeometryId && byId.ContainsKey(id))
            .Select(id => new SceneContainerTreeNode { Label = byId[id].ItemName, IsProduct = true }).ToList();
        if (node.Children.Count == 0)
        {
            node.Children = (collection.Items ?? []).Select(product => new SceneContainerTreeNode
            {
                Label = product.Quantity > 1 ? $"{product.ItemName} ({product.Quantity})" : product.ItemName,
                IsProduct = true
            }).ToList();
        }
        return node;
    }
}
