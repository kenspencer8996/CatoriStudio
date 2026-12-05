using System.Windows;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Views;
namespace CommunityDesigner.Controllers;
public sealed class CommunityLotEditingController : IDisposable
{
    private readonly CommunityDesignerWindow view;
    private Guid editingId;
    private string editingAsset = "";
    private IndustrialLotDefinition? buffer;
    public CommunityLotEditingController(CommunityDesignerWindow view)
    {
        this.view = view;
        view.LotTypeSelector.ItemsSource = Enum.GetValues<LotType>();
        view.CommunitySurface.Models.SelectionChanged += Select;
    }
    private void Select()
    {
        var selected = view.CommunitySurface.Models.Selected;
        bool isLot = selected is not null && IndustrialLotDocument.IsLot(selected.ModelPath);
        view.LotPropertiesPanel.Visibility = isLot ? Visibility.Visible : Visibility.Collapsed;
        if (!isLot)
        {
            editingId = Guid.Empty;
            buffer = null;
            view.LotPropertiesPanel.DataContext = null;
            return;
        }
        if (selected!.InstanceId == editingId && selected.ModelPath == editingAsset)
        {
            return;
        }
        editingId = selected.InstanceId;
        editingAsset = selected.ModelPath;
        buffer = IndustrialLotDocument.Read(selected.ModelPath);
        view.LotPropertiesPanel.DataContext = buffer;
    }
    public bool Apply()
    {
        if (buffer is null || view.CommunitySurface.Models.Selected is not { } selected || selected.InstanceId != editingId)
        {
            return false;
        }
        try
        {
            string encoded = IndustrialLotDocument.Encode(buffer);
            view.CommunitySurface.Playback.Stop();
            view.CommunitySurface.Models.ReplaceAsset(selected.InstanceId, encoded);
            view.CommunityStatus.Text = "Street lot updated.";
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException)
        {
            view.CommunityStatus.Text = error.Message;
            return false;
        }
    }
    public void Dispose()
    {
        view.CommunitySurface.Models.SelectionChanged -= Select;
    }
}
