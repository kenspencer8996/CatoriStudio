using System.ComponentModel;
using System.Runtime.CompilerServices;
namespace ModelDesignerSharpDX.Models;
public sealed class WorldPathKeyframe : INotifyPropertyChanged
{
    public static ControlAction[] AvailableActions { get; } = Enum.GetValues<ControlAction>();
    public event PropertyChangedEventHandler? PropertyChanged;
    private double percent;
    private double angle;
    private double duration;
    private ControlAction action;
    public double PositionPercent
    {
        get => percent;
        set
        {
            Validate(value, 0, 100);
            Set(ref percent, value);
        }
    }
    public ControlAction Action
    {
        get => action;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            Set(ref action, value);
        }
    }
    public double Angle
    {
        get => angle;
        set
        {
            Validate(value, -360, 360);
            Set(ref angle, value);
        }
    }
    public double Duration
    {
        get => duration;
        set
        {
            Validate(value, 0, 3600);
            Set(ref duration, value);
        }
    }
    private static void Validate(double value, double lower, double upper)
    {
        if (!double.IsFinite(value) || value < lower || value > upper)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }
    }
    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
