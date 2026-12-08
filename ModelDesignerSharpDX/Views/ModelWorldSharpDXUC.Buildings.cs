using System.Windows;
using ModelDesignerSharpDX.Controllers;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    public WorldBuildingController Buildings
    {
        get;
        private set;
    } = null!;
    private void AddBuilding_Click(object sender, RoutedEventArgs e)
    {
        Buildings.AddSaved();
    }
    private void NewBuilding_Click(object sender, RoutedEventArgs e)
    {
        Buildings.Create();
    }
    private void CopyEditBuilding_Click(object sender, RoutedEventArgs e)
    {
        Buildings.CopyAndEdit();
    }
    private void CopyBuilding_Click(object sender, RoutedEventArgs e)
    {
        Buildings.CopyOnly();
    }
    private void EditBuilding_Click(object sender, RoutedEventArgs e)
    {
        Buildings.EditExisting();
    }
    private void FitBuildingSite_Click(object sender, RoutedEventArgs e) => Buildings.FitSiteToStreet();
    private void RegenerateBuildingSite_Click(object sender, RoutedEventArgs e) => Buildings.RegenerateSelectedSite();
    private void RefreshBuilding_Click(object sender, RoutedEventArgs e)
    {
        Buildings.RefreshSaved();
    }
}
