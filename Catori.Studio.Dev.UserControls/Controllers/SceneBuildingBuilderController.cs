using System.Windows;
using System.IO;
using Microsoft.Win32;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.Views;
using Catori.Studio.Dev.UserControls.ViewModels;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace Catori.Studio.Dev.UserControls.Controllers;
public sealed class SceneBuildingBuilderController
{
    private readonly ViewSceneEditView view;
    private readonly ViewSceneViewModel scene;
    public SceneBuildingBuilderController(ViewSceneEditView view, ViewSceneViewModel scene)
    {
        this.view = view;
        this.scene = scene;
    }
    public void SelectionChanged()
    {
        if (view.SceneLibraryControlComboBox.SelectedValue as string == SceneLibraryControlCatalog.BuildingBuilderPath && string.IsNullOrWhiteSpace(scene.SceneModelPath) && view.IsLoaded)
        {
            Open();
        }
    }
    public void Open()
    {
        try
        {
            var dialog = new BuildingBuilderWindow { Owner = view };
            if (BuildingDocument.IsBuilding(scene.SceneModelPath))
            {
                var definition = BuildingDocument.Read(scene.SceneModelPath);
                dialog.Controller.Load(definition, definition.SourcePath);
            }
            dialog.Controller.Saved += ApplyDefinition;
            try
            {
                dialog.ShowDialog();
            }
            finally
            {
                dialog.Controller.Saved -= ApplyDefinition;
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(view, exception.Message, "Building Builder", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
    public void ApplyDefinition(ModelDesignerSharpDX.Models.BuildingDefinition definition)
    {
        scene.SceneModelPath = definition.SourcePath;
        scene.SceneModelYUp = false;
        scene.UseUserControl = true;
        scene.UserControlXamlPath = SceneLibraryControlCatalog.BuildingBuilderPath;
        view.SceneLibraryControlComboBox.GetBindingExpression(Selector.SelectedValueProperty)?.UpdateTarget();
        view.SceneModelPathTextBox.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
        view.SceneModelYUpCheckBox.GetBindingExpression(ToggleButton.IsCheckedProperty)?.UpdateTarget();
        view.UseUserControlCheckBox.GetBindingExpression(ToggleButton.IsCheckedProperty)?.UpdateTarget();
    }
    public void ValidateSceneModel(SceneUserControlSource source)
    {
        if (source.IsBuildingScene)
        {
            _ = BuildingDocument.Read(scene.SceneModelPath);
        }
        else if (source.IsModelBackground)
        {
            ModelBackground.ValidatePath(scene.SceneModelPath);
        }
        if (source.IsRoom && !string.IsNullOrWhiteSpace(scene.SceneModelPath)
            && (!File.Exists(scene.SceneModelPath) || !string.Equals(Path.GetExtension(scene.SceneModelPath), ".obj", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("Choose an existing Wavefront OBJ scene model, or clear the model path to use the sample room.");
        }
    }
    public void BrowseSceneModel()
    {
        bool building = view.SceneLibraryControlComboBox.SelectedValue as string == SceneLibraryControlCatalog.BuildingBuilderPath;
        var picker = new OpenFileDialog
        {
            Title = building ? "Choose a building definition" : "Choose the 3D scene environment",
            Filter = building ? "Building definitions (*.building.json;*.json)|*.building.json;*.json" : "3D scene models (*.obj;*.glb)|*.obj;*.glb|Wavefront OBJ (*.obj)|*.obj|Binary glTF (*.glb)|*.glb",
            CheckFileExists = true
        };
        if (picker.ShowDialog(view) == true)
        {
            view.SceneModelPathTextBox.SetCurrentValue(TextBox.TextProperty, picker.FileName);
        }
    }
}
