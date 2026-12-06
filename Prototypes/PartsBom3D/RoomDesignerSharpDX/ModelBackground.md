# SharpDX model scene background

The scene creation/edit dialog now offers **3D model background (SharpDX)** in its scene control list. Choose that control, browse to an OBJ or GLB environment, choose the model's Y-up setting, and save. A model is required for this background type. Existing image and Room3D scene choices keep their previous behavior; the original room editor's optional OBJ environment still works.

`RoomDesignerSharpDX.Views.ModelSceneBackgroundSharpDXUC` is a new XAML UserControl that composes the existing StudioRoomSharpDXUC and ModelDesignerSharpDXUC. It does not implement another viewport. Only the selected control is attached to Studio's preview visual tree. The imported environment fills the scene surface through the existing generated width/height bindings; the camera fits the model on load and resize. Models retain authored scale and root transforms, with an explicit outer Y-up to Z-up rotation when requested.

The background control hides the inherited sample room/furniture/path, design grid, room information overlay, coordinate axes and view cube. A failed import displays its error and clears the previous environment. The existing room editor and reusable avatar action tools remain available over the background. Switching scenes pauses the previous scene's animations. The preview aggregates Changed and hotspot events from the active hosts for the existing controller save/navigation flow.

Selection uses the existing UserControlXamlPath, SceneModelPath, SceneModelYUp and Scene3DJson fields. No database schema change was needed. Studio's source reader admits this one independent background control in addition to existing CatoriUCLibrary controls; it does not accept arbitrary external controls. The existing catalog's development paths are retained, with the new control discovered at `C:\Development\Gaming\ModelTesterSharpDX\RoomDesignerSharpDX\Views\ModelSceneBackgroundSharpDXUC.xaml`.

## Generation and deployment

The existing SceneBackgroundGenerator emits the new control and its model path and axis setting. Dedicated model/action initialization and hotspot registration also work for this background. Runtime export packages the independent SharpDX sources against the generation target's CatoriUCLibrary. The project-reference helper leaves native scene references to that exporter, avoiding a second reference to the authoring runtime.

GenerationAssetPackager now delegates OBJ resources to ObjSceneAssetPackager. It copies the OBJ, referenced material libraries and textures into a deployment resource folder, rewrites material/texture references, and preserves OBJ geometry values. GLB files use the existing single-resource packaging. Missing OBJ dependencies or unsupported texture options produce a generation error. Common texture-map options are preserved; externally referenced files are resolved at generation time rather than required on the destination machine. Existing deployment path resolution and manifests handle the generated scene. No existing game source was edited directly.

## Validation

Final results: the full Studio solution builds with 0 errors (6 existing warnings in the final incremental build). All 21 background assertions, 25 existing avatar assertions and 23 existing room assertions pass. The isolated generated background runtime builds and runs successfully, including packaged OBJ/MTL/texture, avatar startup/motion, pause/stop and deployment manifest validation.

Checks are in `C:\Development\Gaming\Catori2026\ImageLayoutTool\output\model-background\Checks` and reference the production Studio controls. They cover catalog/source recognition, required selection, scene field round trips, one active native viewport, OBJ and GLB import/replacement, authored dimensions, full-surface layout, camera fitting, sample/guide suppression, missing-model errors, avatar actions and dirty events, 2D/room/background switching, and saved model descriptors.

The generated fixture uses the real background generator, runtime exporter, asset packager, model-action generator and deployment templates. It builds and runs with the packaged OBJ, MTL and texture, plus an independently animated avatar and its action map. It checks startup, native skeleton changes, pause/stop and the deployment manifest.

No test opens the user's Studio database. The modal dialog's actual database save and a desktop visual review were not exercised; it continues to use the existing repository save methods and fields.

## Changed production files

Under `C:\Development\Gaming\ModelTesterSharpDX`:

- `ModelDesignerSharpDX/Services/ModelBackground.cs`: native OBJ/GLB environment import, validated bounds, explicit axis rotation, resource ownership and required-path validation.
- `RoomDesignerSharpDX/Views/ModelSceneBackgroundSharpDXUC.xaml` and `.xaml.cs`: new reusable scene-background control, model configuration, camera fitting, error display and cleanup.
- `RoomDesignerSharpDX/Views/StudioRoomSharpDXUC.xaml`: name the existing information overlay so the background can hide it.
- `RoomDesignerSharpDX/Views/StudioRoomSharpDXUC.xaml.cs`: opt-in suppression of room sample content/grid and information overlay; existing room defaults preserved.
- `RoomDesignerSharpDX/ModelBackground.md` and `README.md`: background workflow, generation, verification and this file inventory.

Under `C:\Development\Gaming\Catori2026\Catori.Studio\Catori.Studio.Dev.UserControls`:

- `Objects/SceneUserControlSource.cs`: recognize the approved native background and expose shared 3D source predicates.
- `Objects/SceneLibraryControlCatalog.cs`: add the friendly model-background choice alongside existing scene controls.
- `Views/ViewSceneEditView.xaml`: describe the model background and label the model/axis picker.
- `Views/ViewSceneEditView.xaml.cs`: require the background model and browse OBJ/GLB files, preserving old room validation and repository saving.
- `Views/Scene3DPreviewUC.xaml`: attach selected scene through a ContentControl and declare the reusable background resource in XAML.
- `Views/Scene3DPreviewUC.xaml.cs`: choose the correct native host, configure background/model/JSON, aggregate events, fit background and pause inactive models.
- `Controllers/ViewDesignerViewController.cs`: subscribe once to aggregate preview Changed instead of only the initial room host.
- `Objects/CodeGenerators/SceneBackgroundGenerator.cs`: emit native background configuration and validate its required model.
- `Objects/CodeGenerators/Scene3DGeneration.cs`: generate existing hotspot and explicit avatar setup for both supported native scene types.
- `Objects/CodeGenerators/ModelSceneRuntimeExporter.cs`: include the new native background in runtime export.
- `Objects/CodeGenerators/SceneControlProjectReferences.cs`: leave native references to the runtime exporter.
- `Objects/CodeGenerators/GenerationAssetPackager.cs`: route OBJ resources through dependency packaging.
- `Objects/CodeGenerators/ObjSceneAssetPackager.cs`: copy/rewrite OBJ material and texture dependencies for deployment.

The 2D designer, paths/routes, keyframe processor and original shared Room3DEditor sources were not changed. No Git state was modified. Original replaced files are backed up in the sibling `before` directory; build and run logs are alongside this document.
