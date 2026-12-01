using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using CatoriApp.Core.Objects.Production;
using CatoriApp.Game.Objects.AnimationOnPath;
using ViewDesignerTool.Objects.Data;
using System.Globalization;
using System.Security;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public sealed partial class CodeGenerationTemplateRenderer_Controls : CodeGeneratorBase
{
    private readonly GenerationInput _input;
    private readonly Dictionary<SceneGeometryViewModel, string> _names = [];
    private readonly List<string> _resources = [];
    private readonly List<string> _setup = [];
    private readonly List<string> _hotspots = [];
    private readonly List<string> _cleanup = [];
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public CodeGenerationTemplateRenderer_Controls(GenerationInput input)
    {
        try
        {
            _input = input;
            foreach (var item in input.ScreenGeometrys)
                _names.Add(item, "Item" + Identifier(item.ItemName) + "_" + _names.Count);
        }
        catch (Exception ex)
        {

            throw;
        }
    }

    public Dictionary<string, string> Render()
    {
        Dictionary<string, string> output = new Dictionary<string, string>();
        try
        {
            _resources.Clear();
            _setup.Clear();
            _hotspots.Clear();
            _cleanup.Clear();
            string id = Identifier(_input.View.ViewName);
            string view = id + "View";
            string controller = id + "Controller";
            var scenes = _input.Scenes.Where(scene => scene.IsActive).OrderBy(scene => scene.Ordinal).ThenBy(scene => scene.LayoutSceneId).ToList();
            if (_input.Scenes.Count > 0 && scenes.Count == 0)
            {
                throw new InvalidOperationException("This location has no active scenes. Select a scene and enable 'Include scene in generation' before generating.");
            }
            if (_input.ScreenGeometrys.Any(item => item.SceneId.HasValue && !_input.Scenes.Any(scene => scene.LayoutSceneId == item.SceneId)))
                throw new InvalidOperationException("An item belongs to a scene outside this location.");
            var canvasMarkup = new List<string>();
            var canvasNames = new List<string>();
            foreach (var scene in scenes)
            {
                string name = "Scene" + canvasNames.Count;
                canvasNames.Add(name);
                _setup.Add(RenderTemplate("SceneSession", ("sceneName", name)));
                var items = _input.ScreenGeometrys.Where(item => item.SceneId == scene.LayoutSceneId
                    || (!item.SceneId.HasValue && ReferenceEquals(scene, scenes[0]))).ToList();
                var elements = items.Select(item => RenderItem(item, name, items)).ToList();
                canvasMarkup.Add(RenderTemplate("SceneCanvas", ("sceneName", name),
                    ("imagePath", Xml(scene.BackgroundImagePath)), ("elements", string.Join("\n", elements))));
            }
            var tokens = new (string, string)[]
            {
            ("locationIdentifier", id), ("locationTitle", Xml(_input.View.ViewName)),
            ("viewName", view), ("controllerName", controller),
            ("resources", string.Join("\n", _resources)), ("scenes", string.Join("\n", canvasMarkup)),
            ("generationVersion", _input.Version.ToString(CultureInfo.InvariantCulture)),
            ("sceneIds", string.Join(", ", scenes.Select(scene => scene.LayoutSceneId.ToString(CultureInfo.InvariantCulture) + "L"))),
            ("sceneReferences", string.Join(", ", canvasNames.Select(name => "_view." + name))),
            ("animationSetup", string.Join("\n", _setup)), ("hotspotActions", string.Join("\n", _hotspots)),
            ("cleanup", string.Join("\n", _cleanup))
            };
            output = new Dictionary<string, string>
            {
                [$"Views/{id}/{view}.xaml"] = RenderOutput($"Views/{id}/{view}.xaml", () => RenderTemplate("view", tokens)),
                [$"Views/{id}/{view}.xaml.cs"] = RenderOutput($"Views/{id}/{view}.xaml.cs", () => RenderTemplate("ViewCodeBehind", tokens)),
                [$"Controllers/{controller}.cs"] = RenderOutput($"Controllers/{controller}.cs", () => RenderTemplate("Controller", tokens)),
                [$"Controllers/{controller}.Custom.cs"] = RenderOutput($"Controllers/{controller}.Custom.cs", () => RenderTemplate("ControllerCustom", tokens)),
                ["Objects/GeneratedNavigation.cs"] = RenderOutput("Objects/GeneratedNavigation.cs", () => RenderNavigation()),
                ["Objects/SceneManager.Replaceable.cs"] = RenderOutput("Objects/SceneManager.Replaceable.cs", () => RenderScenes()),
                ["Objects/GeneratedImageView.xaml"] = RenderOutput("Objects/GeneratedImageView.xaml", () => RenderTemplate("ImageView")),
                ["Objects/GeneratedImageView.xaml.cs"] = RenderOutput("Objects/GeneratedImageView.xaml.cs", () => RenderTemplate("ImageViewCodeBehind"))
            };
            foreach (var file in output.Where(file => file.Key.EndsWith(".xaml", StringComparison.Ordinal)))
                XDocument.Parse(file.Value);
        }
        catch (Exception ex)
        {

            throw;
        }
        return output;
    }

    private static string RenderOutput(string path, Func<string> render)
    {
        try
        {
            return render();
        }
        catch (Exception exception)
        {
            exception.Data["Output"] = path;
            throw;
        }
    }

    private string RenderItem(SceneGeometryViewModel item, string scene, IReadOnlyList<SceneGeometryViewModel> sceneItems)
    {
        string output = "";
        try
        {
            string name = _names[item];
            string type = item.ItemType.Trim().ToLowerInvariant();
            string visibility = item.IsVisible == false ? "Collapsed" : "Visible";
            string color = string.IsNullOrWhiteSpace(item.Color) ? "Black" : item.Color;
            _ = new BrushConverter().ConvertFromInvariantString(color);
            if (string.Equals(item.MajorItemType, "Hotspot", StringComparison.OrdinalIgnoreCase))
                return RenderHotspot(item, visibility);
            if (UIHelper.IsPlayablePath(item))
                return RenderAnimation(item, scene, sceneItems);
            if (type is "polygon" or "polyline" or "pline" or "line" or "path")
            {
                string data = GetGeometry(item, type == "polygon");
                string key = name + "Geometry";
                _resources.Add(RenderTemplate("Geometry", ("key", key), ("data", Xml(data))));
                return RenderTemplate("Path", ("name", name), ("key", key), ("color", Xml(color)),
                    ("visibility", visibility), ("z", Number(item.ZIndex)));
            }
            if (type is "rectangle" or "ellipse")
                return RenderTemplate("Shape", ("shape", type == "rectangle" ? "Rectangle" : "Ellipse"),
                    ("name", name), ("shapeProperties", Dimensions(item)), ("color", Xml(color)),
                    ("visibility", visibility), ("z", Number(item.ZIndex)), ("rotation", Number(item.RotationDegrees)));
            output = RenderControl(item, name, Placement(item), scene, sceneItems);
        }
        catch (Exception ex)
        {
            ex.Data["ItemName"] = item.ItemName;
            ex.Data["ItemId"] = item.SceneGeometryId;
            throw;
        }
        return output;

    }

    private string RenderNavigation()
    {
        try
        {
            //    IReadOnlyList<ViewEntity> locations = _input.Views.Count == 0 ? new[] { _input.View } : _input.Views;
            //    if (locations.GroupBy(location => Identifier(location.ViewName), StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
            //        throw new InvalidOperationException("View names collide after conversion to C# identifiers.");
            //    return RenderTemplate("Navigation", ("views", string.Join("\n", locations.Select(location =>
            //        RenderTemplate("NavigationEntry", ("name", Literal(location.ViewName)),
            //            ("type", Literal($"CatoriApp.Game.Views.{Identifier(location.ViewName)}.{Identifier(location.ViewName)}View")))))));
        }
        catch (Exception ex)
        {
            throw;
        }
        return "";
    }

    private string RenderScenes()
    {
        try
        {
            //IReadOnlyList<ViewEntity> locations = _input.Views.Count == 0 ? new[] { _input.View } : _input.Views;
            //var scenes = _input.AllScenes.Count == 0 ? _input.Scenes : _input.AllScenes;
            //return RenderTemplate("Scene", ("scenesadd", string.Join("\n", scenes.Where(scene => scene.IsActive).OrderBy(scene => scene.ViewId).ThenBy(scene => scene.Ordinal)
            //    .Select(scene => RenderTemplate("SceneEntry", ("location", Literal(locations.Single(location => location.ViewId == scene.ViewId).ViewName)),
            //        ("name", Literal(scene.SceneName)), ("ordinal", Number(scene.Ordinal)), ("image", Literal(scene.BackgroundImagePath)))))));

        }
        catch (Exception ex)
        {

            throw;
        }
        return "";
    }

    private static SceneGeometryViewModel FindTarget(long id, IReadOnlyList<SceneGeometryViewModel> items)
    {
        return items.SingleOrDefault(item => item.SceneGeometryId == id)
            ?? throw new InvalidOperationException($"Target {id} is missing or belongs to another scene.");
    }

    private string Identity(SceneGeometryViewModel item) => $"{Identifier(_input.View.ViewName)}:{item.SceneId ?? 0}:{item.ItemName}";
    public static string Identifier(string value)
    {
        string result = Regex.Replace(value, @"[^A-Za-z0-9_]", "_");
        if (string.IsNullOrEmpty(result) || !char.IsLetter(result[0]))
            result = "View_" + result;
        return result;
    }
    private static string Literal(string? value) => JsonSerializer.Serialize(value ?? string.Empty);
    private static string Xml(string? value)
    {
        string escaped = SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;
        return escaped.StartsWith('{') ? "{}" + escaped : escaped;
    }
    private static string Bool(bool value) => value ? "true" : "false";
    private static string Number(double value)
    {
        if (!double.IsFinite(value))
            throw new InvalidOperationException("Generated coordinates and animation settings must be finite.");
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
    private static string Dimensions(SceneGeometryViewModel item) =>
        $"Canvas.Left=\"{Number(item.X)}\" Canvas.Top=\"{Number(item.Y)}\" Width=\"{Number(Math.Max(1, item.Width))}\" Height=\"{Number(Math.Max(1, item.Height))}\"";
    private static string Placement(SceneGeometryViewModel item) => Dimensions(item)
        + $" Panel.ZIndex=\"{Number(item.ZIndex)}\" Visibility=\"{(item.IsVisible == false ? "Collapsed" : "Visible")}\"";
    private static string GetGeometry(SceneGeometryViewModel item, bool closed)
    {
        string output = "";

        try
        {
            if (!UIHelper.IsEmptyPathData(item.ItemDataJson))
            {
                string path = LayoutItemPathSetSerializer.GetFirstPath(item.ItemDataJson);
                _ = Geometry.Parse(path);
                return path;
            }
            var points = item.CurrentPoints.OrderBy(point => point.PointIndex).ToList();
            if (points.Count < 2 && item.ItemType.Equals("Rectangle", StringComparison.OrdinalIgnoreCase))
                return $"M {Number(item.X)},{Number(item.Y)} h {Number(item.Width)} v {Number(item.Height)} h {Number(-item.Width)} Z";
            if (points.Count < (closed ? 3 : 2))
                throw new InvalidOperationException($"'{item.ItemName}' does not have enough geometry points.");
            output = "M " + string.Join(" L ", points.Select(point => Number(point.X) + "," + Number(point.Y))) + (closed ? " Z" : "");

        }
        catch (Exception ex)
        {
            throw;
        } return output;
    }
}

