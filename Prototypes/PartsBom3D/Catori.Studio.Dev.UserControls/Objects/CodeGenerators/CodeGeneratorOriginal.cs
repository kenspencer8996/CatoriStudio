using CatoriUCLibrary.Views;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Objects;
using CatoriApp.Core.Objects.Production;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls;
using ViewDesignerUserControls.Views;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Brushes = System.Windows.Media.Brushes;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators
{
    public class CodeGeneratorOriginal
    {
        public static ViewDesignerView Host;
        private static ViewRepository locationRepository;
        private static long _locationId;
        private static ViewDesignerRepository viewDesignerRepository = new(ViewDesignerRepository.DefaultDatabasePath);
        private const string FactoryControlPanelKind = "FactoryControlPanel";
        private const string PersonControlKind = "PersonUC";
        private static StudioDesignerSettings _designerSettings;
        private static ObservableCollection<SceneGeometryViewModel> _sceneGeometrys;

        public static bool IsPersonControl(SceneGeometryViewModel? item)
      => item != null && string.Equals(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.ComponentKind, PersonControlKind, StringComparison.OrdinalIgnoreCase);
        public static void GenerateCSharpForAllLayouts(ObservableCollection<SceneGeometryViewModel> sceneGeometrys,long locationId,
            StudioDesignerSettings designerSettings, bool showDialogs = true)
        {
            _locationId = locationId;
            _designerSettings = designerSettings;
            _sceneGeometrys = sceneGeometrys;
            locationRepository = new ViewRepository(ViewDesignerRepository.DefaultDatabasePath);
            _sceneGeometrys = sceneGeometrys; 
            var partAssignments = new ViewPartAssignmentService(ViewDesignerRepository.DefaultDatabasePath);
            var componentAssignments = new ViewComponentAssignmentService(ViewDesignerRepository.DefaultDatabasePath);
            var pathSettingsService = new PathProductionSettingsService(ViewDesignerRepository.DefaultDatabasePath);
            var robotTasks = BuildRobotTasks();
            var validation = ValidateCodeGeneration(partAssignments, robotTasks);
            if (showDialogs)
            {
                if (!ShowCodeGenerationValidation(validation))
                    return;
            }
            else
            {
                string[] errors = validation.Where(issue => issue.IsError).Select(issue => issue.Message).ToArray();
                if (errors.Length > 0)
                    throw new InvalidOperationException("Code generation validation failed: " + string.Join("; ", errors));
            }

            long generationVersion = checked(_designerSettings.CodeGenerationVersion + 1);
            string locationName = locationRepository.Get(_locationId)?.ViewName
                ?? throw new InvalidOperationException($"Studio location {_locationId} was not found.");
            string controllerName = GlobalUsercontrolItems.ToCamelIdentifier(locationName) + "Controller";
            bool isStartImage = string.Equals(locationName, UIHelper.StartImageViewName, StringComparison.OrdinalIgnoreCase);
            long generatedViewId = isStartImage
                ? _locationId
                : new ViewDesignerRepository(Host.CatoriDatabasePath)
                    .GetViewIdByName(locationName)
                    ?? throw new InvalidOperationException(
                        $"View '{locationName}' was not found in the configured Catori database.");

            string outputFolder = @"C:\Development\CodeGerated";
            string codefolder = System.IO.Path.Combine(GloalDesigner.GameAppPath, "Controllers"                                                                                                                                                                                             );
            string controllerClassName = $"{ToIdentifier(locationName)}Controller";
            string codefile = System.IO.Path.Combine(
                codefolder,$"{controllerClassName}.cs"
            );
            bool subControllerAlreadyExists = System.IO.File.Exists(codefile);
            string customCodefile = System.IO.Path.Combine(
                codefolder,
                $"{controllerClassName}.Custom.cs"
            );
            string screenmapfolder = outputFolder;
            string screenmapfile = System.IO.Path.Combine(screenmapfolder, $"AnimationLayoutScreenMap_{generatedViewId}.png");

            System.IO.Directory.CreateDirectory(codefolder);
            System.IO.Directory.CreateDirectory(screenmapfolder);
            string code = ""; ///_pathHandlerConveyo11.Start();
            string codestart = "";
            string declarations = "// Generated code for location layout items" + Environment.NewLine;
            code += "private void SetupAnimations()\r\n{\r\n";
            code += "    try\r\n    {\r\n";
            CodeGenerator generator = new CodeGenerator();
            code += $"var generatedView = new CatoriServices.Objects.database.Views.ViewRepository().GetByNameAsync({GlobalUsercontrolItems.ToStringLiteral(locationName)}).GetAwaiter().GetResult()" + Environment.NewLine;
            code += $"    ?? throw new InvalidOperationException({GlobalUsercontrolItems.ToStringLiteral($"View '{locationName}' was not found in the game database. Export the Studio location before running generated code.")});" + Environment.NewLine;
            code += "_locationId = generatedView.ViewId;" + Environment.NewLine;
            code += "var layoutItems = _layoutItemService.GetByViewIdAsync(_locationId).GetAwaiter().GetResult();" + Environment.NewLine;
            code += "var productionPaths = new CatoriServices.Objects.database.Production.ProductionLayoutRepository().GetPaths(_locationId).ToDictionary(path => path.PathName, StringComparer.OrdinalIgnoreCase);" + Environment.NewLine;
            code += "PathAnimationOptions ? options = new PathAnimationOptions();" + Environment.NewLine;
            code += "options.Duration = TimeSpan.FromSeconds(2);" + Environment.NewLine;
            code += "options.InitialScale = .73;" + Environment.NewLine;
            code += "options.AutoStart = false;" + Environment.NewLine;
            code += "PathAnimationOptions droneOptions = new PathAnimationOptions();" + Environment.NewLine;
            code += "droneOptions.Duration = TimeSpan.FromSeconds(2);" + Environment.NewLine;
            code += "droneOptions.InitialScale = .73;" + Environment.NewLine;
            code += "droneOptions.AutoStart = false;" + Environment.NewLine;
            code += "droneOptions.RotateWithPath = false;" + Environment.NewLine;
            code += "droneOptions.ControlWidth = 100;" + Environment.NewLine;
            code += "droneOptions.ControlHeight = 100;" + Environment.NewLine;
            codestart += "public void StartProduction()" + Environment.NewLine + "{" + Environment.NewLine;
            foreach (var layoutItem in _sceneGeometrys.Where(UIHelper.IsPlayablePath))
            {
                var pathSettings = pathSettingsService.Get(layoutItem.SceneGeometryId);
                string safeName = GlobalUsercontrolItems.ToIdentifier(layoutItem.ItemName);
                string handlerName = "_pathHandler" + safeName;
                string handlerDefinition = "PathAnimationHandle " + handlerName + ";";
                var assignment = partAssignments.GetAssignment(layoutItem.SceneGeometryId);
                var componentAssignment = componentAssignments.GetAssigned(layoutItem.SceneGeometryId);
                string productPrefix = assignment != null
                    ? GlobalUsercontrolItems.ToCamelIdentifier(assignment.PartName)
                    : componentAssignment != null
                        ? GlobalUsercontrolItems.ToCamelIdentifier(componentAssignment.Name)
                        : "unassigned";
                string productNameOnly = $"{productPrefix}_part{layoutItem.SceneGeometryId}_productUC";
                declarations += "FrameworkElement " + productNameOnly + ";" + Environment.NewLine;
                declarations += handlerDefinition + Environment.NewLine;
                string imagePath = assignment?.ImagePath ?? componentAssignment?.ImagePath ?? string.Empty;
                string productionPathVariable = "productionPath" + safeName;
                code += $"productionPaths.TryGetValue({GlobalUsercontrolItems.ToStringLiteral(layoutItem.ItemName)}, out var {productionPathVariable});{Environment.NewLine}";
                if (assignment == null && componentAssignment == null)
                    code += $"// WARNING: {layoutItem.ItemName} has no dropped product assignment.{Environment.NewLine}";
                else if (assignment != null)
                    code += $"// Assigned product: {assignment.PartName} (PartId {assignment.PartId}){Environment.NewLine}";
                else
                    code += $"// Assigned Studio component: {componentAssignment!.Name}{Environment.NewLine}";
                var pickupActions = robotTasks
                    .Where(task => task.PickupPath?.SceneGeometryId == layoutItem.SceneGeometryId)
                    .ToList();
                bool isRobotDropTarget = robotTasks.Any(task =>
                    task.DropPath?.SceneGeometryId == layoutItem.SceneGeometryId);
                var pickupAction = pickupActions.FirstOrDefault();
                string targetName = pickupAction?.Robot.ItemName ?? string.Empty;
                string nextAction = pickupAction == null ? string.Empty : "Pickup";
                bool startsAnotherPath = string.Equals(pathSettings.Action,
                    nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase);
                if (startsAnotherPath)
                {
                    if (pathSettings.TargetLayoutItemId is not long startTargetId)
                        throw new InvalidOperationException(
                            $"Path '{layoutItem.ItemName}' uses StartPath but has no target path.");
                    var startTarget = _sceneGeometrys.FirstOrDefault(item =>
                        item.SceneGeometryId == startTargetId && UIHelper.IsPlayablePath(item))
                        ?? throw new InvalidOperationException(
                            $"Path '{layoutItem.ItemName}' has an invalid StartPath target ({startTargetId}).");
                    targetName = startTarget.ItemName;
                    nextAction = nameof(ProductionAction.StartPath);
                }
                else if (string.Equals(pathSettings.Action, nameof(ProductionAction.TransitionToView), StringComparison.OrdinalIgnoreCase)
                    && pathSettings.TargetViewId is long configuredViewId)
                {
                    targetName = viewDesignerRepository.GetViewName(configuredViewId) ?? string.Empty;
                    nextAction = nameof(ProductionAction.TransitionToView);
                }
                else if (pathSettings.TargetLayoutItemId is long configuredTargetId)
                {
                    var configuredTarget = viewDesignerRepository.GetAllSceneGeometrys()
                        .FirstOrDefault(item => item.SceneGeometryId == configuredTargetId);
                    if (configuredTarget != null) targetName = configuredTarget.ItemName;
                    nextAction = string.Equals(pathSettings.Action, nameof(ProductionAction.None),
                        StringComparison.OrdinalIgnoreCase) ? string.Empty : pathSettings.Action;
                }
                if (pickupActions.Count == 0 && !isRobotDropTarget)
                    code += $"// WARNING: {layoutItem.ItemName} is not connected to a robot.{Environment.NewLine}";
                else if (pickupActions.Count == 0)
                    code += $"// {layoutItem.ItemName} is fed by a robot and has no outgoing pickup robot.{Environment.NewLine}";
                else if (pickupActions.Count > 1)
                    code += $"// ERROR: {layoutItem.ItemName} has multiple pickup robots; using {targetName}.{Environment.NewLine}";
                string fallbackImage = "string.IsNullOrWhiteSpace(" + productionPathVariable + "?.PartImagePath) ? " + GlobalUsercontrolItems.ToStringLiteral(imagePath) + " : " + productionPathVariable + ".PartImagePath";
                string productInstance = componentAssignment != null
                    ? productNameOnly + " = CatoriUCLibrary.Views.VisualParts.VisualObjectControlFactory.Create(" + GlobalUsercontrolItems.ToStringLiteral(componentAssignment.ComponentKind) + ", " + GlobalUsercontrolItems.ToStringLiteral(componentAssignment.DefinitionPath) + ") ?? new ProductUC(" + fallbackImage + ");"
                    : productNameOnly + " = new ProductUC(" + fallbackImage + ");";
                code += productInstance + Environment.NewLine;
                string productionIdentity = $"{layoutItem.MajorItemType} {layoutItem.ItemType} {layoutItem.ItemName} {componentAssignment?.Name}";
                bool isDronePath = productionIdentity.Contains("drone", StringComparison.OrdinalIgnoreCase);
                string configuredOptions = "options";
                if (pathSettings.TargetLayoutItemId.HasValue || pathSettings.TargetViewId.HasValue || pathSettings.ControlWidth.HasValue
                    || pathSettings.ControlHeight.HasValue || pathSettings.IsDeferred || isDronePath
                    || pathSettings.StartDelaySeconds > 0 || pathSettings.RetractLandingGearOnStart
                    || pathSettings.LowerLandingGearOnStart || pathSettings.LowerLandingGearOnEnd
                    || componentAssignment != null)
                {
                    configuredOptions = "options" + safeName;
                    code += $"var {configuredOptions} = new PathAnimationOptions {{{Environment.NewLine}";
                    code += $"    Duration = TimeSpan.FromSeconds({pathSettings.DurationSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)}), StartDelay = TimeSpan.FromSeconds({pathSettings.StartDelaySeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)}), AutoStart = false,{Environment.NewLine}";
                    code += $"    RotateWithPath = {pathSettings.RotateWithPath.ToString().ToLowerInvariant()}, AutoReverse = {pathSettings.AutoReverse.ToString().ToLowerInvariant()},{Environment.NewLine}";
                    code += $"    SpeedRatio = {pathSettings.SpeedRatio.ToString(System.Globalization.CultureInfo.InvariantCulture)}, AccelerationRatio = {pathSettings.AccelerationRatio.ToString(System.Globalization.CultureInfo.InvariantCulture)}, DecelerationRatio = {pathSettings.DecelerationRatio.ToString(System.Globalization.CultureInfo.InvariantCulture)},{Environment.NewLine}";
                    code += $"    ZIndex = {pathSettings.ZIndex}, InitialScale = .73";
                    if (pathSettings.LowerLandingGearOnStart || pathSettings.RetractLandingGearOnStart)
                        code += ", Started = control => { if (control is CatoriUCLibrary.Views.AirplaneUC airplane) _ = airplane.SetLandingGearAsync(" + (pathSettings.LowerLandingGearOnStart ? "true" : "false") + ", TimeSpan.FromMilliseconds(650)); }";
                    if (pathSettings.LowerLandingGearOnEnd)
                        code += ", Completed = control => { if (control is CatoriUCLibrary.Views.AirplaneUC airplane) _ = airplane.SetLandingGearAsync(true, TimeSpan.FromMilliseconds(650)); }";
                    double? controlWidth = pathSettings.ControlWidth ?? componentAssignment?.InitialWidth;
                    double? controlHeight = pathSettings.ControlHeight ?? componentAssignment?.InitialHeight;
                    if (controlWidth.HasValue) code += $", ControlWidth = {controlWidth.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
                    if (controlHeight.HasValue) code += $", ControlHeight = {controlHeight.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
                    code += Environment.NewLine + "};" + Environment.NewLine;
                }
                code += generator.GenerateCodeForLayoutItemPath(layoutItem, productNameOnly, handlerName, targetName, nextAction,
                    "string.IsNullOrWhiteSpace(" + productionPathVariable + "?.PartName) ? "
                        + GlobalUsercontrolItems.ToStringLiteral(assignment?.PartName ?? componentAssignment?.Name ?? $"{layoutItem.ItemName}Part")
                        + " : " + productionPathVariable + ".PartName",
                    configuredOptions) + Environment.NewLine;
                code += $"_productionSession.Add({handlerName});{Environment.NewLine}";
                // A drone is a visual/control choice, not necessarily a downstream path.
                // Use the explicit Deferred setting to decide whether StartRoots starts it.
                if (pathSettings.IsDeferred)
                    code += $"_productionSession.AddDeferredPath({GlobalUsercontrolItems.ToStringLiteral(layoutItem.ItemName)});{Environment.NewLine}";
            }
            foreach (var sourcePath in _sceneGeometrys.Where(UIHelper.IsPlayablePath))
            {
                var settings = pathSettingsService.Get(sourcePath.SceneGeometryId);
                if (!string.Equals(settings.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase)
                    || settings.TargetLayoutItemId is not long targetId) continue;
                var targetPath = _sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == targetId && UIHelper.IsPlayablePath(item));
                if (targetPath == null) continue;
                code += $"_productionSession.AddPathHandoff({GlobalUsercontrolItems.ToStringLiteral(sourcePath.ItemName)}, {GlobalUsercontrolItems.ToStringLiteral(targetPath.ItemName)}, TimeSpan.FromSeconds({settings.TargetDelaySeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)}));{Environment.NewLine}";
            }
            code += "foreach (var task in _robotTasks)" + Environment.NewLine;
            code += "    if (!string.IsNullOrWhiteSpace(task.DropPath)) _productionSession.AddDropHandoff(task.RobotName, task.DropPath);" + Environment.NewLine;
            declarations += GenerateRobotTaskCode();
            declarations += "private readonly PathAnimationSession _productionSession = new();" + Environment.NewLine;
            code += "    }" + Environment.NewLine;
            code += "    catch (Exception ex)" + Environment.NewLine;
            code += "    {" + Environment.NewLine;
            code += "        System.Diagnostics.Debug.WriteLine($\"SetupAnimations failed: {ex}\");" + Environment.NewLine;
            code += "        throw;" + Environment.NewLine;
            code += "    }" + Environment.NewLine;
            code += "}" + Environment.NewLine + Environment.NewLine;
            code += "protected override void OnAnimationCompleted(AnimationCompleteMessage message)" + Environment.NewLine;
            code += "{" + Environment.NewLine;
            code += "    switch (message.Action)" + Environment.NewLine;
            code += "    {" + Environment.NewLine;
            code += "        case ProductionAction.None:" + Environment.NewLine;
            code += "            break;" + Environment.NewLine;
            code += "        case ProductionAction.Pickup:" + Environment.NewLine;
            code += "            break;" + Environment.NewLine;
            code += "        case ProductionAction.Drop:" + Environment.NewLine;
            code += "            break;" + Environment.NewLine;
            code += "        case ProductionAction.DronePickup:" + Environment.NewLine;
            foreach (var sourcePath in _sceneGeometrys.Where(UIHelper.IsPlayablePath))
            {
                var settings = pathSettingsService.Get(sourcePath.SceneGeometryId);
                if (!string.Equals(settings.Action, nameof(ProductionAction.DronePickup), StringComparison.OrdinalIgnoreCase)
                    || settings.TargetLayoutItemId is not long targetId) continue;
                var targetPath = _sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == targetId && UIHelper.IsPlayablePath(item));
                if (targetPath == null) continue;
                code += $"            if (string.Equals(message.TargetName, {GlobalUsercontrolItems.ToStringLiteral(targetPath.ItemName)}, StringComparison.OrdinalIgnoreCase)) _pathHandler{GlobalUsercontrolItems.ToIdentifier(targetPath.ItemName)}.Start();" + Environment.NewLine;
            }
            code += "            break;" + Environment.NewLine;
            code += "        case ProductionAction.StartPath:" + Environment.NewLine;
            code += "            // PathAnimationSession starts the configured target with its assigned control." + Environment.NewLine;
            code += "            break;" + Environment.NewLine;
            code += "        case ProductionAction.TransitionToView:" + Environment.NewLine;
            code += "            _ = TransitionToViewViewAsync(message.TargetName);" + Environment.NewLine;
            code += "            break;" + Environment.NewLine;
            code += "        default:" + Environment.NewLine;
            code += "            break;" + Environment.NewLine;
            code += "    }" + Environment.NewLine;
            code += "    System.Diagnostics.Debug.WriteLine($\"Animation completed: {message.AnimationName}; part: {message.PartName}; action: {message.Action}\");" + Environment.NewLine;
            code += "    OnGeneratedAnimationCompleted(message);" + Environment.NewLine;
            code = declarations + Environment.NewLine + code + "}" + Environment.NewLine;
            codestart += "var robotConfigurations = new CatoriServices.Objects.database.Production.ProductionLayoutRepository().GetRobots(_locationId);" + Environment.NewLine;
            codestart += "foreach (var configuration in robotConfigurations)" + Environment.NewLine;
            codestart += "{" + Environment.NewLine;
            codestart += "    var robot = _view.LoadedRobotArms.FirstOrDefault(candidate =>" + Environment.NewLine;
            codestart += "        string.Equals(candidate.AnimationTargetName, configuration.RobotName, StringComparison.Ordinal));" + Environment.NewLine;
            codestart += "    if (robot == null) continue;" + Environment.NewLine;
            codestart += "    robot.ReleasePartAtDrop = configuration.ReleasePartAtDrop;" + Environment.NewLine;
            codestart += "    robot.OutputPartImagePath = configuration.OutputPartImagePath;" + Environment.NewLine;
            codestart += "}" + Environment.NewLine;
            codestart += "_productionSession.StartRoots();" + Environment.NewLine;
            codestart += "OnGeneratedProductionStarted();" + Environment.NewLine;
            codestart += "}" + Environment.NewLine;
            string completeControllerCode = generator.GenerateCompleteViewController(
                code,
                codestart,
                GeneratePeopleCode(),
                GenerateFactoryControlPanelCode(),
                generationVersion,
                controllerClassName
            );
            System.IO.File.WriteAllText(codefile, completeControllerCode);
            //if (!System.IO.File.Exists(customCodefile))
            //{
            //    System.IO.File.WriteAllText(
            //        customCodefile,
            //        generator.GenerateDefaultViewSubControllerPartial(controllerClassName)
            //    );
            //}
            StudioDesignerSettingsStore.SaveCodeGenerationVersion(
                _designerSettings,
                generationVersion
            );
            ViewEntity? generatedView = locationRepository.Get(_locationId);
            if (generatedView?.CreateStartupButton == true
                && (!subControllerAlreadyExists
                    || !StartupViewViewButtonGenerator.ButtonExists(generatedViewId, locationName)))
            {
                try
                {
                    StartupViewViewButtonGenerator.UpdateForView(
                        generatedViewId,
                        locationName,
                        viewDesignerRepository);
                }
                catch (Exception exception)
                {
                    MessageBox.Show(
                        $"The location code was generated, but its StartupView button could not be created.\n\n{exception.Message}",
                        "Startup Button Generation Failed",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            if (showDialogs)
            {
                CaptureScreenToFile(screenmapfile);
                ShowGenerationCompleteDialog(codefolder, codefile);
            }
        }

        private static string GeneratePeopleCode()
        {
            var people = _sceneGeometrys.Where(IsPersonControl).ToList();
            var builder = new System.Text.StringBuilder();
            foreach (var item in people)
            {
                builder.AppendLine($"private PersonUC? _{GlobalUsercontrolItems.ToCamelIdentifier(item.ItemName)};");
            }
            builder.AppendLine();
            builder.AppendLine("private void SetupPeople()");
            builder.AppendLine("{");
            builder.AppendLine("    try");
            builder.AppendLine("    {");
            foreach (var item in people)
            {
                LayoutComponentMetadata metadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)!;
                string variable = "_" + GlobalUsercontrolItems.ToCamelIdentifier(item.ItemName);
                builder.AppendLine($"        {variable} = _view.MainCanvas.Children.OfType<PersonUC>().FirstOrDefault(person =>");
                builder.AppendLine($"            string.Equals(person.ToolTip as string, {GlobalUsercontrolItems.ToStringLiteral(item.ItemName)}, StringComparison.OrdinalIgnoreCase))");
                builder.AppendLine("            ?? CatoriApp.Core.Objects.Shared.GlobalAllApps.GetPerson(new CatoriApp.Core.Objects.Shared.PersonMetadata(");
                builder.AppendLine($"                {GlobalUsercontrolItems.ToStringLiteral(GlobalUsercontrolItems.ToIdentifier(item.ItemName))},");
                builder.AppendLine($"                {item.Width.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
                builder.AppendLine($"                {item.Height.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
                builder.AppendLine($"                PersonActivity.{metadata.StartActivity},");
                builder.AppendLine($"                {metadata.PersonIsDragEnabled.ToString().ToLowerInvariant()},");
                builder.AppendLine($"                {metadata.PersonArmEditingEnabled.ToString().ToLowerInvariant()},");
                builder.AppendLine($"                {GlobalUsercontrolItems.ToStringLiteral(metadata.AvatarSettingsJson)},");
                builder.AppendLine($"                PersonRole.{metadata.Role}));");
                builder.AppendLine($"        {variable}.ToolTip = {GlobalUsercontrolItems.ToStringLiteral(item.ItemName)};");
                builder.AppendLine($"        Canvas.SetLeft({variable}, {item.X.ToString(System.Globalization.CultureInfo.InvariantCulture)});");
                builder.AppendLine($"        Canvas.SetTop({variable}, {item.Y.ToString(System.Globalization.CultureInfo.InvariantCulture)});");
                builder.AppendLine($"        Panel.SetZIndex({variable}, {Math.Max(2200, CanvasHelper.ToCanvasZ(item.ZIndex))});");
                builder.AppendLine($"        if ({variable}.Parent == null)");
                builder.AppendLine("        {");
                builder.AppendLine($"            _view.MainCanvas.Children.Add({variable});");
                builder.AppendLine("        }");
                builder.AppendLine();
            }
            builder.AppendLine("    }");
            builder.AppendLine("    catch (Exception ex)");
            builder.AppendLine("    {");
            builder.AppendLine("        System.Diagnostics.Debug.WriteLine($\"SetupPeople failed: {ex}\");");
            builder.AppendLine("        throw;");
            builder.AppendLine("    }");
            builder.AppendLine("}");
            if (people.Count == 0)
            {
                builder.AppendLine("// No people are configured for this location.");
            }
            return builder.ToString();
        }

        private static string GenerateFactoryControlPanelCode()
        {
            var panels = _sceneGeometrys.Where(IsFactoryControlPanel).ToList();
            var people = _sceneGeometrys.Where(IsPersonControl).ToList();
            var builder = new System.Text.StringBuilder();
            foreach (var item in panels)
            {
                builder.AppendLine($"private FactoryControlPanelUC? _{GlobalUsercontrolItems.ToCamelIdentifier(item.ItemName)};");
            }
            builder.AppendLine();
            builder.AppendLine("private void SetupFactoryControlPanels()");
            builder.AppendLine("{");
            builder.AppendLine("    try");
            builder.AppendLine("    {");
            foreach (var item in panels)
            {
                LayoutComponentMetadata metadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)!;
                string variable = "_" + GlobalUsercontrolItems.ToCamelIdentifier(item.ItemName);
                builder.AppendLine($"        {variable} = new FactoryControlPanelUC"); builder.AppendLine("        {");
                builder.AppendLine($"            Name = {GlobalUsercontrolItems.ToStringLiteral(GlobalUsercontrolItems.ToIdentifier(item.ItemName))},");
                builder.AppendLine($"            Width = {item.Width.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
                builder.AppendLine($"            Height = {item.Height.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
                builder.AppendLine($"            Mode = FactoryControlPanelMode.{metadata.PanelMode},");
                builder.AppendLine($"            AnimationTargetName = {GlobalUsercontrolItems.ToStringLiteral(metadata.AnimationTargetName)},");
                builder.AppendLine($"            ActivationRadius = {metadata.ActivationRadius.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
                builder.AppendLine("            IsDragEnabled = false,");
                if (!string.IsNullOrWhiteSpace(metadata.TargetPersonName))
                {
                    var generatedPerson = people.FirstOrDefault(person => string.Equals(person.ItemName, metadata.TargetPersonName, StringComparison.OrdinalIgnoreCase));
                    string targetExpression = generatedPerson == null
                        ? "_view." + GlobalUsercontrolItems.ToIdentifier(metadata.TargetPersonName)
                        : "_" + GlobalUsercontrolItems.ToCamelIdentifier(generatedPerson.ItemName);
                    builder.AppendLine($"            TargetPerson = {targetExpression}");
                }
                builder.AppendLine("        };");
                builder.AppendLine($"        Canvas.SetLeft({variable}, {item.X.ToString(System.Globalization.CultureInfo.InvariantCulture)});");
                builder.AppendLine($"        Canvas.SetTop({variable}, {item.Y.ToString(System.Globalization.CultureInfo.InvariantCulture)});");
                builder.AppendLine($"        Panel.SetZIndex({variable}, {Math.Max(2200, CanvasHelper.ToCanvasZ(item.ZIndex))});");
                builder.AppendLine($"        _view.MainCanvas.Children.Add({variable});"); builder.AppendLine();
            }
            builder.AppendLine("    }"); builder.AppendLine("    catch (Exception ex)"); builder.AppendLine("    {");
            builder.AppendLine("        System.Diagnostics.Debug.WriteLine($\"SetupFactoryControlPanels failed: {ex}\");");
            builder.AppendLine("        throw;"); builder.AppendLine("    }"); builder.AppendLine("}");
            if (panels.Count == 0) builder.AppendLine("// No factory control panels are configured for this location.");
            return builder.ToString();
        }
        internal static bool IsFactoryControlPanel(SceneGeometryViewModel? item)
       => item != null && string.Equals(LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.ComponentKind, FactoryControlPanelKind, StringComparison.OrdinalIgnoreCase);

        public static IReadOnlyList<CodeGenerationValidationIssue> ValidateCodeGeneration(
            ViewPartAssignmentService partAssignments, IReadOnlyList<RobotLayoutTask> robotTasks)
        {
            var issues = new List<CodeGenerationValidationIssue>();
            var paths = _sceneGeometrys.Where(UIHelper.IsPlayablePath).ToList();

            foreach (var path in paths)
            {
                if (partAssignments.GetAssignment(path.SceneGeometryId) == null)
                    issues.Add(new(false, $"{path.ItemName} � no product"));

                var pickupRobots = robotTasks.Where(task =>
                    task.PickupPath?.SceneGeometryId == path.SceneGeometryId).ToList();
                var dropRobots = robotTasks.Where(task =>
                    task.DropPath?.SceneGeometryId == path.SceneGeometryId).ToList();
                if (pickupRobots.Count == 0 && dropRobots.Count == 0)
                    issues.Add(new(false, $"{path.ItemName} � no handoff"));
                if (pickupRobots.Count > 1)
                    issues.Add(new(true, $"{path.ItemName} � assigned to multiple pickup robots"));
                if (dropRobots.Count > 1)
                    issues.Add(new(true, $"{path.ItemName} � assigned to multiple drop robots"));
            }

            foreach (var robot in robotTasks)
            {
                if (robot.PickupPath == null)
                    issues.Add(new(false, $"{robot.Robot.ItemName} � no pickup path"));
                if (robot.DropPath == null)
                    issues.Add(new(false, $"{robot.Robot.ItemName} � no drop path"));
                if (robot.PickupPath != null && robot.DropPath != null
                    && robot.PickupPath.SceneGeometryId == robot.DropPath.SceneGeometryId)
                    issues.Add(new(true, $"{robot.Robot.ItemName} � pickup and drop use the same path"));
            }

            foreach (var duplicate in paths.GroupBy(path => GlobalUsercontrolItems.ToIdentifier(path.ItemName), StringComparer.OrdinalIgnoreCase)
                        .Where(group => group.Count() > 1))
                issues.Add(new(true, $"{string.Join(", ", duplicate.Select(path => path.ItemName))} � duplicate generated code name"));

            return issues;
        }

        private static bool ShowCodeGenerationValidation(IReadOnlyList<CodeGenerationValidationIssue> issues)
        {
            int errors = issues.Count(issue => issue.IsError);
            int warnings = issues.Count - errors;
            var proceedButton = new Button
            {
                Content = errors == 0 ? "Generate" : "Fix Errors",
                Width = 105,
                IsDefault = true,
                Margin = new Thickness(6, 0, 0, 0)
            };
            var cancelButton = new Button { Content = "Cancel", Width = 90, IsCancel = true, Margin = new Thickness(6, 0, 0, 0) };
            bool proceed = false;
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(cancelButton); buttons.Children.Add(proceedButton);
            var issuePanel = new StackPanel();
            foreach (var issue in issues)
                issuePanel.Children.Add(new TextBlock
                {
                    Text = $"{(issue.IsError ? "?" : "?")} {issue.Message}",
                    Foreground = issue.IsError ? Brushes.DarkRed : Brushes.DarkGoldenrod,
                    FontSize = 14,
                    Margin = new Thickness(0, 2, 0, 2),
                    TextWrapping = TextWrapping.Wrap
                });
            if (issues.Count == 0)
                issuePanel.Children.Add(new TextBlock { Text = "? No validation issues found.", Foreground = Brushes.DarkGreen, FontSize = 14 });
            var content = new StackPanel { Margin = new Thickness(18) };
            content.Children.Add(new TextBlock
            {
                Text = $"{errors} Error{(errors == 1 ? "" : "s")}    {warnings} Warning{(warnings == 1 ? "" : "s")}",
                FontSize = 20,
                FontWeight = FontWeights.SemiBold
            });
            content.Children.Add(new ScrollViewer
            {
                Content = issuePanel,
                MaxHeight = 360,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 14, 0, 18)
            });
            content.Children.Add(buttons);
            var dialog = new Window
            {
                Title = "Code Generation Validation",
                Content = content,
                Width = 620,
                SizeToContent = SizeToContent.Height,
                MaxHeight = 600,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(Host),
                ShowInTaskbar = false,
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(198, 231, 237))
            };
            proceedButton.Click += (_, _) =>
            {
                if (errors == 0)
                {
                    proceed = true; dialog.Close();
                }
                else dialog.Close();
            };
            dialog.ShowDialog();
            return proceed;
        }

        private static void ShowGenerationCompleteDialog(string folder, string codeFile)
        {
            var openFolderButton = new Button { Content = "Open Folder", Width = 105, IsDefault = true, Margin = new Thickness(6, 0, 0, 0) };
            var closeButton = new Button { Content = "Close", Width = 90, IsCancel = true, Margin = new Thickness(6, 0, 0, 0) };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(closeButton); buttons.Children.Add(openFolderButton);
            var content = new StackPanel { Margin = new Thickness(18) };
            content.Children.Add(new TextBlock { Text = "C# code generation is complete.", FontSize = 17, FontWeight = FontWeights.SemiBold });
            content.Children.Add(new TextBlock { Text = codeFile, Margin = new Thickness(0, 8, 0, 16), TextWrapping = TextWrapping.Wrap });
            content.Children.Add(buttons);
            var dialog = new Window
            {
                Title = "Code Generation",
                Content = content,
                Width = 540,
                SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(Host),
                ShowInTaskbar = false,
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(198, 231, 237))
            };
            openFolderButton.Click += (_, _) =>
            {
                try
                {
                    System.Diagnostics.Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"\"{folder}\"",
                        UseShellExecute = true
                    });
                    dialog.Close();
                }
                catch (Exception ex)
                {
                    StudioMessageBox.Show(dialog, $"The generated folder could not be opened.\n\n{ex.Message}",
                        "Open Generated Folder", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            dialog.ShowDialog();
        }

        public static IReadOnlyList<RobotLayoutTask> BuildRobotTasks()
        {
            // New items use the temporary ID 0 until SaveChanges inserts them. There
            // may be several such items, so they cannot be used as dictionary keys.
            // Grouping also keeps this lookup safe if a stale duplicate persisted ID
            // is present in the in-memory collection.
            var itemsById = _sceneGeometrys
                .Where(item => item.SceneGeometryId > 0)
                .GroupBy(item => item.SceneGeometryId)
                .ToDictionary(group => group.Key, group => group.First());
            var tasks = new List<RobotLayoutTask>();
            foreach (var robot in _sceneGeometrys.Where(item => string.Equals(item.MajorItemType, "Robot", StringComparison.OrdinalIgnoreCase)))
            {
                SceneGeometryViewModel? Resolve(string role)
                {
                    var connection = robot.RobotConnections.FirstOrDefault(item =>
                        string.Equals(item.RelationshipType, role, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(item.Role, role, StringComparison.OrdinalIgnoreCase));
                    return connection != null && itemsById.TryGetValue(connection.TargetLayoutItemId, out var path) ? path : null;
                }
                tasks.Add(new RobotLayoutTask(robot, Resolve("Pickup"), Resolve("Drop"), robot.RobotPoses.ToList()));
            }
            return tasks;
        }

        private static string GenerateRobotTaskCode()
        {
            var builder = new System.Text.StringBuilder();
            builder.AppendLine();
            builder.AppendLine("private readonly record struct GeneratedRobotTask(string RobotName, string? PickupPath, string? DropPath, double[][] Poses);");
            builder.AppendLine("private readonly List<GeneratedRobotTask> _robotTasks = new()");
            builder.AppendLine("{");
            foreach (var task in BuildRobotTasks())
            {
                string robotName = JsonSerializer.Serialize(task.Robot.ItemName);
                string pickup = task.PickupPath == null ? "null" : JsonSerializer.Serialize(task.PickupPath.ItemName);
                string drop = task.DropPath == null ? "null" : JsonSerializer.Serialize(task.DropPath.ItemName);
                string poses = "new double[][] { " + string.Join(", ", task.Poses.Select(p =>
                {
                    var angles = JsonSerializer.Deserialize<double[]>(p.Pose) ?? [];
                    return "new double[] { " + string.Join(", ", angles.Select(angle => angle.ToString(System.Globalization.CultureInfo.InvariantCulture))) + " }";
                })) + " }";
                builder.AppendLine($"    new({robotName}, {pickup}, {drop}, {poses}),");
                if (task.PickupPath == null) builder.AppendLine($"    // WARNING: {task.Robot.ItemName} has no Pickup path.");
                if (task.DropPath == null) builder.AppendLine($"    // WARNING: {task.Robot.ItemName} has no Drop path.");
            }
            builder.AppendLine("};");
            return builder.ToString();
        }
        private static void CaptureScreenToFile(string filePath)
        {
            try
            {
                // Get screen dimensions
                int screenWidth = (int)SystemParameters.PrimaryScreenWidth;
                int screenHeight = (int)SystemParameters.PrimaryScreenHeight;

                // Create a bitmap to store the screenshot
                using (Bitmap bmp = new Bitmap(screenWidth, screenHeight))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        // Copy from screen starting at (0,0)
                        g.CopyFromScreen(0, 0, 0, 0, bmp.Size);
                    }

                    // Save to file
                    bmp.Save(filePath, ImageFormat.Png);
                }
            }
            catch (Exception ex)
            {
                StudioMessageBox.Show($"Error capturing screen:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        internal static string ToIdentifier(string value)
        {
            if(string.IsNullOrWhiteSpace(value))return "LayoutItem";
            var builder=new StringBuilder();
            foreach(char character in value)
                builder.Append(char.IsLetterOrDigit(character)||character=='_'?character:'_');
            if(char.IsDigit(builder[0]))builder.Insert(0,'_');
            return builder.ToString();
        }

        internal static string ToCamelIdentifier(string value)
        {
            string identifier=ToIdentifier(value);
            return identifier.Length==0
                ?"product"
                :char.ToLowerInvariant(identifier[0])+identifier[1..];
        }

        internal static string ToStringLiteral(string? value)
        {
            string escaped=(value??string.Empty)
                .Replace("\\","\\\\")
                .Replace("\"","\\\"")
                .Replace("\r","\\r")
                .Replace("\n","\\n");
            return $"\"{escaped}\"";
        }

        internal string GenerateCodeForLayoutItemPath(
            SceneGeometryViewModel layoutItem,
            string productcode,string pathHandlerName,
            string targetName,string nextAction,string partNameExpression,
            string optionsExpression="options")
        {
            
            string codeReturn = string.Empty;
            if (layoutItem == null)
                throw new ArgumentNullException(nameof(layoutItem));
            StringBuilder codeBuilder = new StringBuilder();
            string codeLine = string.Empty;
            // Generate code for the layout item
            codeLine = $"// Code for Layout Item: {layoutItem.ItemName}";
            codeBuilder.AppendLine(codeLine);
            codeLine = $"var layoutItem{layoutItem.SceneGeometryId} = layoutItems.FirstOrDefault(item => string.Equals(item.ItemName, {ToStringLiteral(layoutItem.ItemName)}, StringComparison.OrdinalIgnoreCase))";
            codeBuilder.AppendLine(codeLine);
            codeBuilder.AppendLine($"    ?? layoutItems.FirstOrDefault(item => item.SceneGeometryId == {layoutItem.SceneGeometryId})");
            codeBuilder.AppendLine($"    ?? throw new InvalidOperationException($\"Layout item '{layoutItem.ItemName.Replace("\"","\\\"")}' was not found in location {{_locationId}}.\");");
            string escapedName=layoutItem.ItemName.Replace("\\","\\\\").Replace("\"","\\\"");
            codeLine = $"{pathHandlerName} = GameAnimationHelper.AddControlOnPath(\"{escapedName}\", {partNameExpression}, {ToStringLiteral(targetName)}, {ToStringLiteral(nextAction)}, _view.MainCanvas,";
            codeBuilder.AppendLine(codeLine);
            codeLine = $"    {productcode}, layoutItem{layoutItem.SceneGeometryId}.ItemDataJson ?? string.Empty, {optionsExpression});";
            codeBuilder.AppendLine(codeLine);
            //    _pathAnimationHandler2 = GameAnimationHelper.AddControlOnPath(viewModel.ViewName, _view.MainCanvas,
            //part2SimpleUC, _sceneGeometryViewModels[1].ItemDataJson, options);

            // Add more properties as needed
            // Output the generated code
            codeReturn = codeBuilder.ToString();
            return codeReturn;
        }

        internal string GenerateCompleteViewSubController(
            string animationCode,
            string productionStartCode,
            string peopleCode,
            string factoryControlCode,
            long generationVersion,
            string className)
        {
            string versionText = generationVersion.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var builder = new StringBuilder();
            builder.Append(GenerationHelper.GetStartFileText());
            builder.AppendLine($"//  CODE GENERATION VERSION: {versionText}");
            builder.AppendLine();
            AppendControllerUsings(builder);
            builder.AppendLine("namespace CatoriApp.Game.Controllers.ViewSubControllers");
            builder.AppendLine("{");
            builder.AppendLine($"    // Generated by Catori.Studio.Dev, generation {versionText}. Regenerate in Studio; do not edit by hand.");
            builder.AppendLine($"    [System.CodeDom.Compiler.GeneratedCode(\"Catori.Studio.Dev\", \"{versionText}\")]");
            builder.AppendLine($"    public partial class {className} : ViewSubControllerBase, IViewSubController");
            builder.AppendLine("    {");
            builder.AppendLine($"        public const long GeneratedCodeVersion = {versionText};");
            AppendPartialMethodDeclarations(builder);
            AppendIndentedGeneratedCode(builder, animationCode, 2);
            AppendIndentedGeneratedCode(builder, peopleCode, 2);
            AppendIndentedGeneratedCode(builder, factoryControlCode, 2);
            AppendConstructor(builder, className);
            AppendIndentedGeneratedCode(builder, productionStartCode, 2);
            AppendControllerTail(builder);
            return builder.ToString();
        }

        internal string GenerateDefaultViewSubControllerPartial(string className)
        {
            var builder = new StringBuilder();
            builder.AppendLine("// ============================================================");
            builder.AppendLine("//  CREATED ONCE BY CATORI.STUDIO.DEV");
            builder.AppendLine("//");
            builder.AppendLine("//  This is the user-editable half of the location controller.");
            builder.AppendLine("//  Studio will not overwrite this file after it is created.");
            builder.AppendLine("// ============================================================");
            builder.AppendLine();
            builder.AppendLine("using CatoriApp.Game.Objects.AnimationOnPath;");
            builder.AppendLine();
            builder.AppendLine("namespace CatoriApp.Game.Controllers.ViewSubControllers");
            builder.AppendLine("{");
            builder.AppendLine($"    public partial class {className}");
            builder.AppendLine("    {");
            AppendDefaultPartialMethod(builder, "OnGeneratedViewInitialized", "Add one-time location initialization here.");
            AppendDefaultPartialMethod(builder, "OnGeneratedProductionStarted", "Add custom production-start behavior here.");
            AppendDefaultPartialMethod(builder, "OnGeneratedProductionStopping", "Add custom production-stop behavior here.");
            builder.AppendLine("        partial void OnGeneratedAnimationCompleted(AnimationCompleteMessage message)");
            builder.AppendLine("        {");
            builder.AppendLine("            // Add location-specific animation completion behavior here.");
            builder.AppendLine("        }");
            builder.AppendLine("    }");
            builder.AppendLine("}");
            return builder.ToString();
        }

        private static void AppendControllerUsings(StringBuilder builder)
        {
            string[] namespaces =
            {
                "CatoriApp.Core.Objects.Production",
                "CatoriApp.Game.Objects.AnimationOnPath",
                "CatoriApp.Game.Objects.Hotspots",
                "CatoriServices.Objects.database.Production",
                "CatoriUCLibrary.Views.FactoryControls",
                "CatoriUCLibrary.Views.Person",
                "CatoriUCLibrary.Views",
                "System",
                "System.Collections.Generic",
                "System.Linq",
                "System.Windows.Controls"
            };
            foreach (string item in namespaces)
            {
                builder.AppendLine($"using {item};");
            }
            builder.AppendLine();
        }

        private static void AppendPartialMethodDeclarations(StringBuilder builder)
        {
            builder.AppendLine();
            builder.AppendLine("        partial void OnGeneratedViewInitialized();");
            builder.AppendLine("        partial void OnGeneratedProductionStarted();");
            builder.AppendLine("        partial void OnGeneratedProductionStopping();");
            builder.AppendLine("        partial void OnGeneratedAnimationCompleted(AnimationCompleteMessage message);");
            builder.AppendLine();
        }

        private static void AppendConstructor(StringBuilder builder, string className)
        {
            builder.AppendLine();
            builder.AppendLine($"        public {className}(View_UC view, long locationId)");
            builder.AppendLine("            : base(locationId, view)");
            builder.AppendLine("        {");
            builder.AppendLine("            base._view = view;");
            builder.AppendLine("            _locationId = locationId;");
            builder.AppendLine("            InitializeViewFeature(\"static airplanes\", SetupStaticAirplanes);");
            builder.AppendLine("            InitializeViewFeature(\"people\", SetupPeople);");
            builder.AppendLine("            InitializeViewFeature(\"factory control panels\", SetupFactoryControlPanels);");
            builder.AppendLine("            InitializeViewFeature(\"path animations\", SetupAnimations);");
            builder.AppendLine("            InitializeViewFeature(\"hotspots\", () =>");
            builder.AppendLine("                HotspotLayer.Attach(_view.MainCanvas, LoadLayoutItemsNow(), _view, _productionSession.StartPath));");
            builder.AppendLine("            OnGeneratedViewInitialized();");
            builder.AppendLine("        }");
            builder.AppendLine();
        }

        private static void AppendControllerTail(StringBuilder builder)
        {
            builder.AppendLine();
            builder.AppendLine("        public void StopProduction()");
            builder.AppendLine("        {");
            builder.AppendLine("            OnGeneratedProductionStopping();");
            builder.AppendLine("            _productionSession.StopAll();");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        public void LoadPaths()");
            builder.AppendLine("        {");
            builder.AppendLine("            // Paths are loaded by SetupAnimations.");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        public void OnAnimationCompleted()");
            builder.AppendLine("        {");
            builder.AppendLine("        }");
            builder.AppendLine("    }");
            builder.AppendLine("}");
        }

        private static void AppendDefaultPartialMethod(StringBuilder builder, string methodName, string comment)
        {
            builder.AppendLine($"        partial void {methodName}()");
            builder.AppendLine("        {");
            builder.AppendLine($"            // {comment}");
            builder.AppendLine("        }");
            builder.AppendLine();
        }

        private static void AppendIndentedGeneratedCode(StringBuilder builder, string code, int indentationLevel)
        {
            string indentation = new(' ', indentationLevel * 4);
            using var reader = new System.IO.StringReader(code);
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0)
                {
                    builder.AppendLine();
                    continue;
                }
                builder.Append(indentation);
                builder.AppendLine(line);
            }
        }
    }
}
