using System.IO;
using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;

namespace ModelDesignerSharpDX.Controls;

public sealed class ModelControl : GroupModel3D, CatoriInterfaces.IKeyframeAnimatable
{
    private IEffectsManager? keyframeEffects;
    private IRenderHost? keyframeHost;
    public List<string> GetActions()
    {
        return ActionMap.Mappings.Select(mapping => mapping.ActionName).ToList();
    }
    public void ExecuteKeyframe(string json)
    {
        var commands = CatoriInterfaces.KeyframeCommands.Read(json);
        CatoriInterfaces.KeyframeCommands.Validate(this, commands);
        foreach (var command in commands)
        {
            if (IsPrepared && keyframeEffects is not null && keyframeHost is not null)
            {
                PlayAction(command.Action, keyframeEffects, keyframeHost);
            }
            else
            {
                pendingKeyframeActions.Enqueue(command.Action);
            }
        }
    }
    private readonly Queue<string> pendingKeyframeActions = new();
    private ModelAnimation? animation;
    private readonly Dictionary<string, Rect3D> bounds = new(StringComparer.Ordinal);
    public ImportedGlbModel Imported { get; }
    public ModelPlacement Placement { get; }
    public ModelActionMap ActionMap { get; } = new();
    public IReadOnlyList<string> AnimationNames { get; }
    public bool IsPrepared { get; private set; }
    public bool IsPlaying => animation?.IsPlaying == true;
    public double AnimationPosition => animation?.Position ?? 0;
    public string? PendingAction { get; set; }
    private Rect3D localMotionBounds = Rect3D.Empty;
    public Rect3D MotionBounds => localMotionBounds.IsEmpty ? Rect3D.Empty : Transform.TransformBounds(localMotionBounds);

    public ModelControl(ModelPlacement placement)
    {
        Placement = placement;
        Imported = GlbModelLoader.Load(placement.ModelPath);
        try
        {
            AnimationNames = Imported.Scene.Animations?.CreateAnimationUpdaters().Keys.ToArray() ?? Array.Empty<string>();
            if (AnimationNames.Count == 0)
            {
                throw new InvalidDataException("The model contains no supported animation clips.");
            }
            Name = "Model_" + placement.Id.ToString("N");
            var basis = new GroupModel3D
            {
                Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), placement.SourceYUp ? 90 : 0))
            };
            basis.Children.Add(Imported.Model);
            Children.Add(basis);
            ApplyPlacement();
            string mapPath = string.IsNullOrWhiteSpace(placement.ActionsPath) ? ModelActionMap.SidecarPath(placement.ModelPath) : placement.ActionsPath;
            if (File.Exists(mapPath))
            {
                ActionMap.Load(mapPath, AnimationNames);
            }
        }
        catch
        {
            Imported.Dispose();
            throw;
        }
    }

    public void ApplyPlacement()
    {
        var data = Placement;
        var transform = new Transform3DGroup();
        transform.Children.Add(new ScaleTransform3D(data.Scale, data.Scale, data.Scale));
        transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), data.Rotation)));
        transform.Children.Add(new TranslateTransform3D(data.X, data.Y, data.Z));
        Transform = transform;

    }

    public void Prepare(IEffectsManager effects, IRenderHost host)
    {
        keyframeEffects = effects;
        keyframeHost = host;
        if (IsPrepared)
        {
            return;
        }
        Measure(AnimationNames[0], effects, host);
        IsPrepared = true;
        while (pendingKeyframeActions.TryDequeue(out string? action))
        {
            PlayAction(action, effects, host);
        }
    }

    public void PlayAction(string action, IEffectsManager effects, IRenderHost host)
    {
        string clip = ActionMap.Resolve(action, AnimationNames);
        if (animation?.Name == clip)
        {
            animation.Play();
            return;
        }
        animation?.Dispose();
        animation = null;
        Measure(clip, effects, host);
        animation = new ModelAnimation(Imported, clip);
        animation.Play();
    }

    private void Measure(string clip, IEffectsManager effects, IRenderHost host)
    {
        if (!bounds.TryGetValue(clip, out var measured))
        {
            measured = ModelAnimationBounds.Measure(Imported, effects, host, clip);
            measured = Transform.Inverse!.TransformBounds(measured);
            bounds.Add(clip, measured);
        }
        localMotionBounds = measured;
    }

    public void PauseAnimation()
    {
        animation?.Pause();
    }

    public void StopAnimation()
    {
        animation?.Stop();
        PendingAction = null;
    }

    public void ReloadActions(string path)
    {
        ActionMap.Load(path, AnimationNames);
        animation?.Dispose();
        animation = null;
        PendingAction = null;
    }

    protected override void Dispose(bool disposing)
    {
        animation?.Dispose();
        base.Dispose(disposing);
    }
}


