using System.IO;
using HelixToolkit.Wpf.SharpDX;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldBuildingController
{
    private readonly ModelWorldSharpDXUC view;
    public WorldBuildingController(ModelWorldSharpDXUC view)
    {
        this.view = view;
    }
    public void DropComponent(System.Windows.Point pointer)
    {
        if (view.Models.Selected is not { } child)
        {
            return;
        }
        var target = view.ActiveViewport.FindHits(pointer).OrderBy(hit => hit.Distance)
            .Select(hit => view.Models.FindHit(hit.ModelHit)).FirstOrDefault(model => model is not null && model.InstanceId != child.InstanceId);
        if (target is not null && BuildingDocument.IsBuilding(target.ModelPath))
        {
            Run(() =>
            {
                view.Models.AttachToBuilding(child.InstanceId, target.InstanceId);
                view.WorldStatusText.Text = child.Name + " is now a child of " + target.Name + ". Right-click to detach.";
            });
        }
    }
    public void AddSaved()
    {
        var picker = new OpenFileDialog { Filter = "Building definitions (*.building.json;*.json)|*.building.json;*.json", CheckFileExists = true };
        if (picker.ShowDialog(Window.GetWindow(view)) == true)
        {
            Run(() => Add(BuildingDocument.Read(picker.FileName)));
        }
    }
    public void Create()
    {
        Edit(null, false);
    }
    public void EditExisting()
    {
        Edit(view.Models.Selected, false);
    }
    public void CopyAndEdit()
    {
        Edit(view.Models.Selected, true);
    }
    public void Edit(WorldModelInstance? original, bool copy)
    {
        Run(() =>
        {
            if (original is not null && !BuildingDocument.IsBuilding(original.ModelPath))
            {
                return;
            }
            var definition = original is null ? new BuildingDefinition() : BuildingDocument.Clone(BuildingDocument.Read(original.ModelPath), copy);
            Guid previousId = definition.Id;
            var dialog = new BuildingBuilderWindow { Owner = Window.GetWindow(view) };
            dialog.Controller.Load(definition, definition.SourcePath);
            WorldModelInstance? applied = copy ? null : original;
            void ApplySaved(BuildingDefinition result)
            {
                if (applied is null || result.Id != previousId)
                {
                    applied = Add(result, original);
                    previousId = result.Id;
                }
                else
                {
                    RefreshDefinition(result);
                }
                view.WorldStatusText.Text = "Saved building applied to this scene. Save the view to retain the scene.";
            }
            dialog.Controller.Saved += ApplySaved;
            try
            {
                dialog.ShowDialog();
            }
            finally
            {
                dialog.Controller.Saved -= ApplySaved;
            }
        });
    }
    public void CopyOnly()
    {
        Run(() =>
        {
            if (view.Models.Selected is { } original && BuildingDocument.IsBuilding(original.ModelPath))
            {
                Add(BuildingDocument.Clone(BuildingDocument.Read(original.ModelPath), true), original);
            }
        });
    }
    public WorldModelInstance Add(BuildingDefinition definition, WorldModelInstance? original = null)
    {
        var instance = new WorldModelInstance
        {
            Name = definition.Name,
            ModelPath = BuildingDocument.Encode(definition),
            SourceYUp = false,
            X = original is null ? 0 : original.X + view.Models.GetControl(original.InstanceId).WorldBounds.SizeX + 4,
            Y = original?.Y ?? 0,
            Z = original?.Z ?? 0,
            RotationX = original?.RotationX ?? 0,
            RotationY = original?.RotationY ?? 0,
            RotationZ = original?.RotationZ ?? 0,
            ScaleX = original?.ScaleX ?? 1,
            ScaleY = original?.ScaleY ?? 1,
            ScaleZ = original?.ScaleZ ?? 1
        };
        view.Models.Add(instance);
        return instance;
    }
    public void RefreshDefinition(BuildingDefinition definition)
    {
        string encoded = BuildingDocument.Encode(definition);
        var matches = view.Models.Items.Where(item => BuildingDocument.IsBuilding(item.ModelPath) && BuildingDocument.Read(item.ModelPath).Id == definition.Id).ToArray();
        view.Playback.Stop();
        foreach (var item in matches)
        {
            view.Models.ReplaceAsset(item.InstanceId, encoded);
        }
    }
    public void RefreshSaved()
    {
        Run(() =>
        {
            if (view.Models.Selected is { } selected && BuildingDocument.IsBuilding(selected.ModelPath))
            {
                string path = BuildingDocument.Read(selected.ModelPath).SourcePath;
                if (string.IsNullOrWhiteSpace(path))
                {
                    throw new InvalidOperationException("This building has no saved definition file. Use Edit existing building to save it first.");
                }
                RefreshDefinition(BuildingDocument.Read(path));
            }
        });
    }
    public void UpdateMenu(ContextMenu menu)
    {
        bool building = view.Models.Selected is { } selected && BuildingDocument.IsBuilding(selected.ModelPath);
        foreach (var item in menu.Items.OfType<MenuItem>().Where(item => item.Tag as string == "Building"))
        {
            item.Visibility = building ? Visibility.Visible : Visibility.Collapsed;
        }
    }
    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or InvalidOperationException or System.Text.Json.JsonException or FormatException or NotSupportedException)
        {
            MessageBox.Show(Window.GetWindow(view), exception.Message, "Building Builder", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

