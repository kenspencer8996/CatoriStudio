using System.Windows;
using System.Windows.Input;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private Window? _pauseShortcutWindow;

    private void AttachPauseShortcut()
    {
        var window = Window.GetWindow(this);
        if (ReferenceEquals(window, _pauseShortcutWindow))
        {
            return;
        }
        DetachPauseShortcut();
        _pauseShortcutWindow = window;
        if (window is not null)
        {
            window.AddHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(DesignerPauseShortcut), true);
            Unloaded += DesignerPauseShortcut_Unloaded;
        }
    }

    private void DetachPauseShortcut()
    {
        _pauseShortcutWindow?.RemoveHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(DesignerPauseShortcut));
        _pauseShortcutWindow = null;
        Unloaded -= DesignerPauseShortcut_Unloaded;
    }

    private void DesignerPauseShortcut_Unloaded(object sender, RoutedEventArgs e)
    {
        DetachPauseShortcut();
    }

    private void DesignerPauseShortcut(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11 && Keyboard.Modifiers == ModifierKeys.None && IsVisible)
        {
            e.Handled = true;
            if (!e.IsRepeat && StepPathPlaybackButton.IsEnabled)
            {
                StepPathPlayback_Click(StepPathPlaybackButton, new RoutedEventArgs());
            }
            return;
        }
        if (e.Key != Key.S || Keyboard.Modifiers != ModifierKeys.Control)
        {
            return;
        }
        e.Handled = true;
        if (!e.IsRepeat && !IsKeyframePanelOpen && ActiveWorld3D is not null)
        {
            ActiveWorld3D.Playback.Pause();
            return;
        }
        if (!e.IsRepeat && !IsKeyframePanelOpen && player.HasPlayback && !player.IsPlaybackPaused)
        {
            player.PausePlayback();
            RefreshPlaybackDiagnostics();
        }
    }

    public static readonly DependencyProperty AnimationStepDistanceProperty = DependencyProperty.Register(
        nameof(AnimationStepDistance), typeof(double), typeof(ViewDesignerView), new PropertyMetadata(10.0),
        value => value is double distance && double.IsFinite(distance) && distance > 0);

    public double AnimationStepDistance
    {
        get => (double)GetValue(AnimationStepDistanceProperty);
        set => SetValue(AnimationStepDistanceProperty, value);
    }

    internal void RefreshPlaybackDiagnostics()
    {
        if (player is null)
        {
            return;
        }
        PlayCurrentButton.IsEnabled = !IsKeyframePanelOpen;
        PlayCurrentAllButton.IsEnabled = !IsKeyframePanelOpen;
        RunProductionButton.IsEnabled = !IsKeyframePanelOpen;
        if (ActiveWorld3D is not null)
        {
            var current = ActiveWorld3D.Playback.Current;
            bool running = current is not null && current.Progress < 1;
            bool held = current?.IsPaused == true;
            PausePathPlaybackButton.IsEnabled = running && !held && !IsKeyframePanelOpen;
            ResumePathPlaybackButton.IsEnabled = running && held && !IsKeyframePanelOpen;
            StepPathPlaybackButton.IsEnabled = running && held && !IsKeyframePanelOpen;
            PlayCurrentButton.ToolTip = "Play selected 3D world path";
            PlayCurrentAllButton.ToolTip = "Play all 3D world paths (one per model)";
            PlaybackDiagnosticText.Text = $"Path: {current?.PathName ?? "—"}    Distance: {(current?.Progress ?? 0) * (current?.PathLength ?? 0):0.00} / {current?.PathLength ?? 0:0.00}    State: {(running ? held ? "Paused" : "Running" : "Stopped")}";
            return;
        }
        bool active = player.HasPlayback;
        bool paused = player.IsPlaybackPaused;
        PausePathPlaybackButton.IsEnabled = active && !paused && !IsKeyframePanelOpen;
        StepPathPlaybackButton.IsEnabled = active && paused && !IsKeyframePanelOpen;
        ResumePathPlaybackButton.IsEnabled = active && paused && !IsKeyframePanelOpen;
        var handle = player.DebugHandle;
        PlaybackDiagnosticText.Text = $"Path: {handle?.AnimationName ?? "—"}    Distance: {handle?.CurrentDistance ?? 0:0.00} / {handle?.PathLength ?? 0:0.00}    State: {(active ? paused ? "Paused" : "Running" : "Stopped")}";
    }

    private void PausePathPlayback_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveWorld3D is not null)
        {
            ActiveWorld3D.Playback.Pause();
            return;
        }
        player.PausePlayback();
    }

    private void ResumePathPlayback_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveWorld3D is not null)
        {
            ActiveWorld3D.Playback.Resume();
            return;
        }
        player.ResumePlayback();
    }

    private void StepPathPlayback_Click(object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(AnimationStepDistanceTextBox.Text, out double distance) || !double.IsFinite(distance) || distance <= 0)
        {
            AnimationStepDistanceTextBox.ToolTip = "Enter a finite step distance greater than zero.";
            AnimationStepDistanceTextBox.Focus();
            return;
        }
        AnimationStepDistance = distance;
        if (ActiveWorld3D is not null)
        {
            ActiveWorld3D.Playback.Step(AnimationStepDistance);
            RefreshPlaybackDiagnostics();
            return;
        }
        player.StepPlayback(AnimationStepDistance);
        RefreshPlaybackDiagnostics();
    }
}

