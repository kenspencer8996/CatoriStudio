namespace ViewDesignerData.Interfaces
{
    public class LayoutExportResult
    {
        public LayoutExportResult(
            bool success,
            string message,
            string? outputContents = null)
        {
            Success = success;
            Message = message;
            OutputContents = outputContents;
        }

        public bool Success { get; }

        public string Message { get; }

        public string? OutputContents { get; }
    }
}