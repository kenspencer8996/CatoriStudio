using System.Collections.ObjectModel;
using System.Windows.Controls;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathActionEditorController
{
    private readonly ControlInternalPathActionEditorUC view;
    private ControlInternalPathSequence? sequence;
    private ControlInternalPathStep? step;
    private ObservableCollection<ControlInternalPathEventBinding>? Bindings => view.SequenceEventScopeCheck.IsChecked == true ? sequence?.Events : step?.Events;
    public ControlInternalPathActionEditorController(ControlInternalPathActionEditorUC view)
    {
        this.view = view;
    }
    public void Bind(ControlInternalPathSequence? sequence, ControlInternalPathStep? step, IReadOnlyList<string> actions)
    {
        this.sequence = sequence;
        this.step = step;
        view.InternalBindingActionSelector.ItemsSource = actions;
        view.InternalBindingActionSelector.SelectedIndex = actions.Count > 0 ? 0 : -1;
        view.InternalFrameActionColumn.ItemsSource = actions;
        Refresh();
    }
    public void Refresh()
    {
        view.InternalEventBindingsGrid.ItemsSource = Bindings;
        view.InternalEventKindColumn.ItemsSource = ControlInternalPathActions.Kinds(view.SequenceEventScopeCheck.IsChecked == true ? null : step);
        view.InternalStepKeyframesGrid.ItemsSource = step?.Keyframes;
    }
    public void AddEvent()
    {
        var bindings = Bindings ?? throw new InvalidOperationException("Choose a sequence or step first.");
        var action = view.InternalBindingActionSelector.SelectedItem as string ?? throw new InvalidOperationException("Choose a control action.");
        bindings.Add(new ControlInternalPathEventBinding { Kind = ControlInternalPathActions.Kinds(view.SequenceEventScopeCheck.IsChecked == true ? null : step)[0], ActionJson = action });
    }
    public void DeleteEvent()
    {
        if (view.InternalEventBindingsGrid.SelectedItem is ControlInternalPathEventBinding binding)
        {
            Bindings?.Remove(binding);
        }
    }
    public void AddFrame()
    {
        var selected = step ?? throw new InvalidOperationException("Choose a step first.");
        var action = view.InternalBindingActionSelector.SelectedItem as string ?? throw new InvalidOperationException("Choose a control action.");
        selected.Keyframes.Add(new WorldPathKeyframe { PositionPercent = 50, Action = action });
    }
    public void DeleteFrame()
    {
        if (view.InternalStepKeyframesGrid.SelectedItem is WorldPathKeyframe frame)
        {
            step?.Keyframes.Remove(frame);
        }
    }
    public void Commit()
    {
        foreach (var grid in new[] { view.InternalEventBindingsGrid, view.InternalStepKeyframesGrid })
        {
            if (!grid.CommitEdit(DataGridEditingUnit.Cell, true) || !grid.CommitEdit(DataGridEditingUnit.Row, true))
            {
                throw new ArgumentException("Correct invalid event or keyframe values before continuing.");
            }
        }
    }
    public void Run(Action action)
    {
        try
        {
            Commit();
            action();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.Text.Json.JsonException)
        {
            view.InternalActionEditorStatus.Text = error.Message;
        }
    }
}
