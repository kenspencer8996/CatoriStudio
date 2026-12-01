namespace ViewDesignerTool.Objects.Data
{
    public class MajorItemTypeEntity
    {
        public long LayoutMajorItemTypeId { get; set; }
        public string ItemTypeCode { get; set; } = "";
        public string ItemTypeName { get; set; } = "";
        public long DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public string CreatedAt { get; set; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}
