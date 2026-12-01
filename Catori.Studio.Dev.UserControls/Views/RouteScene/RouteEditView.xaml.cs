using Catori.Studio.Dev.Data.Repositories;

using Catori.Studio.Dev.Data.Entities;
using System.Collections.ObjectModel;
using System.Windows;
using ViewDesignerTool.Objects.Data;
using Catori.Studio.Dev.UserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views
{
    /// <summary>
    /// Interaction logic for RouteEditView.xaml
    /// </summary>
    public partial class RouteEditView : Window
    {
        ViewSceneRepository sceneRepository = new ViewSceneRepository();
        private readonly RouteSceneRepository _routeSceneRepository = new RouteSceneRepository();
        private readonly RouteSceneLayoutRepository _routeSceneLayoutRepository = new();
        private List<RouteScenePositionEntity> _scenePositions = new();
        private List<RouteSceneViewModel> _routeScenes = new();
        public bool RouteSceneLayoutSaveRequested { get; private set; }
        public RouteEditView(RouteViewModel routeViewModel)
        {
            InitializeComponent();
            DataContext = routeViewModel;
            _scenePositions = _routeSceneLayoutRepository.GetForRoute(routeViewModel.RouteId);
            _routeScenes = (_routeSceneRepository.GetByRouteId(routeViewModel.RouteId) ?? new List<RouteSceneEntity>())
                .Select(link => new RouteSceneViewModel(link)).ToList();
            var scenese = sceneRepository.GetByRouteId(routeViewModel.RouteId);
            ObservableCollection<ViewSceneViewModel> scenesCollection = new();
            foreach (var scene in scenese)
            {
                scenesCollection.Add(ViewSceneViewModel.FromEntity(scene));
            }   
            ScenesDataGrid.ItemsSource = scenesCollection;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (!Catori.Studio.Dev.UserControls.Objects.EditorNameValidation.Validate(this, (DataContext as RouteViewModel)?.RouteName, "Route name"))
            {
                return;
            }
            if (DataContext is not RouteViewModel routeViewModel)
            {
                return;
            }
            try
            {
                RouteRepository repo = new RouteRepository();
                var entity = routeViewModel.ToEntity();
                if (routeViewModel.RouteId == 0)
                {
                    repo.Insert(entity);
                    routeViewModel.RouteId = entity.RouteId;
                }
                else
                {
                    repo.Update(entity);
                }
                if (RouteSceneLayoutSaveRequested)
                {
                    _routeSceneRepository.SaveForRoute(routeViewModel.RouteId,
                        _routeScenes.OrderBy(link => link.Sequence).Select(link => link.LayoutSceneId).ToList());
                    _routeSceneLayoutRepository.SaveForRoute(routeViewModel.RouteId, _scenePositions);
                    RouteSceneLayoutSaveRequested = false;
                }
                routeViewModel.Scenes = new ObservableCollection<ViewSceneViewModel>(
                    ((IEnumerable<ViewSceneViewModel>)ScenesDataGrid.ItemsSource));
                DialogResult = true;
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, exception.Message, "Unable to save route", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RouteSceneViewDesignerButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not RouteViewModel route)
            {
                return;
            }
            if (!ScenesDataGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Cell, true)
                || !ScenesDataGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true))
            {
                return;
            }
            var currentScenes = ((IEnumerable<ViewSceneViewModel>)ScenesDataGrid.ItemsSource).ToList();
            var scenes = currentScenes.Concat(sceneRepository.GetForView(route.ViewId)
                .Select(ViewSceneViewModel.FromEntity)).DistinctBy(scene => scene.LayoutSceneId).ToList();
            var designer = new RouteSceneViewDesignerView(scenes, _routeScenes, _scenePositions)
            {
                Owner = this
            };
            designer.ShowDialog();
            if (designer.SaveRequested)
            {
                _scenePositions = designer.ScenePositions.ToList();
                _routeScenes = designer.OrderedSceneIds.Select((id, index) => new RouteSceneViewModel
                {
                    RouteId = route.RouteId,
                    LayoutSceneId = id,
                    Sequence = index + 1
                }).ToList();
                RouteSceneLayoutSaveRequested = true;
                ScenesDataGrid.ItemsSource = new ObservableCollection<ViewSceneViewModel>(
                    designer.OrderedSceneIds.Select(id => scenes.Single(scene => scene.LayoutSceneId == id)));
            }
            designer.Close();
        }
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        public bool HasDeletedScenes { get; private set; }
        public bool HasEditedScenes { get; private set; }

        private void EditRouteSceneButton_Click(object sender, RoutedEventArgs e)
        {
            if (ScenesDataGrid.SelectedItem is ViewSceneViewModel scene)
            {
                Showeditview(scene);
            }
        }

        private void ScenesDataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton != System.Windows.Input.MouseButton.Left
                || e.OriginalSource is not DependencyObject source)
            {
                return;
            }
            var row = System.Windows.Controls.ItemsControl.ContainerFromElement(ScenesDataGrid, source)
                as System.Windows.Controls.DataGridRow;
            if (row?.Item is ViewSceneViewModel scene)
            {
                Showeditview(scene);
                e.Handled = true;
            }
        }

        private void DeleteRouteSceneButton_Click(object sender, RoutedEventArgs e)
        {
            if (ScenesDataGrid.SelectedItem is not ViewSceneViewModel scene)
            {
                return;
            }
            if (MessageBox.Show(this,
                $"Delete scene '{scene.SceneName}'?\n\nThis permanently deletes its geometry, controls, paths, and part assignments, and removes it from every route. The background image file is kept.\n\nDeletion takes effect immediately, even if you later cancel this route editor.",
                "Delete Scene", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                return;
            }
            try
            {
                sceneRepository.Delete(scene.LayoutSceneId, scene.ViewId);
                HasDeletedScenes = true;
                _routeScenes.RemoveAll(link => link.LayoutSceneId == scene.LayoutSceneId);
                _scenePositions.RemoveAll(position => position.LayoutSceneId == scene.LayoutSceneId);
                var scenes = (ObservableCollection<ViewSceneViewModel>)ScenesDataGrid.ItemsSource;
                scenes.Remove(scene);
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, exception.Message, "Unable to delete scene", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            ViewSceneViewModel scene = new ViewSceneViewModel
            {
                IsActive = true,
                LayoutSceneId = 0,
                ViewId = (DataContext as RouteViewModel)?.ViewId ?? 0,
                Ordinal = ScenesDataGrid.Items.Count + 1,
                SceneName = "New Scene",
                BackgroundImagePath = string.Empty
            };
            Showeditview(scene);
        }

        private void Showeditview(ViewSceneViewModel scene)
        {
            var edited = new ViewSceneViewModel(scene.ToEntity());
            var view = new ViewSceneEditView(edited)
            {
                Owner = this
            };
            if (view.ShowDialog() == true)
            {
                HasEditedScenes = true;
                var scenes = (ObservableCollection<ViewSceneViewModel>)ScenesDataGrid.ItemsSource;
                int index = scenes.IndexOf(scene);
                if (index >= 0)
                {
                    scenes[index] = edited;
                }
                else
                {
                    scenes.Add(edited);
                    _routeScenes.Add(new RouteSceneViewModel
                    {
                        RouteId = ((RouteViewModel)DataContext).RouteId,
                        LayoutSceneId = edited.LayoutSceneId,
                        Sequence = _routeScenes.Count + 1
                    });
                    RouteSceneLayoutSaveRequested = true;
                }
                ScenesDataGrid.Items.Refresh();
            }
        }
    }
}








