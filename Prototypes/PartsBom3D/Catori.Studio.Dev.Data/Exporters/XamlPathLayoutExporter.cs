using ViewDesignerData.Exporters;
using ViewDesignerData.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace ViewDesignerData.Exporters
{
    public class XamlPathLayoutExporter : LayoutExporterBase
    {
        public override string DisplayName => "XAML";

        public override string FileExtension => "xaml";

        public override ExportType Export => ExportType.Xaml;

        public override LayoutExportResult ExportLayoutItem(LayoutExportRequest request)
        {
            var data = LoadData(request);
            string outputPath = CreateOutputPath(request, FileExtension);
            var builder = new StringBuilder();
            builder.AppendLine("<Canvas xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">");

            foreach (var item in data.Items)
            {
                builder.AppendLine($"  <!-- {XmlValue(item.ItemName)} ({XmlValue(item.ItemType)}) -->");
                if (!string.IsNullOrWhiteSpace(item.ItemDataJson))
                    builder.AppendLine($"  <Path Data=\"{XmlValue(item.ItemDataJson)}\" Stroke=\"{XmlValue(item.Color ?? "Black")}\" Fill=\"Transparent\" />");
                else
                    builder.AppendLine($"  <Rectangle Canvas.Left=\"{SqlValue(item.X)}\" Canvas.Top=\"{SqlValue(item.Y)}\" Width=\"{SqlValue(item.Width)}\" Height=\"{SqlValue(item.Height)}\" Stroke=\"{XmlValue(item.Color ?? "Black")}\" Fill=\"Transparent\" />");
            }

            StringBuilder sb = new();

            sb.Append($"M {data.Items[0].X},{data.Items[0].Y}");

            for (int i = 1; i < data.Items.Count; i++)
            {
                sb.Append($" L {data.Items[i].X},{data.Items[i].Y}");
            }

            sb.Append(" Z");
            File.WriteAllText(outputPath, builder.ToString());
            return new LayoutExportResult(true, $"Exported XAML to {outputPath}.", outputPath);
        }
    }
}
