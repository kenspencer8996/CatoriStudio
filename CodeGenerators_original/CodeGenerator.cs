
using Catori.Studio.Dev.Data.Data;
using CatoriApp.Game.Objects.AnimationOnPath;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Views;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public class CodeGenerator : CodeGeneratorBase
{
    private static CodeTemplateEntity xamlCode  = new();
    private static CodeTemplateEntity csharpCode = new();
    private static CodeTemplateEntity customCode = new();
    private static SceneGeometryRepository viewDesignerRepository = new SceneGeometryRepository();
    private static ViewModel _location;
    public static bool IsPersonControl(SceneGeometryViewModel? item) => item != null
        && string.Equals(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.ComponentKind, "PersonUC", StringComparison.OrdinalIgnoreCase);

    public static bool IsFactoryControlPanel(SceneGeometryViewModel? item) => item != null
        && string.Equals(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.ComponentKind, "FactoryControlPanel", StringComparison.OrdinalIgnoreCase);

    public static void GenerateCodeForAllLayouts(
        ViewModel location, StudioDesignerSettings designerSettings, string catoriappmainpath , string catorigameappmainpath, bool showDialogs = true)
    {
        using var run = GenerationRunLog.Begin();
        GenerationRunLog.Current?.View(location.ViewId, $"View {location.ViewId}");
        try
        {
            _location = location;
            LoadTemplatesFromFolder();
            var DataForCodeGeneration = GetData( location.ViewId, checked(designerSettings.CodeGenerationVersion + 1));
            GenerationRunLog.Current?.View(location.ViewId, location.ViewName);
            //get list of controls.
            //match controls to DataForCodeGeneration components to find controls on view
            //create xmls for each control and replace tag
            //Create xaml for each control  and replace tag
            xamlCode = GetTemplateFor("View");
            var pathxaml = GetTemplateFor("PathGeometryTemplate");
            string pathXML = string.Empty;
            foreach (var item in DataForCodeGeneration.ScreenGeometrys)
            {
                CodeGenPathEntity codePaths = GetPathCode(DataForCodeGeneration, pathxaml);
                pathXML += codePaths.xamlcodeDef + Environment.NewLine;
            }
            string xamlwithpathoutput = "";
            xamlwithpathoutput = xamlCode.TemplateContent.Replace("{{ViewIdentifier}}", DataForCodeGeneration.View.ViewName)
                .Replace("{{PathGeometry}}", pathXML);  


            var output2 = new CodeGenerationTemplateRenderer_Controls(DataForCodeGeneration).Render();
            GeneratedFileWriter.Write(GameProjectFolder, output2);
            StudioDesignerSettingsStore.SaveCodeGenerationVersion(designerSettings, DataForCodeGeneration.Version);
            if (showDialogs)
                StudioMessageBox.Show($"Generated XAML and UI controllers for {DataForCodeGeneration.View.ViewName} in {GameProjectFolder}.",
                    "Code Generation", MessageBoxButton.OK, MessageBoxImage.Information);

        }
        catch (Exception ex)
        {
            CodeGenCommon.LogFailure($"View {location.ViewId}; version: {designerSettings.CodeGenerationVersion}", ex);
            // Batch callers catch failures per location and continue with the next one.
            if (!showDialogs)
                throw;
            StudioMessageBox.Show($"Code generation failed: {ex.Message}\n\nDetails: {ErrorLogPath}",
                "Code Generation", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static CodeGenPathEntity GetPathCode(GenerationInput dataForCodeGeneration,CodeTemplateEntity pathtemplate)
    {
        CodeGenPathEntity pathout = new CodeGenPathEntity();
        foreach (var screen in dataForCodeGeneration.ScreenGeometrys)
        {
            if (screen.ItemType == "Path")
            {
                var paths = LayoutItemPathSetSerializer.Parse(screen.ItemDataJson);
                var pathExpressions = new List<string>();
                int index = 0;
                string pathdata = string.Empty;
                foreach (var thispath in paths.Paths.OrderBy(path => path.Order))
                {
                    _ = Geometry.Parse(thispath.WpfPath);
                    pathdata = thispath.WpfPath;
                    //string key = name + "Geometry" + index++;
                    //_resources.Add(RenderTemplate("Geometry", ("key", key), ("data", Xml(path.WpfPath))));
                    //pathExpressions.Add(RenderTemplate("AnimationPath", ("key", Literal(key)), ("partName", Literal(path.PartName))));
                }
                string key = screen.ItemName + "Geometry";
                pathout.PathName = screen.ItemName;
                //CCode1 = new CodeGenerationTemplateRenderer_Path(dataForCodeGeneration, screen).Render(),
                pathout.xamlcodeDef = pathtemplate.TemplateContent.Replace("{{key}}", key).Replace("{{data}}", pathdata);

            }
        }          
        return pathout;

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
        var locations = new ViewRepository().GetAll();
        var location = locations.Single(value => value.ViewId == locationId);
        var scenes = new ViewSceneRepository();
        var allScenes = locations.SelectMany(value => scenes.GetForView(value.ViewId)).ToList();
        var settings = new PathProductionSettingsService();
        var parts = new ScenePartAssignmentService();
        var components = new SceneLayoutComponentAssignmentService();
        var relationships = new ViewRelationshipService();
        var items = GetGeometryForGeneration();
        GenerationInput result;
        result = new GenerationInput
            {
                View = location,
                ScreenGeometrys = items,
                Scenes = allScenes.Where(scene => scene.ViewId == locationId).ToList(),
                AllScenes = allScenes,
                Views = locations,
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
                if (string.Equals(item.MajorItemType, "Robot", StringComparison.OrdinalIgnoreCase))
                    result.Robots.Add(item.SceneGeometryId, relationships.GetRobotPathAssignment(locationId, item.SceneGeometryId));
            }
   
        return result;
    }

  
}
