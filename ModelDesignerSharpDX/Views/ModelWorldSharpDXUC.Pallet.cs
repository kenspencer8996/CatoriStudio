using System.Windows;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    private void AddPallet3DButton_Click(object sender, RoutedEventArgs e)
    {
        new WorldWidgetPlacementController(this).Add(new WorldModelInstance
        {
            Name = "Pallet3D",
            ModelPath = Pallet3D.AssetReference,
            SourceYUp = false
        }, 6);
    }
}
