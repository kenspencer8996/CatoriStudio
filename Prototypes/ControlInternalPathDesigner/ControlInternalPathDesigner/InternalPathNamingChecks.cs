using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ControlInternalPathDesigner;
public static class InternalPathNamingChecks
{
    public static void Run(ControlInternalPathEditorUC editor, Action<bool, string> check)
    {
        var owner = editor.Controller.Owner!;
        WorldControlNaming.Rename(editor.PreviewWorld, owner, "RawConveyorL");
        var first = editor.Controller.AddPath();
        var second = editor.Controller.AddPath();
        check(first.Name == "RawConveyorLPath1" && second.Name == "RawConveyorLPath2", "New internal paths use the control name followed by Path1 and Path2");
        var id = second.PathId;
        editor.PreviewWorld.Paths.Items.Remove(first);
        var replacement = editor.Controller.AddPath();
        check(replacement.Name == "RawConveyorLPath1" && editor.PreviewWorld.Paths.Items.Select(path => path.Name).Distinct().Count() == editor.PreviewWorld.Paths.Items.Count, "Path creation after deletion selects an available number without duplicate names");
        WorldControlNaming.Rename(editor.PreviewWorld, owner, "RawConveyor1");
        check(second.PathId == id && second.Name.StartsWith("RawConveyor1Path") && replacement.Name.StartsWith("RawConveyor1Path"), "Renaming a control updates generated path names while preserving path IDs");
        var saved = ControlInternalPathPersistence.Read(ControlInternalPathPersistence.Write(editor.Controller.Capture()));
        check(saved.Control.Name == "RawConveyor1" && saved.Paths.Count(path => path.AutoNameFromControl && path.Name.StartsWith("RawConveyor1Path")) == 2, "Control names and automatic path naming metadata survive reusable JSON persistence");
        second.Name = "EntranceLane";
        WorldControlNaming.Rename(editor.PreviewWorld, owner, "RawConveyorR");
        check(second.Name == "EntranceLane", "Explicitly edited path names remain intact when the control is renamed");
        using var world = new ModelWorldSharpDXUC { IsEditing = true };
        var conveyor = new WorldWidgetPlacementController(world).AddConveyor();
        var route = world.Paths.Items.Single(path => path.OwnerInstanceId == conveyor.InstanceId);
        var routeId = route.PathId;
        WorldControlNaming.Rename(world, conveyor, "RawConveyorL");
        check(route.Name == "RawConveyorLPath1" && route.PathId == routeId, "Right-click naming also updates an existing conveyor's automatically created path");
        var nameDialog = new ControlNameWindow(world, conveyor);
        try
        {
            check(nameDialog.Controller is not null && nameDialog.FindName("ControlNameInput") is System.Windows.Controls.TextBox && world.FindResource("WorldObjectMenu") is System.Windows.Controls.ContextMenu menu && menu.Items.OfType<System.Windows.Controls.MenuItem>().Any(item => item.Name == "WorldSetControlName"), "Named XAML dialog and Set name context command are available in the designer");
        }
        finally
        {
            nameDialog.Close();
        }
        bool rejected = false;
        try
        {
            WorldControlNaming.Rename(world, conveyor, "Raw Conveyor!");
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        check(rejected && conveyor.Name == "RawConveyorL" && route.Name == "RawConveyorLPath1", "Invalid control names are rejected without changing the control or path");
        string scene = WorldSceneState.Capture(world);
        using var reopened = new ModelWorldSharpDXUC();
        WorldSceneState.Load(reopened, scene);
        check(reopened.Models.Items.Single().Name == "RawConveyorL" && reopened.Paths.Items.Single().Name == "RawConveyorLPath1", "Studio scene save/reopen preserves control and generated path names");
    }
}
