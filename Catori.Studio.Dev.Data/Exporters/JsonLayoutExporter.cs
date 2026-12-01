using ViewDesignerData.Exporters;
using ViewDesignerData.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace ViewDesignerData.Exporters
{
    public class JsonLayoutExporter : LayoutExporterBase
    {
        public override string DisplayName => "JSON";

        public override string FileExtension => "json";

        public override ExportType Export => ExportType.Json;

        public override LayoutExportResult ExportLayoutItem(LayoutExportRequest request)
        {
            var data = LoadData(request);
            string outputPath = CreateOutputPath(request, FileExtension);
            var options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(outputPath, JsonSerializer.Serialize(data, options));
            return new LayoutExportResult(true, $"Exported JSON to {outputPath}.", outputPath);
        }
    }
}
