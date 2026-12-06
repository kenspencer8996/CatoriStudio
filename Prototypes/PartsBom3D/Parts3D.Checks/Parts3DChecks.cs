using System.IO;
using System.Text.Json;
using System.Windows.Media.Media3D;
using CatoriInterfaces.Parts;
using Catori.Studio.Dev.Data.Data;
using Microsoft.Data.Sqlite;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Parts;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace BuildingDesigner.Checks;
public static class Parts3DChecks
{
    public static void Run(Action<bool, string> check)
    {
        string folder = Path.Combine(Environment.CurrentDirectory, "Parts3DAcceptance");
        Directory.CreateDirectory(folder);
        string database = Path.Combine(folder, "catalog-" + Guid.NewGuid() + ".db");
        using (var connection = new SqliteConnection("Data Source=" + database))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE Parts(part_id INTEGER PRIMARY KEY,part_name TEXT NOT NULL,description TEXT,image_path TEXT,unit_of_measure TEXT NOT NULL,cost_per_unit NUMERIC NOT NULL,created_at TEXT);
                CREATE TABLE Products(product_id INTEGER PRIMARY KEY,part_id INTEGER,product_name TEXT,product_code TEXT,product_type TEXT,created_at TEXT);
                CREATE TABLE Bill_of_Materials(bom_id INTEGER PRIMARY KEY,parent_part_id INTEGER REFERENCES Parts(part_id),child_part_id INTEGER REFERENCES Parts(part_id),quantity NUMERIC,scrap_factor NUMERIC,effective_date TEXT,UNIQUE(parent_part_id,child_part_id));
                INSERT INTO Parts VALUES(1,'Legacy part','','legacy.png','pcs',2,datetime('now'));
                """;
            command.ExecuteNonQuery();
        }
        var service = new ProductBomDesignerService(database);
        var store = new Part3DAssetStore(database);
        var legacy = service.GetParts().Single();
        check(legacy.PartId == 1 && legacy.PartKey != Guid.Empty && legacy.ImagePath == "legacy.png", "Additive part migration preserves legacy IDs/images and adds stable definition keys");
        var raw = new BomPart { PartName = "RawBlock", UnitOfMeasure = "pcs", CostPerUnit = 3, Visual3DJson = Visual(2, 1, .5) };
        var material = new BomPart { PartName = "Coating", UnitOfMeasure = "kg", CostPerUnit = 4, IsMeasured = true };
        var output = new BomPart { PartName = "FinishedAssembly", UnitOfMeasure = "pcs", CostPerUnit = 10, Visual3DJson = Visual(4, 3, 2) };
        service.SavePart(raw);
        service.SavePart(material);
        service.SavePart(output);
        service.AddPart(output.PartId, raw.PartId, 10, 20);
        int rawLine = service.GetBom(output.PartId).Single().BomId;
        service.UpdateQuantity(rawLine, 2);
        service.AddPart(output.PartId, material.PartId, 30, 40);
        int materialLine = service.GetBom(output.PartId).Single(item => item.ChildPartId == material.PartId).BomId;
        service.UpdateQuantity(materialLine, .5m);
        store.SetScrap(materialLine, .1m);
        var placements = new List<Part3DPlacement>
        {
            new() { Name = "LeftBlock", ChildPartKey = raw.PartKey, X = -1 },
            new() { Name = "RightBlock", ChildPartKey = raw.PartKey, X = 1 }
        };
        output.Assembly3DJson = JsonSerializer.Serialize(placements, Part3DJsonContext.Default.ListPart3DPlacement);
        service.SavePart(output);
        check(service.GetPartsWithChildCounts().Single(item => item.PartId == output.PartId).RequiredDiscreteQuantity == 2, "Capacity counts discrete BOM quantities while measured materials retain their own units");
        bool rejected = false;
        try
        {
            service.AddPart(raw.PartId, output.PartId, 0, 0);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        check(rejected && service.GetBom(raw.PartId).Count == 0, "Indirect BOM cycles are rejected transactionally without leaving a relationship");
        rejected = false;
        try
        {
            service.UpdateQuantity(rawLine, .5m);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        check(rejected && service.GetBom(output.PartId).Single(item => item.BomId == rawLine).Quantity == 2, "Fractional discrete quantities are rejected without changing the saved BOM");
        Guid key = raw.PartKey;
        raw.PartName = "RenamedBlock";
        service.SavePart(raw);
        check(service.GetParts().Single(item => item.PartId == raw.PartId).PartKey == key, "Part definition identity survives a catalog rename");
        using var world = new ModelWorldSharpDXUC();
        var carrier = new WorldModelInstance { Name = "DeliveryTruckTest", ModelPath = WorkTable3D.AssetReference, SourceYUp = false };
        world.Models.Add(carrier);
        world.Parts.Load(store.Read());
        world.Parts.Configure(new Part3DAssignment { ControlInstanceId = carrier.InstanceId, OutputPartKey = output.PartKey, Capacity = 2, OutputZ = 3 });
        var first = world.Parts.Spawn(raw.PartKey, new Point3D(10, 0, 1));
        var second = world.Parts.Spawn(raw.PartKey, new Point3D(12, 0, 1));
        var firstControl = world.Models.GetControl(first.InstanceId);
        check(Math.Abs(firstControl.WorldBounds.SizeX - 2) < .00001 && Math.Abs(firstControl.WorldBounds.SizeY - 1) < .00001 && Math.Abs(firstControl.WorldBounds.SizeZ - .5) < .00001, "3D parts instantiate at authored physical dimensions in feet");
        check(first.InstanceId != second.InstanceId && first.PartInstanceKey != second.PartInstanceKey && first.PartKey == second.PartKey, "Multiple copies of one part have independent physical and trace identities");
        world.Parts.LoadPart(first.InstanceId, carrier.InstanceId, new Point3D(-1, 0, 3));
        world.Parts.LoadPart(second.InstanceId, carrier.InstanceId, new Point3D(1, 0, 3));
        var path = new WorldPathDefinition { TargetInstanceId = carrier.InstanceId, Seconds = 2, Points = new() { new() { X = 0, Z = 2 }, new() { X = 10, Z = 2 } } };
        world.Playback.Play(path);
        world.Playback.Pause();
        world.Playback.AdvanceTime(1);
        var reference = WorldAttachment.Read(Part3DInstances.ReferenceFrame(carrier));
        reference.Append(world.Models.GetControl(carrier.InstanceId).Transform.Value);
        var expected = reference.Transform(new Point3D(-1, 0, 3));
        check((firstControl.Transform.Transform(firstControl.Pivot) - expected).Length < .00001, "Loaded parts follow a generic carrier's live WPF path pose");
        world.Playback.Stop();
        rejected = false;
        try
        {
            world.Parts.Process(carrier.InstanceId);
        }
        catch (InvalidOperationException)
        {
            rejected = true;
        }
        check(rejected && first.IsVisible && second.IsVisible, "Insufficient material cannot partially consume physical inputs");
        world.Parts.AddMaterial(carrier.InstanceId, material.PartKey, 1);
        var finished = world.Parts.Process(carrier.InstanceId);
        check(!first.IsVisible && !second.IsVisible && finished.PartKey == output.PartKey && world.Parts.Program.Stock.Single().Quantity == .45m, "BOM processing consumes required discrete inputs and measured material including scrap");
        check(world.Models.Items.Count(item => item.PartRootInstanceId == finished.InstanceId) == 3, "Finished assemblies include independently placed repeated BOM occurrences");
        string saved = WorldSceneState.Capture(world);
        using var reopened = new ModelWorldSharpDXUC();
        WorldSceneState.Load(reopened, saved);
        check(reopened.Parts.Program.Stock.Single().Quantity == .45m && reopened.Models.Items.Count(item => item.PartRootInstanceId == finished.InstanceId) == 3, "Scene persistence restores part identity, placements, assignments and material balances");
        File.WriteAllText(Path.Combine(folder, "scene.json"), saved);
        File.WriteAllText(Path.Combine(folder, "program.json"), Part3DDocuments.Write(world.Parts.Capture()));
        File.WriteAllText(Path.Combine(folder, "database-path.txt"), database);
    }
    private static string Visual(double length, double width, double height)
    {
        return JsonSerializer.Serialize(new Part3DVisual { ModelPath = WorkTable3D.AssetReference, SourceYUp = false, LengthFeet = length, WidthFeet = width, HeightFeet = height }, Part3DJsonContext.Default.Part3DVisual);
    }
}
