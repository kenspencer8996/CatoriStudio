using System.Windows.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Views;
namespace CommunityDesigner.Controllers;
public sealed class CommunityComponentEditingController : IDisposable
{
    private readonly CommunityDesignerWindow view;
    private Guid editingId;
    private string editingAsset = "";
    private StreetBlockDefinition? buffer;
    public CommunityComponentEditingController(CommunityDesignerWindow view)
    {
        this.view = view;
        view.CommunitySurface.Models.SelectionChanged += Select;
    }
    private void Select()
    {
        var selected = view.CommunitySurface.Models.Selected;
        view.InstanceProperties.DataContext = selected;
        view.StreetPropertiesPanel.Visibility = selected is not null && StreetDocument.IsStreet(selected.ModelPath) ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        if (selected is null || !StreetDocument.IsStreet(selected.ModelPath))
        {
            editingId = Guid.Empty;
            buffer = null;
            view.ComponentArmList.ItemsSource = null;
            return;
        }
        if (selected.InstanceId == editingId && selected.ModelPath == editingAsset)
        {
            return;
        }
        editingId = selected.InstanceId;
        editingAsset = selected.ModelPath;
        buffer = StreetDocument.Read(selected.ModelPath);
        view.ComponentArmList.ItemsSource = buffer.Streets;
        view.ComponentArmList.SelectedIndex = 0;
    }
    public bool Apply()
    {
        if (buffer is null || view.CommunitySurface.Models.Selected is not { } selected || selected.InstanceId != editingId)
        {
            return false;
        }
        try
        {
            view.ComponentPointsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            view.ComponentPointsGrid.CommitEdit(DataGridEditingUnit.Row, true);
            string encoded = StreetDocument.Encode(buffer);
            view.CommunitySurface.Playback.Stop();
            view.CommunitySurface.Models.ReplaceAsset(selected.InstanceId, encoded);
            view.CommunitySurface.Streets.Regenerate(selected, false);
            view.CommunityStatus.Text = "Component updated. Edited routes and keyframes were preserved.";
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException)
        {
            view.CommunityStatus.Text = error.Message;
            return false;
        }
    }
    public WorldModelInstance? Duplicate()
    {
        if (view.CommunitySurface.Models.Selected is not { } selected || !StreetDocument.IsStreet(selected.ModelPath))
        {
            return null;
        }
        string clipboard = WorldObjectClipboard.Copy(view.CommunitySurface, new[] { selected.InstanceId });
        var copies = WorldObjectClipboard.Paste(view.CommunitySurface, clipboard);
        var copy = copies.First(m => m.ParentInstanceId == Guid.Empty && StreetDocument.IsStreet(m.ModelPath));
        view.CommunitySurface.Models.Select(copy);
        return copy;
    }
    public void Delete()
    {
        if (view.CommunitySurface.Models.Selected is { } selected)
        {
            view.CommunitySurface.Playback.Stop();
            view.CommunitySurface.Models.Remove(selected.InstanceId);
        }
    }
    public void Dispose()
    {
        view.CommunitySurface.Models.SelectionChanged -= Select;
    }
    public WorldModelInstance AddAccessory(string assetPath)
    {
        var selected = view.CommunitySurface.Models.Selected ?? throw new InvalidOperationException("Select a street component first.");
        var block = StreetDocument.Read(selected.ModelPath);
        var anchor = StreetLayout.Information(block).Accessories.FirstOrDefault() ?? throw new InvalidOperationException("No accessory anchor is available on this component.");
        var accessory = new WorldModelInstance
        {
            Name = System.IO.Path.GetFileNameWithoutExtension(assetPath),
            ModelPath = assetPath,
            ParentInstanceId = selected.InstanceId,
            X = anchor.X,
            Y = anchor.Y,
            Z = anchor.Z,
            RotationZ = anchor.RotationZ
        };
        view.CommunitySurface.Models.Add(accessory);
        view.CommunitySurface.Models.Select(selected);
        return accessory;
    }
}
