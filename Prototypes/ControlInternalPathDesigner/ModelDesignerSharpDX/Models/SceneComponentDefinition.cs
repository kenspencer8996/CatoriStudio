using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ModelDesignerSharpDX.Models;

public sealed class SceneComponentDefinition : INotifyPropertyChanged
{
    private string name = "";
    private string variant = "CheckIn";
    private double width = 1;
    private double depth = 1;
    private double height = 1;
    private double x;
    private double y;
    private double z;
    private double rotation;
    private double scale = 1;
    private int levels = 4;
    private Guid? parentId;
    private int level;
    private string destination = "Mountains";
    private decimal cost = 25;
    public string Destination
    {
        get => destination;
        set => Set(ref destination, value);
    }
    public decimal Cost
    {
        get => cost;
        set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Ticket cost cannot be negative.");
            }
            Set(ref cost, value);
        }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    public Guid Id { get; set; } = Guid.NewGuid();
    public SceneComponentKind Kind { get; set; }
    public string ModelPath { get; set; } = "";
    public bool SourceYUp { get; set; } = true;
    public string Name
    {
        get => name;
        set => Set(ref name, value);
    }
    public string Variant
    {
        get => variant;
        set => Set(ref variant, value);
    }
    public double Width
    {
        get => width;
        set => Positive(ref width, value);
    }
    public double Depth
    {
        get => depth;
        set => Positive(ref depth, value);
    }
    public double Height
    {
        get => height;
        set => Positive(ref height, value);
    }
    public double X
    {
        get => x;
        set => Number(ref x, value);
    }
    public double Y
    {
        get => y;
        set => Number(ref y, value);
    }
    public double Z
    {
        get => z;
        set => Number(ref z, value);
    }
    public double Rotation
    {
        get => rotation;
        set => Number(ref rotation, value);
    }
    public double Scale
    {
        get => scale;
        set => Positive(ref scale, value);
    }
    public int Levels
    {
        get => levels;
        set
        {
            if (value < 2 || value > 12)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Shelf levels must be between 2 and 12.");
            }
            Set(ref levels, value);
        }
    }
    public Guid? ParentId
    {
        get => parentId;
        set => Set(ref parentId, value);
    }
    public int Level
    {
        get => level;
        set => Set(ref level, value);
    }
    private void Positive(ref double field, double value, [CallerMemberName] string? property = null)
    {
        if (value <= 0 || value > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Dimensions and scale must be positive and at most 1000.");
        }
        Number(ref field, value, property);
    }
    private void Number(ref double field, double value, [CallerMemberName] string? property = null)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Values must be finite.");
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
