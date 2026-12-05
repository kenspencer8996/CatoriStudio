using System.Collections.ObjectModel;
using ModelDesignerSharpDX.Models;
using System.ComponentModel;
using System.Runtime.CompilerServices;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathStep : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    [System.Text.Json.Serialization.JsonRequired]
    public Guid StepId
    {
        get;
        set;
    } = Guid.NewGuid();
    public ObservableCollection<ControlInternalPathEventBinding> Events {
        get;
        set;
    } = new();
    public ObservableCollection<WorldPathKeyframe> Keyframes {
        get;
        set;
    } = new();
    private string name = "Movement";
    private ControlInternalPathStepKind kind;
    private Guid pathId;
    private double seconds = 2;
    public static ControlInternalPathStepKind[] AvailableKinds { get; } = Enum.GetValues<ControlInternalPathStepKind>();
    public string Name
    {
        get => name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Enter a step name.");
            }
            Set(ref name, value);
        }
    }
    public ControlInternalPathStepKind Kind
    {
        get => kind;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentException("Choose a valid step type.");
            }
            Set(ref kind, value);
        }
    }
    public Guid PathId
    {
        get => pathId;
        set => Set(ref pathId, value);
    }
    public double Seconds
    {
        get => seconds;
        set
        {
            if (!double.IsFinite(value) || value <= 0 || value > 86400)
            {
                throw new ArgumentException("Step duration must be greater than zero and at most 86,400 seconds.");
            }
            Set(ref seconds, value);
        }
    }
    private void Set<T>(ref T field, T value, [CallerMemberName] string? property = null)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        }
    }
}
