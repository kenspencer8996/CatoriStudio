using Catori.Studio.Dev.UserControls.ViewModels;
using ViewDesignerTool.Objects.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class ViewScenesListView : Window
{
    private readonly long _locationId;
    private readonly long _layoutsceneId;
    private readonly ViewSceneRepository _sceneRepository = new();

    public ViewScenesListView(long locationId, long layoutsceneId)
    {
        if (locationId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(locationId), "Select a saved location first.");
        }
        _locationId = locationId;
        _layoutsceneId = layoutsceneId;
        InitializeComponent();
        RefreshScenes();
    }

    public bool HasChanges { get; private set; }
    public long? LastEditedSceneId { get; private set; }

    private void RefreshScenes(long? selectedSceneId = null)
    {
        var scenes = _sceneRepository.GetForView(_locationId)
            .Select(scene => new ViewSceneViewModel(scene)).ToList();
        ViewScenesDataGrid.ItemsSource = scenes;
        ViewScenesDataGrid.SelectedItem = scenes.FirstOrDefault(scene => scene.LayoutSceneId == selectedSceneId);
        if (ViewScenesDataGrid.SelectedItem != null)
        {
            ViewScenesDataGrid.ScrollIntoView(ViewScenesDataGrid.SelectedItem);
        }
    }

    private void ViewScenesDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || e.OriginalSource is not DependencyObject source)
        {
            return;
        }
        var row = ItemsControl.ContainerFromElement(ViewScenesDataGrid, source) as DataGridRow;
        if (row?.Item is ViewSceneViewModel scene)
        {
            EditScene(new ViewSceneViewModel(scene.ToEntity()));
            e.Handled = true;
        }
    }

    private void AddViewSceneButton_Click(object sender, RoutedEventArgs e)
    {
        EditScene(new ViewSceneViewModel
        {
            ViewId = _locationId,
            LayoutSceneId = 0,
            SceneName = "New Scene",
            IsActive = true,
            AutoTransition = true
        });
    }

    private void EditScene(ViewSceneViewModel scene)
    {
        try
        {
            var editor = new ViewSceneEditView(scene)
            {
                Owner = this
            };
            if (editor.ShowDialog() == true)
            {
                HasChanges = true;
                LastEditedSceneId = scene.LayoutSceneId;
                RefreshScenes(scene.LayoutSceneId);
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Layout Scenes", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CloseViewScenesButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
