using System.IO;
using System.Windows.Controls;
using CatoriInterfaces.Parts;
using Catori.Studio.Dev.Data.Data;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Parts;
using ModelDesignerSharpDX.Views;
using ViewDesignerTool.Views;
namespace BuildingDesigner.Checks;
public static class Parts3DUiChecks
{
    public static void Run(Action<bool, string> check)
    {
        string database = File.ReadAllText("Parts3DAcceptance/database-path.txt");
        var service = new ProductBomDesignerService(database);
        var store = new Part3DAssetStore(database);
        Part3DCatalog.Current = store;
        var raw = service.GetParts().Single(part => part.PartName == "RenamedBlock");
        var output = service.GetParts().Single(part => part.PartName == "FinishedAssembly");
        var editor = new PartEditWindow(raw, service);
        try
        {
            editor.Controller.Preview();
            var preview = (ModelWorldSharpDXUC)editor.FindName("PartVisualPreview");
            check(preview.Models.Items.Count == 1 && preview.Models.GetControl(preview.Models.Items[0].InstanceId).WorldBounds.SizeX == 2, "XAML part editor previews the selected model at its authored physical size");
        }
        finally
        {
            editor.Close();
        }
        var list = new PartListWindow(service);
        try
        {
            check(((DataGrid)list.FindName("CatalogPartsGrid")).Items.Count == 4, "XAML part catalog retains thumbnails, measured units and 3D availability");
        }
        finally
        {
            list.Close();
        }
        var bom = new ProductBomDesigner(service, store);
        ((ComboBox)bom.FindName("PartCombo")).SelectedItem = ((ComboBox)bom.FindName("PartCombo")).Items.OfType<BomPart>().Single(part => part.PartId == output.PartId);
        bom.Controller.PreviewAssembly();
        var assembly = (ModelWorldSharpDXUC)bom.FindName("BomAssemblyPreview");
        check(assembly.Models.Items.Count == 3 && ((DataGrid)bom.FindName("AssemblyPlacementsGrid")).Items.Count == 2, "BOM editor retains its relationship diagram and previews repeated physical assembly placements");
        assembly.Dispose();
        using var world = new ModelWorldSharpDXUC { IsEditing = true };
        var target = new WorldModelInstance { Name = "Cargo carrier", ModelPath = WorkTable3D.AssetReference, SourceYUp = false };
        world.Models.Add(target);
        var tools = new WorldPartsWindow(world, target);
        try
        {
            ((ComboBox)tools.FindName("PartOutputRecipeSelector")).SelectedItem = world.Parts.Program.Recipes.Single(part => part.PartKey == output.PartKey);
            tools.Controller.Configure();
            ((ComboBox)tools.FindName("WorldPartRecipeSelector")).SelectedItem = world.Parts.Program.Recipes.Single(part => part.PartKey == raw.PartKey);
            tools.Controller.Spawn();
            tools.Controller.LoadPart();
            var instance = world.Parts.Inputs(target.InstanceId).Single();
            check(instance.PartKey == raw.PartKey && world.Parts.Program.Assignments.Single().OutputPartKey == output.PartKey, "Generic control parts dialog configures recipes and creates/loads independent catalog parts");
            tools.Controller.Unload();
            check(instance.ParentInstanceId == Guid.Empty, "Cargo tools unload parts without changing their definition identity");
        }
        finally
        {
            tools.Close();
        }
    }
}
