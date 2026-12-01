using System.IO;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Models;
using System.Globalization;
using System.Text;

namespace ViewDesignerUserControls.Objects;

public class SqlScriptHelper
{
    public Task<string> GetSqlScriptAsync(string imagefilename, string layoutName, string itemType,
        double x, double y, double width, double height, IEnumerable<DesignerLayoutElement> elements)
    {
        return Task.FromResult(GenerateLayoutItemSql(imagefilename, layoutName, itemType, x, y, width, height, elements));
    }

    public static string GenerateLayoutItemSql(string imagefilename, string layoutName, string itemType,
        double x, double y, double width, double height, IEnumerable<DesignerLayoutElement> points)
    {
        var authoredPoints = points.ToList();
        // This export is the polygon/zone editor; its zone names are not control types.
        string geometryType = SceneControlSchema.IsGeometry(itemType) ? itemType : "Polygon";
        string filename = Path.GetFileName(imagefilename);
        var sql = new StringBuilder();
        sql.AppendLine("BEGIN TRANSACTION;");
        sql.AppendLine("CREATE TEMP TABLE ExportGeometryScene AS");
        sql.AppendLine($"SELECT LayoutSceneId,LayoutItemId FROM ViewScene WHERE ImagePath={Text(imagefilename)} OR replace(ImagePath,char(92),'/') LIKE {Text("%/" + filename)};");
        sql.AppendLine("CREATE TEMP TABLE ExportGeometryCheck(Value INTEGER CHECK(Value=1));");
        sql.AppendLine("INSERT INTO ExportGeometryCheck SELECT count(*) FROM ExportGeometryScene;");
        sql.AppendLine("INSERT INTO SceneItem(ItemKind) VALUES('Geometry');");
        sql.AppendLine("CREATE TEMP TABLE ExportGeometryId AS SELECT last_insert_rowid() AS Id;");
        sql.AppendLine("INSERT INTO SceneGeometry(SceneGeometryId,LayoutSceneId,ItemName,ItemType,X,Y,Width,Height,MajorItemType) VALUES");
        sql.AppendLine($"((SELECT Id FROM ExportGeometryId),(SELECT LayoutSceneId FROM ExportGeometryScene),{Text(layoutName)},{Text(geometryType)},{Number(x)},{Number(y)},{Number(width)},{Number(height)},'Zone');");
        for (int index = 0; index < authoredPoints.Count; index++)
        {
            var point = authoredPoints[index];
            sql.AppendLine("INSERT INTO ViewPoint(SceneGeometryId,ViewId,PointIndex,PointRole,X,Y,RotationDegrees) VALUES");
            sql.AppendLine($"((SELECT Id FROM ExportGeometryId),(SELECT LayoutItemId FROM ExportGeometryScene),{index},'Corner',{Number(point.X)},{Number(point.Y)},{Number(point.RotationDegrees)});");
        }
        sql.AppendLine("DROP TABLE ExportGeometryId;");
        sql.AppendLine("DROP TABLE ExportGeometryCheck;");
        sql.AppendLine("DROP TABLE ExportGeometryScene;");
        sql.AppendLine("COMMIT;");
        return sql.ToString();
    }
    private static string Text(string value)
    {
        return "'" + value.Replace("'", "''") + "'";
    }
    private static string Number(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new InvalidOperationException("Geometry coordinates must be finite numbers.");
        }
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
}

