using ModelDesignerSharpDX.Services;
using System.Text.Json;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathEditorController : IDisposable
{
    private readonly ControlInternalPathEditorUC view;
    private readonly Dictionary<Guid, Guid> localIdentities = new();
    private ControlInternalPathDefinition definition = new();
    private bool changing;
    private Guid previewTravelerId;
    public event Action? Invalidating;
    public WorldModelInstance? Owner
    {
        get;
        private set;
    }
    public ControlInternalPathEditorController(ControlInternalPathEditorUC view)
    {
        this.view = view;
        view.PreviewWorld.Paths.Changed += PathsChanged;
    }
    public void SetControl(WorldModelInstance source, ControlInternalPathDefinition? stored = null, double? maximumSize = null)
    {
        Invalidating?.Invoke();
        view.Files.NewControl();
        changing = true;
        try
        {
            view.PreviewWorld.Playback.Stop();
            view.PreviewWorld.Models.Clear();
            view.PreviewWorld.Paths.Items.Clear();
            localIdentities.Clear();
            previewTravelerId = Guid.Empty;
            Owner = new WorldModelInstance
            {
                Name = source.Name,
                ModelPath = source.ModelPath,
                SourceYUp = source.SourceYUp,
                ScaleX = source.ScaleX,
                ScaleY = source.ScaleY,
                ScaleZ = source.ScaleZ
            };
            if (maximumSize is double size)
            {
                new WorldWidgetPlacementController(view.PreviewWorld).Add(Owner, size);
            }
            else
            {
                view.PreviewWorld.Models.Add(Owner);
            }
            stored ??= string.IsNullOrWhiteSpace(Owner.InternalPathDefinitionJson) ? null : ControlInternalPathPersistence.Read(Owner.InternalPathDefinitionJson);
            definition = stored is null ? new ControlInternalPathDefinition
            {
                Name = source.Name + " internal paths",
                ReferenceScaleX = Owner.ScaleX,
                ReferenceScaleY = Owner.ScaleY,
                ReferenceScaleZ = Owner.ScaleZ
            } : Clone(stored);
            if (stored is not null)
            {
                view.PreviewWorld.Paths.Items.Clear();
                var frame = ControlInternalPathCoordinates.Frame(view.PreviewWorld.Models.GetControl(Owner.InstanceId), definition);
                foreach (var path in definition.Paths)
                {
                    var displayed = new WorldPathDefinition { Name = path.Name, AutoNameFromControl = path.AutoNameFromControl, OwnerInstanceId = Owner.InstanceId, Seconds = path.Seconds };
                    foreach (var point in path.Points)
                    {
                        var position = frame.Transform(point.Position);
                        displayed.Points.Add(new WorldPathPoint { X = position.X, Y = position.Y, Z = position.Z });
                    }
                    foreach (var keyframe in path.Keyframes)
                    {
                        displayed.Keyframes.Add(ControlInternalPathActions.Copy(keyframe, Owner.InstanceId));
                    }
                    localIdentities.Add(displayed.PathId, path.PathId);
                    view.PreviewWorld.Paths.Items.Add(displayed);
                }
            }
            view.PreviewWorld.Models.Select(Owner);
            view.PreviewControlName.DataContext = Owner;
            view.InternalControlActionSelector.ItemsSource = view.PreviewWorld.Models.GetControl(Owner.InstanceId).GetActions();
            view.PreviewWorld.FitWorld();
        }
        finally
        {
            changing = false;
        }
        ControlInternalPathPreviewController.Configure(view.PreviewWorld);
        RefreshTraveler();
        PathsChanged();
        view.InternalSequenceEditor.Controller.Bind(definition, this);
    }
    public WorldPathDefinition AddPath()
    {
        var owner = Owner ?? throw new InvalidOperationException("Load a control first.");
        var path = new WorldPathDefinition { Name = WorldControlPathNames.Next(owner.Name, view.PreviewWorld.Paths.Items.Select(path => path.Name)), AutoNameFromControl = true, OwnerInstanceId = owner.InstanceId, Seconds = 2 };
        view.PreviewWorld.Paths.Items.Add(path);
        view.PreviewWorld.WorldPathSelector.SelectedItem = path;
        view.PreviewWorld.OpenPathsPanel();
        return path;
    }
    public double SelectedPathSeconds => view.PreviewWorld.SelectedWorldPath?.Seconds ?? 2;
    public Guid? SelectedLocalPathId => view.PreviewWorld.SelectedWorldPath is { } path && localIdentities.TryGetValue(path.PathId, out Guid id) ? id : null;
    public void RefreshTraveler()
    {
        previewTravelerId = view.TestPlayer.Controller.EnsureSample().InstanceId;
        if (Owner is not null)
        {
            view.PreviewWorld.Models.Select(Owner);
        }
        PathsChanged();
    }
    public void SaveAssetDefault()
    {
        view.SequenceEditor.Controller.Commit();
        var captured = Capture();
        foreach (var sequence in captured.Sequences)
        {
            var plan = ControlInternalPathCompiler.Compile(captured, sequence.SequenceId, Owner!.InstanceId, previewTravelerId);
            ControlInternalPathActionValidation.Validate(view.PreviewWorld.Models, Owner.InstanceId, sequence, plan);
        }
        ControlInternalPathDefaults.Save(Owner!.ModelPath, captured);
        view.InternalPathStatus.Text = "Saved complete asset default for " + Owner.ModelPath + ". Existing world instances retain their copies.";
    }
    public void RestoreAssetDefault()
    {
        var owner = Owner ?? throw new InvalidOperationException("Load a control first.");
        var restored = ControlInternalPathDefaults.CreateFor(owner) ?? throw new InvalidOperationException("This asset has no saved default internal path.");
        SetControl(owner, restored);
        view.InternalPathStatus.Text = "Restored all paths, steps, actions, durations and connection points from the asset default. Apply to save this instance.";
    }
    public void DeletePath()
    {
        if (view.PreviewWorld.SelectedWorldPath is { } path)
        {
            view.PreviewWorld.Paths.Items.Remove(path);
        }
    }
    private void PathsChanged()
    {
        if (changing || Owner is null)
        {
            return;
        }
        changing = true;
        try
        {
            foreach (var path in view.PreviewWorld.Paths.Items)
            {
                path.OwnerInstanceId = Owner.InstanceId;
                path.TargetInstanceId = previewTravelerId;
                path.ActionTargetInstanceId = Owner.InstanceId;
                foreach (var frame in path.Keyframes)
                {
                    frame.TargetInstanceId = Owner.InstanceId;
                }
                if (!localIdentities.ContainsKey(path.PathId) && !path.AutoNameFromControl)
                {
                    path.Name = WorldControlPathNames.Next(Owner.Name, view.PreviewWorld.Paths.Items.Where(other => other != path).Select(other => other.Name));
                    path.AutoNameFromControl = true;
                }
                localIdentities.TryAdd(path.PathId, Guid.NewGuid());
            }
            foreach (var id in localIdentities.Keys.Where(id => !view.PreviewWorld.Paths.Items.Any(path => path.PathId == id)).ToArray())
            {
                localIdentities.Remove(id);
            }
            view.InternalPathStatus.Text = $"{localIdentities.Count} internal paths; {view.PreviewWorld.Paths.Items.Sum(path => path.Points.Count)} editable points.";
        }
        finally
        {
            changing = false;
        }
        view.InternalSequenceEditor.Controller.RefreshPaths();
    }
    public ControlInternalPathDefinition Capture()
    {
        var owner = Owner ?? throw new InvalidOperationException("Load a control first.");
        var inverse = ControlInternalPathCoordinates.Frame(view.PreviewWorld.Models.GetControl(owner.InstanceId), definition);
        if (!inverse.HasInverse)
        {
            throw new InvalidOperationException("The control transform must be invertible.");
        }
        inverse.Invert();
        var captured = Clone(definition);
        captured.Control = new WorldModelInstance { InstanceId = definition.Control.InstanceId, Name = owner.Name, ModelPath = owner.ModelPath, SourceYUp = owner.SourceYUp, ScaleX = owner.ScaleX, ScaleY = owner.ScaleY, ScaleZ = owner.ScaleZ };
        captured.Paths = view.PreviewWorld.Paths.Items.Select(path => new ControlInternalPath
        {
            PathId = localIdentities[path.PathId],
            Name = path.Name,
            AutoNameFromControl = path.AutoNameFromControl,
            Seconds = path.Seconds,
            Keyframes = path.Keyframes.Select(frame => ControlInternalPathActions.Copy(frame, Guid.Empty)).ToList(),
            Points = path.Points.Select(point =>
            {
                var local = inverse.Transform(point.Position);
                return new WorldPathPoint { X = local.X, Y = local.Y, Z = local.Z };
            }).ToList()
        }).ToList();
        return captured;
    }
    public IReadOnlyList<string> GetActions()
    {
        return Owner is null ? Array.Empty<string>() : view.PreviewWorld.Models.GetControl(Owner.InstanceId).GetActions();
    }
    public void ChooseAction()
    {
        if (view.InternalControlActionSelector.SelectedItem is string action)
        {
            view.InternalControlActionInput.Text = action;
        }
    }
    public void ExecuteAction(string json)
    {
        var owner = Owner ?? throw new InvalidOperationException("Load a control first.");
        view.PreviewWorld.ExecuteKeyframeAction(owner.InstanceId, json);
        view.InternalPathStatus.Text = "Executed control action: " + json;
    }
    public void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or JsonException or System.IO.IOException or UnauthorizedAccessException)
        {
            view.InternalPathStatus.Text = error.Message;
        }
    }
    public static ControlInternalPathDefinition Clone(ControlInternalPathDefinition source)
    {
        return ControlInternalPathDocument.Clone(source);
    }
    public void Dispose()
    {
        view.PreviewWorld.Paths.Changed -= PathsChanged;
    }
}
