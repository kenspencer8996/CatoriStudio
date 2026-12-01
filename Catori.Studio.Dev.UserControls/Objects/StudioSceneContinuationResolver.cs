using Catori.Studio.Dev.Data.Entities;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class StudioSceneContinuationResolver
{
    public static IReadOnlyList<SceneGeometryViewModel> OrderForPreparation(IEnumerable<SceneGeometryViewModel> paths, IEnumerable<SceneControlEntity> controls)
    {
        var assignedPaths = controls.Select(control => control.ControlProperties.GetProperty("TaxiPathLayoutItemId"))
            .Where(value => long.TryParse(value, out _)).Select(value => long.Parse(value!)).ToHashSet();
        return paths.OrderBy(path => assignedPaths.Contains(path.SceneGeometryId) ? 0 : 1).ToList();
    }

    public static (long ControlId, long PathId)? Resolve(string? sourceName, string sourceType, IEnumerable<SceneControlEntity> controls)
    {
        var candidates = controls.Where(control => EffectiveType(control) == sourceType).ToList();
        var named = candidates.Where(control => Normalize(control.ControlName) == Normalize(sourceName)).ToList();
        var matches = named.Count > 0 ? named : candidates;
        if (matches.Count == 0)
        {
            return null;
        }
        if (matches.Count != 1)
        {
            throw new InvalidOperationException($"Scene continuation for '{sourceName}' matches multiple {sourceType} instances.");
        }
        var target = matches[0];
        if (!long.TryParse(target.ControlProperties.GetProperty("TaxiPathLayoutItemId"), out long pathId))
        {
            throw new InvalidOperationException($"Arriving control '{target.ControlName}' needs an assigned path.");
        }
        return (target.SceneControlId, pathId);
    }

    private static string Normalize(string? name)
    {
        return string.Concat((name ?? "").Where(char.IsLetterOrDigit)).ToUpperInvariant();
    }

    private static string EffectiveType(SceneControlEntity control)
    {
        string? definition = control.ControlProperties.GetProperty("DefinitionPath");
        return definition?.StartsWith("builtin://", StringComparison.OrdinalIgnoreCase) == true
            ? definition["builtin://".Length..] : control.ControlType;
    }
}
