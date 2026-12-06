using CatoriUCLibrary.Objects;
using Catori.Studio.Dev.Data;

﻿namespace ViewDesignerTool.Objects.Data
{
    public class SceneGeometryEntity
    {
        public long SceneGeometryId { get; set; }
        public long? SceneContainerId { get; set; }
        public long ViewId { get; set; }
        public long? LayoutSceneId { get; set; }
        public string ControlType { get; set; } = string.Empty;
        public string ItemName { get; set; } = "";
        public string? MajorItemType { get; set; }
        private string _itemType = string.Empty;
        private string? _metadataJson;
        private ControlProperties? _controlProperties = new();
        public string ItemType
        {
            get => _itemType;
            set
            {
                if (_controlProperties is not null && (_metadataJson is not null || _controlProperties.Properties.Count > 0))
                {
                    _metadataJson = SceneControlPropertiesSerializer.ToMetadataJson(_controlProperties);
                }
                _itemType = value;
                _controlProperties = SceneControlSchema.IsGeometry(value)
                    ? null : SceneControlPropertiesSerializer.Deserialize(_metadataJson);
            }
        }
        public ControlProperties? ControlProperties
        {
            get => _controlProperties;
            set => _controlProperties = value;
        }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double RotationDegrees { get; set; }
        public long ZIndex { get; set; }
        public bool IsLocked { get; set; }
        public string? MetadataJson
        {
            get => _controlProperties is null ? _metadataJson : SceneControlPropertiesSerializer.ToMetadataJson(_controlProperties);
            set
            {
                var properties = SceneControlSchema.IsGeometry(ItemType)
                    ? null : SceneControlPropertiesSerializer.Deserialize(value);
                _metadataJson = value;
                _controlProperties = properties;
            }
        }
        public string? CreatedAt { get; set; }
        public string? UpdatedAt { get; set; }
        public string? Notes { get; set; }
        public string? Color { get; set; }
        public bool? IsVisible { get; set; }
        public string? ItemDataJson { get; set; }
        public List<SceneLayoutPointEntity> CurrentPoints { get; set; } = new List<SceneLayoutPointEntity>()  ;
        public List<RobotPoseEntity> RobotPoses { get; set; } = new();
    }
}

