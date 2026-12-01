using System.Windows;
using CatoriUCLibrary.Views.Airliner3D;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class KeyframePanelWindow : Window
{
    private readonly Airplane3DUC _airplane;
    private readonly Action _save;
    private bool _committed;

    public KeyframePanelWindow(Airplane3DUC airplane, string path, double distance, bool exists, Action save)
    {
        InitializeComponent();
        _airplane = airplane;
        _save = save;
        PanelPathText.Text = "Path: " + path;
        PanelDistanceText.Text = $"Distance: {distance:0.######}";
        PanelExistingText.Text = exists ? "Existing keyframe — Add updates rotation actions." : "New keyframe at the paused airplane position.";
        _airplane.RotationPreviewChanged += PreviewChanged;
        Closed += PanelClosed;
        UpdateAngles();
    }

    private void PreviewChanged(object? sender, EventArgs e)
    {
        UpdateAngles();
    }

    private void UpdateAngles()
    {
        PanelPitchText.Text = $"Pitch: {_airplane.CurrentPitch:+0.0;-0.0;0.0}°";
        PanelRollText.Text = $"Roll: {_airplane.CurrentRoll:+0.0;-0.0;0.0}° ({_airplane.CurrentBankDirection})";
        PanelHeadingText.Text = "Screen heading: " + _airplane.ScreenHeadingText;
        PanelYawHeadingText.Text = $"Yaw/ground: {_airplane.CurrentHeading:0.0}°";
        PanelStatusText.Text = _airplane.RotationDragStatus;
        AddRotationKeyframeButton.IsEnabled = _airplane.HasRotationPreviewChanges;
    }

    private void AddClicked(object sender, RoutedEventArgs e)
    {
        if (!_airplane.HasRotationPreviewChanges)
        {
            return;
        }
        try
        {
            _save();
            _committed = true;
            Close();
        }
        catch (Exception exception)
        {
            PanelStatusText.Text = exception.Message;
        }
    }

    private void CancelClicked(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void PanelClosed(object? sender, EventArgs e)
    {
        _airplane.RotationPreviewChanged -= PreviewChanged;
        _airplane.EndRotationPreview(_committed);
    }
}

