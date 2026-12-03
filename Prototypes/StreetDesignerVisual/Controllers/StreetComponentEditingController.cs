using System.Windows.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using StreetDesignerVisual.Views;
namespace StreetDesignerVisual.Controllers;
public sealed class StreetComponentEditingController : IDisposable
{
    private readonly StreetNetworkWindow view;
    private Guid editingId;
    private string editingAsset = "";
    private StreetBlockDefinition? buffer;
    public StreetComponentEditingController(StreetNetworkWindow view)
    {
        this.view = view;
        view.NetworkSurface.Models.SelectionChanged += Select;
    }
    private void Select()
    {
        var selected = view.NetworkSurface.Models.Selected;
        view.InstanceProperties.DataContext = selected;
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
        if (buffer is null || view.NetworkSurface.Models.Selected is not { } selected || selected.InstanceId != editingId)
        {
            return false;
        }
        try
        {
            view.ComponentPointsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            view.ComponentPointsGrid.CommitEdit(DataGridEditingUnit.Row, true);
            string encoded = StreetDocument.Encode(buffer);
            view.NetworkSurface.Playback.Stop();
            view.NetworkSurface.Models.ReplaceAsset(selected.InstanceId, encoded);
            view.NetworkSurface.Streets.Regenerate(selected, false);
            view.NetworkStatus.Text = "Component updated. Edited routes and keyframes were preserved.";
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException)
        {
            view.NetworkStatus.Text = error.Message;
            return false;
        }
    }
    public WorldModelInstance? Duplicate()
    {
        if (view.NetworkSurface.Models.Selected is not { } selected || !StreetDocument.IsStreet(selected.ModelPath))
        {
            return null;
        }
        return view.NetworkSurface.Streets.Copy(selected);
    }
    public void Delete()
    {
        if (view.NetworkSurface.Models.Selected is { } selected)
        {
            view.NetworkSurface.Playback.Stop();
            view.NetworkSurface.Models.Remove(selected.InstanceId);
        }
    }
    public void Dispose()
    {
        view.NetworkSurface.Models.SelectionChanged -= Select;
    }
}
