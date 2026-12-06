using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
namespace ModelDesignerSharpDX.Models;

public sealed class ActionZone : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public Guid Id { get; set; } = Guid.NewGuid();
    [JsonIgnore]
    public bool HasView => TargetView is not null;
    private Guid actionTargetInstanceId;
    private string actionJson = "";
    public Guid ActionTargetInstanceId
    {
        get => actionTargetInstanceId;
        set => Set(ref actionTargetInstanceId, value);
    }
    public string ActionJson
    {
        get => actionJson;
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                _ = CatoriInterfaces.KeyframeCommands.Read(value);
            }
            Set(ref actionJson, value);
        }
    }
    [JsonIgnore]
    public bool HasAction => ActionTargetInstanceId != Guid.Empty && !string.IsNullOrWhiteSpace(ActionJson);
    private string name = "ActionZone";
    public string Name
    {
        get => name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Enter an ActionZone name.");
            }
            Set(ref name, value);
        }
    }
    private double x1 = 0;
    public double X1
    {
        get => x1;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            Set(ref x1, value);
        }
    }
    private double y1 = 0;
    public double Y1
    {
        get => y1;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            Set(ref y1, value);
        }
    }
    private double x2 = 1;
    public double X2
    {
        get => x2;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            Set(ref x2, value);
        }
    }
    private double y2 = 1;
    public double Y2
    {
        get => y2;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            Set(ref y2, value);
        }
    }
    private double floorZ = 0;
    public double FloorZ
    {
        get => floorZ;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            Set(ref floorZ, value);
        }
    }
    private double height = 3;
    public double Height
    {
        get => height;
        set
        {
            if (!double.IsFinite(value) || value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            Set(ref height, value);
        }
    }
    private bool enabled = true;
    public bool Enabled
    {
        get => enabled;
        set
        {
            Set(ref enabled, value);
        }
    }
    private ActionZoneCamera? targetView = null;
    public ActionZoneCamera? TargetView
    {
        get => targetView;
        set
        {
            Set(ref targetView, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasView)));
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
