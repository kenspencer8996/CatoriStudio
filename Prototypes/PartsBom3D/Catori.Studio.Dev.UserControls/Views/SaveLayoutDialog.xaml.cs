using ViewDesignerTool.Objects.Data;
using System.Collections.ObjectModel;
using System.Windows;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SaveLayoutDialog : Window
{
    private readonly SceneGeometryRepository _repository = new();
    private readonly ObservableCollection<SceneGeometryViewModel> _items;

    public SaveLayoutDialog() : this(0, string.Empty, null) { }

    public SaveLayoutDialog(long locationId, string catoriAppDatabasePath,
        ObservableCollection<SceneGeometryViewModel>? sceneGeometrys)
    {
        InitializeComponent();
        _items = sceneGeometrys ?? [];
        CurrentItemsDataGrid.ItemsSource = _items;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            foreach (var item in _items)
            {
                if (item.SceneGeometryId == 0)
                    item.SceneGeometryId = _repository.InsertSceneGeometry(item);
                else
                    _repository.UpdateSceneGeometry(item);

                _repository.DeleteViewPointByLayoutId(item.SceneGeometryId);
                for (var index = 0; index < item.CurrentPoints.Count; index++)
                {
                    var point = item.CurrentPoints[index];
                    point.ViewLayoutPointId = 0;
                    point.SceneGeometryId = item.SceneGeometryId;
                    point.ViewId = item.ViewId;
                    point.PointIndex = index;
                    point.ViewLayoutPointId = _repository.InsertViewPoint(point);
                }
            }
            DialogResult = true;
        }
        catch (Exception ex)
        {
            StudioMessageBox.Show($"The layout could not be saved.\n\n{ex.Message}", "Save Layout", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
