using System.ComponentModel;
using System.Text.Json.Nodes;

namespace Catori.Studio.Dev.UserControls.Views;

public sealed class KeyframeControlActionProperties : INotifyPropertyChanged
{
    public JsonObject Node { get; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public KeyframeControlActionProperties(JsonObject node)
    {
        Node = node;
    }

    public string ControlName
    {
        get => Node["ControlName"]?.GetValue<string>() ?? "";
        set
        {
            Node["ControlName"] = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ControlName)));
        }
    }

    public string ActionJson
    {
        get => Node["ActionJson"]?.GetValue<string>() ?? "";
        set
        {
            Node["ActionJson"] = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActionJson)));
        }
    }
}
