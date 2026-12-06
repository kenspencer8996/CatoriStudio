using System.Windows.Controls;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathSequenceEditorController
{
    private readonly ControlInternalPathSequenceEditorUC view;
    private ControlInternalPathDefinition? definition;
    private ControlInternalPathEditorController? editor;
    public ControlInternalPathSequence? Selected => view.InternalSequenceSelector.SelectedItem as ControlInternalPathSequence;
    public ControlInternalPathSequenceEditorController(ControlInternalPathSequenceEditorUC view)
    {
        this.view = view;
    }
    public void Bind(ControlInternalPathDefinition definition, ControlInternalPathEditorController editor)
    {
        this.definition = definition;
        this.editor = editor;
        view.InternalSequenceSelector.ItemsSource = definition.Sequences;
        view.InternalSequenceSelector.SelectedItem = definition.Sequences.FirstOrDefault();
        RefreshPaths();
        Select();
    }
    public void Select()
    {
        view.InternalSequenceNameInput.DataContext = Selected;
        view.InternalSequenceStepsGrid.ItemsSource = Selected?.Steps;
        RefreshActions();
        view.InternalConnectionsStatus.Text = Selected?.Entrance is null ? "No external connections designated." : Selected.Entrance.Name + " / " + Selected.Exit?.Name;
    }
    public void DesignateConnections()
    {
        Commit();
        var sequence = Selected ?? throw new InvalidOperationException("Choose a sequence.");
        ControlInternalPathConnections.Designate(editor!.Capture(), sequence);
        view.InternalConnectionsStatus.Text = sequence.Entrance!.Name + " / " + sequence.Exit!.Name;
    }
    public void RefreshActions()
    {
        view.InternalActionEditor.Controller.Bind(Selected, view.InternalSequenceStepsGrid.SelectedItem as ControlInternalPathStep, editor?.GetActions() ?? Array.Empty<string>());
    }
    public void RefreshPaths()
    {
        if (editor?.Owner is not null)
        {
            view.InternalStepPathColumn.ItemsSource = editor.Capture().Paths;
        }
    }
    public void AddSequence()
    {
        var document = definition ?? throw new InvalidOperationException("Load a control first.");
        var sequence = new ControlInternalPathSequence { Name = "Sequence " + (document.Sequences.Count + 1) };
        document.Sequences.Add(sequence);
        view.InternalSequenceSelector.SelectedItem = sequence;
    }
    public void DeleteSequence()
    {
        if (Selected is { } selected)
        {
            definition!.Sequences.Remove(selected);
            view.InternalSequenceSelector.SelectedItem = definition.Sequences.FirstOrDefault();
        }
    }
    public void AddMovement()
    {
        AddStep(new ControlInternalPathStep { Name = "Movement", Kind = ControlInternalPathStepKind.Movement, PathId = editor?.SelectedLocalPathId ?? editor?.Capture().Paths.FirstOrDefault()?.PathId ?? Guid.Empty, Seconds = editor?.SelectedPathSeconds ?? 2 });
    }
    public void AddPause()
    {
        if (Selected is null || Selected.Steps.Count == 0)
        {
            throw new InvalidOperationException("Add a movement step first, then Add pause to wait at its endpoint. Set the pause duration in Seconds.");
        }
        AddStep(new ControlInternalPathStep { Name = "Pause", Kind = ControlInternalPathStepKind.Pause, Seconds = 5 });
    }
    private void AddStep(ControlInternalPathStep step)
    {
        if (Selected is null)
        {
            AddSequence();
        }
        Selected!.Steps.Add(step);
        view.InternalSequenceStepsGrid.SelectedItem = step;
    }
    public void DeleteStep()
    {
        Commit();
        if (view.InternalSequenceStepsGrid.SelectedItem is ControlInternalPathStep step)
        {
            Selected?.Steps.Remove(step);
        }
    }
    public void MoveStep(int direction)
    {
        Commit();
        if (Selected is { } sequence && view.InternalSequenceStepsGrid.SelectedItem is ControlInternalPathStep step)
        {
            int index = sequence.Steps.IndexOf(step);
            int target = index + direction;
            if (target >= 0 && target < sequence.Steps.Count)
            {
                sequence.Steps.Move(index, target);
            }
        }
    }
    public void Commit()
    {
        view.InternalActionEditor.Controller.Commit();
        view.InternalSequenceStepsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        view.InternalSequenceStepsGrid.CommitEdit(DataGridEditingUnit.Row, true);
        view.InternalSequenceNameInput.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
    }
    public void Validate()
    {
        Commit();
        var sequence = Selected ?? throw new InvalidOperationException("Add a sequence first.");
        var owner = editor?.Owner ?? throw new InvalidOperationException("Load a control first.");
        var plan = ControlInternalPathCompiler.Compile(editor!.Capture(), sequence.SequenceId, owner.InstanceId, Guid.Empty);
        view.InternalSequenceStatus.Text = $"Valid: {plan.Count} connected steps, {plan.Sum(step => step.Path.Seconds):0.###} seconds.";
    }
    public void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.Text.Json.JsonException)
        {
            view.InternalSequenceStatus.Text = error.Message;
        }
    }
}
