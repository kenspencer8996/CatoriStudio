using CatoriUCLibrary.Views;
using Catori.Studio.Dev.Data.Data;
using System.Globalization;
using System.Text.Json;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public sealed partial class CodeGenerationTemplateRenderer_Controls
{
    private string RenderControl(SceneGeometryViewModel item, string name, string placement,
        string scene, IReadOnlyList<SceneGeometryViewModel> sceneItems, StudioViewComponentModel? assigned = null,
        string? productImage = null)
    {
        try
        {
            //var metadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item);
            //string kind = assigned?.ComponentKind ?? metadata?.ComponentKind ?? item.MajorItemType ?? item.ItemType;
            //string image = productImage ?? assigned?.ImagePath ?? metadata?.ImagePath ?? string.Empty;
            //var values = new List<(string, string)> { ("name", name), ("placement", placement), ("imagePath", Xml(image)),
            //("rotation", Number(item.RotationDegrees)) };
            //if (kind.Equals("Robot", StringComparison.OrdinalIgnoreCase))
            //{
            //    var assignment = _input.Robots.GetValueOrDefault(item.SceneGeometryId) ?? new RobotPathAssignment();
            //    string poses = item.RobotPoses.Count == 0 ? item.ItemDataJson ?? "[]" : JsonSerializer.Serialize(item.RobotPoses.Select(pose => new
            //    {
            //        pose.PoseName,
            //        Angles = JsonSerializer.Deserialize<double[]>(pose.Pose)
            //    }));
            //    using var parsedPoses = JsonDocument.Parse(poses);
            //    values.AddRange([("identity", Xml(Identity(item))), ("poses", Xml(poses)),
            //    ("release", Bool(assignment.ReleasePartAtDrop)),
            //    ("outputImage", Xml(assignment.OutputPartId is int part ? _input.PartImages.GetValueOrDefault(part) : null))]);
            //    if (assignment.DropPathItemId is long target)
            //        _setup.Add(RenderTemplate("DropHandoff", ("sceneName", scene), ("robot", Literal(Identity(item))),
            //            ("target", Literal(Identity(FindTarget(target, sceneItems))))));
            //    return RenderTemplate("RobotControl", values.ToArray());
            //}
            //if (kind.Equals("PersonUC", StringComparison.OrdinalIgnoreCase) || kind.Equals("Avatar", StringComparison.OrdinalIgnoreCase))
            //{
            //    string settings = metadata?.AvatarSettingsJson ?? string.Empty;
            //    string definition = assigned?.DefinitionPath ?? metadata?.DefinitionPath ?? string.Empty;
            //    if (!string.IsNullOrWhiteSpace(definition))
            //    {
            //        var avatar = CatoriUCLibrary.Views.VisualParts.VisualObjectControlFactory.Create("Avatar", definition)
            //            as CatoriUCLibrary.Views.PersonUC
            //            ?? throw new InvalidOperationException($"Cannot load avatar '{definition}'.");
            //        settings = JsonSerializer.Serialize(avatar.AvatarSettings);
            //    }
            //    values.AddRange([("settings", Xml(settings)), ("role", metadata?.Role.ToString() ?? "Avatar"),
            //    ("activity", metadata?.StartActivity.ToString() ?? "Idle"),
            //    ("drag", Bool(metadata?.PersonIsDragEnabled ?? false)), ("armEditing", Bool(metadata?.PersonArmEditingEnabled ?? false))]);
            //    return RenderTemplate("PersonControl", values.ToArray());
            //}
            //if (kind.Equals("Airplane", StringComparison.OrdinalIgnoreCase))
            //{
            //    values.Add(("facingRight", Bool(metadata?.IsFacingRight ?? false)));
            //    string definition = assigned?.DefinitionPath ?? metadata?.DefinitionPath ?? string.Empty;
            //    if (!string.IsNullOrWhiteSpace(definition))
            //        _setup.Add(RenderTemplate("AirplaneSettings", ("name", name), ("settings", Literal(ReadAirplaneSettings(definition)))));
            //    return RenderTemplate("AirplaneControl", values.ToArray());
            //}
            //if (kind.Equals("FactoryControlPanel", StringComparison.OrdinalIgnoreCase))
            //{
            //    metadata ??= new LayoutComponentMetadata(0, "");
            //    var person = sceneItems.FirstOrDefault(candidate => candidate.ItemName == metadata.TargetPersonName);
            //    if (!string.IsNullOrWhiteSpace(metadata.TargetPersonName) && person == null)
            //        throw new InvalidOperationException($"Panel '{item.ItemName}' refers to missing person '{metadata.TargetPersonName}'.");
            //    var target = sceneItems.FirstOrDefault(candidate => candidate.ItemName == metadata.AnimationTargetName);
            //    if (target == null)
            //        throw new InvalidOperationException($"Panel '{item.ItemName}' refers to missing animation '{metadata.AnimationTargetName}'.");
            //    values.AddRange([("mode", metadata.PanelMode.ToString()), ("target", Xml(Identity(target))),
            //    ("personBinding", person == null ? "{x:Null}" : "{Binding ElementName=" + _names[person] + "}"),
            //    ("radius", Number(metadata.ActivationRadius))]);
            //    _setup.Add(RenderTemplate("FactorySetup", ("name", name), ("sceneName", scene)));
            //    return RenderTemplate("FactoryControl", values.ToArray());
            //}
            //if (kind.Equals("TicketKiosk", StringComparison.OrdinalIgnoreCase))
            //{
            //    var kioskProperties = TicketKioskMetadata.Read(metadata);
            //    values.AddRange([("destination", Xml(kioskProperties.GetProperty("Destination"))),
            //    ("cost", CatoriUCLibrary.Views.Tickets.TicketKioskProperties.ReadCost(kioskProperties).ToString(CultureInfo.InvariantCulture))]);
            //    return RenderTemplate("TicketControl", values.ToArray());
            //}
            //if (assigned != null && !string.IsNullOrWhiteSpace(assigned.DefinitionPath))
            //    throw new InvalidOperationException($"No XAML template for component kind '{kind}' ({item.ItemName}).");
            //if (productImage != null || assigned != null)
            //    return RenderTemplate("ProductControl", values.ToArray());
            //if (item.ItemType.Equals("Image", StringComparison.OrdinalIgnoreCase))
            //    return RenderTemplate("Image", values.ToArray());
            //throw new InvalidOperationException($"No XAML template for '{item.ItemName}' ({kind}/{item.ItemType}).");

        }
        catch (Exception ex)
        {
            CodeGenCommon.LogFailure(item.ItemName, ex);
            return "";
        }
        return "";
    }

    private string RenderHotspot(SceneGeometryViewModel item, string visibility)
    {
        try
        {
            var action = JsonSerializer.Deserialize<CatoriShared.Hotspots.HotspotActionDefinition>(item.MetadataJson ?? "{}", JsonOptions)
               ?? throw new InvalidOperationException($"Invalid hotspot '{item.ItemName}'.");
            string target = action.Target ?? string.Empty;
            if (action.ActionType == CatoriShared.Hotspots.HotspotActionType.StartPath)
            {
                var path = _input.ScreenGeometrys.SingleOrDefault(candidate => candidate.SceneId == item.SceneId && candidate.ItemName == target)
                    ?? throw new InvalidOperationException($"Hotspot '{item.ItemName}' refers to missing path '{target}'.");
                target = Identity(path);
            }
            string template = action.ActionType switch
            {
                CatoriShared.Hotspots.HotspotActionType.ShowMessage => "HotspotMessage",
                CatoriShared.Hotspots.HotspotActionType.OpenImageWindow => "HotspotOpenImage",
                _ => "Hotspot" + action.ActionType
            };
            string code = action.ActionType is CatoriShared.Hotspots.HotspotActionType.None or CatoriShared.Hotspots.HotspotActionType.ChangeScene ? string.Empty :
                RenderTemplate(template, ("target", Literal(target)), ("message", Literal(action.Message)),
                    ("title", Literal(action.Title)), ("image", Literal(action.ImagePath)));
            if (action.ActionType == CatoriShared.Hotspots.HotspotActionType.ChangeScene)
            {
                if (!long.TryParse(target, out long sceneId) || !_input.Scenes.Any(scene => scene.IsActive && scene.LayoutSceneId == sceneId))
                    throw new InvalidOperationException($"Hotspot '{item.ItemName}' targets missing or inactive scene '{target}'. Choose an active target or re-enable the target scene.");
                code = $"ChangeScene(Array.IndexOf(_sceneIds, {sceneId}L) - _sceneIndex);\n";
            }
            _hotspots.Add(RenderTemplate("HotspotAction", ("name", Literal(_names[item])), ("action", code)));
            return RenderTemplate("Hotspot", ("name", _names[item]), ("data", Xml(GetGeometry(item, true))),
                ("tooltip", Xml(action.ToolTip)), ("z", Number(Math.Max(3000, item.ZIndex))),
                ("visibility", visibility), ("style", action.HighlightOnHover ? "Style=\"{StaticResource GeneratedHotspotStyle}\"" : "Fill=\"Transparent\" Stroke=\"Transparent\""));

        }
        catch (Exception ex)
        {

            throw;
        }
    }

    private static string ReadAirplaneSettings(string path)
    {
        try
        {
            using var document = JsonDocument.Parse(System.IO.File.ReadAllText(path));
            var parts = document.RootElement.GetProperty("Parts");
            object? Part(string name)
            {
                if (!parts.TryGetProperty(name, out var part) || !part.TryGetProperty("IsComplete", out var complete) || !complete.GetBoolean())
                    return null;
                double Value(string key) => part.TryGetProperty(key, out var value) ? value.GetDouble() : 0;
                double width = Value("Width");
                double height = Value("Height");
                return new
                {
                    Name = name,
                    ImagePath = part.GetProperty("CleanedImagePath").GetString(),
                    X = Value("OriginalX"),
                    Y = Value("OriginalY"),
                    Width = width,
                    Height = height,
                    PivotX = width == 0 ? .5 : (Value("PivotSourceX") - Value("OriginalX")) / width,
                    PivotY = height == 0 ? .5 : (Value("PivotSourceY") - Value("OriginalY")) / height,
                    InitialAngle = Value("InitialAngle"),
                    ZOrder = (int)Value("ZOrder")
                };
            }
            return JsonSerializer.Serialize(new
            {
                Body = Part("Body"),
                LeftWing = Part("LeftWing"),
                RightWing = Part("RightWing"),
                LeftPropeller = Part("LeftPropeller"),
                RightPropeller = Part("RightPropeller"),
                Door = Part("Door"),
                LandingGear = Part("LandingGear"),
                LandingGearParts = parts.EnumerateObject()
                    .Where(part => part.Name.StartsWith("LandingGear") && part.Name != "LandingGear")
                    .Select(part => Part(part.Name)).Where(part => part != null).ToArray()
            });

        }
        catch (Exception ex)
        {

            throw;
        } 
    }
}
