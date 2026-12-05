using System.Windows;
using System.Windows.Controls;
using CommunityDesigner.Controllers;
namespace CommunityDesigner.Views;
public partial class CommunityBuildingDialog : Window
{
    public CommunityBuildingDialogController Controller { get; }
    public CommunityBuildingDialog(CommunityDesignerWindow owner, bool populate)
    {
        InitializeComponent();
        Owner = owner;
        Controller = new CommunityBuildingDialogController(this, owner, populate);
    }
    private void Type_Changed(object sender, SelectionChangedEventArgs e)
    {
        Controller?.Filter();
    }
    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        Controller.Accept();
    }
    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
