using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathDesignerWindowController
{
    private readonly ControlInternalPathDesignerWindow view;
    private readonly ModelWorldSharpDXUC world;
    private readonly WorldModelInstance owner;
    private readonly WorldPathDefinition? external;
    public ControlInternalPathDesignerWindowController(ControlInternalPathDesignerWindow view, ModelWorldSharpDXUC world, WorldModelInstance owner, WorldPathDefinition? external)
    {
        this.view = view;
        this.world = world;
        this.owner = owner;
        this.external = external;
        var stored = string.IsNullOrWhiteSpace(owner.InternalPathDefinitionJson) ? null : ControlInternalPathPersistence.Read(owner.InternalPathDefinitionJson);
        view.HostedInternalPathEditor.Controller.SetControl(owner, stored);
    }
    private ControlInternalPathDefinition Capture()
    {
        view.HostedInternalPathEditor.SequenceEditor.Controller.Commit();
        var definition = view.HostedInternalPathEditor.Controller.Capture();
        if (owner.Name != definition.Control.Name)
        {
            ModelDesignerSharpDX.Services.WorldControlNaming.ValidateName(world, owner, definition.Control.Name);
        }
        return definition;
    }
    public void Apply()
    {
        var definition = Capture();
        string json = ControlInternalPathPersistence.Write(definition);
        ApplyName(definition);
        world.Playback.Stop();
        owner.InternalPathDefinitionJson = json;
        view.InternalDesignerApplyStatus.Text = "Definition associated with " + owner.Name + ". Save the Studio scene to retain it.";
    }
    public void Insert()
    {
        var path = external ?? throw new InvalidOperationException("Choose an external route in Studio before opening this designer.");
        var definition = Capture();
        var sequence = view.HostedInternalPathEditor.SequenceEditor.Controller.Selected ?? throw new InvalidOperationException("Choose a sequence first.");
        var prepared = ControlInternalPathInsertion.Prepare(world.Models, world.Paths.Items.ToArray(), path.PathId, owner.InstanceId, definition, sequence.SequenceId);
        world.Playback.Stop();
        world.Paths.Load(prepared);
        ApplyName(definition);
        owner.InternalPathDefinitionJson = ControlInternalPathPersistence.Write(definition);
        view.InternalDesignerApplyStatus.Text = "Inserted " + sequence.Name + ". The external route resumes after internal processing. Save the Studio scene to retain the connections.";
    }
    private void ApplyName(ControlInternalPathDefinition definition)
    {
        if (owner.Name != definition.Control.Name)
        {
            ModelDesignerSharpDX.Services.WorldControlNaming.Rename(world, owner, definition.Control.Name);
        }
    }
    public void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.Text.Json.JsonException)
        {
            view.InternalDesignerApplyStatus.Text = error.Message;
        }
    }
}
