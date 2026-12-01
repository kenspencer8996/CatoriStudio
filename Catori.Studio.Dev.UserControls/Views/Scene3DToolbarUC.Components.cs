using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ModelDesignerSharpDX.Models;

namespace ViewDesignerUserControls.Views;

public partial class Scene3DToolbarUC
{
    private bool refreshingComponents;

    private void AddSceneComponent_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() =>
        {
            if (ComponentKindComboBox.SelectedItem is SceneComponentKind kind)
            {
                scene!.Components.Add(SceneComponentPresets.Create(kind));
            }
        });
    }
    private void ImportPortableItem_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() =>
        {
            var picker = new OpenFileDialog { Title = "Import a portable item", Filter = "3D model (*.glb;*.obj)|*.glb;*.obj", CheckFileExists = true };
            if (picker.ShowDialog(Window.GetWindow(this)) == true)
            {
                var item = SceneComponentPresets.Create(SceneComponentKind.Item);
                item.Name = Path.GetFileNameWithoutExtension(picker.FileName);
                item.ModelPath = picker.FileName;
                scene!.Components.Add(item);
            }
        });
    }
    private void AddAvatar_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() =>
        {
            var picker = new OpenFileDialog { Title = "Create an avatar from an animated GLB", Filter = "Animated GLB (*.glb)|*.glb", CheckFileExists = true };
            if (picker.ShowDialog(Window.GetWindow(this)) == true)
            {
                scene!.Models.Add(new ModelPlacement
                {
                    Name = Path.GetFileNameWithoutExtension(picker.FileName),
                    ModelPath = picker.FileName,
                    ActionsPath = ModelDesignerSharpDX.Services.ModelActionMap.SidecarPath(picker.FileName),
                    IsAvatar = true,
                    WalkAction = "Walk"
                });
            }
        });
    }
    private void ReleaseCarriedItem_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() => scene!.Components.ReleaseCarried(SelectedModelId()));
    }
    private void RemoveSceneComponent_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() => scene!.Components.Remove(scene.Components.Selected?.Id ?? throw new InvalidOperationException("Select a component first.")));
    }
    private void FitSceneComponent_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() => scene!.Designer.FitBounds(scene.Components.GetControl(scene.Components.Selected?.Id ?? throw new InvalidOperationException("Select a component first.")).WorldBounds));
    }
    private void SceneComponent_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshingComponents && scene is not null)
        {
            scene.Components.Select(SceneComponentsGrid.SelectedItem as SceneComponentDefinition);
        }
    }
    private void ComponentVariant_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshingComponents && scene?.Components.Selected is { } selected && ComponentVariantComboBox.SelectedItem is string variant)
        {
            RunModelCommand(() => selected.Variant = variant);
        }
    }
    private void RefreshComponentSelection()
    {
        refreshingComponents = true;
        try
        {
            var selected = scene?.Components.Selected;
            SceneComponentsGrid.SelectedItem = selected;
            ComponentVariantComboBox.ItemsSource = selected is null ? null : SceneComponentPresets.Variants(selected.Kind);
            ComponentVariantComboBox.SelectedItem = selected?.Variant;
            RemoveSceneComponentButton.IsEnabled = selected is not null;
            FitSceneComponentButton.IsEnabled = selected is not null;
        }
        finally
        {
            refreshingComponents = false;
        }
    }
}
