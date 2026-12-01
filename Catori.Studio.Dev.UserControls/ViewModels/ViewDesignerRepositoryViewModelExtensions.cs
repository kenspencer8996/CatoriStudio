using ViewDesignerTool.Objects.Data;
using System.Collections.ObjectModel;

namespace ViewDesignerUserControls.ViewModels;

public static class ViewDesignerRepositoryViewModelExtensions
{
    public static ObservableCollection<SceneGeometryViewModel> GetSceneGeometryViewModels(
        this SceneGeometryRepository repository,
        long locationId)
        => new(repository.GetSceneGeometrys(locationId).Select(SceneGeometryViewModel.FromEntity));

    public static void UpdateViewLayouts(
        this SceneGeometryRepository repository,
        IEnumerable<SceneGeometryViewModel> items)
    {
        foreach (SceneGeometryViewModel item in items)
        {
            if (item.SceneGeometryId == 0)
                repository.InsertSceneGeometry(item);
            else
                repository.UpdateSceneGeometry(item);
        }
    }

    public static long InsertSceneGeometry(
        this SceneGeometryRepository repository,
        SceneGeometryViewModel item)
    {
        SceneGeometryEntity entity = item.ToEntity();
        long id = repository.InsertSceneGeometry(entity);
        item.SceneGeometryId = id;
        return id;
    }

    public static bool UpdateSceneGeometry(
        this SceneGeometryRepository repository,
        SceneGeometryViewModel item)
        => repository.UpdateSceneGeometry(item.ToEntity());
}
