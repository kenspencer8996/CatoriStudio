using ViewDesignerData.Interfaces;
using ViewDesignerTool.Objects.Data;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace ViewDesignerData.Exporters
{
    public static class LayoutExporterFactory
    {
        //public static IReadOnlyList<ILayoutExporter> CreateAll()
        //    => new ILayoutExporter[]
        //    {
        //        new DatabaseDirectLayoutExporter(),
        //        new SqlLayoutExporter(),
        //        new XamlPathLayoutExporter(),
        //        new CSharpLayoutExporter(),
        //        new JsonLayoutExporter()
        //    };

    //    public static ILayoutExporter Create(ExportType exportType)
    //        => CreateAll().First(exporter => exporter.Export == exportType);
    //}

    public abstract class LayoutExporterBase : ILayoutExporter
    {
        public abstract string DisplayName { get; }

        public abstract string FileExtension { get; }

        public abstract ExportType Export { get; }

        public abstract LayoutExportResult ExportLayoutItem(LayoutExportRequest request);

        protected static LayoutExportData LoadData(LayoutExportRequest request)
        {
            var items = request.SourceRepository.GetSceneGeometrys(request.ViewId);
            var selectedIds = request.SelectedRowIds.ToHashSet();
            if (request.TableName == "SceneGeometry")
                items = items.Where(item => selectedIds.Contains(item.SceneGeometryId)).ToList();
            else if (request.TableName == "ViewPoint")
            {
                foreach (var item in items)
                    item.CurrentPoints = item.CurrentPoints
                        .Where(point => selectedIds.Contains(point.ViewLayoutPointId)).ToList();
                items = items.Where(item => item.CurrentPoints.Count > 0).ToList();
            }
            return new LayoutExportData(request.ViewId, items);
        }

        protected static string CreateOutputPath(LayoutExportRequest request, string extension)
        {
            Directory.CreateDirectory(request.OutputDirectory);
            string fileName = $"ViewLayout_{request.ViewId}_{DateTime.Now:yyyyMMdd_HHmmss}.{extension.TrimStart('.')}";
            return Path.Combine(request.OutputDirectory, fileName);
        }

        protected static string SqlValue(string? value)
            => string.IsNullOrEmpty(value) ? "NULL" : $"'{value.Replace("'", "''")}'";

        protected static string SqlValue(bool? value)
            => value.HasValue ? value.Value ? "1" : "0" : "NULL";

        protected static string SqlValue(double? value)
            => value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "NULL";

        protected static string SqlValue(double value)
            => value.ToString(CultureInfo.InvariantCulture);

        protected static string XmlValue(string? value)
            => System.Security.SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;
    }
    public record LayoutExportData(
        long ViewId,
        IReadOnlyList<SceneGeometryEntity> Items);
}
