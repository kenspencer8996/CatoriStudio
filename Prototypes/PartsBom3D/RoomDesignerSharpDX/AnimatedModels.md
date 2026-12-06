# Reusable animated models in Studio

Implemented November 20, 2026. The mapper contract is a JSON array saved beside the GLB as `<model>.actions.json`; for `girlanimated.glb`, use `girlanimated.actions.json`.

```json
[
  { "ActionName": "Walk", "AnimationName": "Armature|mixamo.com|Layer0" }
]
```

The supplied girl has only this one animation clip. Walk is a user-defined action mapped to that clip. Reach needs a real clip before it can be mapped. The original model and its directory were not modified. A starter map is provided at `C:\Development\Gaming\Catori2026\ImageLayoutTool\output\model-actions\girlanimated.actions.json` and can be selected with Reload Actions until the mapper saves its own file.

## Studio workflow

Select an existing Room3D scene. Open Animated models in its contextual toolbar, add the GLB, reload its map, choose an action, and use Play/Pause/Stop. The model list edits name, X/Y/Z, rotation about room Z, scale, and Start in game. Fit frames the selected model's sampled motion envelope. Remove releases the model and its rendering subscription. Scene save persists each placement, stable ID, asset paths, selected action, and startup setting in `AnimatedModels` alongside the existing room JSON. Leaving the 3D scene pauses animation and hides its tools.

Adding a model without a map remains possible: it displays a prepared pose and a message to save/reload the mapper file. Playback requires a valid mapping. Reload validates the complete new array before replacing the current map; missing fields, duplicate actions and unknown clips are errors. Action lookup ignores case; animation clip names match the imported clip names exactly. The map loader also accepts the property casing emitted by the mapper's serializer. Successful reload stops the previous animation.

Scale defaults to 1 and is explicitly editable. No size normalization is applied. The supplied asset's native animated height is about 0.018 m, so it will look tiny in a room at authored scale. A fixed outer rotation converts glTF Y-up to room Z-up; imported transforms and bones remain intact. GPU skinning and native Helix animation updaters drive poses. Bounds readback samples keys and midpoints for camera framing only; it is not CPU skinning or a guarantee for every possible animation curve.

## Public model API

Generic types are in `ModelDesignerSharpDX`, separate from Studio:

- `Models.ModelMapEntity`: notifying ActionName/AnimationName pair, compatible with direct ObservableCollection serialization.
- `Services.ModelActionMap`: observable Mappings, Load/Save/Resolve, sidecar naming and validation. Serialization uses source-generated System.Text.Json metadata.
- `Models.ModelPlacement`: persistent identity, action/startup settings and explicitly authored placement.
- `Controls.ModelControl`: reusable native GroupModel3D with an independently imported hierarchy, map, animation and cached motion envelope. It adds no viewport.
- `Services.ModelAnimation`: the existing native animation player generalized to a selected clip, with Play/Pause/Stop and owned rendering subscription. Replaces GlbAnimationPlayer.
- `Services.ModelAnimationBounds`: per-clip native motion envelope measurement. Replaces AnimatedClipBounds.
- `Services.ModelScene`: owns multiple ModelControl instances in the existing ModelDesignerSharpDXUC; exposes Add, Remove, Select, GetControl, PlayAction, Pause, Stop, ReloadActions, Fit and lifecycle cleanup.
- `Services.ModelSceneDocument`: model descriptor persistence merged into the old room format, plus removal of those descriptors for runtime generation.

For example, after adding a placement, call `room.Models.PlayAction(placement.Id, "Walk")`. The manager resolves the action through that model's map and starts the selected native clip once the renderer is ready. Hiding/unloading pauses playback; explicit startup calls generated before Loaded are queued until native rendering can prepare the model. Separate instances have separate skeletons and clocks.

## Code generation

Studio's background generator emits the native room host. Dedicated model generation emits explicit `Models.Add` and optional `Models.PlayAction` calls. Runtime room JSON excludes AnimatedModels; runtime code does not inspect Studio descriptors to decide what models to create.

ModelSceneRuntimeExporter copies the independent library sources and shared room editor support from packaged templates to the generation target, wiring references to that target's CatoriUCLibrary. The existing GenerationAssetPackager copies both GLB and action JSON and rewrites generated literals through GeneratedDeploymentRuntime.Resolve. Generation requires a saved valid mapping and validates startup actions. A missing map fails generation rather than shipping an unexplained action failure. No existing CatoriApp/game source was edited directly.

The 2D designer, authored paths, routes, keyframe processor and original shared Room3DEditor implementation were not changed. Model action playback animates the imported pose; it does not add custom locomotion or replace path/keyframe movement.

## Verification and limits

- Full Studio solution builds with zero errors (existing-source/dependency warnings remain).
- Production Studio preview/toolbar checks pass 25 model/action assertions: native skeleton motion, action dispatch, actual toolbar handlers, independent instances, pause/stop, mapping reload/validation, placement transforms, persistence, clean loading, scene switching and disposal.
- Existing room regression passes 23 assertions, including original editor identity, native picking, room/OBJ behavior, path playback and hotspot events. One initial run missed its startup picking assertion; the immediate unchanged rerun passed. That test performs visibility/layout changes immediately before a synchronous hit test. No room input code was changed to mask it.
- An isolated fixture generated through the real SceneBackgroundGenerator, ModelSceneGeneration, ModelSceneRuntimeExporter, GenerationAssetPackager and deployment template builds and runs. It verifies packaged GLB/map paths, authored scale, explicit startup action, native skeleton motion, pause/stop and manifest validation. Repeated runtime export does not duplicate project references.
- Checks use isolated data and do not open a user database. Full interactive Studio/database save and a desktop visual review have not been performed in this phase.

Logs and reproducible test sources are in this directory. `Checks/Checks.csproj` references the production projects. Its run regenerates `GeneratedFixture` locally. Run the fixture with `dotnet run --project GeneratedFixture/Game/Game.csproj` after running the checks. The generated fixture is test output, not an edit to the user's game.

## Changed production files and purpose

Under `C:\Development\Gaming\ModelTesterSharpDX\ModelDesignerSharpDX`:

- `Models/ModelMapEntity.cs`, `Models/ModelPlacement.cs`: map and persistent model data.
- `Controls/ModelControl.cs`: reusable independent native animated model.
- `Services/ModelActionMap.cs`, `ModelJsonContext.cs`: validated mapper JSON and generated serialization metadata.
- `Services/ModelScene.cs`, `ModelSceneDocument.cs`: viewport ownership, lifecycle and scene persistence.
- `Services/GlbAnimationPlayer.cs` renamed to `ModelAnimation.cs`: generic selected-clip playback.
- `Services/AnimatedClipBounds.cs` renamed to `ModelAnimationBounds.cs`: generic selected-clip bounds.
- `Views/ModelDesignerSharpDXUC.xaml.cs`: use generic class names and expose FitBounds for model framing.

Under `C:\Development\Gaming\ModelTesterSharpDX\RoomDesignerSharpDX`:

- `Views/StudioRoomSharpDXUC.xaml.cs`: expose Models, aggregate dirty events, merge model save/load, select native model hits.
- `AnimatedModels.md`: model API, mapper format, generation, validation and complete changed-file inventory.
- `README.md`: replace completed phase's pending-avatar notes with the implemented phase documentation.

Under `C:\Development\Gaming\Catori2026\Catori.Studio\Catori.Studio.Dev.UserControls`:

- `Controllers/ViewDesignerViewController.cs`: two 3D integration points use aggregate Changed and SaveDefinition; all other controller behavior preserved.
- `Views/Scene3DToolbarUC.xaml`: named animated-model tools using existing PNG resources and styles.
- `Views/Scene3DToolbarUC.xaml.cs`: attach/detach model selection/status and source the model list.
- `Views/Scene3DToolbarUC.Models.cs`: model import, map reload, selected-action playback and model-list UI handlers.
- `Objects/CodeGenerators/SceneBackgroundGenerator.cs`: emit native room host and legacy-only room JSON.
- `Objects/CodeGenerators/Scene3DGeneration.cs`: append dedicated model initializers to existing 3D setup.
- `Objects/CodeGenerators/ModelSceneGeneration.cs`: validate model/map and emit explicit runtime calls.
- `Objects/CodeGenerators/ModelSceneRuntimeExporter.cs`: export independent runtime sources and references through generation.
- `Objects/CodeGenerators/CodeGenerator.cs`: call runtime exporter in the existing generation pipeline.
- `Catori.Studio.Dev.UserControls.csproj`: package reusable runtime source templates for generation/publishing.

`C:\Development\Gaming\ModelTesterSharpDX\README.md` updates the old generic class names and points to this phase. Backups in `before` and `deployed-before` cover original files replaced in this phase. No Git mutations were performed.
