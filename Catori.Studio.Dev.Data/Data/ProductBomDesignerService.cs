using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data.Data;




public sealed class ProductBomDesignerService
{
    private readonly string _connectionString;
    private readonly string databasePath;
    public ProductBomDesignerService() : this(null)
    {
    }
    public ProductBomDesignerService(string? databasePath)
    {
        this.databasePath = databasePath ?? SqlHelper.GetDatabasePath();
        _connectionString = new SqliteConnectionStringBuilder { DataSource = this.databasePath, ForeignKeys = true }.ToString();
        Part3DSchema.Ensure(this.databasePath);
        EnsureLayoutTable();
    }

    private void EnsureLayoutTable() => Execute(@"CREATE TABLE IF NOT EXISTS PartBomLayoutItem(
part_bom_layout_item_id INTEGER PRIMARY KEY AUTOINCREMENT,
parent_part_id INTEGER NOT NULL,
child_part_id INTEGER NOT NULL,
x REAL NOT NULL,
y REAL NOT NULL,
FOREIGN KEY(parent_part_id) REFERENCES Parts(part_id) ON DELETE CASCADE,
FOREIGN KEY(child_part_id) REFERENCES Parts(part_id) ON DELETE CASCADE,
UNIQUE(parent_part_id,child_part_id));");

    public List<BomProduct> GetProducts()
    {
        using var c=Open(); using var cmd=c.CreateCommand();
        cmd.CommandText=@"SELECT p.product_id,p.part_id,p.product_name,p.product_code,p.product_type,pt.part_name
FROM Products p JOIN Parts pt ON pt.part_id=p.part_id ORDER BY p.product_name;";
        using var r=cmd.ExecuteReader(); var result=new List<BomProduct>();
        while(r.Read()) result.Add(new BomProduct { ProductId=r.GetInt32(0),PartId=r.GetInt32(1),ProductName=r.GetString(2),ProductCode=r.GetString(3),ProductType=r.GetString(4),PartName=r.GetString(5) });
        return result;
    }

    public List<BomPart> GetParts()
    {
        using var c=Open(); using var cmd=c.CreateCommand();
        cmd.CommandText="SELECT part_id,part_name,description,image_path,unit_of_measure,cost_per_unit FROM Parts ORDER BY part_name;";
        using var r=cmd.ExecuteReader(); var result=new List<BomPart>();
        while(r.Read()) result.Add(new BomPart { PartId=r.GetInt32(0),PartName=r.GetString(1),Description=r.IsDBNull(2)?string.Empty:r.GetString(2),ImagePath=r.IsDBNull(3)?null:r.GetString(3),UnitOfMeasure=r.GetString(4),CostPerUnit=r.GetDecimal(5) });
        new Part3DAssetStore(databasePath).Enrich(result);
        return result;
    }

    public List<BomPart> GetPartsWithChildCounts()
    {
        using var c=Open();using var cmd=c.CreateCommand();
        cmd.CommandText=@"SELECT p.part_id,p.part_name,p.description,p.image_path,p.unit_of_measure,p.cost_per_unit,COUNT(b.child_part_id)
FROM Parts p LEFT JOIN Bill_of_Materials b ON b.parent_part_id=p.part_id
GROUP BY p.part_id,p.part_name,p.description,p.image_path,p.unit_of_measure,p.cost_per_unit ORDER BY p.part_name;";
        using var r=cmd.ExecuteReader();var result=new List<BomPart>();
        while(r.Read())result.Add(new BomPart { PartId=r.GetInt32(0),PartName=r.GetString(1),Description=r.IsDBNull(2)?string.Empty:r.GetString(2),ImagePath=r.IsDBNull(3)?null:r.GetString(3),UnitOfMeasure=r.GetString(4),CostPerUnit=r.GetDecimal(5),ChildCount=r.GetInt32(6) });
        new Part3DAssetStore(databasePath).Enrich(result);
        return result;
    }

    public int SavePart(BomPart part)
    {
        if (string.IsNullOrWhiteSpace(part.PartName) || string.IsNullOrWhiteSpace(part.UnitOfMeasure) || part.CostPerUnit < 0)
        {
            throw new ArgumentException("Enter a part name, unit and non-negative cost.");
        }
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = part.PartId == 0
            ? "INSERT INTO Parts(part_name,description,image_path,unit_of_measure,cost_per_unit,created_at) VALUES(@Name,@Description,@Image,@Unit,@Cost,datetime('now')); SELECT last_insert_rowid();"
            : "UPDATE Parts SET part_name=@Name,description=@Description,image_path=@Image,unit_of_measure=@Unit,cost_per_unit=@Cost WHERE part_id=@Id; SELECT @Id;";
        command.Parameters.AddWithValue("@Id", part.PartId);
        command.Parameters.AddWithValue("@Name", part.PartName);
        command.Parameters.AddWithValue("@Description", part.Description);
        command.Parameters.AddWithValue("@Image", (object?)part.ImagePath ?? DBNull.Value);
        command.Parameters.AddWithValue("@Unit", part.UnitOfMeasure);
        command.Parameters.AddWithValue("@Cost", part.CostPerUnit);
        int previousId = part.PartId;
        Guid previousKey = part.PartKey;
        try
        {
            part.PartId = Convert.ToInt32(command.ExecuteScalar());
            Part3DAssetStore.Save(connection, transaction, part);
            transaction.Commit();
            return part.PartId;
        }
        catch
        {
            part.PartId = previousId;
            part.PartKey = previousKey;
            throw;
        }
    }
    public int SaveProduct(BomProduct product)
    {
        using var c=Open(); using var cmd=c.CreateCommand();
        cmd.CommandText=product.ProductId==0
            ? "INSERT INTO Products(product_name,product_code,product_type,part_id,created_at) VALUES(@Name,@Code,@Type,@Part,datetime('now')); SELECT last_insert_rowid();"
            : "UPDATE Products SET product_name=@Name,product_code=@Code,product_type=@Type,part_id=@Part WHERE product_id=@Id; SELECT @Id;";
        if(product.ProductId!=0) cmd.Parameters.AddWithValue("@Id",product.ProductId);
        cmd.Parameters.AddWithValue("@Name",product.ProductName);cmd.Parameters.AddWithValue("@Code",product.ProductCode);cmd.Parameters.AddWithValue("@Type",product.ProductType);cmd.Parameters.AddWithValue("@Part",product.PartId);
        return product.ProductId=Convert.ToInt32(cmd.ExecuteScalar());
    }

    public List<BomDesignerItem> GetBom(int parentPartId)
    {
        using var c=Open(); using var cmd=c.CreateCommand();
        cmd.CommandText= @"SELECT b.bom_id,b.parent_part_id,b.child_part_id,b.quantity,p.part_name,
COALESCE(l.X,180+((b.bom_id-1)%4)*190),COALESCE(l.Y,240+((b.bom_id-1)/4)*130)
FROM Bill_of_Materials b JOIN Parts p ON p.part_id=b.child_part_id
LEFT JOIN PartBomLayoutItem l ON l.parent_part_id=b.parent_part_id AND l.child_part_id=b.child_part_id
WHERE b.parent_part_id=@Parent ORDER BY b.bom_id;"; cmd.Parameters.AddWithValue("@Parent",parentPartId);
        using var r=cmd.ExecuteReader(); var result=new List<BomDesignerItem>();
        while(r.Read()) result.Add(new BomDesignerItem { BomId=r.GetInt32(0),ParentPartId=r.GetInt32(1),ChildPartId=r.GetInt32(2),Quantity=r.GetDecimal(3),PartName=r.GetString(4),X=r.GetDouble(5),Y=r.GetDouble(6) });
        return result;
    }

    public void AddPart(int parentPartId,int childPartId,double x,double y)
    {
        if(parentPartId==childPartId) throw new InvalidOperationException("A part cannot contain itself.");
        using var c=Open(); using var t=c.BeginTransaction();
        Execute(c,t,"INSERT INTO Bill_of_Materials(parent_part_id,child_part_id,quantity,scrap_factor,effective_date) VALUES(@Parent,@Child,1,0,date('now'));",("@Parent",parentPartId),("@Child",childPartId));
        SavePosition(c,t,parentPartId,childPartId,x,y);
        _ = Part3DAssetStore.Read(c, t);
        t.Commit();
    }
    public void UpdateQuantity(int id, decimal value)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction, "UPDATE Bill_of_Materials SET quantity=@Value WHERE bom_id=@Id;", ("@Value", value), ("@Id", id));
        _ = Part3DAssetStore.Read(connection, transaction);
        transaction.Commit();
    }
    public void SavePosition(int parent,int child,double x,double y) { using var c=Open();using var t=c.BeginTransaction();SavePosition(c,t,parent,child,x,y);t.Commit(); }
    public void RemovePart(int id,int parent,int child) { using var c=Open();using var t=c.BeginTransaction();Part3DAssetStore.RemovePlacements(c,t,parent,child);Execute(c,t,"DELETE FROM Bill_of_Materials WHERE bom_id=@Id;",("@Id",id));Execute(c,t,"DELETE FROM PartBomLayoutItem WHERE parent_part_id=@Parent AND child_part_id=@Child;",("@Parent",parent),("@Child",child));t.Commit(); }
    private static void SavePosition(SqliteConnection c,SqliteTransaction t,int parent,int child,double x,double y)=>Execute(c,t,"INSERT INTO PartBomLayoutItem(parent_part_id,child_part_id,x,y) VALUES(@Parent,@Child,@X,@Y) ON CONFLICT(parent_part_id,child_part_id) DO UPDATE SET x=excluded.x,y=excluded.y;",("@Parent",parent),("@Child",child),("@X",x),("@Y",y));
    private void Execute(string sql,params (string,object)[] values){using var c=Open();using var cmd=c.CreateCommand();cmd.CommandText=sql;Add(cmd,values);cmd.ExecuteNonQuery();}
    private static void Execute(SqliteConnection c,SqliteTransaction t,string sql,params (string,object)[] values){using var cmd=c.CreateCommand();cmd.Transaction=t;cmd.CommandText=sql;Add(cmd,values);cmd.ExecuteNonQuery();}
    private static void Add(SqliteCommand cmd,params (string,object)[] values){foreach(var value in values)cmd.Parameters.AddWithValue(value.Item1,value.Item2);}
    private SqliteConnection Open(){var c=new SqliteConnection(_connectionString);c.Open();return c;}
}
