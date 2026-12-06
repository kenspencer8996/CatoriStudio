using Catori.Studio.Dev.Data.Entities;
using CatoriShared.Keyframes;
using System.Text.Json;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class KeyframeStartPathResolver
{
    public static IReadOnlyList<long> GetTargets(Keyframes definitions, string sourcePath, IEnumerable<SceneControlEntity> sceneControls)
    {
        var controls = sceneControls.ToList();
        var targets = new HashSet<long>();
        foreach (var command in definitions.Frames.Where(frame => string.Equals(frame.PathName, sourcePath, StringComparison.OrdinalIgnoreCase))
            .SelectMany(frame => frame.Actions))
        {
            using var document = JsonDocument.Parse(command.ActionJson);
            if (!document.RootElement.TryGetProperty("Actions", out var actions)
                || actions.ValueKind != JsonValueKind.Array
                || !actions.EnumerateArray().Any(action => action.TryGetProperty("Action", out var value)
                    && value.ValueKind == JsonValueKind.String && value.GetString() == "Start"))
            {
                continue;
            }
            var matches = controls.Where(control => command.ControlName == "scene-control:" + control.SceneControlId
                || string.Equals(command.ControlName, control.ControlName, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count != 1)
            {
                throw new InvalidOperationException($"Keyframe Start target '{command.ControlName}' is missing or ambiguous in this scene.");
            }
            var control = matches[0];
            if (control.ControlType != "SimpleCar"
                && !string.Equals(control.ControlProperties.GetProperty("DefinitionPath"), "builtin://SimpleCar", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (!long.TryParse(control.ControlProperties.GetProperty("TaxiPathLayoutItemId"), out long target))
            {
                throw new InvalidOperationException($"Car '{control.ControlName}' needs an assigned path before its keyframe Start can run.");
            }
            targets.Add(target);
        }
        return targets.ToList();
    }
}
