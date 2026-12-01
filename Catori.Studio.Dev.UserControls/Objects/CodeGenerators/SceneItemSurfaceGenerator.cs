namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class SceneItemSurfaceGenerator
{
    public static string Prepare(string canvasTemplate, string canvasName, IEnumerable<ViewDesignerUserControls.ViewModels.SceneGeometryViewModel>? shelves = null)
    {
        string surface = canvasName + "DroppedItems";
        string target = "ctrls:ItemDropTarget.Surface=\"{Binding ElementName=" + surface + "}\" ";
        int canvas = canvasTemplate.IndexOf("<Canvas ", StringComparison.Ordinal);
        if (canvas < 0 || !canvasTemplate.Contains("{{SceneContent}}", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The scene canvas template must contain a Canvas and SceneContent placeholder.");
        }
        string shelfGeometry = ShelfDropGeometryGenerator.Render(shelves ?? []);
        return canvasTemplate.Insert(canvas + "<Canvas ".Length, target)
            .Replace("{{SceneContent}}", "{{SceneContent}}" + Environment.NewLine
                + "<ctrls:ItemSceneSurface x:Name=\"" + surface
                + "\" Width=\"{Binding ActualWidth, ElementName=" + canvasName
                + "}\" Height=\"{Binding ActualHeight, ElementName=" + canvasName
                + "}\" Panel.ZIndex=\"9999\">" + Environment.NewLine + shelfGeometry
                + Environment.NewLine + "</ctrls:ItemSceneSurface>", StringComparison.Ordinal);
    }
}
