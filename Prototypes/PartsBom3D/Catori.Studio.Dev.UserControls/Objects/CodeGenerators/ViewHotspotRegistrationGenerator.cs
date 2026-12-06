using System.Text;
using System.Text.Json;
using Catori.Studio.Dev.Data;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class ViewHotspotRegistrationGenerator
{
    public static (string View, string Controller) Render(IEnumerable<SceneGeometryViewModel> hotspots,
        string controllerName, string canvasName, Func<SceneGeometryViewModel, string> controlName)
    {
        var output = new StringBuilder();
        var controller = new StringBuilder();
        var views = new ViewRepository().GetAll();
        foreach (var hotspot in hotspots.Where(item => !GeometryGenerationEligibility.IsUndrawnHotspot(item)))
        {
            var properties = SceneControlPropertiesSerializer.Deserialize(hotspot.MetadataJson);
            string? action = properties.GetProperty("ActionType");
            if (action != "4" && !string.Equals(action, "OpenWindow", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            string? target = properties.GetProperty("Target");
            var destination = views.FirstOrDefault(view =>
                string.Equals(target, view.ViewName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(target, view.ViewName + "View", StringComparison.OrdinalIgnoreCase)
                || string.Equals(target, "CatoriApp.Game.Views." + view.ViewName + "." + view.ViewName + "View", StringComparison.OrdinalIgnoreCase));
            if (destination == null)
            {
                continue;
            }
            string name = controlName(hotspot);
            string destinationType = "CatoriApp.Game.Views." + destination.ViewName + "." + destination.ViewName + "View";
            string targetLiteral = JsonSerializer.Serialize(destinationType);
            output.AppendLine($"_view.{name}.Cursor = System.Windows.Input.Cursors.Hand;");
            output.AppendLine($"_view.{name}.MouseLeftButtonUp += (_, e) =>");
            output.AppendLine("{");
            output.AppendLine($"    TravelerNavigation.Open({targetLiteral}, _view);");
            output.AppendLine("    e.Handled = true;");
            output.AppendLine("};");
            string dropTarget = $"new {controllerName}DropTarget(_view.{name}, _view.{canvasName}, {destination.ViewId}L, (_, traveler) =>\n"
                + "{\n"
                + "    if (traveler is CatoriUCLibrary.Views.PersonUC person)\n"
                + "    {\n"
                + $"        TravelerNavigation.Open({targetLiteral}, _view, person);\n"
                + "    }\n"
                + "}, element => element is CatoriUCLibrary.Views.PersonUC)";
            output.AppendLine($"_dragManagers[Array.IndexOf(_scenes, _view.{canvasName})].RegisterDropTarget({dropTarget});");
            controller.AppendLine($"navigation.RegisterDropTarget(_view.{name}, {dropTarget});");
        }
        return (output.ToString(), controller.ToString());
    }
}
