using CatoriShared.AnimationHelpers;
using ModelDesignerSharpDX.Views;

namespace RoomDesignerSharpDX.Services;

public static class SceneWorldPathBinding
{
    public static void Configure(ModelWorldSharpDXUC world)
    {
        world.Playback.KeyframeRunnerFactory = path =>
        {
            var runner = new PathKeyframeRunner(path.Keyframes.Select(frame => new PathKeyframeTrigger(frame.PositionPercent, _ =>
            {
                world.ExecuteKeyframeAction(frame.TargetInstanceId == Guid.Empty ? path.EffectiveActionTargetInstanceId : frame.TargetInstanceId, frame.Json);
                return Task.CompletedTask;
            })));
            return percent => runner.Advance(percent, 0, false, world);
        };
    }
}

