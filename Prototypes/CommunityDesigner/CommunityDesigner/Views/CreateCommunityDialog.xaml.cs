using System.Windows;
using CommunityDesigner.Controllers;
namespace CommunityDesigner.Views;
public partial class CreateCommunityDialog : Window
{
    public CreateCommunityController Controller { get; }
    public CreateCommunityDialog(CommunityDesignerWindow owner)
    {
        InitializeComponent();
        Owner = owner;
        Controller = new CreateCommunityController(this, owner);
    }
    private void Dialog_Loaded(object sender, RoutedEventArgs e)
    {
        Controller.Apply();
    }
    private void Counts_LostFocus(object sender, RoutedEventArgs e)
    {
        Controller.SyncSpacingCounts();
    }
    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        Controller.Apply();
    }
    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        Controller.Ok();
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
