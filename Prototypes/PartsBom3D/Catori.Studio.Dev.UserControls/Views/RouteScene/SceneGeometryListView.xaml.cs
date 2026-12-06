using Catori.Studio.Dev.Data.Repositories;
using Catori.Studio.Dev.UserControls.ViewModels;
using ViewDesignerUserControls.Views;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace Catori.Studio.Dev.UserControls.Views
{
    /// <summary>
    /// Interaction logic for SceneGeometryListView.xaml
    /// </summary>
    public partial class SceneGeometryListView : Window
    {
        ObservableCollection<SceneGeometryViewModel> _scenes;
        public bool OpenContainersRequested { get; private set; }
        long _locationId = 0;
        long _layoutsceneid = 0;
        public SceneGeometryListView(
            ObservableCollection< SceneGeometryViewModel> scenes, long locationId, long layoutSceneId)
        {
            InitializeComponent();
            _scenes = scenes;
            _locationId = locationId;
            _layoutsceneid = layoutSceneId;
            ScenesDataGrid.ItemsSource = _scenes;
            RefreshContainerTree();
        }

        private void RefreshContainerTree()
        {
            SceneGeometryContainerTree.ItemsSource = SceneContainerTreeNode.Build(new SceneContainerRepository().GetByScene(_layoutsceneid), _scenes);
        }

        private void ContainerTree_Selected(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is SceneContainerTreeNode { Geometry: { } item })
            {
                ScenesDataGrid.SelectedItem = item;
                ScenesDataGrid.ScrollIntoView(item);
            }
        }

        private void ManageContainers_Click(object sender, RoutedEventArgs e)
        {
            OpenContainersRequested = true;
            Close();
        }

        private void ScenesDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ScenesDataGrid.SelectedItem is SceneGeometryViewModel selected)
            {
                var dialog = new SceneGeometryEditView(selected, _scenes)
                {
                    Owner = this,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner
                };
                if (dialog.ShowDialog() == true && dialog.DeleteRequested)
                {
                    var repository = new ViewDesignerTool.Objects.Data.SceneGeometryRepository();
                    repository.DeleteSceneGeometry(selected.SceneGeometryId);
                    _scenes.Remove(selected);
                    RefreshContainerTree();
                }
                RefreshContainerTree();

            }
        }


        private void AddGeometryButton_Click_1(object sender, RoutedEventArgs e)
        {
            var model = new SceneGeometryViewModel();
            model.SceneId = _layoutsceneid;
            model.ViewId = _locationId;
            model.SceneContainerId = (SceneGeometryContainerTree.SelectedItem as SceneContainerTreeNode)?.Container?.SceneContainerId;
            if (model.SceneContainerId.HasValue)
            {
                model.ItemType = "Rectangle";
                model.MajorItemType = "Shelf";
            }

            SceneGeometryEditView view = new SceneGeometryEditView(model, _scenes);
            view.Owner = this;
            view.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            if (view.ShowDialog() == true && !view.DeleteRequested)
            {
                _scenes.Add(model);
                RefreshContainerTree();
            }
        }
        private void CloseGeometryButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}

