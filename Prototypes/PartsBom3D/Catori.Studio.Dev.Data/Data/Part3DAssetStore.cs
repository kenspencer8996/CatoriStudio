using System.Text.Json;
using CatoriInterfaces.Parts;
using Microsoft.Data.Sqlite;
namespace Catori.Studio.Dev.Data.Data;
public sealed class Part3DAssetStore : IPart3DCatalog
{
    private readonly string databasePath;
    public Part3DAssetStore(string databasePath)
    {
        this.databasePath = databasePath;
        Part3DSchema.Ensure(databasePath);
    }
    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = databasePath, ForeignKeys = true }.ToString());
        connection.Open();
        return connection;
    }
    public void Enrich(IEnumerable<BomPart> parts)
    {
        var lookup = parts.ToDictionary(part => part.PartId);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT part_id,part_key,visual_3d_json,assembly_3d_json,quantity_kind FROM Parts;";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (lookup.TryGetValue(reader.GetInt32(0), out var part))
            {
                part.PartKey = Guid.Parse(reader.GetString(1));
                part.Visual3DJson = reader.GetString(2);
                part.Assembly3DJson = reader.GetString(3);
                part.IsMeasured = reader.GetString(4) == "Measured";
            }
        }
        reader.Close();
        command.CommandText = "SELECT b.parent_part_id,SUM(CASE WHEN p.quantity_kind='Discrete' THEN CAST(b.quantity*(1+COALESCE(b.scrap_factor,0)) AS INTEGER)+(b.quantity*(1+COALESCE(b.scrap_factor,0))>CAST(b.quantity*(1+COALESCE(b.scrap_factor,0)) AS INTEGER)) ELSE 0 END) FROM Bill_of_Materials b JOIN Parts p ON p.part_id=b.child_part_id GROUP BY b.parent_part_id;";
        using var quantities = command.ExecuteReader();
        foreach (var part in lookup.Values)
        {
            part.RequiredDiscreteQuantity = part.IsMeasured ? 0 : 1;
        }
        while (quantities.Read())
        {
            if (lookup.TryGetValue(quantities.GetInt32(0), out var part))
            {
                part.RequiredDiscreteQuantity = quantities.GetDecimal(1);
            }
        }
    }
    public static void Save(SqliteConnection connection, SqliteTransaction transaction, BomPart part)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT part_key FROM Parts WHERE part_id=@Id;";
        command.Parameters.AddWithValue("@Id", part.PartId);
        string stored = Convert.ToString(command.ExecuteScalar()) ?? "";
        Guid key = stored.Length == 0 ? part.PartKey == Guid.Empty ? Guid.NewGuid() : part.PartKey : Guid.Parse(stored);
        if (part.PartKey != Guid.Empty && stored.Length > 0 && part.PartKey != key)
        {
            throw new ArgumentException("A saved part's identity cannot be changed.");
        }
        command.CommandText = "UPDATE Parts SET part_key=@Key,visual_3d_json=@Visual,assembly_3d_json=@Assembly,quantity_kind=@Kind WHERE part_id=@Id;";
        command.Parameters.AddWithValue("@Key", key.ToString());
        command.Parameters.AddWithValue("@Visual", part.Visual3DJson);
        command.Parameters.AddWithValue("@Assembly", part.Assembly3DJson);
        command.Parameters.AddWithValue("@Kind", part.IsMeasured ? "Measured" : "Discrete");
        command.ExecuteNonQuery();
        _ = Read(connection, transaction);
        part.PartKey = key;
    }
    public Part3DProgram Read()
    {
        using var connection = Open();
        return Read(connection, null);
    }
    public static Part3DProgram Read(SqliteConnection connection, SqliteTransaction? transaction)
    {
        var program = new Part3DProgram();
        var byId = new Dictionary<int, Part3DRecipe>();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT part_id,part_key,part_name,unit_of_measure,cost_per_unit,visual_3d_json,assembly_3d_json,quantity_kind FROM Parts;";
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                string visual = reader.GetString(5);
                string placements = reader.GetString(6);
                var recipe = new Part3DRecipe
                {
                    CatalogPartId = reader.GetInt32(0),
                    PartKey = Guid.Parse(reader.GetString(1)),
                    Name = reader.GetString(2),
                    Unit = reader.GetString(3),
                    CostPerUnit = reader.GetDecimal(4),
                    Visual = string.IsNullOrWhiteSpace(visual) ? null : JsonSerializer.Deserialize(visual, Part3DJsonContext.Default.Part3DVisual),
                    Placements = string.IsNullOrWhiteSpace(placements) ? new() : JsonSerializer.Deserialize(placements, Part3DJsonContext.Default.ListPart3DPlacement) ?? throw new ArgumentException("Assembly placements cannot be null."),
                    IsMeasured = reader.GetString(7) == "Measured"
                };
                byId.Add(recipe.CatalogPartId, recipe);
                program.Recipes.Add(recipe);
            }
        }
        command.CommandText = "SELECT parent_part_id,child_part_id,quantity,scrap_factor FROM Bill_of_Materials;";
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                byId[reader.GetInt32(0)].Requirements.Add(new Part3DRequirement { PartKey = byId[reader.GetInt32(1)].PartKey, Quantity = reader.GetDecimal(2), ScrapFactor = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3) });
            }
        }
        Part3DDocuments.Validate(program);
        return program;
    }
    public static void RemovePlacements(SqliteConnection connection, SqliteTransaction transaction, int parent, int child)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT part_key FROM Parts WHERE part_id=@Child;";
        command.Parameters.AddWithValue("@Child", child);
        Guid childKey = Guid.Parse(Convert.ToString(command.ExecuteScalar())!);
        command.CommandText = "SELECT assembly_3d_json FROM Parts WHERE part_id=@Parent;";
        command.Parameters.AddWithValue("@Parent", parent);
        string json = Convert.ToString(command.ExecuteScalar()) ?? "";
        var placements = string.IsNullOrWhiteSpace(json) ? new List<Part3DPlacement>() : JsonSerializer.Deserialize(json, Part3DJsonContext.Default.ListPart3DPlacement)!;
        placements.RemoveAll(item => item.ChildPartKey == childKey);
        command.CommandText = "UPDATE Parts SET assembly_3d_json=@Json WHERE part_id=@Parent;";
        command.Parameters.AddWithValue("@Json", JsonSerializer.Serialize(placements, Part3DJsonContext.Default.ListPart3DPlacement));
        command.ExecuteNonQuery();
    }
    public void SaveRequirement(int bomId, decimal quantity, decimal scrap)
    {
        if (quantity <= 0 || scrap < 0 || scrap > 1)
        {
            throw new ArgumentException("Quantity must be positive and scrap must be between zero and one.");
        }
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "UPDATE Bill_of_Materials SET quantity=@Quantity,scrap_factor=@Scrap WHERE bom_id=@Id;";
        command.Parameters.AddWithValue("@Quantity", quantity);
        command.Parameters.AddWithValue("@Scrap", scrap);
        command.Parameters.AddWithValue("@Id", bomId);
        command.ExecuteNonQuery();
        _ = Read(connection, transaction);
        transaction.Commit();
    }
    public void SetScrap(int bomId, decimal scrap)
    {
        if (scrap < 0 || scrap > 1)
        {
            throw new ArgumentException("Scrap factor must be between zero and one.");
        }
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "UPDATE Bill_of_Materials SET scrap_factor=@Scrap WHERE bom_id=@Id;";
        command.Parameters.AddWithValue("@Scrap", scrap);
        command.Parameters.AddWithValue("@Id", bomId);
        command.ExecuteNonQuery();
        _ = Read(connection, transaction);
        transaction.Commit();
    }
}
