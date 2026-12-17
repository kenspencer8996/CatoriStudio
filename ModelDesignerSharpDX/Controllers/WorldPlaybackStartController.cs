using System.Windows;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class WorldPlaybackStartController
{
    private readonly ModelWorldSharpDXUC view;

    public WorldPlaybackStartController(ModelWorldSharpDXUC view)
    {
        this.view = view;
    }

    public bool Start(bool all)
    {
        try
        {
            view.CommitPathEdits();
            var available = view.Paths.Items.ToArray();
            var requested = all ? available : new[] { view.SelectedWorldPath ?? throw new InvalidOperationException("Select a path first.") };
            if (!all && requested[0].TargetInstanceId == Guid.Empty)
            {
                throw new InvalidOperationException("Assign a model to path '" + requested[0].Name + "' first.");
            }
            IReadOnlyList<WorldPathDefinition> roots = WorldPlaybackSelection.Roots(requested, available);
            var groups = roots.GroupBy(path => path.TargetInstanceId).ToArray();
            if (groups.Any(group => group.Count() > 1))
            {
                if (!view.IsEditing)
                {
                    throw new InvalidOperationException("Choose a single start route per model before playback.");
                }
                var choices = groups.Select(group => new WorldPlaybackRouteChoice(view.Models.GetControl(group.Key).Definition.Name, group.ToArray(), view.SelectedWorldPath)).ToArray();
                var dialog = new WorldPlaybackRoutesWindow(choices) { Owner = Window.GetWindow(view) };
                if (dialog.ShowDialog() != true)
                {
                    view.WorldStatusText.Text = "Playback canceled; existing routes are unchanged.";
                    return false;
                }
                roots = dialog.Controller.SelectedPaths!;
            }
            try
            {
                view.BeginPlaybackInput();
                view.Playback.PlayAll(roots);
            }
            finally
            {
                view.EndPlaybackInput();
            }
            view.WorldStatusText.Text = "Playing " + string.Join(", ", roots.Select(path => path.Name));
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.IO.IOException or System.Text.Json.JsonException)
        {
            view.WorldStatusText.Text = "Playback: " + error.Message;
            return false;
        }
    }
}
