using System.ComponentModel;
using System.Runtime.CompilerServices;
namespace ModelDesignerSharpDX.Controls;
public sealed class RobotPose : INotifyPropertyChanged
{
    private double baseAngle;
    private double shoulder = -25;
    private double elbow = 55;
    private double wrist;
    private double gripper = .35;
    public event PropertyChangedEventHandler? PropertyChanged;
    public double Base { get => baseAngle; set => Set(ref baseAngle, value, -180, 180); }
    public double Shoulder { get => shoulder; set => Set(ref shoulder, value, -85, 85); }
    public double Elbow { get => elbow; set => Set(ref elbow, value, -135, 135); }
    public double Wrist { get => wrist; set => Set(ref wrist, value, -180, 180); }
    public double Gripper { get => gripper; set => Set(ref gripper, value, 0, 1); }
    private void Set(ref double field, double value, double minimum, double maximum, [CallerMemberName] string? name = null)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }
        value = Math.Clamp(value, minimum, maximum);
        if (field == value)
        {
            return;
        }
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
    public void Reset()
    {
        Base = 0;
        Shoulder = -25;
        Elbow = 55;
        Wrist = 0;
        Gripper = .35;
    }
}
