using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Services;

public sealed class ActionZoneAvatarSource : IDisposable
{
    private ModelScene? legacy;
    private ModelWorldSharpDXUC? world;
    private WorldPathPlayer? observedPlayer;
    public event Action? Changed;
    public event Action? ResetRequested;
    public void SetLegacy(ModelScene models)
    {
        if (legacy is not null)
        {
            legacy.Changed -= Notify;
        }
        legacy = models;
        legacy.Changed += Notify;
    }
    public void SetWorld(ModelWorldSharpDXUC editor)
    {
        if (world is not null)
        {
            world.Models.Changed -= Notify;
            world.Playback.Changed -= PlaybackChanged;
        }
        world = editor;
        world.Models.Changed += Notify;
        world.Playback.Changed += PlaybackChanged;
        observedPlayer = world.Playback.Current;
    }
    public IEnumerable<ActionZoneAvatar> Read()
    {
        if (legacy is not null)
        {
            foreach (var avatar in legacy.Items.Where(model => model.IsAvatar))
            {
                yield return new ActionZoneAvatar(avatar.Id, new Point3D(avatar.X, avatar.Y, avatar.Z));
            }
        }
        if (world is not null)
        {
            foreach (var avatar in world.Models.Items.Where(model => model.IsAvatar && model.IsVisible))
            {
                var control = world.Models.GetControl(avatar.InstanceId);
                var bounds = control.WorldBounds;
                var pivot = control.Transform.Transform(control.Pivot);
                yield return new ActionZoneAvatar(avatar.InstanceId, new Point3D(pivot.X, pivot.Y, bounds.Z));
            }
        }
    }
    private void PlaybackChanged()
    {
        if (!ReferenceEquals(observedPlayer, world?.Playback.Current))
        {
            observedPlayer = world?.Playback.Current;
            ResetRequested?.Invoke();
        }
        Changed?.Invoke();
    }
    private void Notify()
    {
        Changed?.Invoke();
    }
    public void Dispose()
    {
        if (legacy is not null)
        {
            legacy.Changed -= Notify;
        }
        if (world is not null)
        {
            world.Models.Changed -= Notify;
            world.Playback.Changed -= PlaybackChanged;
        }
    }
}
