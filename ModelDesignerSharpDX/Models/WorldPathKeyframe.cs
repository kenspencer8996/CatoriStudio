using System.ComponentModel;
using System.Runtime.CompilerServices;
namespace ModelDesignerSharpDX.Models;
public sealed class WorldPathKeyframe : INotifyPropertyChanged
{

    public event PropertyChangedEventHandler? PropertyChanged;
    private IReadOnlyList<string> availableActions = Array.Empty<string>();
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<string> AvailableActions { get => availableActions; set => Set(ref availableActions, value); }
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid AvailableActionsTarget { get; set; }
    private double percent;
    private double angle;
    private double duration;
    private string action = "StartEngine1";
    public double PositionPercent
    {
        get => percent;
        set
        {
            Validate(value, 0, 100);
            Set(ref percent, value);
        }
    }
    [System.Text.Json.Serialization.JsonConverter(typeof(LegacyControlActionConverter))]
    public string Action
    {
        get => action;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            Set(ref action, value);
        }
    }
    private string parametersJson = "";
    private Guid targetInstanceId;
    private Guid? startPathId;
    public Guid? StartPathId
    {
        get => startPathId;
        set => Set(ref startPathId, value);
    }
    private Guid? automaticOwnerInstanceId;
    public string ParametersJson
    {
        get => parametersJson;
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                using var document = System.Text.Json.JsonDocument.Parse(value);
                if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object)
                {
                    throw new ArgumentException("Parameters must be a JSON object.");
                }
            }
            Set(ref parametersJson, value);
        }
    }
    public Guid TargetInstanceId
    {
        get => targetInstanceId;
        set => Set(ref targetInstanceId, value);
    }
    public Guid? AutomaticOwnerInstanceId
    {
        get => automaticOwnerInstanceId;
        set => Set(ref automaticOwnerInstanceId, value);
    }
    [System.Text.Json.Serialization.JsonIgnore]
    public string Json => CatoriInterfaces.KeyframeCommands.Pack(Action, Angle, Duration,
        Action == Services.WorldPathStartAction.Name ? Services.WorldPathStartAction.Parameters(StartPathId) : ParametersJson);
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
