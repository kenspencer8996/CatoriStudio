using System.Windows;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Views;

public partial class SceneObjectPropertiesWindow : Window
{
    public SceneObjectPropertiesController Controller { get; }

    public SceneObjectPropertiesWindow(SceneObjectProperties properties)
    {
        InitializeComponent();
        Controller = new SceneObjectPropertiesController(this, properties);
        DataContext = Controller.Properties;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Controller.Close();
    }
}
