using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Views;

public partial class AttachmentPointEditorWindow : Window
{
    public AttachmentPointEditorController Controller { get; }

    public AttachmentPointEditorWindow(WorldModelInstance model) : this(model, null)
    {
    }

    public AttachmentPointEditorWindow(WorldModelInstance model, Matrix3D? worldTransform)
    {
        InitializeComponent();
        Controller = new AttachmentPointEditorController(this, model, worldTransform);
        DataContext = Controller;
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        Controller.Add();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        Controller.Delete();
    }

    private void SaveDefaults_Click(object sender, RoutedEventArgs e)
    {
        Controller.SaveDefaults();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        Controller.ApplyAndClose();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Controller.Cancel();
    }
    private void Editor_Loaded(object sender, RoutedEventArgs e)
    {
        Controller.Preview.Fit();
    }

    private void Editor_Closed(object? sender, EventArgs e)
    {
        Controller.Dispose();
    }

    private void Preview_RightDown(object sender, MouseButtonEventArgs e)
    {
        Controller.Preview.RightDown(e);
    }

    private void Preview_RightUp(object sender, MouseButtonEventArgs e)
    {
        Controller.Preview.RightUp(e);
    }

    private void SurfaceAdd_Click(object sender, RoutedEventArgs e)
    {
        Controller.Preview.NamePickedPoint();
    }

    private void Point_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Controller?.Preview.Select(AttachmentPointsGrid.SelectedItem as AttachmentPointDefinition);
    }

    private void PreviewFit_Click(object sender, RoutedEventArgs e)
    {
        Controller.Preview.Fit();
    }

    private void Markers_Changed(object sender, RoutedEventArgs e)
    {
        Controller?.Preview.ShowMarkers(AttachmentMarkersVisibleCheck.IsChecked == true);
    }
}
