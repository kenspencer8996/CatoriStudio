using System.Windows;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Controllers;

namespace ModelDesignerSharpDX.Views;

public partial class AttachmentPointNameWindow : Window
{
    public AttachmentPointNameController Controller { get; }

    public AttachmentPointNameWindow(Point3D localPosition)
    {
        InitializeComponent();
        Controller = new AttachmentPointNameController(this, localPosition);
        DataContext = Controller;
    }

    private void Name_Loaded(object sender, RoutedEventArgs e)
    {
        Controller.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Controller.Save();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Controller.Cancel();
    }
}
