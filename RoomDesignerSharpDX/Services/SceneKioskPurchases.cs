using System.Windows.Media.Media3D;
using CommunityToolkit.Mvvm.Messaging;
using CatoriUCLibrary.Objects.Economy;
using CatoriUCLibrary.Views.Tickets;
using ModelDesignerSharpDX.Controls.Kiosk;
using RoomDesignerSharpDX.Views;
namespace RoomDesignerSharpDX.Services;
/// <summary>Uses the existing avatar account and purchased-ticket registry for native 3D kiosks.</summary>
public sealed class SceneKioskPurchases
{
    private readonly StudioRoomSharpDXUC scene;
    private readonly GameEconomy? economy;
    public SceneKioskPurchases(StudioRoomSharpDXUC scene, GameEconomy? economy = null)
    {
        this.scene = scene;
        this.economy = economy;
    }
    public bool Purchase(Kiosk3D kiosk, Point3D location)
    {
        var avatars = scene.Models.Items.Where(model => model.IsAvatar)
            .Select(model => (Name: model.Name, Position: new Point3D(model.X, model.Y, model.Z))).ToList();
        if (scene.NativeWorldEditor is { } world)
        {
            avatars.AddRange(world.Models.Items.Where(model => model.IsAvatar && model.IsVisible).Select(model =>
            {
                var bounds = world.Models.GetControl(model.InstanceId).WorldBounds;
                return (Name: model.Name, Position: new Point3D(bounds.X + bounds.SizeX / 2, bounds.Y + bounds.SizeY / 2, bounds.Z));
            }));
        }
        var nearest = avatars.Where(avatar => !string.IsNullOrWhiteSpace(avatar.Name) && (avatar.Position - location).Length <= 8)
            .OrderBy(avatar => (avatar.Position - location).Length).FirstOrDefault();
        if (string.IsNullOrWhiteSpace(nearest.Name))
        {
            kiosk.SetPurchaseStatus("Move an avatar closer");
            return false;
        }
        var purchased = new TicketPurchasedMessage(kiosk.Destination, kiosk.Cost, DateTime.Now, nearest.Name);
        if (!(economy ?? GameEconomy.Current).TryPurchase("Avatar:" + nearest.Name, kiosk.Cost,
            "ticket:" + nearest.Name + ":" + purchased.Destination + ":" + purchased.PurchasedDateTime.Ticks, "Ticket: " + purchased.Destination))
        {
            kiosk.SetPurchaseStatus("Insufficient funds");
            return false;
        }
        PurchasedTicketRegistry.Add(purchased);
        WeakReferenceMessenger.Default.Send(purchased);
        kiosk.SetPurchaseStatus("Ticket purchased");
        return true;
    }
}
