using CatoriInterfaces;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public static class WorldKeyframeExecutionController
{
    public static void Execute(ModelWorldSharpDXUC world, Guid modelId, string json)
    {
        var commands = KeyframeCommands.Read(json);
        if (commands.All(command => command.Action != WorldPathStartAction.Name))
        {
            world.Models.GetControl(modelId).ExecuteKeyframe(json);
            return;
        }
        foreach (var command in commands)
        {
            if (command.Action == WorldPathStartAction.Name)
            {
                world.Playback.StartPath(WorldPathStartAction.PathId(command), modelId);
            }
            else
            {
                world.Models.GetControl(modelId).ExecuteKeyframe(command.Json);
            }
        }
    }
}
