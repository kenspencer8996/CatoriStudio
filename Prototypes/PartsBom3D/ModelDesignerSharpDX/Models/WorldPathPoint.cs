using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows.Media.Media3D;
namespace ModelDesignerSharpDX.Models;
public sealed class WorldPathPoint : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private double x;
    private double y;
    private double z;
    public double X
    {
        get => x;
        set => Set(ref x, value);
    }
    public double Y
    {
        get => y;
        set => Set(ref y, value);
    }
    public double Z
    {
        get => z;
        set => Set(ref z, value);
    }
    [JsonIgnore]
    public Point3D Position => new(X, Y, Z);
    private void Set(ref double field, double value, [CallerMemberName] string? name = null)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Path coordinates must be finite.");
        }
        if (field != value)
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
