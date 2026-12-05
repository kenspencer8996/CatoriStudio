using System.Windows;
using CommunityDesigner.Controllers;
namespace CommunityDesigner.Views;
public partial class StreetSpacingDialog : Window
{
    public StreetSpacingDialogController Controller { get; }
    public StreetSpacingDialog(CommunityDesignerWindow owner)
    {
        InitializeComponent();
        Owner = owner;
        Controller = new StreetSpacingDialogController(this, owner);
    }
    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        Controller.Apply();
    }
    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (Controller.Accept())
        {
            DialogResult = true;
        }
    }
    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Controller.Cancel();
    }
    private void Dialog_Closed(object? sender, EventArgs e)
    {
        Controller.Dispose();
    }
}
