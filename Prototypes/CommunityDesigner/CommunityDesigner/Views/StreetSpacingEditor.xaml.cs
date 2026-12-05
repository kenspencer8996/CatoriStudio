using System.Windows;
using System.Windows.Controls;
using CommunityDesigner.Controllers;
namespace CommunityDesigner.Views;
public partial class StreetSpacingEditor : UserControl
{
    public StreetSpacingEditorController Controller { get; }
    public StreetSpacingEditor()
    {
        InitializeComponent();
        Controller = new StreetSpacingEditorController(this);
    }
    private void Mode_Changed(object sender, RoutedEventArgs e)
    {
        Controller?.UpdateMode();
    }
}
