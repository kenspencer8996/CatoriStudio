using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.ViewModels;
using ViewDesignerTool.Objects.Data;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ViewDesignerUserControls.Views;

namespace Catori.Studio.Dev.UserControls.Views
{
    public partial class ViewSceneEditView : Window
    {
        ViewSceneRepository sceneRepository = new ViewSceneRepository();
        ViewSceneViewModel _viewSceneViewModel;
        private readonly Catori.Studio.Dev.UserControls.Controllers.SceneBuildingBuilderController buildingController;
        public ViewSceneEditView(ViewSceneViewModel viewSceneViewModel)
        {
            ArgumentNullException.ThrowIfNull(viewSceneViewModel);
            _viewSceneViewModel = viewSceneViewModel;
            if (viewSceneViewModel.LayoutSceneId == 0
                && string.Equals(viewSceneViewModel.SceneName, "New Scene", StringComparison.OrdinalIgnoreCase))
            {
                var names = sceneRepository.GetForView(viewSceneViewModel.ViewId)
                    .Select(scene => scene.SceneName).ToHashSet(StringComparer.OrdinalIgnoreCase);
                string name = "New Scene";
                int suffix = 2;
                while (names.Contains(name))
                {
                    name = "New Scene " + suffix;
                    suffix++;
                }
                viewSceneViewModel.SceneName = name;
            }
            InitializeComponent();
            buildingController = new Catori.Studio.Dev.UserControls.Controllers.SceneBuildingBuilderController(this, viewSceneViewModel);
            _ = new Catori.Studio.Dev.UserControls.Controllers.LayoutSceneOptionsController(this, viewSceneViewModel);
            DataContext = viewSceneViewModel;
        }

        private void BuildingBuilder_Click(object sender, RoutedEventArgs e)
        {
            buildingController.Open();
        }
        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(OrdinalTextBox.Text, out _))
            {
                MessageBox.Show(this, "Enter a valid whole number for the ordinal.", "Layout Scene",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                OrdinalTextBox.Focus();
                return;
            }

            SceneNameTextBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            BackgroundImagePathTextBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            OrdinalTextBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            IsActiveCheckBox.GetBindingExpression(ToggleButton.IsCheckedProperty)?.UpdateSource();
            IsAutoTransitionCheckBox.GetBindingExpression(ToggleButton.IsCheckedProperty)?.UpdateSource();
            if (!EditorNameValidation.Validate(this, _viewSceneViewModel.SceneName, "Scene name", fileName: true))
            {
                return;
            }
            try
            {
                string name = _viewSceneViewModel.SceneName;
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new InvalidOperationException("Enter a name for this scene.");
                }
                if (sceneRepository.GetForView(_viewSceneViewModel.ViewId)
                    .Any(scene => scene.LayoutSceneId != _viewSceneViewModel.LayoutSceneId
                        && string.Equals(scene.SceneName.Trim(), name, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show(this, $"A scene named '{name}' already exists in this location. Enter a different scene name.",
                        "Duplicate Scene Name", MessageBoxButton.OK, MessageBoxImage.Warning);
                    SceneNameTextBox.Focus();
                    SceneNameTextBox.SelectAll();
                    return;
                }
                UseUserControlCheckBox.GetBindingExpression(ToggleButton.IsCheckedProperty)?.UpdateSource();
                SceneModelPathTextBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
                SceneModelYUpCheckBox.GetBindingExpression(ToggleButton.IsCheckedProperty)?.UpdateSource();
                if (_viewSceneViewModel.UseUserControl)
                {
                    SceneLibraryControlComboBox.GetBindingExpression(Selector.SelectedValueProperty)?.UpdateSource();
                    _viewSceneViewModel.UserControlXamlPath = SceneUserControlSource.ResolvePath(_viewSceneViewModel.UserControlXamlPath);
                    var source = SceneUserControlSource.Read(_viewSceneViewModel.UserControlXamlPath);
                    buildingController.ValidateSceneModel(source);
                }
                if (_viewSceneViewModel.LayoutSceneId == 0)
                {
                    var savedScene = sceneRepository.Add(_viewSceneViewModel.ToEntity());
                    _viewSceneViewModel.LayoutSceneId = savedScene.LayoutSceneId;
                    _viewSceneViewModel.Ordinal = savedScene.Ordinal;
                }
                else
                {
                    sceneRepository.Update(_viewSceneViewModel.ToEntity());
                }
                DialogResult = true;
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, exception.Message, "Unable to save scene",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void SceneLibraryControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SceneLibraryControlComboBox.SelectedItem is SceneLibraryControlChoice)
            {
                UseUserControlCheckBox.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
                buildingController.SelectionChanged();
            }
        }

        private void BrowseSceneModel_Click(object sender, RoutedEventArgs e)
        {
            buildingController.BrowseSceneModel();
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Image files (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|All files (*.*)|*.*"
            };
            if (openFileDialog.ShowDialog() == true)
            {
                BackgroundImagePathTextBox.SetCurrentValue(TextBox.TextProperty, openFileDialog.FileName);
            }   
        }
    }
}

