using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
using RoomDesignerSharpDX.Services;
namespace RoomDesignerSharpDX.Views;
public partial class StudioRoomSharpDXUC
{
    private ModelWorldSharpDXUC? nativeWorldEditor;
    public ModelWorldSharpDXUC? NativeWorldEditor
    {
        get => nativeWorldEditor;
        set
        {
            if (nativeWorldEditor is not null)
            {
                nativeWorldEditor.Models.KioskPurchaseRequested -= PurchaseWorldKiosk;
            }
            nativeWorldEditor = value;
            if (nativeWorldEditor is not null)
            {
                nativeWorldEditor.Models.KioskPurchaseRequested += PurchaseWorldKiosk;
            }
        }
    }
    private void PurchaseSceneKiosk(SceneComponentDefinition definition)
    {
        var kiosk = Components.GetControl(definition.Id).Kiosk!;
        new SceneKioskPurchases(this).Purchase(kiosk, new Point3D(definition.X, definition.Y, definition.Z));
        ModelStatusText.Text = kiosk.PurchaseStatus;
    }
    private void PurchaseWorldKiosk(WorldModelInstance definition)
    {
        var kiosk = NativeWorldEditor!.Models.GetControl(definition.InstanceId).Kiosk!;
        new SceneKioskPurchases(this).Purchase(kiosk, new Point3D(definition.X, definition.Y, definition.Z));
        ModelStatusText.Text = kiosk.PurchaseStatus;
    }
}
