using System.Windows;
using System.Windows.Input;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    private bool ownsActionZones;
    public ActionZoneEditor ActionZones { get; private set; } = null!;
    public event Action? ActionZonesChanged;

    private void InitializeActionZones(ActionZoneEditor? shared)
    {
        ownsActionZones = shared is null;
        if (shared is null)
        {
            var root = (GroupModel3D)FindResource("ActionZoneVisuals");
            EditorViewer.AddObject(root);
            ActionZones = new ActionZoneEditor(EditorViewer.Viewport, root);
        }
        else
        {
            ActionZones = shared;
        }
        ActionZones.SetWorld(this);
        ActionZones.StatusChanged += World_ActionZoneStatusChanged;
        ActionZones.Changed += World_ActionZonesChanged;
        ActionZones.DrawingStarted += CloseToolPanels;
        ActionZones.Camera.Changed += World_ActionZoneCameraChanged;
        ActionZones.IsEditing = IsEditing;
    }
    private void DetachActionZones()
    {
        ActionZones.StatusChanged -= World_ActionZoneStatusChanged;
        ActionZones.Changed -= World_ActionZonesChanged;
        ActionZones.DrawingStarted -= CloseToolPanels;
        ActionZones.Camera.Changed -= World_ActionZoneCameraChanged;
        if (ownsActionZones)
        {
            ActionZones.Dispose();
            EditorViewer.RemoveObject((GroupModel3D)FindResource("ActionZoneVisuals"));
        }
    }
    private void World_ActionZoneStatusChanged(string message)
    {
        WorldStatusText.Text = message;
    }
    private void World_ActionZonesChanged()
    {
        ActionZonesChanged?.Invoke();
    }
    private void World_ActionZoneCameraChanged()
    {
        Interaction.Rebase(Mouse.GetPosition(EditorViewer.Viewport));
    }
    private void World_ActionZoneKeyDown(object sender, KeyEventArgs e)
    {
        if (HandleObjectClipboardKey(e))
        {
            return;
        }
        if (e.Key == Key.Escape && ActionZones.IsDrawing)
        {
            ActionZones.CancelDrawing();
            e.Handled = true;
        }
    }
    public void CommitPathEdits()
    {
        if (!WorldPathPointsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Cell,true)
            || !WorldPathPointsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row,true)
            || !WorldPathKeyframesGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Cell,true)
            || !WorldPathKeyframesGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row,true))
            throw new InvalidOperationException("Correct the highlighted path or keyframe value before saving.");
    }
    public string SavePathsAndActionZones()
    {
        CommitPathEdits();
        string json = ModelDesignerSharpDX.Parts.Part3DSceneDocument.Write(ModelDesignerSharpDX.InternalPaths.ControlInternalPathSceneDocument.Write(ActionZoneDocument.WriteWorld(WorldPathSerialization.Write(Paths.Items), ActionZones.Items, Models.Items.Where(model => model.IsAvatar).Select(model => model.InstanceId)), Models.Items), Parts.Capture(), Models.Items);
        return AttachmentPointSceneDocument.Write(json, Models.Items);
    }
}
