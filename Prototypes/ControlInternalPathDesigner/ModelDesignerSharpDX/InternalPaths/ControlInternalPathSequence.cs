using System.Collections.ObjectModel;
using System.ComponentModel;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathSequence : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    [System.Text.Json.Serialization.JsonRequired]
    public Guid SequenceId
    {
        get;
        set;
    } = Guid.NewGuid();
    public ObservableCollection<ControlInternalPathEventBinding> Events {
        get;
        set;
    } = new();
    public ControlInternalPathConnection? Entrance {
        get;
        set;
    }
    public ControlInternalPathConnection? Exit {
        get;
        set;
    }
    private string name = "Internal sequence";
    public string Name
    {
        get => name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Enter a sequence name.");
            }
            if (name != value)
            {
                name = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }
    }
    public ObservableCollection<ControlInternalPathStep> Steps
    {
        get;
        set;
    } = new();
}
