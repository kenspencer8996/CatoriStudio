using System.Windows;
using ViewDesignerTool.Objects.Data;
namespace ViewDesignerUserControls.Views;
public partial class ComponentMovementPathView : Window
{
    public long? SelectedPathId => (MovementPathComboBox.SelectedItem as SceneGeometryViewModel)?.SceneGeometryId;
    public ComponentMovementPathView(string name, IEnumerable<SceneGeometryViewModel> paths, long? currentId)
    {
        InitializeComponent();
        ComponentNameText.Text = name;
        var choices = paths.ToList();
        MovementPathComboBox.ItemsSource = choices;
        MovementPathComboBox.SelectedItem = choices.FirstOrDefault(path => path.SceneGeometryId == currentId);
        CurrentMovementPathText.Text = "Movement path: " + (choices.FirstOrDefault(path => path.SceneGeometryId == currentId)?.ItemName ?? "Not assigned");
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPathId == null)
        {
            MessageBox.Show(this, "Choose a movement path first.");
            return;
        }
        DialogResult = true;
    }
}
