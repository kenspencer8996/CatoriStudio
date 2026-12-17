using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class WorldPlaybackRoutesController
{
    private readonly WorldPlaybackRoutesWindow view;
    public IReadOnlyList<WorldPlaybackRouteChoice> Choices { get; }
    public IReadOnlyList<WorldPathDefinition>? SelectedPaths { get; private set; }

    public WorldPlaybackRoutesController(WorldPlaybackRoutesWindow view, IReadOnlyList<WorldPlaybackRouteChoice> choices)
    {
        this.view = view;
        Choices = choices;
    }

    public void Start()
    {
        if (Choices.Any(choice => choice.SelectedPath is null || !choice.Paths.Contains(choice.SelectedPath)))
        {
            view.PlaybackChoiceStatus.Text = "Choose an available start path for every model.";
            return;
        }
        SelectedPaths = Choices.Select(choice => choice.SelectedPath!).ToArray();
        view.DialogResult = true;
    }

    public void Cancel()
    {
        view.Close();
    }
}
