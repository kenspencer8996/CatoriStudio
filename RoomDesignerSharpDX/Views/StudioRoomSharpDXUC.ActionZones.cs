using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Services;
namespace RoomDesignerSharpDX.Views;

public partial class StudioRoomSharpDXUC
{
    public ActionZoneEditor ActionZones { get; private set; } = null!;
    private void InitializeActionZones()
    {
        var root = (GroupModel3D)FindResource("ActionZoneVisuals");
        Designer.AddObject(root);
        ActionZones = new ActionZoneEditor(Designer.Viewport, root);
        ActionZones.SetLegacy(Models);
        ActionZones.Changed += () => Changed?.Invoke();
        ActionZones.StatusChanged += message => ModelStatusText.Text = message;
        ActionZones.DrawingStarted += () =>
        {
            Interaction.Cancel();
            ComponentInteraction.Cancel();
        };
        ActionZones.Camera.Changing += ExitRoom;
        ActionZones.Camera.Changed += ComponentInteraction.RebaseAfterCameraChange;
    }
}
