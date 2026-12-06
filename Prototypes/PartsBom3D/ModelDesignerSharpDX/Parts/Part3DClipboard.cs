using CatoriInterfaces.Parts;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Parts;
public static class Part3DClipboard
{
    public static Part3DProgram Prepare(Part3DProgram current, WorldObjectClipboardData data, IReadOnlyDictionary<Guid, Guid> ids)
    {
        var result = Part3DDocuments.Read(Part3DDocuments.Write(current));
        var source = data.PartProgram ?? new Part3DProgram();
        foreach (var recipe in source.Recipes.Where(recipe => !result.Recipes.Any(item => item.PartKey == recipe.PartKey)))
        {
            result.Recipes.Add(recipe);
        }
        foreach (var assignment in source.Assignments.Where(item => ids.ContainsKey(item.ControlInstanceId)))
        {
            assignment.ControlInstanceId = ids[assignment.ControlInstanceId];
            result.Assignments.Add(assignment);
        }
        foreach (var stock in source.Stock.Where(item => ids.ContainsKey(item.ControlInstanceId)))
        {
            stock.ControlInstanceId = ids[stock.ControlInstanceId];
            result.Stock.Add(stock);
        }
        foreach (var model in data.Models.Where(item => item.PartKey != Guid.Empty))
        {
            if (ids.TryGetValue(model.PartRootInstanceId, out Guid root))
            {
                model.PartRootInstanceId = root;
            }
            else
            {
                var top = model;
                while (ids.ContainsKey(top.ParentInstanceId))
                {
                    top = data.Models.Single(item => item.InstanceId == top.ParentInstanceId);
                }
                model.PartRootInstanceId = ids[top.InstanceId];
            }
            model.PartInstanceKey = Guid.NewGuid();
        }
        Part3DDocuments.Validate(result);
        return result;
    }
}
