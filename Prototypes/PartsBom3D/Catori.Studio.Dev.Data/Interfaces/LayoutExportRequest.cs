using ViewDesignerTool.Objects.Data;

namespace ViewDesignerData.Interfaces
{
    public class LayoutExportRequest
    {
        public LayoutExportRequest(
            long locationId,
            SceneGeometryRepository sourceRepository,
            string targetDatabasePath,
            string outputDirectory,
            string tableName,
            IReadOnlyCollection<long> selectedRowIds)
        {
            ViewId = locationId;
            SourceRepository = sourceRepository;
            TargetDatabasePath = targetDatabasePath;
            OutputDirectory = outputDirectory;
            TableName = tableName;
            SelectedRowIds = selectedRowIds;
        }

        public long ViewId { get; }

        public SceneGeometryRepository SourceRepository { get; }

        public string TargetDatabasePath { get; }

        public string OutputDirectory { get; }

        public string TableName { get; }

        public IReadOnlyCollection<long> SelectedRowIds { get; }
    }
}
