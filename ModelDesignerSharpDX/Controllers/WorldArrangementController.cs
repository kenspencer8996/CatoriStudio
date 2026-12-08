using System.IO;
using System.Windows;
using Microsoft.Win32;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldArrangementController
{
    private readonly ModelWorldSharpDXUC view;
    public WorldArrangementController(ModelWorldSharpDXUC view)
    {
        this.view = view;
    }
    public void Apply(string command)
    {
        Run(() =>
        {
            var parts = command.Split(':');
            view.EndObjectGesture();
            view.Playback.Stop();
            WorldArrangement.Apply(view.Models, view.ObjectSelection.Selected(), parts[0], parts[1]);
            view.WorldStatusText.Text = "Applied " + parts[1] + " on " + parts[0] + " to selected objects.";
        });
    }
    public void Save()
    {
        Run(() =>
        {
            var ids = view.ObjectSelection.Selected();
            if (ids.Length == 0)
            {
                throw new ArgumentException("Select objects to save as a group.");
            }
            Directory.CreateDirectory(CatoriInterfaces.CatoriDataPaths.Groups);
            var dialog = new SaveFileDialog { InitialDirectory = CatoriInterfaces.CatoriDataPaths.Groups, Filter = "Named object group|*.objectgroup.json", DefaultExt = ".objectgroup.json", FileName = "New group" };
            if (dialog.ShowDialog(Window.GetWindow(view)) == true)
            {
                File.WriteAllText(dialog.FileName, WorldObjectClipboard.Copy(view, ids));
                view.WorldStatusText.Text = "Saved reusable group: " + Path.GetFileName(dialog.FileName);
            }
        });
    }
    public void Open()
    {
        Run(() =>
        {
            var dialog = new OpenFileDialog { InitialDirectory = CatoriInterfaces.CatoriDataPaths.Groups, Filter = "Named object group|*.objectgroup.json" };
            if (dialog.ShowDialog(Window.GetWindow(view)) == true)
            {
                var models = WorldObjectClipboard.Paste(view, File.ReadAllText(dialog.FileName));
                view.WorldModelsGrid.SelectedItems.Clear();
                foreach (var model in models)
                {
                    view.WorldModelsGrid.SelectedItems.Add(model);
                }
                view.WorldStatusText.Text = "Inserted group: " + Path.GetFileName(dialog.FileName);
            }
        });
    }
    private void Run(Action action)
    {
        if (!view.IsEditing || !view.AllowModelManipulation)
        {
            return;
        }
        try
        {
            action();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or IOException or System.Text.Json.JsonException or UnauthorizedAccessException)
        {
            view.WorldStatusText.Text = error.Message;
        }
    }
}
