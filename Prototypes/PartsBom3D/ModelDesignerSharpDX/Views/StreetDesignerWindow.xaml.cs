using System.Windows;
using System.Windows.Controls;
using ModelDesignerSharpDX.Controllers;
namespace ModelDesignerSharpDX.Views;
public partial class StreetDesignerWindow : Window
{
    public StreetDesignerController Controller
    {
        get;
    }
    public StreetDesignerWindow()
    {
        InitializeComponent();
        Controller = new StreetDesignerController(this);
        Closed += (_, _) => Controller.Dispose();
    }
    private void Street_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Controller?.Select();
    }
    private void StreetPoint_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Controller?.SelectPoint();
    }
    private void Command_Click(object sender, RoutedEventArgs e)
    {
        switch ((sender as FrameworkElement)?.Tag as string)
        {
            case "New":
                Controller.New();
                break;
            case "Open":
                Controller.Open();
                break;
            case "Save":
                Controller.Save(false, true);
                break;
            case "SaveAs":
                Controller.Save(true, true);
                break;
            case "Accept":
                Controller.Save(false, true);
                break;
            case "Duplicate":
                Controller.Duplicate();
                break;
            case "DeleteFile":
                Controller.DeleteFile();
                break;
            case "Fit":
                StreetPreview.FitWorld();
                break;
            case "AddStreet":
                Controller.AddStreet();
                break;
            case "CopyStreet":
                Controller.CopyStreet();
                break;
            case "DeleteStreet":
                Controller.DeleteStreet();
                break;
            case "ApplyDefaults":
                Controller.ApplyDefaults();
                break;
            case "SetLength":
                Controller.SetLength();
                break;
            case "RotateStreet":
                Controller.RotateStreet();
                break;
            case "AddPoint":
                Controller.AddPoint();
                break;
            case "RemovePoint":
                Controller.RemovePoint();
                break;
            case "Connect":
                Controller.Connect();
                break;
            case "DeleteConnection":
                Controller.DeleteConnection();
                break;
            case "EditPoints":
                StreetPreview.TogglePathsPanel();
                break;
        }
    }
}
