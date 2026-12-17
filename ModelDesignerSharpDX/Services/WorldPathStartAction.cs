using CatoriInterfaces;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public static class WorldPathStartAction
{
    public const string Name = "Start path";

    public static string Parameters(Guid? pathId)
    {
        if (pathId is null || pathId == Guid.Empty)
        {
            throw new ArgumentException("Choose a path for the Start path keyframe.");
        }
        return new System.Text.Json.Nodes.JsonObject { ["PathId"] = pathId.Value.ToString() }.ToJsonString();
    }

    public static Guid PathId(KeyframeCommand command)
    {
        if (!command.TryGet("PathId", out var value) || value.ValueKind != System.Text.Json.JsonValueKind.String
            || !Guid.TryParse(value.GetString(), out var id) || id == Guid.Empty)
        {
            throw new ArgumentException("Choose a path for the Start path keyframe.");
        }
        return id;
    }

    public static IEnumerable<WorldPathKeyframe> Frames(WorldPathDefinition path)
    {
        return path.InternalTraversal is { } traversal ? path.Keyframes.Concat(traversal.InheritedKeyframes) : path.Keyframes;
    }

    public static IEnumerable<Guid> References(WorldPathDefinition path)
    {
        return Frames(path).Where(frame => frame.Action == Name).Select(frame => frame.StartPathId
            ?? throw new ArgumentException("Choose a path for the Start path keyframe on '" + path.Name + "'."));
    }
}
