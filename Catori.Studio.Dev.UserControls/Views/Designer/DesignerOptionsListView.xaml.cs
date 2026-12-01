using Catori.Studio.Dev.Data.Repositories;
using Catori.Studio.Dev.UserControls.ViewModels;
using ViewDesignerTool.Objects.Data;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ViewDesignerUserControls.Views
{
    public partial class DesignerOptionsListView : Window
    {
        public List<long> DeletedLayoutItemIds { get; } = new();
        public static readonly DependencyProperty SelectedLayoutItemProperty =
            DependencyProperty.Register(nameof(SelectedLayoutItem), typeof(SceneGeometryViewModel),
                typeof(DesignerOptionsListView), new PropertyMetadata(null));
        public ObservableCollection<SceneGeometryViewModel> sceneGeometryModels = new();
        private readonly SceneGeometryRepository _sceneDesrepository = new();
        private readonly RouteRepository _routeRepository = new();
        private readonly ViewSceneRepository _viewSceneRepository = new();
        long _locationid;
        private readonly long? _layoutSceneId;

        public DesignerOptionsListView() 
        {
            InitializeComponent();
            ConfigureItemFilter();
            AddSceneGeometryButton.IsEnabled = false;
        }

        public DesignerOptionsListView(long locationid, ObservableCollection<SceneGeometryViewModel> models,
            long? layoutSceneId = null)
            : this()
        {
            ArgumentNullException.ThrowIfNull(models);
            sceneGeometryModels = new ObservableCollection<SceneGeometryViewModel>(
                models.Select(model => SceneGeometryViewModel.FromEntity(model.ToEntity())));
            RouteList.ViewId = locationid;
            _locationid = locationid;
            _layoutSceneId = layoutSceneId ?? models.FirstOrDefault()?.SceneId;
            ConfigureItemFilter();
            AddSceneGeometryButton.IsEnabled = _locationid > 0 && _layoutSceneId > 0;
            var routes = _routeRepository.GetByViewId(locationid);
            RouteListViewModel routelistmodel = new RouteListViewModel();
            foreach (var route in routes)
            {
                RouteViewModel routeModel = new RouteViewModel(route);
                var sceneentities = _viewSceneRepository.GetByRouteId(route.RouteId);
                foreach (var scene in sceneentities)
                {
                    ViewSceneViewModel sceneModel = new ViewSceneViewModel(scene);
                    routeModel.Scenes.Add(sceneModel);
                }
                routelistmodel.AddRoute(routeModel);
            }
            RouteList.AddRouteModel(routelistmodel);
            RefreshGeometryContainerTree();
        }

        private void RefreshGeometryContainerTree()
        {
            var containers = _layoutSceneId.HasValue
                ? new SceneContainerRepository(_sceneDesrepository.DatabasePath).GetByScene(_layoutSceneId.Value)
                : new List<Catori.Studio.Dev.Data.Entities.SceneContainerEntity>();
            var visibleItems = sceneGeometryModels.Where(MatchesItemFilter).ToList();
            if (!string.IsNullOrWhiteSpace(SceneItemsFilterBox.Text))
            {
                var containerIds = visibleItems.Select(item => item.SceneContainerId).ToHashSet();
                containers = containers.Where(container => containerIds.Contains(container.SceneContainerId)).ToList();
            }
            GeometryContainerTree.ItemsSource = SceneContainerTreeNode.Build(containers, visibleItems);
        }

        private void ConfigureItemFilter()
        {
            var view = new System.Windows.Data.ListCollectionView(sceneGeometryModels);
            view.Filter = item => item is SceneGeometryViewModel geometry && MatchesItemFilter(geometry);
            ScenesDataGrid.ItemsSource = view;
        }

        private bool MatchesItemFilter(SceneGeometryViewModel item)
        {
            return SceneItemFilter.Matches(item, SceneItemsFilterBox.Text);
        }

        private void SceneItemsFilter_Changed(object sender, TextChangedEventArgs e)
        {
            if (ScenesDataGrid == null || GeometryContainerTree == null)
            {
                return;
            }
            if (!CommitSceneEdits())
            {
                return;
            }
            System.Windows.Data.CollectionViewSource.GetDefaultView(ScenesDataGrid.ItemsSource)?.Refresh();
            RefreshGeometryContainerTree();
        }

        private void ClearSceneItemsFilter_Click(object sender, RoutedEventArgs e)
        {
            SceneItemsFilterBox.Clear();
        }

        private void GeometryContainerTree_Selected(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is SceneContainerTreeNode { Geometry: { } item })
            {
                SelectedLayoutItem = item;
                ScenesDataGrid.SelectedItem = item;
                ScenesDataGrid.ScrollIntoView(item);
            }
        }

        internal void ShowScenesTab()
        {
            DesignerOptionsTabs.SelectedItem = ScenesTab;
        }

        public SceneGeometryViewModel? SelectedLayoutItem
        {
            get => (SceneGeometryViewModel?)GetValue(SelectedLayoutItemProperty);
            set => SetValue(SelectedLayoutItemProperty, value);
        }

        private void LayoutItemsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left || e.OriginalSource is not DependencyObject source)
            {
                return;
            }
            var row = ItemsControl.ContainerFromElement(ScenesDataGrid, source) as DataGridRow;
            if (row?.Item is not SceneGeometryViewModel item || !CommitSceneEdits())
            {
                return;
            }
            SelectedLayoutItem = item;
            EditLayoutItem(item, isNew: false);
            e.Handled = true;
        }

        private void NewButton_Click(object sender, RoutedEventArgs e)
        {
            if (_locationid <= 0 || _layoutSceneId is not > 0 || !CommitSceneEdits())
            {
                return;
            }
            var newItem = new SceneGeometryViewModel
            {
                ItemName = "NewItem",
                SceneContainerId = (GeometryContainerTree.SelectedItem as SceneContainerTreeNode)?.Container?.SceneContainerId,
                ViewId = _locationid,
                SceneId = _layoutSceneId,
                IsVisible = true
            };
            EditLayoutItem(newItem, isNew: true);
        }

        private void EditLayoutItem(SceneGeometryViewModel item, bool isNew)
        {
            try
            {
                var edited = SceneGeometryViewModel.FromEntity(item.ToEntity());
                var editView = new SceneGeometryEditView(edited,
                    sceneGeometryModels.Where(existing => !ReferenceEquals(existing, item))) { Owner = this };
                bool? accepted = editView.ShowDialog();
                if (editView.DeleteRequested)
                {
                    DeleteLayoutItem(item);
                }
                else if (accepted == true)
                {
                    if (!isNew)
                    {
                        sceneGeometryModels[sceneGeometryModels.IndexOf(item)] = edited;
                    }
                    item = edited;
                    if (isNew)
                    {
                        sceneGeometryModels.Add(item);
                    }
                    SelectedLayoutItem = item;
                    ScenesDataGrid.ScrollIntoView(item);
                }
                ScenesDataGrid.Items.Refresh();
                RefreshGeometryContainerTree();
            }
            catch (Exception exception)
            {
                StudioMessageBox.Show(this, $"The geometry could not be saved.\n\n{exception.Message}",
                    "Scene Geometry", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool CommitSceneEdits()
        {
            return ScenesDataGrid.CommitEdit(DataGridEditingUnit.Cell, true)
                && ScenesDataGrid.CommitEdit(DataGridEditingUnit.Row, true);
        }

        private void PersistLayoutItem(SceneGeometryViewModel item)
        {
            if (item.SceneGeometryId == 0)
            {
                item.SceneGeometryId = _sceneDesrepository.InsertSceneGeometry(item.ToEntity());
            }
            else if (!_sceneDesrepository.UpdateSceneGeometry(item.ToEntity()))
            {
                throw new InvalidOperationException("The layout item was not found in the database.");
            }
        }

        private void DeleteLayoutItem(SceneGeometryViewModel item)
        {
            try
            {
                if (item.SceneGeometryId > 0)
                {
                    if (!_sceneDesrepository.DeleteSceneGeometry(item.SceneGeometryId))
                    {
                        throw new InvalidOperationException("The layout item was not found in the database.");
                    }
                    DeletedLayoutItemIds.Add(item.SceneGeometryId);
                }
                sceneGeometryModels.Remove(item);
                SelectedLayoutItem = null;
            }
            catch (Exception exception)
            {
                StudioMessageBox.Show(this, $"The layout item could not be deleted.\n\n{exception.Message}",
                    "Delete Layout Item", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!CommitSceneEdits())
                {
                    return;
                }
                if (sceneGeometryModels.Any(item => string.IsNullOrWhiteSpace(item.ItemName)))
                {
                    throw new InvalidOperationException("Each layout item needs a name.");
                }
                if (sceneGeometryModels.GroupBy(item => item.ItemName, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
                {
                    throw new InvalidOperationException("Layout item names must be unique.");
                }
                foreach (var item in sceneGeometryModels)
                {
                    PersistLayoutItem(item);
                }
                StudioMessageBox.Show(this, "Scene geometry saved.", "Save Scene Geometry",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception exception)
            {
                StudioMessageBox.Show(this, $"The layout items could not be saved.\n\n{exception.Message}",
                    "Save Layout Items", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}

