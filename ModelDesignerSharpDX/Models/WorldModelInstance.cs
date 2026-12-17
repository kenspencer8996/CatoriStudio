using System.ComponentModel;
using System.Runtime.CompilerServices;
namespace ModelDesignerSharpDX.Models;

public sealed class WorldModelInstance : INotifyPropertyChanged
{
    private AttachmentPointCollection attachmentPoints = new();

    public WorldModelInstance()
    {
        attachmentPoints.Owner = this;
        attachmentPoints.Changed += AttachmentPointsChanged;
    }

    public AttachmentPointCollection AttachmentPoints
    {
        get => attachmentPoints;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(attachmentPoints, value))
            {
                return;
            }
            if (value.Owner is not null)
            {
                throw new ArgumentException("Models require independent attachment point collections.");
            }
            attachmentPoints.Changed -= AttachmentPointsChanged;
            attachmentPoints.Owner = null;
            attachmentPoints = value;
            attachmentPoints.Owner = this;
            attachmentPoints.Changed += AttachmentPointsChanged;
            AttachmentPointsChanged();
        }
    }

    private void AttachmentPointsChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AttachmentPoints)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public Guid InstanceId { get; set; } = Guid.NewGuid();
    public Guid PartKey { get; set; }
    public Guid PartRootInstanceId { get; set; }
    public Guid PartInstanceKey { get; set; }
    public Guid ParentInstanceId { get; set; }
    public double[] AttachmentTransform { get; set; } = Array.Empty<double>();
    public string ModelPath { get; set; } = "";
    public bool SourceYUp { get; set; } = true;
    private string internalPathDefinitionJson = "";
    public string InternalPathDefinitionJson
    {
        get => internalPathDefinitionJson;
        set => Set(ref internalPathDefinitionJson, value);
    }
    private bool isAvatar;
    public bool IsAvatar
    {
        get => isAvatar;
        set => Set(ref isAvatar, value);
    }
    private string name = "Model";
    private bool isVisible = true;
    public string Name
    {
        get => name;
        set => Set(ref name, value);
    }
    public bool IsVisible
    {
        get => isVisible;
        set => Set(ref isVisible, value);
    }
    private double x;
    public double X
    {
        get => x;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Transforms must be finite; scale must be positive.");
            }
            Set(ref x, value);
        }
    }

    private double y;
    public double Y
    {
        get => y;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Transforms must be finite; scale must be positive.");
            }
            Set(ref y, value);
        }
    }

    private double z;
    public double Z
    {
        get => z;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Transforms must be finite; scale must be positive.");
            }
            Set(ref z, value);
        }
    }

    private double rotationX;
    public double RotationX
    {
        get => rotationX;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Transforms must be finite; scale must be positive.");
            }
            Set(ref rotationX, value);
        }
    }

    private double rotationY;
    public double RotationY
    {
        get => rotationY;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Transforms must be finite; scale must be positive.");
            }
            Set(ref rotationY, value);
        }
    }

    private double rotationZ;
    public double RotationZ
    {
        get => rotationZ;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Transforms must be finite; scale must be positive.");
            }
            Set(ref rotationZ, value);
        }
    }

    private double scaleX = 1;
    public double ScaleX
    {
        get => scaleX;
        set
        {
            if (!double.IsFinite(value) || value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Transforms must be finite; scale must be positive.");
            }
            Set(ref scaleX, value);
        }
    }

    private double scaleY = 1;
    public double ScaleY
    {
        get => scaleY;
        set
        {
            if (!double.IsFinite(value) || value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Transforms must be finite; scale must be positive.");
            }
            Set(ref scaleY, value);
        }
    }

    private double scaleZ = 1;
    public double ScaleZ
    {
        get => scaleZ;
        set
        {
            if (!double.IsFinite(value) || value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Transforms must be finite; scale must be positive.");
            }
            Set(ref scaleZ, value);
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
