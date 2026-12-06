using ViewDesignerData.Exporters;
using ViewDesignerData.Interfaces;
using ViewDesignerTool.Objects.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace ViewDesignerData.Exporters
{
    public class SqlLayoutExporter : LayoutExporterBase
    {
        public override string DisplayName => "SQL";

        public override string FileExtension => "sql";

        public override ExportType Export => ExportType.Sql;

        public override LayoutExportResult ExportLayoutItem(LayoutExportRequest request)
        {
            var data = LoadData(request);
            string outputPath = CreateOutputPath(request, FileExtension);
            var builder = new StringBuilder();

            builder.AppendLine("BEGIN TRANSACTION;");
            builder.AppendLine("-- Requires the Studio scene schema. Existing unselected items are preserved.");
            builder.AppendLine("CREATE TEMP TABLE ExportSceneMap(SourceId INTEGER PRIMARY KEY, TargetId INTEGER NOT NULL);");
            foreach (var scene in new ViewSceneRepository().GetForView(request.ViewId))
            {
                string match = $"LayoutItemId={request.ViewId} AND SceneName={SqlValue(scene.SceneName)} AND Ordinal={scene.Ordinal}";
                builder.AppendLine($"INSERT INTO ViewScene(LayoutItemId, ImagePath, Ordinal, SceneName) SELECT {request.ViewId}, {SqlValue(scene.BackgroundImagePath)}, {scene.Ordinal}, {SqlValue(scene.SceneName)} WHERE NOT EXISTS(SELECT 1 FROM ViewScene WHERE {match});");
                builder.AppendLine($"INSERT INTO ExportSceneMap SELECT {scene.LayoutSceneId}, LayoutSceneId FROM ViewScene WHERE {match};");
            }

            foreach (var item in data.Items)
            {
                string sceneId = $"(SELECT TargetId FROM ExportSceneMap WHERE SourceId={item.LayoutSceneId})";
                builder.AppendLine($"DELETE FROM ViewPoint WHERE SceneGeometryId IN (SELECT SceneGeometryId FROM SceneGeometry WHERE LayoutSceneId={sceneId} AND ItemName={SqlValue(item.ItemName)});");
                builder.AppendLine($"DELETE FROM SceneGeometry WHERE LayoutSceneId={sceneId} AND ItemName={SqlValue(item.ItemName)};");
                builder.AppendLine("INSERT INTO SceneGeometry (LayoutSceneId, ItemName, ItemType, X, Y, Z, Width, Height, RotationDegrees, ZIndex, IsLocked, MetadataJson, MajorItemType, CreatedAt, UpdatedAt, Notes, Color, IsVisible, ItemDataJson) VALUES " +
                    $"({sceneId}, {SqlValue(item.ItemName)}, {SqlValue(item.ItemType)}, {SqlValue(item.X)}, {SqlValue(item.Y)}, {SqlValue(item.Z)}, {SqlValue(item.Width)}, {SqlValue(item.Height)}, {SqlValue(item.RotationDegrees)}, {item.ZIndex}, {(item.IsLocked ? 1 : 0)}, {SqlValue(item.MetadataJson)}, {SqlValue(item.MajorItemType)}, {SqlValue(item.CreatedAt)}, {SqlValue(item.UpdatedAt)}, {SqlValue(item.Notes)}, {SqlValue(item.Color)}, {SqlValue(item.IsVisible)}, {SqlValue(item.ItemDataJson)});");
                builder.AppendLine("CREATE TEMP TABLE IF NOT EXISTS TempLayoutItemId (SceneGeometryId INTEGER);");
                builder.AppendLine("DELETE FROM TempLayoutItemId;");
                builder.AppendLine("INSERT INTO TempLayoutItemId VALUES (last_insert_rowid());");

                foreach (var point in item.CurrentPoints)
                {
                    builder.AppendLine("INSERT INTO ViewPoint (SceneGeometryId, ViewId, PointIndex, PointRole, X, Y, RotationDegrees, CreatedAt, UpdatedAt, Notes, Color, IsVisible) VALUES " +
                        $"((SELECT SceneGeometryId FROM TempLayoutItemId), {point.ViewId}, {point.PointIndex}, {SqlValue(point.PointRole)}, {SqlValue(point.X)}, {SqlValue(point.Y)}, {SqlValue(point.RotationDegrees)}, {SqlValue(point.CreatedAt)}, {SqlValue(point.UpdatedAt)}, {SqlValue(point.Notes)}, {SqlValue(point.Color)}, {SqlValue(point.IsVisible)});");
                }
            }

            builder.AppendLine("DROP TABLE IF EXISTS TempLayoutItemId;");
            builder.AppendLine("DROP TABLE ExportSceneMap;");
            builder.AppendLine("COMMIT;");
            File.WriteAllText(outputPath, builder.ToString());
            return new LayoutExportResult(true, $"Exported SQL to {outputPath}.", outputPath);
        }
    }
}
