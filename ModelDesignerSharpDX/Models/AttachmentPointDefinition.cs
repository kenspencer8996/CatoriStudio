using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ModelDesignerSharpDX.Models;

// Coordinates are feet, Z-up, in the owning model's local coordinate system.
// Names are display labels; marker WPF identifiers must use the immutable ID.
public sealed class AttachmentPointDefinition : INotifyPropertyChanged
{
    private Guid id = Guid.NewGuid();
    private string name = "AttachmentPoint";
    private string description = "";
    private string? compatibilityCategory;
    private AttachmentPointType type = AttachmentPointType.Both;
    private double x;
    private double y;
    private double z;
    private double rotationX;
    private double rotationY;
    private double rotationZ;
    internal AttachmentPointCollection? Owner { get; set; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public Guid Id
    {
        get => id;
        init
        {
            if (value == Guid.Empty)
            {
                throw new ArgumentException("Attachment point IDs must be nonempty.");
            }
            id = value;
        }
    }

    public string Name
    {
        get => name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("An attachment point name is required.");
            }
            Set(ref name, value);
        }
    }

    public string Description
    {
        get => description;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref description, value);
        }
    }

    public AttachmentPointType Type
    {
        get => type;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Use Source, Target or Both.");
            }
            Set(ref type, value);
        }
    }

    public string? CompatibilityCategory
    {
        get => compatibilityCategory;
        set => Set(ref compatibilityCategory, value);
    }

    public double X
    {
        get => x;
        set => SetFinite(ref x, value);
    }

    public double Y
    {
        get => y;
        set => SetFinite(ref y, value);
    }

    public double Z
    {
        get => z;
        set => SetFinite(ref z, value);
    }

    // Degrees, applied about local X, then Y, then Z (matching Studio).
    public double RotationX
    {
        get => rotationX;
        set => SetFinite(ref rotationX, value);
    }

    public double RotationY
    {
        get => rotationY;
        set => SetFinite(ref rotationY, value);
    }

    public double RotationZ
    {
        get => rotationZ;
        set => SetFinite(ref rotationZ, value);
    }

    private void SetFinite(ref double field, double value, [CallerMemberName] string? property = null)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Attachment coordinates and rotations must be finite.");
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
