using CatoriUCLibrary.Views;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators.Helpers;
using CatoriApp.Core.Objects.Production;
using CatoriApp.Game.Objects.AnimationOnPath;
using CatoriShared.AnimationHelpers;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Controllers;
using ViewDesignerUserControls.Objects.GeometryTools;
using ViewDesignerUserControls.Views;
using ViewDesignerUserControls.Views.GenericLabels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Numerics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Shapes;
namespace Catori.Studio.Dev.UserControls.Controllers.Helpers
{
    public partial class PlayerHelper : ControllerHelperBase
    {
        private CatoriShared.Keyframes.SceneKeyframeWatcher? _keyframeWatcher;
        private PathPlaybackSettingsSnapshot? _playbackSettings;
        private PathPlaybackSettingsSnapshot PlaybackSettings => _playbackSettings ??= new PathPlaybackSettingsSnapshot();
        private readonly Dictionary<string, Action<string>> _keyframeHandlers = new(StringComparer.OrdinalIgnoreCase);
        public readonly PathAnimationSession _productionSession = new();
        private readonly List<FrameworkElement> _playbackAirplanes = new();
        SceneGeometryRepository viewDesignerRepository = new();
        ViewDesignerViewController _designerViewController;
        internal PlayerHelper(ViewDesignerView view, ViewDesignerViewController controller)
        {
            _view = view;
            _designerViewController = controller;
            _view.Unloaded += (_, _) => StopProductLines();
            _productionSession.PlaybackChanged += _view.RefreshPlaybackDiagnostics;
        }
        /// <summary>
        /// Runs animations for all playable paths in the current scene, applying handoffs, deferred starts, and chained StartPath actions.
        /// </summary>
        internal void RunPathAnimations(ObservableCollection<SceneGeometryViewModel> sceneGeometrys, bool startSceneEntry = false, bool startPaused = false, string? continuationName = null, string? continuationType = null)
        {
            if (_view.IsKeyframePanelOpen)
            {
                return;
            }
            StopProductLines();
            if (startPaused) _productionSession.Pause();
            _playbackSettings = new PathPlaybackSettingsSnapshot();
            var robotTasks = RobotCodeGenHelper.BuildRobotTasks(sceneGeometrys).Where(task => task.Poses.Count > 0).ToList();
            var handoffs = BuildPathRunHandoffs(sceneGeometrys);

            var preparationOrder = StudioSceneContinuationResolver.OrderForPreparation(
                sceneGeometrys.Where(UIHelper.IsPlayablePath), GetPlaybackControls());
            foreach (var layoutItem in preparationOrder)
            {
                StartProductLine(layoutItem, handoffs, false);
            }

            foreach (var task in robotTasks)
            {
                if (task.DropPath != null)
                    _productionSession.AddDropHandoff(task.Robot.ItemName, task.DropPath.ItemName);
            }
            ConfigurePathHandoffs(_productionSession, sceneGeometrys);
            _productionSession.StartRoots();
            var revealSettingsService = PlaybackSettings;
            var revealTargetIds = sceneGeometrys.Where(UIHelper.IsPlayablePath)
                .Select(path => revealSettingsService.Get(path.SceneGeometryId))
                .Where(settings => settings.Action == nameof(ProductionAction.RevealAndStartPath))
                .Select(settings => settings.TargetLayoutItemId).ToHashSet();
            var revealTargetNames = sceneGeometrys.Where(path => revealTargetIds.Contains(path.SceneGeometryId))
                .Select(path => path.ItemName).ToHashSet();
            // Deferred paths wait for a handoff, but their placed components
            // remain visible and selectable at the beginning of the path.
            foreach (var handle in _productionSession.Handles)
            {
                if (handle.Host.Visibility == Visibility.Collapsed
                    && handle.Host.Content is FrameworkElement component
                    && _playbackAirplanes.Contains(component)
                    && !revealTargetNames.Contains(handle.AnimationName)
                    && sceneGeometrys.Any(path => path.ItemName == handle.AnimationName
                        && PlaybackSettings.Get(path.SceneGeometryId).IsDeferred))
                {
                    handle.Host.Visibility = Visibility.Visible;
                }
            }

            if (startSceneEntry && continuationType is not null)
            {
                var continuation = StudioSceneContinuationResolver.Resolve(continuationName, continuationType, GetPlaybackControls());
                if (continuation is { } target)
                {
                    var entryPath = sceneGeometrys.FirstOrDefault(path => path.SceneGeometryId == target.PathId && UIHelper.IsPlayablePath(path))
                        ?? throw new InvalidOperationException($"Continuation path {target.PathId} is missing from the arriving scene.");
                    var handle = _productionSession.Handles.FirstOrDefault(value => value.AnimationName == entryPath.ItemName);
                    if (handle is not null && !handle.IsActive && !handle.IsComplete)
                    {
                        _productionSession.StartPath(entryPath.ItemName);
                        KeyframeExecutionLog.Write?.Invoke($"Scene continuation started: control={target.ControlId}, path={entryPath.ItemName}");
                    }
                }
            }
        }

        /// <summary>
        /// Configures path handoffs.
        /// </summary>
        private void ConfigurePathHandoffs(PathAnimationSession session,
            ObservableCollection<SceneGeometryViewModel> sceneGeometrys)
        {
            var service = PlaybackSettings;
            foreach (var source in sceneGeometrys.Where(UIHelper.IsPlayablePath))
            {
                var settings = service.Get(source.SceneGeometryId);
                if (settings.IsDeferred) session.AddDeferredPath(source.ItemName);
                bool dronePickup = string.Equals(settings.Action, nameof(ProductionAction.DronePickup), StringComparison.OrdinalIgnoreCase);
                if ((!dronePickup && settings.Action != nameof(ProductionAction.RevealAndStartPath) && !string.Equals(settings.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase))
                    || settings.TargetLayoutItemId is not long targetId) continue;
                var target = sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == targetId && UIHelper.IsPlayablePath(item));
                if (target == null) continue;
                // A chained target is never a production root. Persist that fact so
                // Studio playback and subsequently generated game code agree.
                var targetSettings = service.Get(target.SceneGeometryId);
                if (!targetSettings.IsDeferred)
                {
                    targetSettings.IsDeferred = true;
                    service.Save(targetSettings);
                }
                session.AddDeferredPath(target.ItemName);
                bool targetHasOwnComponent = sceneGeometrys.Any(item =>
                    LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.TaxiPathLayoutItemId == target.SceneGeometryId);
                if (settings.Action == nameof(ProductionAction.RevealAndStartPath))
                {
                    var handle = session.Handles.FirstOrDefault(candidate => candidate.AnimationName == target.ItemName);
                    if (handle != null)
                    {
                        handle.Host.Visibility = Visibility.Collapsed;
                    }
                }
                if (!dronePickup && settings.Action != nameof(ProductionAction.RevealAndStartPath)
                    && !settings.TargetControlId.HasValue && !targetHasOwnComponent)
                    session.AddPathHandoff(source.ItemName, target.ItemName, TimeSpan.FromSeconds(settings.TargetDelaySeconds));
            }
        }

        /// <summary>
        /// Starts production playback for the currently selected production path/item.
        /// </summary>
        internal void RunSelectedProductLine(SceneGeometryViewModel _selectedGeometry,
            ObservableCollection<SceneGeometryViewModel> sceneGeometrys)
        {
            if (_view.IsKeyframePanelOpen)
            {
                return;
            }
            StopProductLines();
            if (_selectedGeometry == null || !UIHelper.IsPlayablePath(_selectedGeometry))
            {
                StudioMessageBox.Show("Select a conveyor path that has been drawn, then press Play.",
                    "Play Conveyor", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var preparation = Stopwatch.StartNew();
            _playbackSettings = new PathPlaybackSettingsSnapshot();
            var handoffs = BuildPathRunHandoffs(sceneGeometrys);
            var service = PlaybackSettings;
            var visited = new HashSet<long>();
            var pending = new Queue<SceneGeometryViewModel>();
            pending.Enqueue(_selectedGeometry);
            var controls = GetPlaybackControls();
            while (pending.TryDequeue(out var current))
            {
                if (!visited.Add(current.SceneGeometryId))
                {
                    continue;
                }
                StartProductLine(current, handoffs, false);
                var settings = service.Get(current.SceneGeometryId);
                var targets = new List<long>();
                if ((settings.Action == nameof(ProductionAction.RevealAndStartPath)
                    || string.Equals(settings.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(settings.Action, nameof(ProductionAction.DronePickup), StringComparison.OrdinalIgnoreCase))
                    && settings.TargetLayoutItemId is long targetId)
                {
                    targets.Add(targetId);
                }
                if (_keyframeWatcher is not null)
                {
                    targets.AddRange(KeyframeStartPathResolver.GetTargets(_keyframeWatcher.Current, current.ItemName, controls));
                }
                foreach (long target in targets.Distinct())
                {
                    var targetPath = sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == target
                        && item.SceneId == _selectedGeometry.SceneId && UIHelper.IsPlayablePath(item));
                    if (targetPath is null)
                    {
                        throw new InvalidOperationException($"Playback target path {target} is missing from this scene.");
                    }
                    pending.Enqueue(targetPath);
                }
            }
            ConfigurePathHandoffs(_productionSession, sceneGeometrys);
            preparation.Stop();
            KeyframeExecutionLog.Write?.Invoke($"Playback prepared: path={_selectedGeometry.ItemName}, paths={visited.Count}, elapsed={preparation.Elapsed.TotalMilliseconds:0.###}ms");
            _productionSession.StartPath(_selectedGeometry.ItemName);
        }



        /// <summary>
        /// Performs the controller operation 'Build Production Handoffs'.
        /// </summary>
        public IReadOnlyDictionary<long, ProductionHandoff> BuildPathRunHandoffs(ObservableCollection<SceneGeometryViewModel> sceneGeometrys)
        {
            var handoffs = BuildProductionHandoffs(RobotCodeGenHelper.BuildRobotTasks(sceneGeometrys).Where(task => task.Poses.Count > 0)).ToDictionary();
            var service = PlaybackSettings;
            foreach (var path in sceneGeometrys.Where(UIHelper.IsPlayablePath))
            {
                var settings = service.Get(path.SceneGeometryId);
                if (!Enum.TryParse<ProductionAction>(settings.Action, true, out var action)) continue;
                if (action == ProductionAction.TransitionToView && settings.TargetViewId is long locationId)
                {
                    string targetName = viewDesignerRepository.GetViewName(locationId) ?? string.Empty;
                    handoffs[path.SceneGeometryId] = new ProductionHandoff(targetName, action);
                }
                else if (settings.TargetLayoutItemId is long targetId)
                {
                    var target = sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == targetId);
                    if (target != null) handoffs[path.SceneGeometryId] = new ProductionHandoff(target.ItemName, action);
                }
            }
            return handoffs;
        }

        /// <summary>
        /// Performs the controller operation 'Build Production Handoffs'.
        /// </summary>
        private static IReadOnlyDictionary<long, ProductionHandoff> BuildProductionHandoffs(
            IEnumerable<RobotLayoutTask> robotTasks)
        {
            var handoffs = new Dictionary<long, ProductionHandoff>();
            foreach (var task in robotTasks)
            {
                if (task.PickupPath != null)
                    handoffs[task.PickupPath.SceneGeometryId] =
                        new ProductionHandoff(task.Robot.ItemName, ProductionAction.Pickup);
            }
            return handoffs;
        }

        /// <summary>
        /// Performs the controller operation 'Start Product Line'.
        /// </summary>
        private void StartProductLine(SceneGeometryViewModel layoutItem,
            IReadOnlyDictionary<long, ProductionHandoff> handoffs, bool startImmediately = true)
        {
            try
            {
                // Use the same assignment source as the labels shown on the designer.
                // This keeps playback and the visible PartA/PartB badges in lockstep.
                var assignment = _view.PartSelectorControl.GetAssignment(layoutItem.SceneGeometryId);
                var componentAssignmentService = new SceneLayoutComponentAssignmentService();
                var assignedComponent = componentAssignmentService.GetAssigned(layoutItem.SceneGeometryId);
                var component = assignedComponent ?? (assignment == null
                    ? new StudioViewComponentService().GetAll()
                        .FirstOrDefault(value => string.Equals(value.Name, layoutItem.MajorItemType, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(value.Name, layoutItem.ItemName, StringComparison.OrdinalIgnoreCase))
                    : null);
                string? animationImagePath = assignedComponent?.ImagePath ?? assignment?.ImagePath ?? component?.ImagePath;
                string animationPartName = assignedComponent?.Name ?? assignment?.PartName ?? component?.Name ?? $"{layoutItem.ItemName}Part";
                Debug.WriteLine($"Starting path '{layoutItem.ItemName}' with part " +
                    $"'{animationPartName}' and image '{animationImagePath ?? "<none>"}'.");
                var placedAirplane = _view.DesignCanvas.Children.OfType<FrameworkElement>()
                    .FirstOrDefault(airplane => airplane.Tag is SceneGeometryViewModel item
                        && LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.TaxiPathLayoutItemId == layoutItem.SceneGeometryId);
                var chainAirplane = placedAirplane ?? FindAirplaneForPath(layoutItem);
                // Starting a downstream path directly must borrow the placed
                // component too. Already borrowed components wait for the chain handoff.
                if (placedAirplane == null && chainAirplane != null && !_playbackAirplanes.Contains(chainAirplane))
                {
                    placedAirplane = chainAirplane;
                }
                // Linked paths receive the existing actor at handoff. Their legacy
                // part assignment must not create an unrelated visible control.
                FrameworkElement part = placedAirplane
                    ?? (chainAirplane != null
                        ? new CatoriUCLibrary.Views.ProductUC(null)
                        : CatoriUCLibrary.Views.VisualParts.VisualObjectControlFactory.Create(
                            component?.ComponentKind, component?.DefinitionPath)
                            ?? new CatoriUCLibrary.Views.ProductUC(animationImagePath));
                if (placedAirplane != null)
                {
                    _playbackAirplanes.Add(placedAirplane);
                    GameAnimationHelper.DetachFromParent(placedAirplane);
                    StudioAirlinerPlaybackReset.Apply(placedAirplane, true);
                }
                else
                {
                    part.Width = component?.InitialWidth ?? 50;
                    part.Height = component?.InitialHeight ?? 50;
                }
                _keyframeWatcher ??= new CatoriShared.Keyframes.SceneKeyframeWatcher(
                    CatoriShared.Keyframes.SceneKeyframeStore.FileName(_designerViewController.KeyframeViewName
                        ?? throw new InvalidOperationException("Select a view before playback."), _designerViewController.KeyframeSceneName
                        ?? throw new InvalidOperationException("Select a scene before playback.")), _view.Dispatcher);
                var pathFrames = new CatoriShared.Keyframes.Keyframes
                {
                    Frames = _keyframeWatcher.Current.Frames.Where(frame => string.Equals(frame.PathName, layoutItem.ItemName, StringComparison.OrdinalIgnoreCase)).ToList()
                };
                var processor = new CatoriShared.Keyframes.KeyframeProcessor(pathFrames,
                    CatoriShared.Keyframes.SceneKeyframeStore.PathLength(LayoutItemPathSetSerializer.GetFirstPath(layoutItem.ItemDataJson)));
                _keyframeWatcher.DefinitionsChanged += definitions =>
                {
                    pathFrames.Frames = definitions.Frames.Where(frame => string.Equals(frame.PathName, layoutItem.ItemName, StringComparison.OrdinalIgnoreCase)).ToList();
                    processor.Reset();
                };
                foreach (var namedControl in _view.DesignCanvas.Children.OfType<FrameworkElement>().Concat(_playbackAirplanes).Append(part).Distinct())
                {
                    if (namedControl is CatoriInterfaces.IAnimationPlaybackControl playbackControl)
                    {
                        _productionSession.RegisterPlaybackControl(playbackControl);
                    }
                    if (namedControl is CatoriInterfaces.IKeyframeAnimatable animatable)
                    {
                        string name = namedControl.Tag is SceneGeometryViewModel geometry ? geometry.ItemName : namedControl.Name;
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            _keyframeHandlers[name] = animatable.ExecuteKeyframe;
                            if (namedControl.Tag is SceneGeometryViewModel instance)
                            {
                                _keyframeHandlers["scene-control:" + instance.SceneGeometryId] = animatable.ExecuteKeyframe;
                            }
                        }
                    }
                }
                processor.KeyframeActionTriggered += action =>
                {
                    string keyframeNumbers = string.Join(", ", _keyframeWatcher!.Current.Frames
                        .Select((frame, index) => frame.Actions.Contains(action) ? (index + 1).ToString() : null)
                        .Where(number => number is not null));
                    string distances = string.Join(", ", pathFrames.Frames.Where(frame => frame.Actions.Contains(action)).Select(frame => frame.KeyframeDistance));
                    if (_keyframeHandlers.TryGetValue(action.ControlName, out var handler))
                    {
                        KeyframeExecutionLog.Write?.Invoke($"Keyframe executing: keyframe={keyframeNumbers}, view={_designerViewController.KeyframeViewName}, scene={_designerViewController.KeyframeSceneName}, path={layoutItem.ItemName}, distance={distances}, control={action.ControlName}, action={action.ActionJson}");
                        handler(action.ActionJson);
                    }
                    else
                    {
                        string message = $"Keyframe skipped: keyframe={keyframeNumbers}, control '{action.ControlName}' was not found. Available controls: {string.Join(", ", _keyframeHandlers.Keys)}. View={_designerViewController.KeyframeViewName}, scene={_designerViewController.KeyframeSceneName}, path={layoutItem.ItemName}, distance={distances}.";
                        Debug.WriteLine(message);
                        KeyframeExecutionLog.Write?.Invoke(message);
                    }
                };
                handoffs.TryGetValue(layoutItem.SceneGeometryId, out var handoff);
                var definition = new PathAnimationDefinition(
                    layoutItem.ItemName,
                    animationPartName,
                    layoutItem.ItemDataJson,
                    handoff?.TargetName ?? string.Empty,
                    handoff?.NextAction ?? ProductionAction.None);
                var savedOptions = PlaybackSettings
                    .Get(layoutItem.SceneGeometryId);
                var handle = GameAnimationHelper.AddControlOnPath(definition, _view.DesignCanvas, part,
                    new PathAnimationOptions
                    {
                        AutoStart = false,
                        ProgressChanged = processor.ProcessKeyframes,
                        PathSelected = data => processor.SetPathLength(CatoriShared.Keyframes.SceneKeyframeStore.PathLength(data)),
                        HoldAtEndUntilHandoff = true,
                        PreserveControlSizeOnHandoff = part is CatoriUCLibrary.Views.Airliner3D.Airplane3DUC
                            || chainAirplane is CatoriUCLibrary.Views.Airliner3D.Airplane3DUC,
                        Duration = TimeSpan.FromSeconds(savedOptions.DurationSeconds),
                        StartDelay = TimeSpan.FromSeconds(savedOptions.StartDelaySeconds),
                        ControlWidth = part is CatoriUCLibrary.Views.Airliner3D.Airplane3DUC ? part.Width : savedOptions.ControlWidth ?? chainAirplane?.Width ?? component?.InitialWidth,
                        ControlHeight = part is CatoriUCLibrary.Views.Airliner3D.Airplane3DUC ? part.Height : savedOptions.ControlHeight ?? chainAirplane?.Height ?? component?.InitialHeight,
                        RotateWithPath = StudioPathRotationPolicy.ShouldRotate(part, chainAirplane, processor.HasFrames, savedOptions.RotateWithPath),
                        ControlAnchorOnPath = part is PersonUC || chainAirplane is PersonUC ? new Point(0.5, 1) : null,
                        IsHitTestVisible = chainAirplane != null,
                        AutoReverse = savedOptions.AutoReverse,
                        SpeedRatio = savedOptions.SpeedRatio,
                        AccelerationRatio = savedOptions.AccelerationRatio,
                        DecelerationRatio = savedOptions.DecelerationRatio,
                        ZIndex = savedOptions.ZIndex
                        ,
                        Started = savedOptions.LowerLandingGearOnStart || savedOptions.RetractLandingGearOnStart
                            ? control =>
                            {
                                _ = StudioPlaneLandingGear.SetAsync(control, savedOptions.LowerLandingGearOnStart);
                            }
                        : null,
                        Completed = control =>
                        {
                            if (savedOptions.Action == nameof(ProductionAction.ParkAndDisembark) && control is AirplaneUC parkedPlane)
                            {
                                var planes = _view.DesignCanvas.Children.OfType<AirplaneUC>()
                                    .Concat(_playbackAirplanes.OfType<AirplaneUC>()).Distinct().ToList();
                                var crewPlane = planes.FirstOrDefault(plane => plane.BoardedPilot != null || plane.BoardedPassenger != null);
                                foreach (var plane in planes)
                                {
                                    plane.StopEngines();
                                }
                                _ = parkedPlane.ParkAndDisembarkAsync(_view.DesignCanvas, crewPlane);
                            }
                            if ((savedOptions.Action == nameof(ProductionAction.RevealAndStartPath)
                                || string.Equals(savedOptions.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase))
                                && savedOptions.TargetLayoutItemId is long nextPathId
                                && (savedOptions.TargetControlId.HasValue || _designerViewController.sceneGeometrys.Any(item =>
                                    LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.TaxiPathLayoutItemId == nextPathId)))
                            {
                                _ = StartAssignedComponentPathAsync(layoutItem.ItemName, nextPathId, savedOptions.TargetDelaySeconds);
                            }

                            if (string.Equals(savedOptions.Action, nameof(ProductionAction.DronePickup), StringComparison.OrdinalIgnoreCase)
                                && savedOptions.TargetLayoutItemId is long deliveryId)
                            {
                                _ = StartDroneDeliveryAsync(layoutItem, deliveryId, savedOptions.TargetDelaySeconds);
                            }
                            if (savedOptions.LowerLandingGearOnEnd)
                            {
                                _ = StudioPlaneLandingGear.SetAsync(control, true);
                            }
                            if (string.Equals(savedOptions.Action, nameof(ProductionAction.TransitionToScene), StringComparison.OrdinalIgnoreCase)
                                && savedOptions.TargetSceneId is long sceneId)
                            {
                                _designerViewController.TransitionToSceneForPlayback(sceneId, control);
                            }
                            else if (string.Equals(savedOptions.Action, nameof(ProductionAction.TransitionToView), StringComparison.OrdinalIgnoreCase)
                                && savedOptions.TargetViewId is long locationId)
                            {
                                string? locationName = viewDesignerRepository.GetViewName(locationId);
                                if (!string.IsNullOrWhiteSpace(locationName))
                                {
                                    _view.Dispatcher.BeginInvoke(new Action(() => _view.RequestViewTransition(locationName, locationId)));
                                }
                            }
                        }
                    });
                if (part is CatoriUCLibrary.Views.Airliner3D.Airplane3DUC taxiPlane)
                {
                    AirlinerTaxiOrientation.Attach(taxiPlane);
                }
                // AutoStart=false leaves the host visible in the shared framework.
                // Prepared paths must remain hidden until Start or an actor handoff.
                handle.Host.Visibility = Visibility.Collapsed;
                _productionSession.Add(handle);
                if (part.GetType().Name == "SimpleCar" && part.Tag is SceneGeometryViewModel car
                    && Catori.Studio.Dev.Data.SceneControlPropertiesSerializer.Deserialize(car.MetadataJson).Properties.Any(property =>
                        property.Key.EndsWith("PathLayoutItemId", StringComparison.OrdinalIgnoreCase)
                        && long.TryParse(property.Value, out long assignedId) && assignedId == layoutItem.SceneGeometryId))
                {
                    string key = "scene-control:" + car.SceneGeometryId;
                    Action<string> start = json =>
                    {
                        if (HasCarStart(json))
                        {
                            _productionSession.StartPath(layoutItem.ItemName);
                        }
                    };
                    _keyframeHandlers[key] = start;
                    _keyframeHandlers[car.ItemName] = start;
                    if (_keyframeWatcher.Current.Frames.SelectMany(frame => frame.Actions).Any(action =>
                        (action.ControlName == key || action.ControlName == car.ItemName) && HasCarStart(action.ActionJson)))
                    {
                        _productionSession.AddDeferredPath(layoutItem.ItemName);
                    }
                }
                if (startImmediately) handle.Start();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Unable to play path {layoutItem.SceneGeometryId} ({layoutItem.ItemName}): {ex}");
                StudioMessageBox.Show($"'{layoutItem.ItemName}' could not be played.\n\n{ex.Message}",
                    "Play Conveyor", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

    private static bool HasCarStart(string json)
    {
        using var document = System.Text.Json.JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("Actions", out var actions)
            && actions.ValueKind == System.Text.Json.JsonValueKind.Array
            && actions.EnumerateArray().Any(action => action.TryGetProperty("Action", out var command)
                && command.ValueKind == System.Text.Json.JsonValueKind.String && command.GetString() == "Start");
    }

        private async Task StartAssignedComponentPathAsync(string sourceName, long targetId, double delaySeconds)
        {
            var source = _productionSession.Handles.FirstOrDefault(handle => handle.AnimationName == sourceName);
            var targetItem = _designerViewController.sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == targetId);
            var target = _productionSession.Handles.FirstOrDefault(handle => handle.AnimationName == targetItem?.ItemName);
            if (source == null || target == null)
            {
                return;
            }
            if (delaySeconds > 0)
            {
                await _productionSession.DelayAsync(TimeSpan.FromSeconds(delaySeconds));
            }
            await _view.Dispatcher.InvokeAsync(() =>
            {
                if (_productionSession.Handles.Contains(source) && _productionSession.Handles.Contains(target))
                {
                    var sourceItem = _designerViewController.sceneGeometrys.FirstOrDefault(item => item.ItemName == sourceName);
                    long? actorId = sourceItem == null ? null : PlaybackSettings.Get(sourceItem.SceneGeometryId).TargetControlId;
                    var actor = actorId.HasValue ? _view.DesignCanvas.Children.OfType<FrameworkElement>()
                        .Concat(_playbackAirplanes).FirstOrDefault(element => element.Tag is SceneGeometryViewModel item
                            && item.SceneGeometryId == actorId.Value) : null;
                    if (actorId.HasValue)
                    {
                        if (actor == null)
                        {
                            throw new InvalidOperationException("The selected object is no longer available for the next path.");
                        }
                        target.StartWithPart(actor);
                    }
                    else
                    {
                        target.Start();
                    }
                }
            });
        }

        private async Task StartDroneDeliveryAsync(SceneGeometryViewModel source, long deliveryId, double delaySeconds)
        {
            var target = _designerViewController.sceneGeometrys.FirstOrDefault(item => item.SceneGeometryId == deliveryId);
            var sourceHandle = _productionSession.Handles.FirstOrDefault(handle => handle.AnimationName == source.ItemName);
            var targetHandle = _productionSession.Handles.FirstOrDefault(handle => handle.AnimationName == target?.ItemName);
            if (sourceHandle == null || targetHandle == null)
                return;
            if (delaySeconds > 0)
                await _productionSession.DelayAsync(TimeSpan.FromSeconds(delaySeconds));
            await _view.Dispatcher.InvokeAsync(() =>
            {
                if (!_productionSession.Handles.Contains(sourceHandle) || !_productionSession.Handles.Contains(targetHandle))
                    return;
                sourceHandle.Host.Visibility = Visibility.Collapsed;
                targetHandle.Start();
            });
        }

        private List<Catori.Studio.Dev.Data.Entities.SceneControlEntity> GetPlaybackControls()
        {
            return _designerViewController.sceneGeometrys.Where(item => !SceneControlSchema.IsGeometry(item.ItemType))
                .Select(item => new Catori.Studio.Dev.Data.Entities.SceneControlEntity
                {
                    SceneControlId = item.SceneGeometryId,
                    SceneId = item.SceneId,
                    ControlName = item.ItemName,
                    ControlType = item.ControlType,
                    ItemType = item.ItemType,
                    ControlProperties = item.ControlProperties ?? new()
                }).ToList();
        }

        private FrameworkElement? FindAirplaneForPath(SceneGeometryViewModel target)
        {
            var service = PlaybackSettings;
            var airplanes = _view.DesignCanvas.Children.OfType<FrameworkElement>()
                .Concat(_playbackAirplanes).Distinct();
            var pathSettings = _designerViewController.sceneGeometrys.Where(UIHelper.IsPlayablePath)
                .ToDictionary(path => path.SceneGeometryId, path => service.Get(path.SceneGeometryId));
            if (pathSettings.Count > 0)
            {
                var resolved = PathAnimationControlResolver.Resolve(target,
                    GetPlaybackControls(),
                    _designerViewController.sceneGeometrys, pathSettings);
                if (resolved != null)
                {
                    return airplanes.FirstOrDefault(element => element.Tag is SceneGeometryViewModel item
                        && item.SceneGeometryId == resolved.SceneControlId);
                }
            }
            foreach (var airplane in airplanes)
            {
                if (airplane.Tag is not SceneGeometryViewModel item)
                {
                    continue;
                }
                long? current = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.TaxiPathLayoutItemId;
                var visited = new HashSet<long>();
                while (current is long pathId && visited.Add(pathId))
                {
                    if (pathId == target.SceneGeometryId)
                    {
                        return airplane;
                    }
                    var settings = service.Get(pathId);
                    current = string.Equals(settings.Action, nameof(ProductionAction.StartPath), StringComparison.OrdinalIgnoreCase)
                        ? settings.TargetLayoutItemId : null;
                }
            }
            return null;
        }

        /// <summary>
        /// Performs the controller operation 'Stop Product Lines'.
        /// </summary>
        internal void StopWatchingKeyframes()
        {
            _keyframeWatcher?.Dispose();
            _keyframeWatcher = null;
        }

        internal void StopProductLines()
        {
            _designerViewController.CloseKeyframePanel();
            StopWatchingKeyframes();
            _playbackSettings = null;
            try { _productionSession.Clear(); }
            catch (Exception ex) { Debug.WriteLine($"Unable to dispose path animations: {ex}"); }
            foreach (var airplane in _playbackAirplanes)
            {
                GameAnimationHelper.DetachFromParent(airplane);
                if (airplane.Tag is not SceneGeometryViewModel item || !_designerViewController.sceneGeometrys.Contains(item))
                {
                    continue;
                }
                StudioAirlinerPlaybackReset.Apply(airplane);
                Canvas.SetLeft(airplane, item.X);
                Canvas.SetTop(airplane, item.Y);
                Panel.SetZIndex(airplane, (int)Math.Clamp(item.ZIndex, int.MinValue, int.MaxValue));
                _view.DesignCanvas.Children.Add(airplane);
            }
            _playbackAirplanes.Clear();
            _keyframeHandlers.Clear();
        }
        /// <summary>
        /// Plays path.
        /// </summary>
        public void PlayPath(SceneGeometryViewModel? thisItem)
        {
            if (thisItem == null || UIHelper.IsEmptyPathData(_designerViewController.GetActivePathData(thisItem)))
                return;
            RenderPathVisual(thisItem);
        }

        /// <summary>
        /// Renders or refreshes the visual representation of a path-based layout item on the design canvas.
        /// </summary>
        public void RenderPathVisual(SceneGeometryViewModel item)
        {
            RemovePathVisual(item.SceneGeometryId);
            // Remove path visuals created by older/transient renderers as well. The
            // retained visual below is the single authoritative canvas path.
            foreach (var orphan in _view.DesignCanvas.Children.OfType<System.Windows.Shapes.Path>()
                .Where(path => path.Name != "PreviewPath"
                    && path.Tag is SceneGeometryViewModel tagged
                    && tagged.SceneGeometryId == item.SceneGeometryId).ToList())
            {
                _view.DesignCanvas.Children.Remove(orphan);
            }
            string activePathData = _designerViewController.GetActivePathData(item);
            if (UIHelper.IsEmptyPathData(activePathData)) return;
            if (item.CurrentPoints.Count == 0)
            {
                try
                {
                    var recovered = PathGeometryBuilder.RecoverDesignPoints(activePathData);
                    item.CurrentPoints = recovered.Select((point, index) => new SceneLayoutPointEntity
                    {
                        SceneGeometryId = item.SceneGeometryId,
                        ViewId = item.ViewId,
                        PointIndex = index,
                        PointRole = index == 0 ? "PathStart" : index == recovered.Count - 1 ? "PathEnd" : "PathNode",
                        X = point.X,
                        Y = point.Y,
                        IsVisible = true
                    }).ToList();
                }
                catch (FormatException) { return; }
            }
            bool selected = _designerViewController._selectedGeometry?.SceneGeometryId == item.SceneGeometryId;
            var path = new System.Windows.Shapes.Path
            {
                Data = Catori.Studio.Dev.UserControls.Objects.PathTickGeometry.Create(Geometry.Parse(activePathData)),
                Stroke = selected ? Brushes.Gold : Brushes.LimeGreen,
                StrokeThickness = selected ? 8 : 4,
                Fill = Brushes.Transparent,
                Stretch = Stretch.None,
                IsHitTestVisible = false,
                Tag = item
            };
            int baseZ = CanvasHelper.ToCanvasZ(item.ZIndex);
            Panel.SetZIndex(path, baseZ);
            _designerViewController._renderedPathVisuals[item.SceneGeometryId] = path;
            _view.DesignCanvas.Children.Add(path);

            Rect bounds = path.Data.Bounds;
            var label = new GenericLabelUC
            {
                Color = item.GenericLabel.Color,
                Indicator = item.GenericLabel.Indicator,
                LabelName = _designerViewController.GetPathLinkLabel(item),
                ShowOnlyIndicator = false,
                IsHitTestVisible = true,
                Tag = item,
                Cursor = Cursors.Hand,
                ToolTip = "Click this label to select the path. Right-click for path options.",
                Visibility = _designerViewController.PathLabelsVisible ? Visibility.Visible : Visibility.Collapsed
            };
            Canvas.SetLeft(label, bounds.Left);
            Canvas.SetTop(label, bounds.Top + bounds.Height / 2);
            Panel.SetZIndex(label, CanvasHelper.OffsetCanvasZ(baseZ, 1));
            _designerViewController._renderedPathLabels[item.SceneGeometryId] = label;
            _view.DesignCanvas.Children.Add(label);

            List<Ellipse> handles = new List<Ellipse>();
            foreach (var pair in item.CurrentPoints.OrderBy(p => p.PointIndex).Select((point, index) => (point, index)))
            {
                var handle = new Ellipse { Tag = new ViewDesignerViewController.PathNodeDragInfo(item, pair.index) };
                ViewDesignerViewController.ApplyPathHandleStyle(handle, selected, pair.index, item.CurrentPoints.Count);
                ViewDesignerViewController.PositionPathHandle(handle, pair.point.X, pair.point.Y);
                handle.PreviewMouseLeftButtonDown += _designerViewController.PathHandle_MouseLeftButtonDown;
                handle.PreviewMouseMove += _designerViewController.PathHandle_MouseMove;
                handle.PreviewMouseLeftButtonUp += _designerViewController.PathHandle_MouseLeftButtonUp;
                handle.LostMouseCapture += _designerViewController.PathHandle_LostMouseCapture;
                Panel.SetZIndex(handle, _designerViewController.PathHandleLayer(item, selected));
                handles.Add(handle);
                _view.DesignCanvas.Children.Add(handle);
            }
            _designerViewController._renderedPathHandles[item.SceneGeometryId] = handles;
            _designerViewController.RenderPathConnections();
            _designerViewController.RefreshKeyframeMarkers();
            _designerViewController.RefreshCurveTimings();
        }

        /// <summary>
        /// Removes path visual.
        /// </summary>
        public void RemovePathVisual(long itemId)
        {
            if (_designerViewController._renderedPathVisuals.Remove(itemId, out var path)) _view.DesignCanvas.Children.Remove(path);
            if (_designerViewController._renderedPathLabels.Remove(itemId, out var label)) _view.DesignCanvas.Children.Remove(label);
            if (_designerViewController._renderedPathHandles.Remove(itemId, out var handles))
                foreach (var handle in handles) _view.DesignCanvas.Children.Remove(handle);
        }

        /// <summary>
        /// Clears rendered path visuals.
        /// </summary>
        public void ClearRenderedPathVisuals()
        {
            foreach (var path in _designerViewController._renderedPathVisuals.Values.ToList()) _view.DesignCanvas.Children.Remove(path);
            foreach (var label in _designerViewController._renderedPathLabels.Values.ToList()) _view.DesignCanvas.Children.Remove(label);
            foreach (var handle in _designerViewController._renderedPathHandles.Values.SelectMany(handles => handles).ToList()) _view.DesignCanvas.Children.Remove(handle);
            _designerViewController._renderedPathVisuals.Clear();
            _designerViewController._renderedPathLabels.Clear();
            _designerViewController._renderedPathHandles.Clear();
            _designerViewController.ClearRenderedPathConnections();
            _designerViewController._draggedPathNode = null;
            _designerViewController.CancelPathConnectionDrag();
        }

    }
}
