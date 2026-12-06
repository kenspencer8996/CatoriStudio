namespace ViewDesignerData.Interfaces
{
    public interface ILayoutExporter
    {
        string DisplayName { get; }

        string FileExtension { get; }

        ExportType Export { get; }

        LayoutExportResult ExportLayoutItem(LayoutExportRequest request);
    }
}