using System.Windows;
using System.Windows.Input;
using CommunityDesigner.Controllers;
namespace CommunityDesigner.Views;
public partial class CommunityDesignerWindow : Window
{
    public CommunityDesignerController Controller { get; }
    public CommunityDesignerWindow()
    {
        InitializeComponent();
        Controller = new CommunityDesignerController(this);
    }
    private void Toolbox_MouseDown(object sender, MouseButtonEventArgs e)
    {
        Controller.BeginToolboxDrag(e.GetPosition(this));
    }
    private void Toolbox_MouseMove(object sender, MouseEventArgs e)
    {
        Controller.DragToolbox(sender, e);
    }
    private void Surface_DragOver(object sender, DragEventArgs e)
    {
        Controller.DragOver(e);
    }
    private void Surface_Drop(object sender, DragEventArgs e)
    {
        Controller.Drop(e);
    }
    private void Window_Closed(object? sender, EventArgs e)
    {
        Controller.Dispose();
        CommunitySurface.Dispose();
    }
    private void Arm_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        ArmProperties.DataContext = ComponentArmList.SelectedItem;
    }
    private void AddBuilding_Click(object sender, RoutedEventArgs e)
    {
        Controller.Buildings.Open(false);
    }
    private void PopulateLots_Click(object sender, RoutedEventArgs e)
    {
        Controller.Buildings.Open(true);
    }
    private void FurnishHouses_Click(object sender, RoutedEventArgs e)
    {
        Controller.Buildings.FurnishHouses();
    }
    private void StreetSpacing_Click(object sender, RoutedEventArgs e)
    {
        Controller.EditSpacing();
    }
    private void AddStreetPaths_Click(object sender, RoutedEventArgs e)
    {
        Controller.EdgeStreets.Cancel();
        Controller.Buildings.Cancel();
        Controller.Routes.AddAll();
    }
    private void AddOutsideStreets_Click(object sender, RoutedEventArgs e)
    {
        Controller.Perimeter.Add();
    }
    private void AddEdgeStreet_Click(object sender, RoutedEventArgs e)
    {
        Controller.EdgeStreets.Begin();
    }
    private void EdgeStreet_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        Controller?.EdgeStreets?.Select();
    }
    private void CreateCommunity_Click(object sender, RoutedEventArgs e)
    {
        Controller.CreateCommunity();
    }
    private void ApplyLot_Click(object sender, RoutedEventArgs e)
    {
        Controller.LotEditing.Apply();
    }
    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        Controller.Editing.Apply();
    }
    private void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        Controller.Editing.Duplicate();
    }
    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        Controller.Editing.Delete();
    }
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && Controller.Buildings.IsPlacing)
        {
            Controller.Buildings.Cancel();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Escape && Controller.EdgeStreets.IsPlacing)
        {
            Controller.EdgeStreets.Cancel();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Delete && Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase && Keyboard.FocusedElement is not System.Windows.Controls.DataGridCell && !ComponentPointsGrid.IsKeyboardFocusWithin)
        {
            Controller.Editing.Delete();
            e.Handled = true;
        }
    }
    private void Snapping_Changed(object sender, RoutedEventArgs e)
    {
        if (Controller is not null)
        {
            Controller.Connections.Enabled = EnableSnappingCheckBox.IsChecked == true;
            Controller.Hints.Refresh();
        }
    }
    private void Snap_Click(object sender, RoutedEventArgs e)
    {
        Controller.SnapSelected();
    }
    private void Disconnect_Click(object sender, RoutedEventArgs e)
    {
        if (CommunitySurface.Models.Selected is { } selected)
        {
            Controller.Connections.Disconnect(selected.InstanceId);
            Controller.Hints.Refresh();
            CommunityStatus.Text = "Component disconnected. Its geometry and paths remain editable.";
        }
    }
    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        Controller.Input.Begin(e);
    }
    private void Window_MouseMove(object sender, MouseEventArgs e)
    {
        Controller.Input.Move(e);
    }
    private void Window_MouseUp(object sender, MouseButtonEventArgs e)
    {
        Controller.Input.End(e);
    }
    private void Window_LostMouseCapture(object sender, MouseEventArgs e)
    {
        Controller?.Input.Cancel();
    }
    private void Surface_DragLeave(object sender, DragEventArgs e)
    {
        PlacementPreviewImage.Visibility = Visibility.Collapsed;
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Controller.Files.Save(false);
    }
    private void SaveAs_Click(object sender, RoutedEventArgs e)
    {
        Controller.Files.Save(true);
    }
    private void FrameAll_Click(object sender, RoutedEventArgs e)
    {
        Controller.Camera.FrameAll();
    }
    private void Open_Click(object sender, RoutedEventArgs e)
    {
        Controller.Files.Open();
    }
    private void AddAccessory_Click(object sender, RoutedEventArgs e)
    {
        var picker = new Microsoft.Win32.OpenFileDialog { Filter = "Accessory models|*.glb;*.obj" };
        if (picker.ShowDialog(this) != true)
        {
            return;
        }
        try
        {
            Controller.Editing.AddAccessory(picker.FileName);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.IO.IOException)
        {
            CommunityStatus.Text = error.Message;
        }
    }
}
