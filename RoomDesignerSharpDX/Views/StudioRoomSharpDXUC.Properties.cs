using System.Windows;
using RoomDesignerSharpDX.Controllers;

namespace RoomDesignerSharpDX.Views;

public partial class StudioRoomSharpDXUC
{
    private void RoomProperties_Click(object sender, RoutedEventArgs e)
    {
        new RoomObjectPropertiesController(this).Show();
    }
}
