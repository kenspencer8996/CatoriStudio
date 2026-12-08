using System.Windows;
using ModelDesignerSharpDX.Controllers;
namespace ModelDesignerSharpDX.Views;
public partial class BuildingBuilderWindow : Window
{
    public BuildingBuilderController Controller
    {
        get;
    }
    public BuildingBuilderWindow()
    {
        InitializeComponent();
        Controller = new BuildingBuilderController(this);
        Closed += (_, _) => Controller.Dispose();
    }
    private void Opening_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        e.Handled = Controller.Openings.Begin(e.GetPosition(BuildingPreview.Viewport));
    }
    private void Opening_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            e.Handled = Controller.Openings.Move(e.GetPosition(BuildingPreview.Viewport));
        }
        else
        {
            Controller.Openings.End();
        }
    }
    private void Opening_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        Controller.Openings.End();
        BuildingPreview.ReleaseMouseCapture();
    }
    private void Opening_LostCapture(object sender, System.Windows.Input.MouseEventArgs e)
    {
        Controller.Openings.End();
    }
    private void Building_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        Controller.DeleteOpening(e);
    }
    private void ShowRoof_Changed(object sender, RoutedEventArgs e)
    {
        Controller?.SetRoofVisible(BuildingShowRoofCheckBox.IsChecked == true);
    }
    private void AddLoadingDoor_Click(object sender, RoutedEventArgs e) => Controller.AddLoadingDoor();
    private void New_Click(object sender, RoutedEventArgs e)
    {
        Controller.New();
    }
    private void Open_Click(object sender, RoutedEventArgs e)
    {
        Controller.Open();
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Controller.Save(false, false);
    }
    private void SaveAs_Click(object sender, RoutedEventArgs e)
    {
        Controller.Save(true, false);
    }
    private void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        Controller.Duplicate();
    }
    private void Fit_Click(object sender, RoutedEventArgs e)
    {
        Controller.Fit();
    }
    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        Controller.Save(false, true);
    }
    private void Counts_Click(object sender, RoutedEventArgs e)
    {
        Controller.SetCounts();
    }
    private void Distribute_Click(object sender, RoutedEventArgs e)
    {
        Controller.DistributeWindows();
    }
    private void Texture_Click(object sender, RoutedEventArgs e)
    {
        Controller.BrowseTexture();
    }
}
