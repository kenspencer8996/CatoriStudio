using System.Windows;
using ModelDesignerSharpDX.Controllers;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    public WorldStreetController Streets
    {
        get;
        private set;
    } = null!;
    private void StreetCommand_Click(object sender, RoutedEventArgs e)
    {
        switch (sender is System.Windows.Controls.MenuItem menu ? menu.CommandParameter as string : (sender as FrameworkElement)?.Tag as string)
        {
            case "StreetCar":
                Models.Add(new Models.WorldModelInstance { Name = "Car", ModelPath = Controls.SceneComponentControl.SimpleCarAssetReference, SourceYUp = false });
                break;
            case "NewStreet":
                Streets.Create();
                break;
            case "AddStreet":
                Streets.AddSaved();
                break;
            case "EditStreet":
                Streets.EditSelected(false);
                break;
            case "CopyEditStreet":
                Streets.EditSelected(true);
                break;
            case "CopyStreet":
                Streets.CopySelected();
                break;
            case "RegenerateStreet":
                Streets.RegenerateSelected(false);
                break;
            case "ReplaceStreetPaths":
                Streets.RegenerateSelected(true);
                break;
            case "StreetAccessories":
                Streets.PlaceAccessories();
                break;
        }
    }
}
