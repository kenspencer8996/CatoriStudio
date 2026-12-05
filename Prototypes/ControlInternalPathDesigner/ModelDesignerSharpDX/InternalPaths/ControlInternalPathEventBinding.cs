using System.ComponentModel;
using CatoriInterfaces;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathEventBinding : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    [System.Text.Json.Serialization.JsonRequired]
    public Guid BindingId {
        get;
        set;
    } = Guid.NewGuid();
    private ControlInternalPathEventKind kind;
    private string actionJson = "ShowObject";
    public ControlInternalPathEventKind Kind
    {
        get => kind;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentException("Choose a valid sequence event.");
            }
            kind = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Kind)));
        }
    }
    public string ActionJson
    {
        get => actionJson;
        set
        {
            _ = KeyframeCommands.Read(value);
            actionJson = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionJson)));
        }
    }
}
