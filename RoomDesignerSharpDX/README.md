# Studio SharpDX room integration — phase 1

Studio's existing Room3D scene preview now renders through ModelDesignerSharpDXUC. The existing Room3DEditor, RoomSceneCodec and RoomLinePlayback remain unchanged. The new RoomDesignerSharpDX library has no dependency on Studio services or its database.

## What is implemented

- Existing Room3DSceneUC scene-source selections are recognized as before, but Studio hosts StudioRoomSharpDXUC for their preview.
- The room host embeds the already working ModelDesignerSharpDXUC. There is one Viewport3DX in the production preview and no legacy HelixViewport3D.
- WpfGeometryBridge translates the editor's existing mesh/group/visual data into native SharpDX meshes and materials. Transforms retain their original coordinate values and identity; editor hit tests resolve back to the original GeometryModel3D objects. This is a geometry compatibility boundary, not another viewport or a rendering engine.
- Existing room dimensions/walls, OBJ environments, shelves, selection handles, rotation/resize commands, floor projection, child-drop payloads, named lines, assignments, hotspot events and interior navigation keep their editor contracts.
- Existing scene JSON, object IDs and line/hotspot relationships are preserved. No database schema or saved data is migrated.
- Studio's production contextual toolbar and child-drag helper now accept the native room host. The existing 3D scene-activation branch continues to show/hide the tools.
- The 2D designer, path/route implementation, keyframe processor, original shared Room3D editor and original game source were not modified.

The room host's XAML contains the prior procedural geometry as data resources. Those resources are converted to native meshes; they are not placed in a legacy viewport. Existing source visibility transforms and explicitly authored editor scales are retained. No new coordinate normalization or asset scale correction is applied.

## Verification

The complete Catori.Studio.Dev.sln built successfully: 0 errors and 134 warnings in existing source/dependencies. The new room integration and check projects built with 0 warnings and 0 errors.

The production-control integration runner passed 23 assertions covering native initialization, old OBJ loading, room/shelf construction, native picking with editor identity, floor projection within a screen pixel, existing line creation and keyframe playback/stop, rotation and resize, hotspot event forwarding, original JSON round trips, interior navigation and camera restoration, actor positioning, and native render-error state.

The runner references the actual compiled Studio preview and toolbar controls. It also checks 3D context visibility, switching to a 2D context and back, one native viewport and zero legacy viewports. Its 2D canvas is a test surface; this is not an end-to-end exercise of Studio's full 2D designer. The original 2D and scene-activation implementations remain untouched.

No user database is opened by the test window. The manual desktop visual check remains pending: Computer Use app approval timed out before a screenshot could be inspected. Automated rendering and interaction checks completed successfully.

Build and run:

```powershell
dotnet build C:\Development\Gaming\Catori2026\Catori.Studio\Catori.Studio.Dev.sln -m:1 -p:UseSharedCompilation=false
dotnet build C:\Development\Gaming\ModelTesterSharpDX\RoomDesignerSharpDX.Checks\Checks.csproj -m:1 -p:UseSharedCompilation=false
C:\Development\Gaming\ModelTesterSharpDX\RoomDesignerSharpDX.Checks\bin\Debug\net10.0-windows10.0.19041.0\Checks.exe
```

For the isolated production-control preview, run Checks.exe with `--preview`. Select 3D/2D using the two test buttons; room editing tools are the actual Studio toolbar. Those two buttons and the test 2D surface belong only to the check window.

## Files changed and why

Paths below are relative to their indicated root.

Catori2026/Catori.Studio:

- Catori.Studio.Dev.sln: include the reused ModelDesignerSharpDX and new RoomDesignerSharpDX libraries.
- Catori.Studio.Dev.UserControls/Catori.Studio.Dev.UserControls.csproj: reference the native room integration library.
- Catori.Studio.Dev.UserControls/Views/Scene3DPreviewUC.xaml: host the native room adapter.
- Catori.Studio.Dev.UserControls/Views/Scene3DPreviewUC.xaml.cs: expose the native room type and its existing JSON dependency-property contract.
- Catori.Studio.Dev.UserControls/Views/Scene3DToolbarUC.xaml.cs: change the room-host type alias; preserve toolbar commands and editor behavior.
- Catori.Studio.Dev.UserControls/Views/Scene3DChildDragInteraction.cs: change the room-host type alias; preserve the existing payload/editor identity.

ModelTesterSharpDX:

- ModelDesignerSharpDX/Views/ModelDesignerSharpDXUC.xaml.cs: expose the existing Viewport3DX to the room input adapter.
- ModelDesignerSharpDX/Services/WpfGeometryBridge.cs: native mesh/material conversion, transform sharing, hit identity and cache cleanup.
- RoomDesignerSharpDX/RoomDesignerSharpDX.csproj: independent WPF room-host library referencing the reusable renderer and existing shared editor library.
- RoomDesignerSharpDX/Views/StudioRoomSharpDXUC.xaml: room geometry resources, reused viewport and existing room overlays/input wiring.
- RoomDesignerSharpDX/Views/StudioRoomSharpDXUC.xaml.cs: preserve the room host/editor contract and synchronize its geometry with the native renderer.
- RoomDesignerSharpDX/Services/SharpDXRoomInteraction.cs: adapt room picking, handles and editing input to the native viewport.
- RoomDesignerSharpDX/Services/SharpDXRoomFloorProjection.cs: native floor ray projection and depth checks.
- RoomDesignerSharpDX/Services/SharpDXRoomDropPlacement.cs: retain existing child/library drop rules using the native projection.
- RoomDesignerSharpDX/Services/SharpDXRoomNavigation.cs: retain room camera navigation with native camera/settings APIs.
- RoomDesignerSharpDX/README.md: phase status, verification, file inventory and next steps.
- RoomDesignerSharpDX.Checks/Checks.csproj, Program.cs, CheckWindow.xaml and CheckWindow.xaml.cs: isolated production-control integration tests and optional visual preview.

Original Studio-file copies and logs are retained in C:\Development\Gaming\Catori2026\ImageLayoutTool\output\studio-sharpdx-room. No Git staging, commits, resets or reverts were performed.

## Reusable animated models — implemented November 20

The room/avatar generation phase is now implemented. See [AnimatedModels.md](AnimatedModels.md) for the model action API, mapper array contract, Studio workflow, runtime export, complete changed-file inventory and verification. ModelAnimation and ModelAnimationBounds are the shared generic animation classes.

## Model scene backgrounds — implemented November 20

See [ModelBackground.md](ModelBackground.md) for the new OBJ/GLB background control, scene-creation workflow, native viewport reuse, resource packaging, verification and changed-file inventory.

## Reusable components and avatar interactions

See [SceneComponents.md](SceneComponents.md) for airport kiosks, simple cars, reusable counters, wood/industrial shelves, portable inventory, avatar carry/release and drag walking, persistence, generation, verification and the changed-file inventory.
