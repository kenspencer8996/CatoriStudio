using System.Globalization;
using Microsoft.Win32;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathTestController : IDisposable
{
    private readonly ControlInternalPathTestUC view;
    private ControlInternalPathEditorUC? editor;
    private WorldModelInstance? sample;
    private string samplePath = WorkTable3D.AssetReference;
    public ControlInternalPathSequencePlayer? Player {
        get;
        private set;
    }
    public ControlInternalPathTestController(ControlInternalPathTestUC view)
    {
        this.view = view;
    }
    public void Bind(ControlInternalPathEditorUC editor)
    {
        this.editor = editor;
        editor.Controller.Invalidating += Invalidate;
    }
    private void Invalidate()
    {
        Stop();
        sample = null;
    }
    public void Play()
    {
        if (Player?.State == ControlInternalPathPlaybackState.Paused)
        {
            Player.Resume();
        }
        else if (Player?.State != ControlInternalPathPlaybackState.Playing)
        {
            Restart();
        }
    }
    public void Restart()
    {
        Stop();
        var root = editor ?? throw new InvalidOperationException("Load a control first.");
        root.SequenceEditor.Controller.Commit();
        var sequence = root.SequenceEditor.Controller.Selected ?? throw new InvalidOperationException("Choose a sequence.");
        var owner = root.Controller.Owner ?? throw new InvalidOperationException("Load a control first.");
        var traveler = EnsureSample();
        Player = new ControlInternalPathSequencePlayer(root.PreviewWorld.Models, root.PreviewWorld, owner.InstanceId, traveler.InstanceId, root.Controller.Capture(), sequence.SequenceId);
        Player.ProgressChanged += Refresh;
        view.InternalExecutionLog.ItemsSource = Player.Log;
        Player.Restart();
        Refresh();
    }
    public WorldModelInstance EnsureSample()
    {
        var root = editor ?? throw new InvalidOperationException("Load a control first.");
        if (sample is null || !root.PreviewWorld.Models.Items.Contains(sample))
        {
            sample = new WorldWidgetPlacementController(root.PreviewWorld).Add(new WorldModelInstance { Name = "Internal sequence sample", ModelPath = samplePath, SourceYUp = !samplePath.StartsWith("builtin:", StringComparison.OrdinalIgnoreCase) }, 1);
        }
        return sample!;
    }
    public void Pause()
    {
        Player?.Pause();
    }
    public void Stop()
    {
        if (Player is not null)
        {
            Player.ProgressChanged -= Refresh;
            Player.Dispose();
            Player = null;
        }
        Refresh();
    }
    public void Advance()
    {
        if (!double.TryParse(view.InternalTestStepSecondsInput.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double seconds) || !double.IsFinite(seconds) || seconds <= 0)
        {
            throw new ArgumentException("Enter a positive finite time step in seconds.");
        }
        if (Player is null || Player.State is ControlInternalPathPlaybackState.Completed or ControlInternalPathPlaybackState.Faulted)
        {
            Restart();
        }
        Player!.Pause();
        Player.AdvanceTime(seconds);
    }
    public void ChooseSample()
    {
        var dialog = new OpenFileDialog { Filter = "3D assets (*.obj;*.glb)|*.obj;*.glb" };
        if (dialog.ShowDialog() == true)
        {
            Stop();
            if (sample is not null)
            {
                editor!.PreviewWorld.Models.Remove(sample.InstanceId);
                sample = null;
            }
            samplePath = dialog.FileName;
            editor!.Controller.RefreshTraveler();
            view.InternalTestStatus.Text = "Sample: " + System.IO.Path.GetFileName(samplePath);
        }
    }
    private void Refresh()
    {
        view.InternalTestStatus.Text = Player is null ? "Stopped" : $"{Player.State}: {Player.CurrentStep?.Name} | elapsed {Player.ElapsedSeconds:0.00}s | remaining {Player.RemainingSeconds:0.00}s";
        if (Player?.LastError is not null)
        {
            view.InternalTestStatus.Text += " | " + Player.LastError.Message;
        }
    }
    public void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.IO.IOException or System.Text.Json.JsonException)
        {
            view.InternalTestStatus.Text = error.Message;
        }
    }
    public void Dispose()
    {
        if (editor is not null)
        {
            editor.Controller.Invalidating -= Invalidate;
        }
        Stop();
    }
}
