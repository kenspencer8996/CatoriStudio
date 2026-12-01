using CatoriUCLibrary.Objects;
﻿using Catori.Studio.Dev.Data.Data;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Views.GenericLabels;
using System.Collections.ObjectModel;
using Catori.Studio.Dev.Data;
namespace ViewDesignerUserControls.ViewModels;

public class SceneGeometryViewModel : ViewmodelBase
{
    private long _sceneGeometryId;
    private long? _sceneContainerId;
    public long? SceneContainerId { get => _sceneContainerId; set => SetProperty(ref _sceneContainerId, value); }
    private long _locationId;
    private string _controlType = string.Empty;
    private string _itemName = string.Empty;
    private string? _majorItemType;
    private string _itemType = string.Empty;
    private double _x;
    private double _y;
    private double _z;
    private double _width;
    private double _height;
    private double _rotationDegrees;
    private long _zIndex;
    private bool _isLocked;
    private string? _metadataJson;
    private ControlProperties? _controlProperties;
    private string? _createdAt;
    private string? _updatedAt;
    private string? _notes;
    private string? _color;
    private bool? _isVisible;
    private string? _itemDataJson;
    private List<SceneLayoutPointEntity> _currentPoints = [];
    private List<RobotPoseEntity> _robotPoses = [];
    private List<ViewRelationshipTarget> _robotConnections = [];
    private GenericLabelUC _genericLabel = new();

    public long SceneGeometryId { get => _sceneGeometryId; set => SetProperty(ref _sceneGeometryId, value); }
    public long ViewId { get => _locationId; set => SetProperty(ref _locationId, value); }
    public long? SceneId { get; set; }
    public string ControlType
    {
        get { return _controlType; }
        set { SetProperty(ref _controlType, value); }
    }
    public string ItemName { get => _itemName; set => SetProperty(ref _itemName, value); }
    public string? MajorItemType { get => _majorItemType; set => SetProperty(ref _majorItemType, value); }
    public string ItemType { get => _itemType; set => SetProperty(ref _itemType, value); }
    public double X { get => _x; set => SetProperty(ref _x, value); }
    public double Y { get => _y; set => SetProperty(ref _y, value); }
    public double Z { get => _z; set => SetProperty(ref _z, value); }
    public double Width { get => _width; set => SetProperty(ref _width, value); }
    public double Height { get => _height; set => SetProperty(ref _height, value); }
    public double RotationDegrees { get => _rotationDegrees; set => SetProperty(ref _rotationDegrees, value); }
    public long ZIndex { get => _zIndex; set => SetProperty(ref _zIndex, value); }
    public bool IsLocked { get => _isLocked; set => SetProperty(ref _isLocked, value); }
    public ControlProperties? ControlProperties
    {
        get => SceneControlSchema.IsGeometry(ItemType) ? null
            : _controlProperties ??= SceneControlPropertiesSerializer.Deserialize(_metadataJson);
        set => SetProperty(ref _controlProperties, value);
    }
    public string? MetadataJson
    {
        get => ControlProperties is { } properties
            ? SceneControlPropertiesSerializer.ToMetadataJson(properties) : _metadataJson;
        set
        {
            // Parse first so invalid JSON cannot replace the current valid property bag.
            var properties = SceneControlSchema.IsGeometry(ItemType)
                ? null : SceneControlPropertiesSerializer.Deserialize(value);
            _controlProperties = properties;
            SetProperty(ref _metadataJson, value);
        }
    }
    public string? CreatedAt { get => _createdAt; set => SetProperty(ref _createdAt, value); }
    public string? UpdatedAt { get => _updatedAt; set => SetProperty(ref _updatedAt, value); }
    public string? Notes { get => _notes; set => SetProperty(ref _notes, value); }
    public string? Color { get => _color; set => SetProperty(ref _color, value); }
    public bool? IsVisible { get => _isVisible; set => SetProperty(ref _isVisible, value); }
    public string? ItemDataJson { get => _itemDataJson; set => SetProperty(ref _itemDataJson, value); }
    public List<SceneLayoutPointEntity> CurrentPoints { get => _currentPoints; set => SetProperty(ref _currentPoints, value); }
    public List<RobotPoseEntity> RobotPoses { get => _robotPoses; set => SetProperty(ref _robotPoses, value); }
    public List<ViewRelationshipTarget> RobotConnections { get => _robotConnections; set => SetProperty(ref _robotConnections, value); }
    public GenericLabelUC GenericLabel { get => _genericLabel; set => SetProperty(ref _genericLabel, value); }

    public static SceneGeometryViewModel FromEntity(SceneGeometryEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        return new SceneGeometryViewModel
        {
            SceneGeometryId = entity.SceneGeometryId,
            ViewId = entity.ViewId,
            SceneId = entity.LayoutSceneId,
            ItemName = entity.ItemName,
            MajorItemType = entity.MajorItemType,
            ItemType = entity.ItemType,
            ControlType = entity.ControlType,
            X = entity.X,
            Y = entity.Y,
            Z = entity.Z,
            SceneContainerId = entity.SceneContainerId,
            Width = entity.Width,
            Height = entity.Height,
            RotationDegrees = entity.RotationDegrees,
            ZIndex = entity.ZIndex,
            IsLocked = entity.IsLocked,
            MetadataJson = entity.MetadataJson,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            Notes = entity.Notes,
            Color = entity.Color,
            IsVisible = entity.IsVisible,
            ItemDataJson = entity.ItemDataJson,
            CurrentPoints = entity.CurrentPoints,
            RobotPoses = entity.RobotPoses
        };
    }

    public SceneGeometryEntity ToEntity()
        => new()
        {
            SceneGeometryId = SceneGeometryId,
            ViewId = ViewId,
            LayoutSceneId = SceneId,
            ItemName = ItemName,
            MajorItemType = MajorItemType,
            ItemType = ItemType,
            ControlType = ControlType,
            X = X,
            Y = Y,
            Z = Z,
            SceneContainerId = SceneContainerId,
            Width = Width,
            Height = Height,
            RotationDegrees = RotationDegrees,
            ZIndex = ZIndex,
            IsLocked = IsLocked,
            MetadataJson = MetadataJson,
            ControlProperties = ControlProperties,
            CreatedAt = CreatedAt,
            UpdatedAt = UpdatedAt,
            Notes = Notes,
            Color = Color,
            IsVisible = IsVisible,
            ItemDataJson = ItemDataJson,
            CurrentPoints = CurrentPoints,
            RobotPoses = RobotPoses
        };
}

