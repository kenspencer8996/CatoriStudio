using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
namespace ModelDesignerSharpDX.Models;
public sealed class WorldPathDefinition : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    [System.Text.Json.Serialization.JsonRequired]
    public Guid PathId {
        get;
        set;
    } = Guid.NewGuid();
    public Guid? OwnerInstanceId
    {
        get;
        set;
    }
    // Optional authoring provenance; these remain ordinary editable Studio paths.
    public Guid? StreetInstanceId
    {
        get;
        set;
    }
    public string StreetPathKey
    {
        get;
        set;
    } = "";
    public string StreetGeneratedFingerprint
    {
        get;
        set;
    } = "";
    private Guid? nextPathId;
    public Guid? NextPathId { get => nextPathId; set => Set(ref nextPathId, value == Guid.Empty ? null : value); }
    private WorldPathRouteSet? routeSet;
    public WorldPathRouteSet? RouteSet { get => routeSet; set => Set(ref routeSet, value); }
    private int routeSetNextIndex;
    public int RouteSetNextIndex { get => routeSetNextIndex; set => Set(ref routeSetNextIndex, Math.Max(0, value)); }
    public bool IsPause
    {
        get;
        set;
    }
    public double PauseDirectionX
    {
        get;
        set;
    } = 1;
    public double PauseDirectionY
    {
        get;
        set;
    }
    public double PauseDirectionZ
    {
        get;
        set;
    }
    public ModelDesignerSharpDX.InternalPaths.ControlInternalPathTraversal? InternalTraversal {
        get;
        set;
    }
    public ModelDesignerSharpDX.InternalPaths.WorldPathControlConnection? StartConnection {
        get;
        set;
    }
    public ModelDesignerSharpDX.InternalPaths.WorldPathControlConnection? EndConnection {
        get;
        set;
    }
    public bool AutoNameFromControl
    {
        get;
        set;
    }
    private Guid actionTargetInstanceId;
    public Guid ActionTargetInstanceId
    {
        get => actionTargetInstanceId;
        set => Set(ref actionTargetInstanceId, value);
    }
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid EffectiveActionTargetInstanceId => ActionTargetInstanceId == Guid.Empty ? TargetInstanceId : ActionTargetInstanceId;
    private string name = "3D path";
    private string color = "DeepSkyBlue";
    private Guid targetInstanceId;
    private double seconds = 10;
    private bool alignToPath = true;
    public ObservableCollection<WorldPathPoint> Points {
        get;
        set;
    } = new();
    public ObservableCollection<WorldPathKeyframe> Keyframes {
        get;
        set;
    } = new();
    public string Name
    {
        get => name;
        set => Set(ref name, value);
    }
    public string Color
    {
        get => color;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Choose a path color or enter a color name or #RRGGBB.");
            }
            try
            {
                _ = System.Windows.Media.ColorConverter.ConvertFromString(value);
            }
            catch (Exception exception) when (exception is FormatException or NotSupportedException or ArgumentException)
            {
                throw new ArgumentException("Enter a valid path color name or #RRGGBB.", nameof(value), exception);
            }
            Set(ref color, value);
        }
    }

    public Guid TargetInstanceId
    {
        get => targetInstanceId;
        set => Set(ref targetInstanceId, value);
    }
    public double Seconds
    {
        get => seconds;
        set
        {
            if (!double.IsFinite(value) || value <= 0 || value > 86400)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Duration must be between 0 and 86400 seconds.");
            }
            Set(ref seconds, value);
        }
    }
    public bool AlignToPath
    {
        get => alignToPath;
        set => Set(ref alignToPath, value);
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

