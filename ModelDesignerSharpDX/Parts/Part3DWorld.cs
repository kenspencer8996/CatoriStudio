using System.Collections.ObjectModel;
using System.Windows.Media.Media3D;
using CatoriInterfaces.Parts;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Parts;
public sealed class Part3DWorld : IDisposable
{
    private readonly ModelWorldSharpDXUC world;
    private readonly Dictionary<Guid, Guid> waitingTravelers = new();
    private readonly HashSet<(Guid Execution, Guid Control, Guid Sequence, Guid Traveler)> completed = new();
    public Part3DProgram Program {
        get;
        private set;
    } = new();
    public ObservableCollection<string> Log { get; } = new();
    public event Action? Changed;
    public Part3DWorld(ModelWorldSharpDXUC world)
    {
        this.world = world;
        world.Playback.Logged += OnEvent;
    }
    public void Load(Part3DProgram program)
    {
        Program = Part3DDocuments.Read(Part3DDocuments.Write(program));
        completed.Clear();
        waitingTravelers.Clear();
        Log.Clear();
        Changed?.Invoke();
    }
    public Part3DProgram Capture()
    {
        return Part3DDocuments.Read(Part3DDocuments.Write(Program));
    }
    public void RefreshCatalog(Part3DProgram catalog)
    {
        var candidate = Capture();
        foreach (var recipe in catalog.Recipes)
        {
            candidate.Recipes.RemoveAll(existing => existing.PartKey == recipe.PartKey);
            candidate.Recipes.Add(recipe);
        }
        Load(candidate);
    }
    public WorldModelInstance Spawn(Guid partKey, Point3D position)
    {
        var models = Part3DInstances.Prepare(Program, partKey, position);
        world.UpdateRuntime(() =>
        {
            foreach (var model in models)
            {
                world.Models.Add(model);
            }
        });
        Log.Add("Created " + Recipe(partKey).Name + " instance " + models[0].PartInstanceKey);
        Changed?.Invoke();
        return models[0];
    }
    private Part3DRecipe Recipe(Guid key)
    {
        return Program.Recipes.SingleOrDefault(recipe => recipe.PartKey == key) ?? throw new ArgumentException("Part is missing from this scene's compiled catalog.");
    }
    public void Configure(Part3DAssignment assignment)
    {
        _ = world.Models.GetControl(assignment.ControlInstanceId);
        var candidate = Capture();
        candidate.Assignments.RemoveAll(item => item.ControlInstanceId == assignment.ControlInstanceId);
        candidate.Assignments.Add(assignment);
        Part3DDocuments.Validate(candidate);
        if (Inputs(assignment.ControlInstanceId).Count > assignment.Capacity)
        {
            throw new ArgumentException("Unload parts before reducing the control capacity.");
        }
        Program = candidate;
        Changed?.Invoke();
    }
    public IReadOnlyList<WorldModelInstance> Inputs(Guid control)
    {
        return world.Models.Items.Where(model => model.InstanceId == model.PartRootInstanceId && model.PartKey != Guid.Empty && model.ParentInstanceId == control && model.IsVisible).ToArray();
    }
    public void LoadPart(Guid instanceId, Guid controlId, Point3D localPosition)
    {
        var part = world.Models.GetControl(instanceId).Definition;
        if (part.InstanceId != part.PartRootInstanceId || part.PartKey == Guid.Empty || !part.IsVisible)
        {
            throw new ArgumentException("Choose an active root part instance to load.");
        }
        var assignment = Program.Assignments.SingleOrDefault(item => item.ControlInstanceId == controlId)
            ?? throw new ArgumentException("Configure this control's capacity first.");
        if (part.ParentInstanceId != controlId && Inputs(controlId).Count >= assignment.Capacity)
        {
            throw new ArgumentException("This control has no free part capacity.");
        }
        world.UpdateRuntime(() => Part3DInstances.AttachAt(world.Models, part, controlId, localPosition));
        Log.Add("Loaded " + Recipe(part.PartKey).Name + " on " + world.Models.GetControl(controlId).Definition.Name);
        Changed?.Invoke();
    }
    public void UnloadPart(Guid instanceId)
    {
        var part = world.Models.GetControl(instanceId).Definition;
        if (part.InstanceId != part.PartRootInstanceId || part.PartKey == Guid.Empty)
        {
            throw new ArgumentException("Choose a root part instance.");
        }
        world.UpdateRuntime(() => world.Models.DetachFromBuilding(instanceId));
        Log.Add("Unloaded " + Recipe(part.PartKey).Name);
        Changed?.Invoke();
    }
    public void AddMaterial(Guid controlId, Guid partKey, decimal quantity)
    {
        if (!Recipe(partKey).IsMeasured || quantity <= 0 || !Program.Assignments.Any(item => item.ControlInstanceId == controlId))
        {
            throw new ArgumentException("Choose measured material, a configured control and a positive quantity.");
        }
        var stock = Program.Stock.SingleOrDefault(item => item.ControlInstanceId == controlId && item.PartKey == partKey);
        if (stock is null)
        {
            stock = new Part3DStock { ControlInstanceId = controlId, PartKey = partKey };
            Program.Stock.Add(stock);
        }
        stock.Quantity += quantity;
        Log.Add("Added " + quantity + " " + Recipe(partKey).Unit + " of " + Recipe(partKey).Name);
        Changed?.Invoke();
    }
    public WorldModelInstance Process(Guid controlId, Guid? travelerId = null)
    {
        bool wasWaiting = waitingTravelers.TryGetValue(controlId, out Guid waitingTraveler);
        travelerId ??= wasWaiting ? waitingTraveler : null;
        var assignment = Program.Assignments.Single(item => item.ControlInstanceId == controlId);
        var output = Recipe(assignment.OutputPartKey);
        var inputs = Inputs(controlId);
        var consumed = new List<WorldModelInstance>();
        var materials = new List<(Part3DStock Stock, decimal Quantity)>();
        foreach (var requirement in output.Requirements)
        {
            var part = Recipe(requirement.PartKey);
            decimal required = requirement.Quantity * (1 + requirement.ScrapFactor);
            if (part.IsMeasured)
            {
                var stock = Program.Stock.SingleOrDefault(item => item.ControlInstanceId == controlId && item.PartKey == part.PartKey);
                if (stock is null || stock.Quantity < required)
                {
                    throw new InvalidOperationException("Waiting for " + required + " " + part.Unit + " of " + part.Name + ".");
                }
                materials.Add((stock, required));
            }
            else
            {
                int count = checked((int)decimal.Ceiling(required));
                var matches = inputs.Where(item => item.PartKey == part.PartKey).Take(count).ToArray();
                if (matches.Length != count)
                {
                    throw new InvalidOperationException("Waiting for " + count + " instances of " + part.Name + ".");
                }
                consumed.AddRange(matches);
            }
        }
        Guid? reuse = travelerId.HasValue && consumed.Any(item => item.InstanceId == travelerId) ? travelerId : null;
        var owner = world.Models.GetControl(controlId);
        var local = new Point3D(assignment.OutputX, assignment.OutputY, assignment.OutputZ);
        var frame = WorldAttachment.Read(Part3DInstances.ReferenceFrame(owner.Definition));
        frame.Append(owner.Transform.Value);
        var prepared = Part3DInstances.Prepare(Program, output.PartKey, frame.Transform(local), reuse);
        world.UpdateRuntime(() =>
        {
            foreach (var input in consumed)
            {
                foreach (var member in world.Models.Items.Where(item => item.PartRootInstanceId == input.InstanceId).ToArray())
                {
                    member.IsVisible = false;
                }
            }
            if (reuse is Guid id)
            {
                var current = world.Models.GetControl(id).Definition;
                var replacement = prepared[0];
                current.ParentInstanceId = Guid.Empty;
                current.AttachmentTransform = Array.Empty<double>();
                current.SourceYUp = replacement.SourceYUp;
                current.ScaleX = replacement.ScaleX;
                current.ScaleY = replacement.ScaleY;
                current.ScaleZ = replacement.ScaleZ;
                current.X = replacement.X;
                current.Y = replacement.Y;
                current.Z = replacement.Z;
                current.RotationX = replacement.RotationX;
                current.RotationY = replacement.RotationY;
                current.RotationZ = replacement.RotationZ;
                current.PartKey = output.PartKey;
                current.PartInstanceKey = replacement.PartInstanceKey;
                current.Name = replacement.Name;
                current.IsVisible = true;
                world.Models.ReplaceAsset(id, replacement.ModelPath);
                foreach (var member in prepared.Skip(1))
                {
                    world.Models.Add(member);
                }
            }
            else
            {
                foreach (var member in prepared)
                {
                    world.Models.Add(member);
                }
            }
            foreach (var material in materials)
            {
                material.Stock.Quantity -= material.Quantity;
            }
        });
        waitingTravelers.Remove(controlId);
        var result = world.Models.GetControl(prepared[0].InstanceId).Definition;
        if (wasWaiting && reuse.HasValue && world.Playback.Current is not null)
        {
            world.Playback.ReleaseTraveler(reuse.Value);
        }
        Log.Add("Produced " + output.Name + " instance " + result.PartInstanceKey + "; consumed " + consumed.Count + " discrete inputs.");
        Changed?.Invoke();
        return result;
    }
    private void OnEvent(ControlInternalPathLogEntry entry)
    {
        if (entry.IsKeyframe || entry.Context.Kind != ControlInternalPathEventKind.SequenceCompleted)
        {
            return;
        }
        var assignment = Program.Assignments.SingleOrDefault(item => item.ControlInstanceId == entry.Context.ControlInstanceId && item.ProcessOnSequenceCompleted && item.SequenceId == entry.Context.SequenceId);
        if (assignment is null || !completed.Add((entry.Context.ExecutionId, entry.Context.ControlInstanceId, entry.Context.SequenceId, entry.Context.TravelerInstanceId)))
        {
            return;
        }
        try
        {
            var traveler = world.Models.GetControl(entry.Context.TravelerInstanceId).Definition;
            if (traveler.PartKey != Guid.Empty && traveler.ParentInstanceId != assignment.ControlInstanceId)
            {
                LoadPart(traveler.InstanceId, assignment.ControlInstanceId, new Point3D());
            }
            Process(assignment.ControlInstanceId, traveler.InstanceId);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            waitingTravelers[assignment.ControlInstanceId] = entry.Context.TravelerInstanceId;
            world.Playback.HoldTraveler(entry.Context.TravelerInstanceId);
            Log.Add(error.Message);
            Changed?.Invoke();
        }
    }
    public void Dispose()
    {
        world.Playback.Logged -= OnEvent;
    }
}



