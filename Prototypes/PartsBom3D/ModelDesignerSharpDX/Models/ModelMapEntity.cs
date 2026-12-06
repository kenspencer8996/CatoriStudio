using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ModelDesignerSharpDX.Models;

public sealed class ModelMapEntity : INotifyPropertyChanged
{
    private string animationName = "";
    private string actionName = "";
    public event PropertyChangedEventHandler? PropertyChanged;

    public string AnimationName
    {
        get => animationName;
        set => Set(ref animationName, value);
    }

    public string ActionName
    {
        get => actionName;
        set => Set(ref actionName, value);
    }

    private void Set(ref string field, string value, [CallerMemberName] string? property = null)
    {
        if (field != value)
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        }
    }
}
