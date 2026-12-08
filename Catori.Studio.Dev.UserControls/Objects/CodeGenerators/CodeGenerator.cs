using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;

using Catori.Studio.Dev.Data;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Repositories;
using CatoriApp.Game.Objects.AnimationOnPath;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Views.Shared;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using System.Xml;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public class CodeGenerator : CodeGeneratorBase
{
    private static CodeTemplateEntity xamlCode  = new();
    private static CodeTemplateEntity csharpCode = new();
    private static CodeTemplateEntity customCode = new();
    private static SceneGeometryRepository viewDesignerRepository = new SceneGeometryRepository();
    private static ViewModel _location;
    public static void GenerateCodeForView(
        ViewModel location, StudioDesignerSettings designerSettings, 
        string catoriappmainpath , string catorigameappmainpath,
        bool showDialogs = true)
    {
        using var run = GenerationRunLog.Begin();
        GenerationRunLog.Current?.View(location.ViewId, $"View {location.ViewId}");
        SceneControlRepository sceneControlRepository = new SceneControlRepository();
        try
        {
            var controls = sceneControlRepository.GetAll();
            string projectFolderViews;
            string projectFolderController;
            _location = location;
            LoadTemplatesFromFolder();
            var DataForCodeGeneration = GetData( location.ViewId, checked(designerSettings.CodeGenerationVersion + 1));
            bool isWorldView = DataForCodeGeneration.View.WorldType == ViewWorldType.ThreeDimensional;
            GenerationRunLog.Current?.View(location.ViewId, location.ViewName);
            xamlCode = GetTemplateFor("View");
            var pathxaml = GetTemplateFor("PathGeometryTemplate");
            string controlSourceFolder = FindControlSourceFolder(xamlCode.TemplateContent, catoriappmainpath, catorigameappmainpath);
            string outputFolder = string.IsNullOrWhiteSpace(catorigameappmainpath) ? catoriappmainpath : catorigameappmainpath;
            PathKeyframeRuntimeExporter.Ensure(outputFolder, false);
            bool airlinerRuntimeExported = false;
            EconomyConfigurationExporter.Export(catoriappmainpath);
            var assets = new GenerationAssetPackager(outputFolder, controlSourceFolder, catoriappmainpath, TemplateFolder);
            var propertyNames = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            //get list of controls.
            //match controls to DataForCodeGeneration components to find controls on view
            //create xmls for each control and replace tag
            //Create xaml for each control  and replace tag
            //code section
            string pathgeometryXAML = string.Empty;
            string locationName = GeneratedIdentifier.FromName(DataForCodeGeneration.View.ViewName);
            string viewName = locationName + "View";
            string controllerName = locationName + "Controller";
            string setupanimationsCode = "";
            foreach (var scene in DataForCodeGeneration.Scenes.Where(_ => !isWorldView))
            {
                foreach (var control in controls.Where(control => control.SceneId == scene.LayoutSceneId))
                {
                    setupanimationsCode += "RegisterKeyframeControl(_view."
                        + GetGeneratedName(scene.SceneName + "Canvas", "Scene", scene.LayoutSceneId) + ", "
                        + System.Text.Json.JsonSerializer.Serialize(control.ControlName) + ", _view."
                        + GetGeneratedName(control.ControlName, "Item", control.SceneControlId) + ");" + Environment.NewLine;
                    setupanimationsCode += "RegisterKeyframeControl(_view."
                        + GetGeneratedName(scene.SceneName + "Canvas", "Scene", scene.LayoutSceneId) + ", "
                        + System.Text.Json.JsonSerializer.Serialize("scene-control:" + control.SceneControlId) + ", _view."
                        + GetGeneratedName(control.ControlName, "Item", control.SceneControlId) + ");" + Environment.NewLine;
                }
            }
            string canvasScenesXAML = "";
            var controlPropertyAssignments = new StringBuilder();
            var stockProductJson = new Dictionary<long, (string Json, string Kind)>();
            var hotspotRegistrations = new StringBuilder();
            var controllerHotspotRegistrations = new StringBuilder();
            var animationHandlers = new StringBuilder(PathKeyframeCodeGenerator.ControllerMembers);
            var animationCleanup = new StringBuilder("DisposeKeyframeWatchers();" + Environment.NewLine);
            var sceneEntryStarts = new StringBuilder();
            hotspotRegistrations.Append(ModelWorldGeneration.Initializers(DataForCodeGeneration.View));
            if (isWorldView)
            {
                animationCleanup.AppendLine("_view.World3D.Dispose();");
            }
            var failures = new GenerationFailureCollector();
            foreach (var item in DataForCodeGeneration.Scenes)
            {
                try
                {
                    string canvasname = GetGeneratedName(item.SceneName + "Canvas", "Scene", item.LayoutSceneId);
                    if (isWorldView)
                    {
                        canvasScenesXAML += FillTemplate(GetTemplateFor("CanvasSceneTemplate").TemplateContent,
                            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                            {
                                ["CanvasName"] = canvasname,
                                ["SceneBackground"] = "",
                                ["SceneContent"] = ""
                            });
                        continue;
                    }
                    if (!isWorldView)
                    {
                        controllerHotspotRegistrations.Append(Scene3DGeneration.NavigationRegistration(item, canvasname, DataForCodeGeneration.Scenes));
                    }
                    string canvasxaml = SceneItemSurfaceGenerator.Prepare(GetTemplateFor("CanvasSceneTemplate").TemplateContent, canvasname,
                        DataForCodeGeneration.ScreenGeometrys.Where(geometry => geometry.SceneId == item.LayoutSceneId));
                    PersonItemRuntimeExporter.Ensure(outputFolder, [AppContext.BaseDirectory, TemplateFolder, controlSourceFolder]);
                    var scenegeometrys = DataForCodeGeneration.ScreenGeometrys.Where(s => s.SceneId == item.LayoutSceneId && SceneControlSchema.IsGeometry(s.ItemType)).ToList();
                    string canvasTempxaml = "";
                    string itemContainers = SceneItemContainerGenerator.Render(Enumerable.Empty<SceneGeometryViewModel>(),
                        new SceneContainerRepository().GetByScene(item.LayoutSceneId));
                    if (!string.IsNullOrWhiteSpace(itemContainers))
                    {
                        PersonItemRuntimeExporter.Ensure(outputFolder, [AppContext.BaseDirectory, TemplateFolder, controlSourceFolder]);
                        canvasTempxaml += itemContainers;
                    }
                    foreach (var geometry in scenegeometrys)
                    {
                        try
                        {
                            var hotspotCode = SceneHotspotRegistrationGenerator.Render(new[] { geometry }, DataForCodeGeneration.Scenes,
                                controllerName, canvasname, hotspot => GetGeneratedName(hotspot.ItemName, "Item", hotspot.SceneGeometryId));
                            hotspotRegistrations.Append(hotspotCode.View);
                            controllerHotspotRegistrations.Append(hotspotCode.Controller);
                            canvasTempxaml += SceneItemContainerGenerator.Render(new[] { geometry }, Enumerable.Empty<SceneContainerEntity>());
                            if (string.Equals(geometry.MajorItemType, "ArrivalPoint", StringComparison.Ordinal))
                            {
                                continue;
                            }
                            if (GeometryGenerationEligibility.IsUndrawnHotspot(geometry))
                            {
                                GenerationRunLog.Current?.Warning($"Skipped undrawn hotspot '{geometry.ItemName}' in scene '{item.SceneName}'. Draw its outline in Studio to include it.");
                                continue;
                            }
                            //setupanimationsCode
                            if (geometry.ItemType == "Path")
                            {
                                SceneControlEntity? animationControl = PathAnimationControlResolver.Resolve(geometry, controls, DataForCodeGeneration.ScreenGeometrys, DataForCodeGeneration.PathSettings);
                                if (animationControl != null)
                                {
                                    PathProductionSettings settings = DataForCodeGeneration.PathSettings.TryGetValue(geometry.SceneGeometryId, out var savedSettings)
                                        ? savedSettings : new PathProductionSettings { SourceLayoutItemId = geometry.SceneGeometryId };
                                    var animation = RenderPathAnimation(geometry, animationControl, canvasname, item.SceneName, DataForCodeGeneration.View.ViewName, settings,
                                        DataForCodeGeneration.ScreenGeometrys, DataForCodeGeneration.PathSettings, DataForCodeGeneration.Scenes.Select(scene => scene.LayoutSceneId).ToHashSet(),
                                        DataForCodeGeneration.PathSettings.Values.Where(value => value.Action == "TransitionToScene" && value.TargetSceneId.HasValue)
                                            .Select(value => value.TargetSceneId!.Value).ToHashSet());
                                    setupanimationsCode += animation.Setup;
                                    animationHandlers.Append(animation.Handlers);
                                    animationCleanup.Append(animation.Cleanup);
                                    sceneEntryStarts.Append(animation.EntryStarts);
                                }
                                else
                                {
                                    if (CatoriShared.Keyframes.SceneKeyframeStore.Load(DataForCodeGeneration.View.ViewName, item.SceneName).Frames.Any(frame => string.Equals(frame.PathName, geometry.ItemName, StringComparison.OrdinalIgnoreCase)))
                                    {
                                        throw new InvalidOperationException($"Path '{geometry.ItemName}' has keyframes but no unambiguous assigned control. Edit its assignment before generating.");
                                    }
                                    GenerationRunLog.Current?.Warning($"Path '{geometry.ItemName}' has no unambiguous placed control; its animation was skipped.");
                                }
                                CodeGenPathEntity codePaths = GetPathCode(geometry, pathxaml);
                                pathgeometryXAML += codePaths.xamlcodeDef + Environment.NewLine;
                                canvasTempxaml += HotspotGeometryGenerator.Prepare(GetGeometryXAMLTemplate(geometry), geometry);
                            }
                            else
                            {
                                canvasTempxaml += HotspotGeometryGenerator.Prepare(GetGeometryXAMLTemplate(geometry), geometry);
                            }
                        }
                        catch (Exception exception)
                        {
                            failures.Add(locationName, item.SceneName, geometry.ItemName, geometry.SceneGeometryId, exception);
                        }
                    }
                    foreach (var ctrl in controls)
                    {
                        if (ctrl.SceneId != item.LayoutSceneId)
                        {
                            continue;
                        }
                        try
                        {
                            string controlType = ResolveControlType(ctrl);
                            if (controlType == "Airplane3DUC" && !airlinerRuntimeExported)
                            {
                                PathKeyframeRuntimeExporter.Ensure(outputFolder, true);
                                airlinerRuntimeExported = true;
                            }
                            if (controlType is "ItemUC" or "PersonUC")
                            {
                                PersonItemRuntimeExporter.Ensure(outputFolder, [AppContext.BaseDirectory, TemplateFolder, controlSourceFolder]);
                            }
                            XmlConvert.VerifyNCName(controlType);
                            if (!propertyNames.TryGetValue(controlType, out HashSet<string>? allowedProperties))
                            {
                                allowedProperties = GetWritableControlProperties(controlSourceFolder, controlType, new HashSet<string>(StringComparer.Ordinal));
                                if (controlType == "Image")
                                {
                                    allowedProperties.UnionWith(["Source", "Stretch", "StretchDirection", "Opacity"]);
                                }
                                propertyNames.Add(controlType, allowedProperties);
                            }
                            string initializationTemplate = GetTemplateFor(controlType + "Initialization").TemplateContent;
                            if (!string.IsNullOrWhiteSpace(initializationTemplate))
                            {
                                string definitionPath = ctrl.ControlProperties.GetProperty("DefinitionPath") ?? string.Empty;
                                if (!string.IsNullOrWhiteSpace(definitionPath))
                                {
                                    if (!File.Exists(definitionPath))
                                    {
                                        throw new FileNotFoundException($"Visual definition for '{ctrl.ControlName}' was not found.", definitionPath);
                                    }
                                    controlPropertyAssignments.AppendLine(FillTemplate(initializationTemplate,
                                        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                                        {
                                            ["ControlName"] = GetGeneratedName(ctrl.ControlName, "Item", ctrl.SceneControlId),
                                            ["DefinitionJson"] = System.Text.Json.JsonSerializer.Serialize(assets.PrepareValue(File.ReadAllText(definitionPath), Path.GetDirectoryName(definitionPath)))
                                        }));
                                }
                            }
                            if (controlType == "Airplane3DUC")
                            {
                                bool facingRight = string.Equals(ctrl.ControlProperties.GetProperty("IsFacingRight"), "true", StringComparison.OrdinalIgnoreCase);
                                double bank = AirlinerScenePresentation.ParseBank(ctrl.ControlProperties.GetProperty("AirlinerBankDegrees"));
                                controlPropertyAssignments.AppendLine(GeneratedAirlinerPresentation.Render(GetGeneratedName(ctrl.ControlName, "Item", ctrl.SceneControlId), facingRight, bank,
                                    AirlinerScenePresentation.ParseSetting(ctrl.ControlProperties.GetProperty("InitialLandingGearRetracted"), false),
                                    AirlinerScenePresentation.ParseSetting(ctrl.ControlProperties.GetProperty("AlignWithPath"), true),
                                    AirlinerScenePresentation.ParseSetting(ctrl.ControlProperties.GetProperty("PreserveSizeOnPath"), true),
                                    AirlinerScenePresentation.ParseSetting(ctrl.ControlProperties.GetProperty("ShowRotationalAxis"), false)));
                            }
                            var control = new XElement(controlType);
                            control.SetAttributeValue("Name", GetGeneratedName(ctrl.ControlName, "Item", ctrl.SceneControlId));
                            foreach (var prop in ctrl.ControlProperties.Properties)
                            {
                                // Only source-declared writable properties are XAML attributes.
                                // Studio metadata and serializer bookkeeping never become control attributes.
                                if (prop.Key == "ControlProperties" || !allowedProperties.Contains(prop.Key))
                                {
                                    continue;
                                }
                                XmlConvert.VerifyNCName(prop.Key);
                                string propertyValue = prop.Value ?? string.Empty;
                                if (controlType == "PersonUC" && prop.Key == "AvatarSettingsJson"
                                    && !string.IsNullOrWhiteSpace(propertyValue))
                                {
                                    string role = NormalizeEnumPropertyValue(controlSourceFolder, controlType, "Role",
                                        ctrl.ControlProperties.GetProperty("Role") ?? "Avatar");
                                    propertyValue = PersonAvatarRoleNormalizer.Apply(propertyValue, role);
                                }
                                string value = assets.PrepareValue(NormalizeEnumPropertyValue(controlSourceFolder, controlType, prop.Key, propertyValue));
                                if (prop.Key.EndsWith("Json", StringComparison.OrdinalIgnoreCase))
                                {
                                    controlPropertyAssignments.AppendLine(RenderStringPropertyAssignment(GetGeneratedName(ctrl.ControlName, "Item", ctrl.SceneControlId), prop.Key, value));
                                    continue;
                                }
                                if (value.StartsWith("{", StringComparison.Ordinal))
                                {
                                    value = "{}" + value;
                                }
                                control.SetAttributeValue(prop.Key, value);
                            }
                            if (controlType == "PersonUC")
                            {
                                control.SetAttributeValue("ItemDropTarget.IsEnabled", "True");
                                control.SetAttributeValue("MoneyAccountId", "Avatar:" + ctrl.SceneControlId.ToString(CultureInfo.InvariantCulture));
                            }
                            if (controlType == "Image")
                            {
                                string image = ctrl.ControlProperties.GetProperty("Source")
                                    ?? ctrl.ControlProperties.GetProperty("ImagePath") ?? "";
                                if (string.IsNullOrWhiteSpace(image))
                                {
                                    throw new InvalidOperationException($"Image '{ctrl.ControlName}' has no source image.");
                                }
                                control.SetAttributeValue("Source", assets.PrepareValue(image));
                                if (control.Attribute("Stretch") == null)
                                {
                                    control.SetAttributeValue("Stretch", "Uniform");
                                }
                            }
                            if (controlType == "TicketKioskUC")
                            {
                                TicketKioskGenerationProperties.Apply(control, ctrl);
                            }
                            if (controlType == "ItemUC")
                            {
                                string gameFolder = string.IsNullOrWhiteSpace(catorigameappmainpath) ? catoriappmainpath : catorigameappmainpath;
                                PersonItemRuntimeExporter.Ensure(gameFolder, [AppContext.BaseDirectory, TemplateFolder, controlSourceFolder]);
                                string itemJson = ctrl.ControlType == "GarmentDisplayUC"
                                    ? StorePersonItemAssetExporter.ExportImage(ctrl.ControlProperties.GetProperty("ImagePath") ?? "", ctrl.ControlName, gameFolder)
                                    : StorePersonItemAssetExporter.Export(ctrl.ControlProperties.GetProperty("DefinitionPath") ?? "", gameFolder);
                                itemJson = StoreItemEconomyGenerator.Prepare(itemJson, ctrl.SceneControlId, DataForCodeGeneration.ScreenGeometrys, gameFolder);
                                stockProductJson[ctrl.SceneControlId] = (assets.PrepareValue(itemJson), controlType);
                                control.SetAttributeValue("ItemJson", "{}" + stockProductJson[ctrl.SceneControlId].Json);
                            }
                            if (controlType == "GarmentDisplayUC")
                            {
                                string gameFolder = string.IsNullOrWhiteSpace(catorigameappmainpath) ? catoriappmainpath : catorigameappmainpath;
                                string outfitJson = StoreGarmentAssetExporter.Export(ctrl.ControlProperties.GetProperty("DefinitionPath") ?? "", gameFolder);
                                stockProductJson[ctrl.SceneControlId] = (assets.PrepareValue(outfitJson), controlType);
                                control.SetAttributeValue("OutfitJson", "{}" + stockProductJson[ctrl.SceneControlId].Json);
                            }
                            control.SetAttributeValue("Canvas.Left", Number(ctrl.Left));
                            control.SetAttributeValue("Canvas.Top", Number(ctrl.Top));
                            control.SetAttributeValue("Width", Number(ctrl.Width));
                            control.SetAttributeValue("Height", Number(ctrl.Height));
                            control.SetAttributeValue("Panel.ZIndex", ctrl.ZIndex);
                            control.SetAttributeValue("Visibility", ctrl.IsVisible == false ? "Collapsed" : "Visible");
                            control.SetAttributeValue("IsHitTestVisible", ctrl.IsLocked ? "False" : "True");
                            LayoutControlRotationGenerator.Apply(control, ctrl.RotationDegrees);
                            canvasTempxaml += GeneratedStoreDisplay.Render(control, RenderControlFragment) + Environment.NewLine;
                        }
                        catch (Exception exception)
                        {
                            failures.Add(locationName, item.SceneName, ctrl.ControlName, ctrl.SceneControlId, exception);
                        }
                    }

                    canvasScenesXAML += FillTemplate(canvasxaml, new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["CanvasName"] = canvasname,
                        ["SceneContent"] = canvasTempxaml,
                        ["scenexaml"] = canvasTempxaml,
                        ["SceneBackground"] = isWorldView ? "" : SceneBackgroundGenerator.Render(item, canvasname),
                        ["ImagePath"] = Xml(item.BackgroundImagePath)
                    });

                }
                catch (Exception exception)
                {
                    failures.Add(locationName, item.SceneName, "Scene", item.LayoutSceneId, exception);
                }
            }
 
            failures.ThrowIfAny();
            controlPropertyAssignments.AppendLine("            HookGeneratedProducts();");
            controlPropertyAssignments.AppendLine("            CatoriUCLibrary.Views.AvatarMoneyWindowController.Attach(this);");
            string codeController = GetTemplateFor("ViewControllerTemplate").TemplateContent;
            if (isWorldView)
            {
                codeController = codeController.Replace("if (_disposed || _sceneTransitioning)", "if (_disposed || _sceneTransitioning || _scenes.Length == 0)", StringComparison.Ordinal);
            }
            string codeBehind = GetTemplateFor("ViewCodeBehindTemplate").TemplateContent;
            string xamlwithpathoutput = "";
            var values = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
            {
                ["ViewIdentifier"] = locationName,
                ["HotspotRegistrations"] = hotspotRegistrations.ToString(),
                ["AnimationHandlers"] = animationHandlers.ToString(),
                ["AnimationCleanup"] = animationCleanup.ToString(),
                ["SceneEntryStarts"] = sceneEntryStarts.ToString(),
                ["DropTargetName"] = controllerName + "DropTarget",
                ["ViewName"] = viewName,
                ["ControllerName"] = controllerName,
                ["PathGeometry"] = pathgeometryXAML,
                ["CanvasScenes"] = canvasScenesXAML,
                ["SceneContent"] = canvasScenesXAML,
                ["scenexaml"] = canvasScenesXAML,
                ["worldxaml"] = ModelWorldGeneration.Background(DataForCodeGeneration.View),
                ["animationnsetupcode"] = setupanimationsCode,
                ["ControlPropertyAssignments"] = controlPropertyAssignments.ToString(),
                ["version"] = DataForCodeGeneration.Version.ToString(CultureInfo.InvariantCulture),
                ["scenes"] = string.Join(", ", DataForCodeGeneration.Scenes.Select(scene => "_view." + GetGeneratedName(scene.SceneName + "Canvas", "Scene", scene.LayoutSceneId))),
                ["ControlSceneIds"] = string.Join(", ", DataForCodeGeneration.Scenes.Where(scene => !string.IsNullOrWhiteSpace(scene.UserControlXamlPath)).Select(scene => scene.LayoutSceneId.ToString(CultureInfo.InvariantCulture))),
                ["scenesarraylist"] = string.Join(", ", DataForCodeGeneration.Scenes.Select(scene => scene.LayoutSceneId.ToString(CultureInfo.InvariantCulture)))
            };
            string locationTemplate = ModelWorldGeneration.PrepareViewTemplate(xamlCode.TemplateContent, DataForCodeGeneration.View);
            if (DataForCodeGeneration.Scenes.Count > 0)
            {
                locationTemplate = AddSceneContentToken(locationTemplate);
            }
            xamlwithpathoutput = assets.PrepareXaml(FillTemplate(locationTemplate, values));
            XDocument generatedView = XDocument.Parse(xamlwithpathoutput);
            string generatedClass = generatedView.Root?.Attribute(XName.Get("Class", "http://schemas.microsoft.com/winfx/2006/xaml"))?.Value
                ?? throw new InvalidOperationException("The view template requires an x:Class attribute.");
            int classSeparator = generatedClass.LastIndexOf('.');
            if (classSeparator < 1 || generatedClass[(classSeparator + 1)..] != viewName)
            {
                throw new InvalidOperationException("The view template x:Class must end with the generated view name.");
            }
            values["ViewNamespace"] = generatedClass[..classSeparator];
            string productActivationCode = ProductActivationGenerator.Render(values["ViewNamespace"], viewName,
                DataForCodeGeneration.ScreenGeometrys, DataForCodeGeneration.Scenes, stockProductJson, GetGeneratedName);
            values["ControllerHotspotRegistrations"] = controllerHotspotRegistrations.ToString();
            values["ControllerInput"] = FillTemplate(GetTemplateFor("ViewControllerInput").TemplateContent, values);
            codeController = TravelerRevealBindingGenerator.AddControllerSupport(codeController, animationCleanup.ToString());
            codeController = assets.PrepareCSharp(FillTemplate(codeController, values));
            codeController = AirportTicketRouteGenerator.Apply(codeController, locationName);
            bool beachCarArrival = locationName == "AirportTerminalExterior"
                && DataForCodeGeneration.Scenes.Any(scene => scene.LayoutSceneId == 18)
                && DataForCodeGeneration.ScreenGeometrys.Any(path => path.SceneGeometryId == 126)
                && controls.Any(control => control.SceneControlId == 125 && control.SceneId == 18);
            codeController = AirportCarArrivalGenerator.Apply(codeController, beachCarArrival);
            codeController = codeController.Replace("GeneratedNavigation.Open(message.TargetName, _view);",
                "TravelerNavigation.Open(message.TargetName, _view);", StringComparison.Ordinal);
            codeController = codeController.Replace("arrivingAvatar.Role.ToString() == \"Avatar\"",
                "(arrivingAvatar.Role.ToString() == \"Avatar\" || arrivingAvatar.Role.ToString() == \"Passenger\")", StringComparison.Ordinal);
            if (controlPropertyAssignments.Length > 0)
            {
                codeBehind = AddControlPropertyAssignmentToken(codeBehind);
            }
            codeBehind = assets.PrepareCSharp(FillTemplate(codeBehind, values));
            // Validate before any existing generated file is replaced.
            XDocument.Parse(xamlwithpathoutput);

            //output section
            if (!string.IsNullOrWhiteSpace(catorigameappmainpath))
            {
                projectFolderViews = System.IO.Path.Combine(catorigameappmainpath, "Views", locationName);
                projectFolderController = System.IO.Path.Combine(catorigameappmainpath, "Controllers", locationName);
            }
            else
            {
                projectFolderViews = System.IO.Path.Combine(catoriappmainpath, "Views");
                projectFolderController = System.IO.Path.Combine(catoriappmainpath, "Controllers");
            }
            if (!System.IO.Directory.Exists(projectFolderViews))
                System.IO.Directory.CreateDirectory(projectFolderViews);
            if (!System.IO.Directory.Exists(projectFolderController))   
                System.IO.Directory.CreateDirectory(projectFolderController);

            string viewFileName = viewName + ".xaml";
            string viewCodeFileName = viewName + ".xaml.cs";
            string controllerFileName = controllerName + ".cs";
            // var output2 = new CodeGenerationTemplateRenderer_Controls(DataForCodeGeneration).Render();
            
            ModelSceneRuntimeExporter.Ensure(outputFolder, isWorldView ? Array.Empty<ViewSceneEntity>() : DataForCodeGeneration.Scenes, isWorldView);
            SceneControlProjectReferences.Ensure(
                string.IsNullOrWhiteSpace(catorigameappmainpath) ? catoriappmainpath : catorigameappmainpath,
                DataForCodeGeneration.Scenes);
            GenerationDependencyAudit.Run(outputFolder, assets);
            assets.SaveManifestAndProjectItems();
            string runtimeTemplate = DataRootRuntimeGeneration.Prepare(GetTemplateFor("GeneratedDeploymentRuntime").TemplateContent.Replace("\r\n", "\n"));
            string runtimePathTemplate = GetTemplateFor("GeneratedRuntimePathExtension").TemplateContent;
            if (string.IsNullOrWhiteSpace(runtimeTemplate) || string.IsNullOrWhiteSpace(runtimePathTemplate))
            {
                throw new InvalidOperationException("The GeneratedDeploymentRuntime template is required for deployment logging and path resolution.");
            }
            GeneratedFileWriter.Write(Path.Combine(outputFolder, "GeneratedDeploymentRuntime.cs"), runtimeTemplate);
            GeneratedFileWriter.Write(Path.Combine(outputFolder, "GeneratedRuntimePathExtension.cs"), runtimePathTemplate);
            if (!isWorldView)
            {
            var arrivals = DataForCodeGeneration.ScreenGeometrys
                .Where(geometry => string.Equals(geometry.MajorItemType, "ArrivalPoint", StringComparison.Ordinal)).ToList();
            if (arrivals.Count > 1)
            {
                throw new InvalidOperationException("Place only one ArrivalPoint per destination view.");
            }
            var arrival = arrivals.SingleOrDefault();
            var arrivalScene = arrival == null ? DataForCodeGeneration.Scenes.First()
                : DataForCodeGeneration.Scenes.Single(scene => scene.LayoutSceneId == arrival.SceneId);
            var arrivalPosition = TravelerArrivalGenerator.ResolvePosition(arrival?.X ?? 860, arrival?.Y ?? 740,
                arrival?.CurrentPoints.Select(point => (point.X, point.Y)) ?? Enumerable.Empty<(double X, double Y)>());
            var revealedPathIds = DataForCodeGeneration.PathSettings.Values
                .Where(settings => settings.Action == "RevealAndStartPath" && settings.TargetLayoutItemId.HasValue)
                .Select(settings => settings.TargetLayoutItemId!.Value).ToHashSet();
            var arrivalActors = DataForCodeGeneration.ScreenGeometrys
                .Where(path => path.SceneId == arrivalScene.LayoutSceneId && revealedPathIds.Contains(path.SceneGeometryId))
                .Select(path => PathAnimationControlResolver.Resolve(path, controls, DataForCodeGeneration.ScreenGeometrys, DataForCodeGeneration.PathSettings))
                .Where(actor => actor != null && ResolveControlType(actor) == "PersonUC")
                .DistinctBy(actor => actor!.SceneControlId).ToList();
            string? arrivalActorName = arrivalActors.Count == 1
                ? GetGeneratedName(arrivalActors[0]!.ControlName, "Item", arrivalActors[0]!.SceneControlId) : null;
            string travelerView = TravelerArrivalGenerator.RenderView(values["ViewNamespace"], viewName,
                GetGeneratedName(arrivalScene.SceneName + "Canvas", "Scene", arrivalScene.LayoutSceneId), arrivalScene.LayoutSceneId,
                arrivalPosition.X, arrivalPosition.Y, arrival?.Width > 0 ? arrival.Width : 120, arrival?.Height > 0 ? arrival.Height : 160, arrivalActorName);
            GeneratedFileWriter.Write(Path.Combine(projectFolderViews, viewName + ".Traveler.g.cs"), travelerView);
            GeneratedFileWriter.Write(Path.Combine(outputFolder, "Objects", "TravelerNavigation.g.cs"), TravelerArrivalGenerator.RenderRuntime());
            }
            if (isWorldView)
            {
                GeneratedFileWriter.Write(Path.Combine(outputFolder, "Objects", "TravelerNavigation.g.cs"), TravelerArrivalGenerator.RenderRuntime());
            }
            GeneratedFileWriter.Write(Path.Combine(projectFolderViews, viewFileName), xamlwithpathoutput);
            GeneratedFileWriter.Write(Path.Combine(projectFolderViews, viewCodeFileName), codeBehind);
            GeneratedFileWriter.Write(Path.Combine(projectFolderViews, viewName + ".Products.g.cs"), productActivationCode);
            GeneratedFileWriter.Write(Path.Combine(projectFolderController, controllerFileName), codeController);
            if (locationName == "AirportTerminalExterior")
            {
                var beachScene = DataForCodeGeneration.Scenes.SingleOrDefault(scene => scene.LayoutSceneId == 18);
                var beachCar = controls.SingleOrDefault(control => control.SceneControlId == 125);
                var beachCarPath = DataForCodeGeneration.ScreenGeometrys.SingleOrDefault(path => path.SceneGeometryId == 126);
                string carArrivalCode = AirportCarArrivalGenerator.Render(controllerName,
                    beachCarArrival ? GetGeneratedName(beachScene!.SceneName + "Canvas", "Scene", 18) : null,
                    beachCarArrival ? GetGeneratedName(beachCar!.ControlName, "Item", 125) : null,
                    beachCarArrival ? GetGeneratedName(beachCarPath!.ItemName, "Item", 126) : null,
                    beachCarArrival ? beachCarPath!.ItemDataJson : null);
                GeneratedFileWriter.Write(Path.Combine(projectFolderController, controllerName + ".CarArrival.g.cs"), carArrivalCode);
            }

            if (hotspotRegistrations.Length > 0)
            {
                string dropTargetCode = assets.PrepareCSharp(FillTemplate(GetTemplateFor("SceneHotspotDropTarget").TemplateContent, values));
                GeneratedFileWriter.Write(Path.Combine(projectFolderController, controllerName + "DropTarget.cs"), dropTargetCode);
            }
            GeneratedBuildOutputs.Invalidate(catoriappmainpath);
            StudioDesignerSettingsStore.SaveCodeGenerationVersion(designerSettings, DataForCodeGeneration.Version);
            //if (showDialogs)
            //    StudioMessageBox.Show($"Generated XAML and UI controllers for {DataForCodeGeneration.View.ViewName} in {GameProjectFolder}.",
            //        "Code Generation", MessageBoxButton.OK, MessageBoxImage.Information);

        }
        catch (Exception ex)
        {
            CodeGenCommon.LogFailure($"View {location.ViewId}; version: {designerSettings.CodeGenerationVersion}", ex);
            // Batch callers catch failures per location and continue with the next one.
            if (!showDialogs)
                throw;
            Catori.Studio.Dev.UserControls.Views.GenerationReportWindow.ShowReport(
                $"Code generation failed: {ex.Message}\n\nDetails: {ErrorLogPath}");
        }
    }
    private static (string Setup, string Handlers, string Cleanup, string EntryStarts) RenderPathAnimation(
        SceneGeometryViewModel geometry, SceneControlEntity control, string canvasName, string sceneName, string viewName, PathProductionSettings settings,
        IEnumerable<SceneGeometryViewModel> paths, IReadOnlyDictionary<long, PathProductionSettings> pathSettings, HashSet<long> sceneIds, HashSet<long> animatedSceneIds)
    {
        string pathName = GetGeneratedName(geometry.ItemName, "Item", geometry.SceneGeometryId);
        string type = ResolveControlType(control);
        bool incomingPath = pathSettings.Values.Any(value => (value.Action is "StartPath" or "RevealAndStartPath")
            && value.TargetLayoutItemId == geometry.SceneGeometryId);

        bool explicitlyAssigned = control.ControlProperties.Properties.Any(property =>
            property.Key.EndsWith("PathLayoutItemId", StringComparison.OrdinalIgnoreCase)
            && long.TryParse(property.Value, out long id) && id == geometry.SceneGeometryId);
        string startTemplate = explicitlyAssigned && !animatedSceneIds.Contains(geometry.SceneId ?? 0) ? GetTemplateFor(type + "AnimationStartRegistration").TemplateContent : string.Empty;
        string target = string.Empty;
        string? revealControlName = null;
        bool startsOtherObject = settings.Action == "StartPath" && settings.TargetControlId.HasValue;
        if (settings.Action == "TransitionToScene")
        {
            if (settings.TargetSceneId is not long sceneId || !sceneIds.Contains(sceneId))
            {
                throw new InvalidOperationException($"Path '{geometry.ItemName}' requires a generated target scene.");
            }
            target = sceneId.ToString(CultureInfo.InvariantCulture);
        }
        else if (settings.Action == "TransitionToView")
        {
            var location = settings.TargetViewId is long locationId ? new ViewRepository().Get(locationId) : null;
            if (location == null || string.IsNullOrWhiteSpace(location.ViewName))
            {
                throw new InvalidOperationException($"Path '{geometry.ItemName}' requires a target location.");
            }
            string targetIdentifier = GeneratedIdentifier.FromName(location.ViewName);
            target = $"CatoriApp.Game.Views.{targetIdentifier}.{targetIdentifier}View";
        }
        else if (settings.Action is "StartPath" or "RevealAndStartPath")
        {
            var targetPath = paths.SingleOrDefault(path => path.SceneGeometryId == settings.TargetLayoutItemId);
            if (targetPath == null || targetPath.SceneId != geometry.SceneId)
            {
                throw new InvalidOperationException($"Path '{geometry.ItemName}' requires a target path in the same scene.");
            }
            if (settings.Action == "RevealAndStartPath")
            {
                var assigned = new SceneControlRepository().GetAll().Where(candidate => candidate.SceneId == targetPath.SceneId
                    && candidate.ControlProperties.Properties.Any(property => property.Key.EndsWith("PathLayoutItemId", StringComparison.OrdinalIgnoreCase)
                        && long.TryParse(property.Value, out long id) && id == targetPath.SceneGeometryId)).ToList();
                if (assigned.Count != 1 || assigned[0].SceneControlId == control.SceneControlId)
                {
                    throw new InvalidOperationException($"Path '{geometry.ItemName}' requires a target path assigned to a different scene object.");
                }
                revealControlName = GetGeneratedName(assigned[0].ControlName, "Item", assigned[0].SceneControlId);
            }
            target = GetGeneratedName(targetPath.ItemName, "Item", targetPath.SceneGeometryId);
        }
        string action = string.IsNullOrWhiteSpace(settings.Action) ? "None" : settings.Action;
        if (!Enum.TryParse<CatoriApp.Core.Objects.Production.ProductionAction>(action, out var parsedAction))
        {
            throw new InvalidOperationException($"Path '{geometry.ItemName}' has an unsupported action '{action}'.");
        }
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["PathName"] = pathName,
            ["SceneId"] = (geometry.SceneId ?? 0).ToString(CultureInfo.InvariantCulture),
            ["CanvasName"] = canvasName,
            ["ControlName"] = GetGeneratedName(control.ControlName, "Item", control.SceneControlId),
            ["HandlerName"] = "Start_" + pathName,
            ["PathJson"] = System.Text.Json.JsonSerializer.Serialize(geometry.ItemDataJson),
            ["Target"] = System.Text.Json.JsonSerializer.Serialize(target),
            ["Action"] = (startsOtherObject || parsedAction is CatoriApp.Core.Objects.Production.ProductionAction.RevealAndStartPath
                or CatoriApp.Core.Objects.Production.ProductionAction.ParkAndDisembark) ? "None" : parsedAction.ToString(),
            ["Duration"] = Number(settings.DurationSeconds),
            ["StartDelay"] = Number(settings.StartDelaySeconds),
            ["TargetDelay"] = Number(settings.TargetDelaySeconds),
            ["RotateWithPath"] = type == "Airplane3DUC" || type is not "SimpleCar" and not "PersonUC" && settings.RotateWithPath ? "true" : "false",
            ["AutoReverse"] = settings.AutoReverse ? "true" : "false",
            ["SpeedRatio"] = Number(settings.SpeedRatio),
            ["AccelerationRatio"] = Number(settings.AccelerationRatio),
            ["DecelerationRatio"] = Number(settings.DecelerationRatio),
            ["ZIndex"] = settings.ZIndex.ToString(CultureInfo.InvariantCulture),
            ["ControlWidth"] = Number(control.Width),
            ["ControlHeight"] = Number(control.Height)
        };
        string registrationTemplate = GetTemplateFor("PathAnimationRegistration").TemplateContent;
        registrationTemplate = PathAnimationAnchorGenerator.Apply(registrationTemplate, type);
        registrationTemplate = PathKeyframeCodeGenerator.Apply(registrationTemplate, sceneName, geometry.ItemName, "keyframes_" + pathName, viewName);
        if (startsOtherObject || parsedAction == CatoriApp.Core.Objects.Production.ProductionAction.RevealAndStartPath)
        {
            registrationTemplate = RevealPathActionGenerator.Apply(registrationTemplate, canvasName, target, settings.TargetDelaySeconds, revealControlName);
        }
        if (parsedAction == CatoriApp.Core.Objects.Production.ProductionAction.ParkAndDisembark)
        {
            if (type != nameof(CatoriUCLibrary.Views.AirplaneUC))
            {
                throw new InvalidOperationException($"Path '{geometry.ItemName}' must animate an airplane to park and disembark.");
            }
            var planes = new SceneControlRepository().GetAll()
                .Where(plane => plane.SceneId.HasValue && sceneIds.Contains(plane.SceneId.Value) && ResolveControlType(plane) == nameof(CatoriUCLibrary.Views.AirplaneUC))
                .Select(plane => GetGeneratedName(plane.ControlName, "Item", plane.SceneControlId)).ToList();
            registrationTemplate = AirplaneParkingActionGenerator.Apply(registrationTemplate, canvasName, planes);
        }
        string setup = FillTemplate(registrationTemplate, values);
        if (type == "Airplane3DUC")
        {
            setup = "if (!CatoriShared.Keyframes.SceneKeyframeStore.Load(" + System.Text.Json.JsonSerializer.Serialize(viewName) + ", " + System.Text.Json.JsonSerializer.Serialize(sceneName) + ").Frames.Any(frame => string.Equals(frame.PathName, " + System.Text.Json.JsonSerializer.Serialize(geometry.ItemName) + ", StringComparison.OrdinalIgnoreCase)))\n{\n_view.@" + values["ControlName"] + ".SetHeading(0);\n}" + Environment.NewLine + setup;
        }
        bool waitsForControlEvent = !string.IsNullOrWhiteSpace(startTemplate) && type != "SimpleCar";
        if (settings.IsDeferred || incomingPath || waitsForControlEvent)
        {
            setup += FillTemplate(GetTemplateFor("PathAnimationDeferred").TemplateContent, values);
        }
        if (parsedAction == CatoriApp.Core.Objects.Production.ProductionAction.StartPath && !startsOtherObject)
        {
            setup += FillTemplate(GetTemplateFor("PathAnimationHandoff").TemplateContent, values);
        }
        bool revealedOnCompletion = pathSettings.Values.Any(value => value.Action == "RevealAndStartPath"
            && value.TargetLayoutItemId == geometry.SceneGeometryId);
        if (revealedOnCompletion)
        {
            string animatedControl = "_view." + values["ControlName"];
            setup += animatedControl + ".Visibility = Visibility.Collapsed;" + Environment.NewLine;
            setup += "System.Windows.Controls.Panel.SetZIndex(" + animatedControl + ", "
                + settings.ZIndex.ToString(CultureInfo.InvariantCulture) + ");" + Environment.NewLine;
        }
        if (type == "SimpleCar" && explicitlyAssigned)
        {
            setup += "RegisterCarKeyframePath(_view." + canvasName + ", "
                + System.Text.Json.JsonSerializer.Serialize("scene-control:" + control.SceneControlId) + ", "
                + System.Text.Json.JsonSerializer.Serialize(control.ControlName) + ", "
                + System.Text.Json.JsonSerializer.Serialize(pathName) + ", "
                + System.Text.Json.JsonSerializer.Serialize(viewName) + ", " + System.Text.Json.JsonSerializer.Serialize(sceneName) + ");" + Environment.NewLine;
        }
        string handlers = string.Empty;
        string cleanup = string.Empty;
        if (!string.IsNullOrWhiteSpace(startTemplate))
        {
            setup += FillTemplate(startTemplate, values);
            handlers = FillTemplate(GetTemplateFor(type + "AnimationStartHandler").TemplateContent, values);
            cleanup = FillTemplate(GetTemplateFor(type + "AnimationStartCleanup").TemplateContent, values);
        }
        if (type == "Airplane3DUC" && explicitlyAssigned && !animatedSceneIds.Contains(geometry.SceneId ?? 0))
        {
            string actor = "_view." + values["ControlName"];
            string handler = values["HandlerName"];
            setup += actor + ".PassengerDropCompleted += " + handler + ";" + Environment.NewLine;
            handlers = "private void " + handler + "(object? sender, EventArgs e)\n{\n"
                + "if (_disposed || " + actor + ".BoardedPilot is null || " + actor + ".BoardedPassenger is null)\n{\nreturn;\n}\n"
                + actor + ".StartEngine(1);\n" + actor + ".StartEngine(2);\n"
                + "_sessions[_view." + canvasName + "].StartPath(" + System.Text.Json.JsonSerializer.Serialize(pathName) + ");\n}\n";
            cleanup = actor + ".PassengerDropCompleted -= " + handler + ";" + Environment.NewLine;
        }
        string entryStarts = explicitlyAssigned && !incomingPath && !settings.IsDeferred && animatedSceneIds.Contains(geometry.SceneId ?? 0)
            ? FillTemplate(GetTemplateFor("PathAnimationSceneEntry").TemplateContent, values) : string.Empty;
        if (type == "SimpleCar" && !string.IsNullOrWhiteSpace(entryStarts))
        {
            entryStarts = "if (!CarHasAuthoredStart("
                + System.Text.Json.JsonSerializer.Serialize(viewName) + ", "
                + System.Text.Json.JsonSerializer.Serialize(sceneName) + ", "
                + System.Text.Json.JsonSerializer.Serialize("scene-control:" + control.SceneControlId) + ", "
                + System.Text.Json.JsonSerializer.Serialize(control.ControlName) + "))\n{\n" + entryStarts + "\n}\n";
        }
        return (setup, handlers, cleanup, entryStarts);
    }

    private static string GetGeneratedName(string name, string category, long id)
    {
        return GeneratedIdentifier.FromName(name) + "_" + category + "_" + id.ToString(CultureInfo.InvariantCulture);
    }

    private static string NormalizeEnumPropertyValue(string sourceFolder, string controlType, string propertyName, string value)
    {
        if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long number))
        {
            return value;
        }
        string propertyType = string.Empty;
        foreach (string file in Directory.EnumerateFiles(sourceFolder, controlType + "*.cs", SearchOption.AllDirectories))
        {
            string source = File.ReadAllText(file);
            var property = Regex.Match(source, @"\bpublic\s+(?:(?:new|virtual|override|required|sealed)\s+)*(?<type>[\w.]+)\??\s+" + Regex.Escape(propertyName) + @"\s*\{");
            if (property.Success)
            {
                propertyType = property.Groups["type"].Value.Split('.').Last();
                break;
            }
        }
        if (string.IsNullOrWhiteSpace(propertyType))
        {
            return value;
        }
        foreach (string file in Directory.EnumerateFiles(sourceFolder, propertyType + ".cs", SearchOption.AllDirectories))
        {
            string source = Regex.Replace(File.ReadAllText(file), @"//[^\r\n]*|/\*[\s\S]*?\*/", string.Empty);
            var declaration = Regex.Match(source, @"\benum\s+" + Regex.Escape(propertyType) + @"(?:\s*:\s*\w+)?\s*\{(?<members>[^}]*)\}");
            if (!declaration.Success)
            {
                continue;
            }
            long next = 0;
            foreach (string member in declaration.Groups["members"].Value.Split(','))
            {
                var entry = Regex.Match(member.Trim(), @"^(?<name>\w+)(?:\s*=\s*(?<value>-?\d+|0[xX][0-9a-fA-F]+))?$");
                if (!entry.Success)
                {
                    if (string.IsNullOrWhiteSpace(member))
                    {
                        continue;
                    }
                    throw new InvalidOperationException($"Cannot resolve enum member '{member.Trim()}' for property '{propertyName}'.");
                }
                string explicitValue = entry.Groups["value"].Value;
                if (!string.IsNullOrWhiteSpace(explicitValue))
                {
                    next = explicitValue.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                        ? Convert.ToInt64(explicitValue[2..], 16)
                        : long.Parse(explicitValue, CultureInfo.InvariantCulture);
                }
                if (next == number)
                {
                    return entry.Groups["name"].Value;
                }
                next++;
            }
            throw new InvalidOperationException($"Value '{value}' has no declared member in enum '{propertyType}' for property '{propertyName}'.");
        }
        return value;
    }

    private static string RenderStringPropertyAssignment(string controlName, string propertyName, string value)
    {
        string name = GeneratedIdentifier.FromName(controlName);
        XmlConvert.VerifyNCName(propertyName);
        // JSON string serialization also supplies an escaped C# string literal.
        string literal = System.Text.Json.JsonSerializer.Serialize(value);
        return "        this.@" + name + ".@" + propertyName + " = Catori.Generated.GeneratedDeploymentRuntime.ResolveJson(" + literal + ");";
    }

    private static string AddControlPropertyAssignmentToken(string template)
    {
        if (template.Contains("{{ControlPropertyAssignments}}", StringComparison.OrdinalIgnoreCase))
        {
            return template;
        }
        var calls = Regex.Matches(template, @"\bInitializeComponent\s*\(\s*\)\s*;");
        if (calls.Count != 1)
        {
            throw new InvalidOperationException("The code-behind template requires a ControlPropertyAssignments token or exactly one InitializeComponent call.");
        }
        Match call = calls[0];
        return template.Insert(call.Index + call.Length, Environment.NewLine + "{{ControlPropertyAssignments}}");
    }

    private static string FindControlSourceFolder(string template, params string[] projectFolders)
    {
        var root = XDocument.Parse(template).Root;
        string declaration = root?.GetNamespaceOfPrefix("ctrls")?.NamespaceName
            ?? throw new InvalidOperationException("The view template must declare its control namespace using the ctrls prefix.");
        var assembly = Regex.Match(declaration, @"(?:^|;)assembly=([^;]+)");
        if (!assembly.Success)
        {
            throw new InvalidOperationException("The view template's control namespace must specify its assembly.");
        }
        string libraryName = assembly.Groups[1].Value;
        var seeds = new List<string>(projectFolders);
        seeds.Add(AppContext.BaseDirectory);
        seeds.Add(TemplateFolder);
        foreach (string seed in seeds)
        {
            if (string.IsNullOrWhiteSpace(seed))
            {
                continue;
            }
            var directory = new DirectoryInfo(Path.GetFullPath(seed));
            for (int level = 0; directory is not null && level < 7; level++, directory = directory.Parent)
            {
                if (!directory.Exists || directory.Parent is null)
                {
                    continue;
                }
                string direct = Path.Combine(directory.FullName, libraryName);
                if (File.Exists(Path.Combine(direct, libraryName + ".csproj")))
                {
                    return direct;
                }
                foreach (string child in Directory.EnumerateDirectories(directory.FullName))
                {
                    string candidate = Path.Combine(child, libraryName);
                    if (File.Exists(Path.Combine(candidate, libraryName + ".csproj")))
                    {
                        return candidate;
                    }
                }
            }
        }
        throw new InvalidOperationException($"Cannot find source for control assembly '{libraryName}' to validate generated properties.");
    }

    private static HashSet<string> GetWritableControlProperties(string sourceFolder, string typeName, HashSet<string> visited)
    {
        var properties = new HashSet<string>(StringComparer.Ordinal);
        if (!visited.Add(typeName))
        {
            return properties;
        }
        // Source inspection avoids reflection and control-specific property lists.
        foreach (string file in Directory.EnumerateFiles(sourceFolder, typeName + "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                || file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            {
                continue;
            }
            string source = File.ReadAllText(file);
            var declaration = Regex.Match(source, @"\bclass\s+" + Regex.Escape(typeName) + @"\b(?:\s*:\s*(?<base>[\w.]+))?");
            if (!declaration.Success)
            {
                continue;
            }
            foreach (Match property in Regex.Matches(source,
                @"\bpublic\s+(?:(?:new|virtual|override|required|sealed)\s+)*[\w.<>,?\[\]]+\s+(?<name>\w+)\s*\{(?<body>(?>[^{}]+|\{(?<Depth>)|\}(?<-Depth>))*)(?(Depth)(?!))\}"))
            {
                string body = property.Groups["body"].Value;
                if (Regex.IsMatch(body, @"\bset\b") && !Regex.IsMatch(body, @"\b(?:private|protected|internal)\s+set\b"))
                {
                    properties.Add(property.Groups["name"].Value);
                }
            }
            string parent = declaration.Groups["base"].Value.Split('.').Last();
            if (!string.IsNullOrWhiteSpace(parent))
            {
                properties.UnionWith(GetWritableControlProperties(sourceFolder, parent, visited));
            }
        }
        return properties;
    }

    private static string RenderControlFragment(XElement control)
    {
        // Prefix declarations belong to the view template, never to individual controls.
        var result = new StringBuilder();
        bool isAirliner = control.Name.LocalName == "Airplane3DUC";
        result.Append(isAirliner ? "<airliner:" : control.Name.LocalName == "Image" ? "<" : "<ctrls:");
        result.Append(control.Name.LocalName);
        if (isAirliner)
        {
            result.Append(" xmlns:airliner=\"clr-namespace:CatoriUCLibrary.Views.Airliner3D;assembly=CatoriUCLibrary\"");
        }
        foreach (var attribute in control.Attributes())
        {
            result.Append(' ');
            result.Append(attribute.Name.LocalName == "Name" ? "x:Name"
                : attribute.Name.LocalName.StartsWith("ItemDropTarget.", StringComparison.Ordinal)
                    ? "ctrls:" + attribute.Name.LocalName : attribute.Name.LocalName);
            result.Append("=\"");
            result.Append(Xml(attribute.Value));
            result.Append('"');
        }
        result.Append(" />");
        return result.ToString();
    }

    private static string AddSceneContentToken(string template)
    {
        if (Regex.IsMatch(template, @"\{\{(?:CanvasScenes|SceneContent|scenexaml)\}\}", RegexOptions.IgnoreCase))
        {
            return template;
        }
        // Older location templates expose an empty canvas instead of a scene-content token.
        // Match structure rather than a particular view or element name.
        var hosts = Regex.Matches(template, @"<Canvas\b[^>]*(?:/\s*>|>\s*</Canvas\s*>)");
        if (hosts.Count != 1)
        {
            throw new InvalidOperationException("The location XAML template needs a scene-content token or exactly one empty canvas to host generated scenes.");
        }
        Match host = hosts[0];
        string content;
        if (Regex.IsMatch(host.Value, @"/\s*>$"))
        {
            content = Regex.Replace(host.Value, @"/\s*>$", ">" + Environment.NewLine + "{{CanvasScenes}}" + Environment.NewLine + "</Canvas>");
        }
        else
        {
            int start = host.Value.IndexOf('>') + 1;
            content = host.Value.Insert(start, Environment.NewLine + "{{CanvasScenes}}" + Environment.NewLine);
        }
        return template[..host.Index] + content + template[(host.Index + host.Length)..];
    }

    private static string ResolveControlType(SceneControlEntity control)
    {
        if (control.ControlType is "PersonItemUC" or "ItemUC" or "GarmentDisplayUC")
        {
            return "ItemUC";
        }
        if (control.ControlProperties.GetProperty("DefinitionPath") == "builtin://ClothesTreeUC")
        {
            return "ClothesTreeUC";
        }
        if (control.ControlProperties.GetProperty("DefinitionPath") == "builtin://Airplane3DUC")
        {
            return "Airplane3DUC";
        }
        if (control.ControlProperties.GetProperty("DefinitionPath") == "builtin://PilotAirplaneUC")
        {
            return "PilotAirplaneUC";
        }
        if (string.Equals(control.ControlProperties.GetProperty("DefinitionPath"), "builtin://SimpleCar", StringComparison.OrdinalIgnoreCase))
        {
            return "SimpleCar";
        }
        // New records use the explicit column. Older records retain their type in metadata.
        if (!string.IsNullOrWhiteSpace(control.ControlType))
        {
            return control.ControlType.Trim();
        }
        try
        {
            return SceneControlTypeResolver.Resolve(new SceneGeometryEntity
            {
                ItemName = control.ControlName,
                ItemType = control.ItemType,
                MajorItemType = control.MajorItemType,
                ControlProperties = control.ControlProperties
            });
        }
        catch (Exception exception)
        {
            exception.Data["Item"] = control.ControlName;
            throw;
        }
    }

    private static string Number(double value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    private static string Xml(string value)
    {
        return System.Security.SecurityElement.Escape(value) ?? string.Empty;
    }

    private static string FillTemplate(string template, IReadOnlyDictionary<string,string> values)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            throw new InvalidOperationException("A required generation template is missing or empty.");
        }
        return Regex.Replace(template, @"\{\{([A-Za-z][A-Za-z0-9]*)\}\}", match =>
        {
            string key = match.Groups[1].Value;
            if (!values.TryGetValue(key, out string? value))
            {
                throw new InvalidOperationException($"Missing value for template token '{key}'.");
            }
            return value;
        });
    }

    private static string GetGeometryResourceKey(SceneGeometryViewModel geometry)
    {
        return GeneratedIdentifier.FromName(geometry.ItemName) + "Geometry_"
            + geometry.SceneGeometryId.ToString(CultureInfo.InvariantCulture);
    }

    private static string GetGeometryXAMLTemplate(SceneGeometryViewModel geometry)
    {
        string name = GetGeneratedName(geometry.ItemName, "Item", geometry.SceneGeometryId);
        bool isHotspot = string.Equals(geometry.MajorItemType, "Hotspot", StringComparison.OrdinalIgnoreCase)
            || !string.IsNullOrWhiteSpace(SceneControlPropertiesSerializer.Deserialize(geometry.MetadataJson).GetProperty("ActionType"));
        CodeTemplateEntity definition = GetTemplateFor(geometry.ItemType);
        string template = definition.TemplateContent;
        var orderedPoints = geometry.CurrentPoints.OrderBy(point => point.PointIndex).ToList();
        var pointValues = new List<string>();
        foreach (var point in orderedPoints)
        {
            // Stored points are canvas coordinates; the template adds the item's canvas offset.
            pointValues.Add(Number(point.X - geometry.X) + "," + Number(point.Y - geometry.Y));
        }
        if ((template.Contains("{{Points}}", StringComparison.OrdinalIgnoreCase)
            || template.Contains("{{X1}}", StringComparison.OrdinalIgnoreCase)) && orderedPoints.Count < 2)
        {
            var exception = new InvalidOperationException($"Geometry '{geometry.ItemName}' requires at least two saved points.");
            exception.Data["Template"] = definition.FilePath;
            exception.Data["Item"] = geometry.ItemName;
            throw exception;
        }
        try
        {
            return FillTemplate(template, new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = name,
            ["ControlName"] = name,
            ["key"] = GetGeometryResourceKey(geometry),
            ["data"] = Xml(geometry.ItemDataJson ?? string.Empty),
            ["Points"] = string.Join(" ", pointValues),
            ["X1"] = Number(orderedPoints.Count > 0 ? orderedPoints[0].X : geometry.X),
            ["Y1"] = Number(orderedPoints.Count > 0 ? orderedPoints[0].Y : geometry.Y),
            ["X2"] = Number(orderedPoints.Count > 1 ? orderedPoints[^1].X : geometry.X + geometry.Width),
            ["Y2"] = Number(orderedPoints.Count > 1 ? orderedPoints[^1].Y : geometry.Y + geometry.Height),
            ["Left"] = Number(geometry.X),
            ["Top"] = Number(geometry.Y),
            ["Width"] = Number(geometry.Width),
            ["Height"] = Number(geometry.Height),
            ["RotationDegrees"] = Number(geometry.RotationDegrees),
            ["color"] = isHotspot ? "Transparent" : Xml(geometry.Color ?? "White"),
            ["Stroke"] = isHotspot ? "Transparent" : Xml(geometry.Color ?? "White"),
            ["Fill"] = "Transparent",
            ["StrokeThickness"] = isHotspot ? "0" : "1",
            ["RadiusX"] = "0",
            ["RadiusY"] = "0",
            ["visibility"] = geometry.IsVisible == false ? "Collapsed" : "Visible",
            ["z"] = geometry.ZIndex.ToString(CultureInfo.InvariantCulture)
            });
        }
        catch (Exception exception)
        {
            exception.Data["Template"] = definition.FilePath;
            exception.Data["Item"] = geometry.ItemName;
            throw;
        }
    }

    private static CodeGenPathEntity GetPathCode(SceneGeometryViewModel screen, CodeTemplateEntity pathtemplate)
    {
        var paths = LayoutItemPathSetSerializer.Parse(screen.ItemDataJson);
        var figures = new List<string>();
        foreach (var thispath in paths.Paths.OrderBy(path => path.Order))
        {
            Geometry.Parse(thispath.WpfPath);
            figures.Add(thispath.WpfPath);
        }
        string key = GetGeometryResourceKey(screen);
        return new CodeGenPathEntity
        {
            PathName = screen.ItemName,
            xamlcodeDef = FillTemplate(pathtemplate.TemplateContent, new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
            {
                ["key"] = key,
                ["data"] = Xml(string.Join(" ", figures))
            })
        };
    }

    public static string ErrorLogPath => GenerationRunLog.Current?.LogPath ?? GenerationRunLog.LastLogPath ?? string.Empty;

    private static ObservableCollection<SceneGeometryViewModel> GetGeometryForGeneration()
    {
        var entity = viewDesignerRepository.GetSceneGeometrys(_location.ViewId).Select(SceneGeometryViewModel.FromEntity);
        // Export receives linked items from every screen; generation validates screen support separately.
        return new ObservableCollection<SceneGeometryViewModel>(entity);
    }

    public static GenerationInput GetData
        (long locationId, long version)
    {
        var location = new ViewRepository().Get(locationId); 
        var scenes = new ViewSceneRepository();
        var locationScenes = scenes.GetForView(locationId).ToList();
        var settings = new PathProductionSettingsService();
        var parts = new ScenePartAssignmentService();
        var components = new SceneLayoutComponentAssignmentService();
        var relationships = new ViewRelationshipService();
        var items = location.WorldType == ViewWorldType.ThreeDimensional
            ? new ObservableCollection<SceneGeometryViewModel>() : GetGeometryForGeneration();
        GenerationInput result;
        result = new GenerationInput
            {
                View = location,
                ScreenGeometrys = items,
                Scenes = locationScenes.Where(scene => scene.ViewId == locationId).ToList(),
                AllScenes = locationScenes,
                Version = version,
                PartImages = new ProductBomDesignerService().GetParts()
                   .ToDictionary(part => part.PartId, part => part.ImagePath ?? string.Empty)
            };
            foreach (var item in items)
            {
                if (UIHelper.IsPlayablePath(item))
                {
                    result.PathSettings.Add(item.SceneGeometryId, settings.Get(item.SceneGeometryId));
                    if (parts.GetAssignment(item.SceneGeometryId) is { } assignment)
                        result.Parts.Add(item.SceneGeometryId, assignment);
                    if (components.GetAssigned(item.SceneGeometryId) is { } component)
                        result.Components.Add(item.SceneGeometryId, component);
                }
            }
   
        return result;
    }

  
}










