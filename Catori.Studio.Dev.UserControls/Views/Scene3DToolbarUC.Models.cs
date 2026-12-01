using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;

namespace ViewDesignerUserControls.Views;

public partial class Scene3DToolbarUC
{
    private bool refreshingModels;

    private void AddAnimatedModel_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() =>
        {
            var picker = new OpenFileDialog { Title = "Add animated model", Filter = "Binary glTF (*.glb)|*.glb", CheckFileExists = true };
            if (picker.ShowDialog(Window.GetWindow(this)) == true)
            {
                scene!.Models.Add(new ModelPlacement
                {
                    Name = Path.GetFileNameWithoutExtension(picker.FileName),
                    ModelPath = picker.FileName,
                    ActionsPath = ModelActionMap.SidecarPath(picker.FileName)
                });
            }
        });
    }

    private void ReloadModelActions_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() =>
        {
            var model = scene!.Models.Selected ?? throw new InvalidOperationException("Select a model first.");
            string path = string.IsNullOrWhiteSpace(model.ActionsPath) ? ModelActionMap.SidecarPath(model.ModelPath) : model.ActionsPath;
            if (!File.Exists(path))
            {
                var picker = new OpenFileDialog { Title = "Load model actions JSON", Filter = "Actions JSON (*.json)|*.json", InitialDirectory = Path.GetDirectoryName(model.ModelPath), FileName = Path.GetFileName(path) };
                if (picker.ShowDialog(Window.GetWindow(this)) != true)
                {
                    return;
                }
                path = picker.FileName;
            }
            scene.Models.ReloadActions(model.Id, path);
        });
    }

    private void PlayModelAction_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() =>
        {
            var model = scene!.Models.Selected ?? throw new InvalidOperationException("Select a model first.");
            scene.Models.PlayAction(model.Id, model.ActionName);
        });
    }

    private void PauseModelAction_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() => scene!.Models.Pause(SelectedModelId()));
    }

    private void StopModelAction_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() => scene!.Models.Stop(SelectedModelId()));
    }

    private void FitAnimatedModel_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() => scene!.Models.Fit(SelectedModelId()));
    }

    private void RemoveAnimatedModel_Click(object sender, RoutedEventArgs e)
    {
        RunModelCommand(() => scene!.Models.Remove(SelectedModelId()));
    }

    private Guid SelectedModelId()
    {
        return scene?.Models.Selected?.Id ?? throw new InvalidOperationException("Select a model first.");
    }

    private void RunModelCommand(Action command)
    {
        try
        {
            if (scene is null || scene.Navigation.IsInside)
            {
                throw new InvalidOperationException("Select a 3D scene in design mode first.");
            }
            command();
            RefreshModelSelection();
        }
        catch (Exception exception)
        {
            ModelAnimationStatusText.Text = exception.Message;
        }
    }

    private void AnimatedModel_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshingModels && scene is not null)
        {
            scene.Models.Select(AnimatedModelsGrid.SelectedItem as ModelPlacement);
        }
    }

    private void ModelAction_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshingModels && scene?.Models.Selected is { } selected)
        {
            selected.ActionName = ModelActionComboBox.SelectedValue as string ?? "";
            RefreshModelSelection();
        }
    }

    private void ModelStatusChanged()
    {
        RefreshModelSelection();
        ModelAnimationStatusText.Text = scene?.Models.Status ?? "";
    }

    private void RefreshModelSelection()
    {
        refreshingModels = true;
        try
        {
            var selected = scene?.Models.Selected;
            AnimatedModelsGrid.SelectedItem = selected;
            ModelDesignerSharpDX.Controls.ModelControl? control = null;
            if (selected is not null)
            {
                try
                {
                    control = scene!.Models.GetControl(selected.Id);
                }
                catch (InvalidOperationException)
                {
                    // Missing assets remain selectable so they can be removed without losing other scene data.
                }
            }
            ModelActionComboBox.ItemsSource = control?.ActionMap.Mappings;
            ModelActionComboBox.SelectedValue = selected?.ActionName;
            ReloadModelActionsButton.IsEnabled = control is not null;
            PlayModelActionButton.IsEnabled = control is not null && control.ActionMap.Mappings.Any(mapping => string.Equals(mapping.ActionName, selected?.ActionName, StringComparison.OrdinalIgnoreCase));
            PauseModelActionButton.IsEnabled = control?.IsPlaying == true;
            StopModelActionButton.IsEnabled = control is not null;
            FitAnimatedModelButton.IsEnabled = control?.IsPrepared == true;
            RemoveAnimatedModelButton.IsEnabled = selected is not null;
        }
        finally
        {
            refreshingModels = false;
        }
    }
}
