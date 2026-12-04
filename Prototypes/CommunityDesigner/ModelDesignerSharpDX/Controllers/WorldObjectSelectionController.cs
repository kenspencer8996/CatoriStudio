using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldObjectSelectionController
{
    private readonly ModelWorldSharpDXUC view;
    public WorldObjectSelectionController(ModelWorldSharpDXUC view)
    {
        this.view = view;
    }
    public Guid[] Selected()
    {
        var ids = view.WorldModelsGrid.SelectedItems.OfType<WorldModelInstance>().Select(m => m.InstanceId).ToArray();
        return ids.Length == 0 && view.Models.Selected is { } primary ? new[] { primary.InstanceId } : ids;
    }
    public void Copy()
    {
        Run(() =>
        {
            var ids = Selected();
            if (ids.Length == 0)
            {
                return;
            }
            string json = WorldObjectClipboard.Copy(view, ids);
            var data = new DataObject();
            data.SetData(WorldObjectClipboard.Format, json);
            data.SetText(json);
            Clipboard.SetDataObject(data, true);
            view.WorldStatusText.Text = "Copied " + ids.Length + " objects. Switch scenes and paste to create independent copies.";
        });
    }
    public void Paste()
    {
        Run(() =>
        {
            if (!Clipboard.ContainsData(WorldObjectClipboard.Format))
            {
                view.WorldStatusText.Text = "Copy Studio 3D objects first.";
                return;
            }
            string json = Clipboard.GetData(WorldObjectClipboard.Format) as string ?? "";
            var models = WorldObjectClipboard.Paste(view, json);
            view.WorldModelsGrid.SelectedItems.Clear();
            foreach (var model in models)
            {
                view.WorldModelsGrid.SelectedItems.Add(model);
            }
            view.WorldStatusText.Text = "Pasted " + models.Count + " independent objects.";
        });
    }
    public void Delete()
    {
        Run(() =>
        {
            view.EndObjectGesture();
            int count = WorldObjectClipboard.Delete(view, Selected());
            view.WorldStatusText.Text = "Deleted " + count + " selected objects. Authored routes are retained; removed targets are unassigned.";
        });
    }
    public bool KeyDown(KeyEventArgs e)
    {
        if (e.Handled || !view.IsEditing || !view.AllowModelManipulation)
        {
            return false;
        }
        for (var element = Keyboard.FocusedElement as DependencyObject; element is not null; element = (element is Visual ? VisualTreeHelper.GetParent(element) : null) ?? LogicalTreeHelper.GetParent(element))
        {
            if (element is TextBoxBase or PasswordBox || element is DataGridCell { IsEditing: true } || element is DataGrid grid && !ReferenceEquals(grid, view.WorldModelsGrid))
            {
                return false;
            }
        }
        bool control = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        if ((e.Key == Key.Delete || control && e.Key == Key.C) && Selected().Length == 0)
        {
            return false;
        }
        if (control && e.Key == Key.C)
        {
            Copy();
        }
        else if (control && e.Key == Key.V)
        {
            Paste();
        }
        else if (e.Key == Key.Delete)
        {
            Delete();
        }
        else
        {
            return false;
        }
        e.Handled = true;
        return true;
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
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.IO.IOException or System.IO.InvalidDataException or System.Text.Json.JsonException or System.Runtime.InteropServices.ExternalException or FormatException)
        {
            view.WorldStatusText.Text = e.Message;
        }
    }
}
