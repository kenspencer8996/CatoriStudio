using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ModelDesignerSharpDX.Models;

public sealed class ModelPlacement : INotifyPropertyChanged
{
    private string name = "";
    private string actionName = "";
    private double x;
    private double y;
    private double z;
    private double rotation;
    private double scale = 1;
    private bool playOnStart;
    public event PropertyChangedEventHandler? PropertyChanged;
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ModelPath { get; set; } = "";
    public string ActionsPath { get; set; } = "";
    public bool SourceYUp { get; set; } = true;
    private bool isAvatar;
    private string walkAction = "Walk";
    public bool IsAvatar
    {
        get => isAvatar;
        set => Set(ref isAvatar, value);
    }
    public string WalkAction
    {
        get => walkAction;
        set => Set(ref walkAction, value);
    }

    public string Name
    {
        get => name;
        set => Set(ref name, value);
    }

    public string ActionName
    {
        get => actionName;
        set => Set(ref actionName, value);
    }

    public bool PlayOnStart
    {
        get => playOnStart;
        set => Set(ref playOnStart, value);
    }

    public double X
    {
        get => x;
        set => SetNumber(ref x, value);
    }

    public double Y
    {
        get => y;
        set => SetNumber(ref y, value);
    }

    public double Z
    {
        get => z;
        set => SetNumber(ref z, value);
    }

    public double Rotation
    {
        get => rotation;
        set => SetNumber(ref rotation, value);
    }

    public double Scale
    {
        get => scale;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Scale must be positive.");
            }
            SetNumber(ref scale, value);
        }
    }

    private void SetNumber(ref double field, double value, [CallerMemberName] string? property = null)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Coordinates must be finite.");
        }
        Set(ref field, value, property);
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
