using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ModelDesignerSharpDX.Models;

public sealed class WorldPlaybackRouteChoice : INotifyPropertyChanged
{
    private WorldPathDefinition? selectedPath;
    public string ModelName { get; }
    public IReadOnlyList<WorldPathDefinition> Paths { get; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public WorldPathDefinition? SelectedPath
    {
        get => selectedPath;
        set
        {
            selectedPath = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedPath)));
        }
    }

    public WorldPlaybackRouteChoice(string modelName, IReadOnlyList<WorldPathDefinition> paths, WorldPathDefinition? preferred)
    {
        ModelName = modelName;
        Paths = paths;
        SelectedPath = paths.Contains(preferred!) ? preferred : paths.FirstOrDefault();
    }
}
