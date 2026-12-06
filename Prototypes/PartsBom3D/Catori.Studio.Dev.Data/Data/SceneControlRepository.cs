using Catori.Studio.Dev.Data.Entities;
using ViewDesignerTool.Objects.Data;

namespace Catori.Studio.Dev.Data.Repositories;

public sealed class SceneControlRepository
{
    private readonly SceneGeometryRepository _items;
    public SceneControlRepository(string? databasePath = null)
    {
        _items = new SceneGeometryRepository(databasePath);
    }
    public List<SceneControlEntity> GetAll()
    {
        return _items.GetAllSceneGeometrys().Where(item => !SceneControlSchema.IsGeometry(item.ItemType)).Select(FromItem).ToList();
    }
    public SceneControlEntity? GetById(long id)
    {
        var item = _items.GetSceneGeometry(id);
        return item is null || SceneControlSchema.IsGeometry(item.ItemType) ? null : FromItem(item);
    }
    public void Insert(SceneControlEntity item)
    {
        Validate(item);
        item.SceneControlId = _items.InsertSceneGeometry(ToItem(item));
    }
    public void Update(SceneControlEntity item)
    {
        Validate(item);
        if (GetById(item.SceneControlId) is null || !_items.UpdateSceneGeometry(ToItem(item)))
        {
            throw new InvalidOperationException("The scene control no longer exists.");
        }
    }
    public void Delete(long id)
    {
        if (GetById(id) is not null)
        {
            _items.DeleteSceneGeometry(id);
        }
    }
    private static void Validate(SceneControlEntity item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (SceneControlSchema.IsGeometry(item.ItemType))
        {
            throw new InvalidOperationException("Geometry cannot be saved as a scene control.");
        }
    }
    private static SceneControlEntity FromItem(SceneGeometryEntity item)
    {
        return new SceneControlEntity
        {
            SceneControlId = item.SceneGeometryId,
            SceneId = item.LayoutSceneId,
            ControlName = item.ItemName,
            ControlType = item.ControlType,
            ItemType = item.ItemType,
            MajorItemType = item.MajorItemType,
            Left = item.X,
            Top = item.Y,
            Z = item.Z,
            Width = item.Width,
            Height = item.Height,
            RotationDegrees = item.RotationDegrees,
            ZIndex = item.ZIndex,
            IsLocked = item.IsLocked,
            IsVisible = item.IsVisible,
            ControlProperties = item.ControlProperties ?? new(),
            ItemDataJson = item.ItemDataJson,
            Notes = item.Notes,
            Color = item.Color,
            CreatedAt = item.CreatedAt,
            UpdatedAt = item.UpdatedAt,
        };
    }
    private static SceneGeometryEntity ToItem(SceneControlEntity item)
    {
        return new SceneGeometryEntity
        {
            SceneGeometryId = item.SceneControlId,
            LayoutSceneId = item.SceneId,
            ItemName = item.ControlName,
            ControlType = item.ControlType,
            ItemType = item.ItemType,
            MajorItemType = item.MajorItemType,
            X = item.Left,
            Y = item.Top,
            Z = item.Z,
            Width = item.Width,
            Height = item.Height,
            RotationDegrees = item.RotationDegrees,
            ZIndex = item.ZIndex,
            IsLocked = item.IsLocked,
            IsVisible = item.IsVisible,
            MetadataJson = item.MetadataJson,
            ItemDataJson = item.ItemDataJson,
            Notes = item.Notes,
            Color = item.Color,
            CreatedAt = item.CreatedAt,
            UpdatedAt = item.UpdatedAt,
        };
    }
}

