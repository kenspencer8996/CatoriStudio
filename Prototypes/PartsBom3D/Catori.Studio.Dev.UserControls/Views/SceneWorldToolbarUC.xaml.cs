using System.Windows;
using System.Windows.Controls;
using ModelDesignerSharpDX.Views;

namespace ViewDesignerUserControls.Views;

public partial class SceneWorldToolbarUC : UserControl
{
    private ModelDesignerSharpDX.Services.ActionZoneEditor? zones;
    private readonly Catori.Studio.Dev.UserControls.Controllers.BuildingRoofPreviewController roofPreview;
    public ModelWorldSharpDXUC? Editor { get; private set; }

    public SceneWorldToolbarUC()
    {
        InitializeComponent();
        roofPreview = new Catori.Studio.Dev.UserControls.Controllers.BuildingRoofPreviewController(this);
        ActionZonesPanel.DrawingStarted += () => ActionZonesPopup.IsOpen = false;
    }

    public void SetEditor(ModelWorldSharpDXUC? editor, ModelDesignerSharpDX.Services.ActionZoneEditor? actionZones = null)
    {
        var nextZones = actionZones ?? editor?.ActionZones;
        if (!ReferenceEquals(zones, nextZones))
        {
            zones?.CancelDrawing();
            ActionZonesPopup.IsOpen = false;
        }
        zones = nextZones;
        ActionZonesPanel.SetEditor(zones);
        OpenActionZonesButton.Visibility = zones is null ? Visibility.Collapsed : Visibility.Visible;
        Open3DPathsButton.Visibility = editor is null ? Visibility.Collapsed : Visibility.Visible;
        Open3DWidgetsButton.Visibility = editor is null ? Visibility.Collapsed : Visibility.Visible;
        if (!ReferenceEquals(Editor, editor))
        {
            Editor?.CloseToolPanels();
        }
        Editor = editor;
        roofPreview.Bind(editor?.Designer);
        Visibility = editor is null && zones is null ? Visibility.Collapsed : Visibility.Visible;
        if (editor is not null)
        {
            editor.ShowToolButtons = false;
        }
    }

    private void ShowRoofs_Changed(object sender, RoutedEventArgs e)
    {
        roofPreview?.Refresh();
    }
    private void OpenActionZones_Click(object sender, RoutedEventArgs e)
    {
        if (zones is not null)
        {
            zones.Camera.Remember();
            ActionZonesPopup.IsOpen = true;
        }
    }

    private void OpenPaths_Click(object sender, RoutedEventArgs e)
    {
        Editor?.TogglePathsPanel();
    }

    private void OpenWidgets_Click(object sender, RoutedEventArgs e)
    {
        Editor?.OpenWidgetsPanel(Open3DWidgetsButton);
    }
}
