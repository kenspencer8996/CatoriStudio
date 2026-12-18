using System.Windows;
using ModelDesignerSharpDX.Controllers;

namespace ModelDesignerSharpDX.Views;

public partial class DesignerStatusDetailsWindow : Window
{
    public DesignerStatusDetailsController Controller { get; }

    public DesignerStatusDetailsWindow(string details)
    {
        InitializeComponent();
        Controller = new DesignerStatusDetailsController(this, details);
        DataContext = Controller;
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        Controller.Copy();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Controller.Close();
    }
}
