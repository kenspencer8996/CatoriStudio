using System.Windows;
using System.Windows.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Views;

public partial class ActionZonePanelUC : UserControl
{
    public ActionZoneEditor? Editor { get; private set; }
    public event Action? DrawingStarted;
    private readonly ModelDesignerSharpDX.Controllers.ActionZoneActionController actions;
    public ActionZonePanelUC()
    {
        InitializeComponent();
        actions = new ModelDesignerSharpDX.Controllers.ActionZoneActionController(this);
    }
    public void SetEditor(ActionZoneEditor? editor)
    {
        if (Editor is not null)
        {
            Editor.StatusChanged -= ShowStatus;
        }
        Editor = editor;
        ActionZonesGrid.ItemsSource = editor?.Items;
        actions.Bind();
        if (editor is not null)
        {
            editor.StatusChanged += ShowStatus;
        }
    }
    private void ZoneActionTarget_Changed(object sender, SelectionChangedEventArgs e)
    {
        actions?.RefreshActions();
    }
    private void ZoneAction_Changed(object sender, SelectionChangedEventArgs e)
    {
        actions?.ChooseAction();
    }
    private void ApplyZoneAction_Click(object sender, RoutedEventArgs e)
    {
        Run(actions.Apply);
    }
    private void ExecuteZoneAction_Click(object sender, RoutedEventArgs e)
    {
        Run(actions.Execute);
    }
    private void ShowStatus(string message)
    {
        ActionZoneStatusText.Text = message;
        if (Editor?.Selected is not null && !ReferenceEquals(ActionZonesGrid.SelectedItem, Editor.Selected))
        {
            ActionZonesGrid.SelectedItem = Editor.Selected;
        }
    }
    private void Run(Action action)
    {
        try
        {
            if (Editor is null)
            {
                return;
            }
            action();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.Text.Json.JsonException)
        {
            ShowStatus(exception.Message);
        }
    }
    private void Draw_Click(object sender, RoutedEventArgs e)
    {
        Run(() =>
        {
            if (!double.TryParse(ZoneFloorInput.Text, out double floor) || !double.TryParse(ZoneHeightInput.Text, out double height))
            {
                throw new ArgumentException("Enter valid floor and trigger heights.");
            }
            Editor!.BeginDrawing(ZoneNameInput.Text, floor, height);
            DrawingStarted?.Invoke();
        });
    }
    private void Zone_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Editor?.Select(ActionZonesGrid.SelectedItem as ActionZone);
        actions.Select();
    }
    private void Capture_Click(object sender, RoutedEventArgs e)
    {
        Run(() => Editor!.CaptureTarget());
    }
    private void Preview_Click(object sender, RoutedEventArgs e)
    {
        Run(() => Editor!.PreviewTarget());
    }
    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        Run(() => Editor!.Camera.Restore());
    }
    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        Run(() => Editor!.RemoveSelected());
    }
}
