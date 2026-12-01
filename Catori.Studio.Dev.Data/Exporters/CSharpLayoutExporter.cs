using ViewDesignerData.Exporters;
using ViewDesignerData.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace ViewDesignerData.Exporters
{
    public class CSharpLayoutExporter : LayoutExporterBase
    {
        public override string DisplayName => "C#";

        public override string FileExtension => "cs";

        public override ExportType Export => ExportType.CSharp;

        public override LayoutExportResult ExportLayoutItem(LayoutExportRequest request)
        {
            var data = LoadData(request);
            string outputPath = CreateOutputPath(request, FileExtension);
            var builder = new StringBuilder();
            builder.AppendLine("using System.Collections.Generic;");
            builder.AppendLine();
            builder.AppendLine("public static class ExportedViewLayout");
            builder.AppendLine("{");
            builder.AppendLine($"    public const long ViewId = {request.ViewId};");
            builder.AppendLine($"    public static IReadOnlyList<string> Items {{ get; }} = new[] {{ {string.Join(", ", data.Items.Select(item => "\"" + item.ItemName.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""))} }};");
            builder.AppendLine("}");
            File.WriteAllText(outputPath, builder.ToString());
            return new LayoutExportResult(true, $"Exported C# to {outputPath}.", outputPath);
        }
    }
}
