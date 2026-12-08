# Reusable 3D components and avatar interactions

## Studio use

Select a Room3D or SharpDX model-background scene. Open **3D components and portable items** in the contextual toolbar, choose the component type, and press Add. Select a component in the list or viewport and choose its style. Name, position, rotation, dimensions, scale and shelf-level count are editable in the component grid. Fit frames the selected component; Remove keeps its stored items in the scene.

| Component | Construction and variants |
|---|---|
| Airport kiosk | Pedestal, foot, housing, touchscreen/bezel/options, passport scanner, ticket slot and brand panel; CheckIn and Information variants |
| Simple car | Body, cabin, windshield/rear/side windows, pillars, four cylindrical tires and hubs, door handles, headlights, tail lights and bumpers; Blue, Red and White variants |
| Counter | Cabinet base, doors, handles, plinth and worktop; Kitchen, Airport and Service variants, with raised passenger ledge and front panel for Airport |
| Shelf | Adjustable level count; Wood uses side/back panels and wood decks, Industrial uses steel uprights, cross braces, rails and metal decks |
| Portable item | Reusable colored package, or an imported OBJ/GLB through Import portable item |

These are native SharpDX meshes with reusable parameterized geometry classes, independent instances and serializable definitions. They are visual scene assets. The existing ModelDesignerSharpDXUC renders them; no additional viewport implementation was introduced.

Drag portable items onto a shelf deck or counter worktop. Each stored item retains its identity and follows its container. Drop onto a free space on a deck; oversized items, occupied positions and insufficient vertical clearance reject the transfer and restore the previous attachment/placement. Drag an item off a surface to put it on the floor or transfer it to another surface. Switching a shelf between Wood and Industrial preserves its contents. Removing a container or an occupied shelf level leaves its items on the floor.

In **Animated models**, the new Add avatar button imports an animated GLB and marks it as an avatar. The Avatar and Walk action columns also configure existing imported models. The action sidecar remains the mapper's plain `<model>.actions.json` array; the selected Walk action must map to a real clip. Default action name is Walk. Imported model scale remains explicitly authored; the supplied girl's tiny native dimensions still require an explicit user scale for room-sized use.

Mouse-drag an avatar to move her directly on the room floor. Heading follows drag direction; her mapped native Walk action runs while the pointer moves and pauses on mouse release or a stationary pointer. This is local pointer-driven placement as requested. Authored path playback continues through the existing keyframe system.

Dropping a portable item onto the avatar attaches it at an avatar-relative body anchor. One item can be carried at a time. Its world size stays constant when the avatar has a different authored scale. Select the avatar and use Release carried item to place it on the floor at its current position. Carried items follow avatar position and heading. Changing the avatar back to a regular model releases its carried item before saving. The body anchor follows the reusable control transform.

Avatar pointer targeting uses the already measured native animation envelope as an interaction volume. The supplied GLB's imported rest-pose bounds do not match its GPU-skinned pose, and ordinary mesh picking missed the visible avatar in verification. Ray/envelope tests select the closest avatar while respecting nearer native geometry. Animation remains native Helix GPU skinning.

## Saving and generated games

Components are stored in a `Components` array alongside the existing room and AnimatedModels JSON. Stable IDs preserve shelf/counter/avatar ownership, surface level and item placement. Avatar identity and WalkAction are part of ModelPlacement. Serialization uses the existing source-generated JSON context. Loading component data does not mark the scene dirty.

SceneComponentGeneration emits explicit component construction and attachment data. ModelSceneGeneration emits the avatar flags and WalkAction. Existing Scene3DGeneration combines these with explicit model/action setup for both native scene types. ModelSceneDocument.RoomOnly strips component and animated-model descriptors from runtime room JSON; runtime source executes generated calls. The existing runtime-source exporter and model/resource packager include the new classes and imported portable assets. Existing CatoriApp/game source was not edited directly.

## Verification

Final validation: Studio builds with 0 errors (7 existing warnings in the final incremental build). The new suite passes all 34 assertions; the existing avatar, room and background suites pass 25, 23 and 21 assertions respectively. The generated runtime builds with 0 errors and runs successfully.

The production Studio control runner passes 34 component/interaction assertions covering all native model types, production shelf-style UI, released geometry, surface ownership, movement, capacity rejection, all counter variants, carry scale/placement/release, visible-avatar picking, pointer-driven Walk/idle/release, actual shelf-to-counter-to-avatar pointer transfers, the production release button, save/load, clean loading container/level removal, avatar type changes, and all four car tires meeting the ground.

The isolated generated runtime fixture exercises explicit creation of all components and stored contents, avatar startup/native skeleton motion, pause/stop, style changes, surface-to-avatar transfers, carry scale and release, imported background dependencies and deployment manifests. Logs are in the same workspace output folder.

Tests use the real compiled preview, toolbar and pointer interaction service with projected screen coordinates. They do not open a user database or automate the desktop mouse. Full interactive Studio/database use has not been visually reviewed in this phase.

## Changed production files

Paths in this group are under `C:\Development\Gaming\ModelTesterSharpDX\ModelDesignerSharpDX`:

- `Models/SceneComponentKind.cs`: supported reusable component kinds.
- `Models/SceneComponentDefinition.cs`: notifying, serializable component dimensions, style, placement and item ownership.
- `Models/SceneComponentPresets.cs`: reusable default dimensions and allowed variants.
- `Models/ModelPlacement.cs`: notifying IsAvatar and WalkAction settings.
- `Geometry/ComponentMesh.cs`: shared native material/box/cylinder building blocks.
- `Geometry/AirportKioskGeometry.cs`: full kiosk geometry and variants.
- `Geometry/SimpleCarGeometry.cs`: full simple-car geometry and colors.
- `Geometry/CounterGeometry.cs`: shared kitchen/airport/service counter construction.
- `Geometry/ShelfGeometry.cs`: wood/industrial construction and shelf-level surfaces.
- `Controls/SceneComponentControl.cs`: independently owned native component meshes, style rebuilding and framing bounds.
- `Services/SceneComponentScene.cs`: component ownership, selection, storage/carry transfers, transforms, load and cleanup.
- `Services/SceneComponentDocument.cs`: component JSON persistence.
- `Services/ModelJsonContext.cs`: generated metadata for component definitions.
- `Services/ModelSceneDocument.cs`: remove component descriptors from generated runtime room metadata.

Under `C:\Development\Gaming\ModelTesterSharpDX\RoomDesignerSharpDX`:

- `Services/SceneComponentInteraction.cs`: local avatar/component pointer dragging, surface transfer/drop, walking idle timer and cancellation.
- `Services/AvatarPicking.cs`: camera-ray picking against the measured animated avatar envelope with native-hit occlusion.
- `Views/StudioRoomSharpDXUC.xaml.cs`: compose Components and ComponentInteraction; merge persistence/dirty events; route native pointer input and cleanup.
- `Views/ModelSceneBackgroundSharpDXUC.xaml.cs`: expose component API to generated background scenes and dispose owned components.
- `SceneComponents.md` and `README.md`: workflow, verification and this changed-file inventory.

Under `C:\Development\Gaming\Catori2026\Catori.Studio\Catori.Studio.Dev.UserControls`:

- `Views/Scene3DToolbarUC.xaml`: named component tools, editable component grid, styles, Add avatar, avatar/WalkAction columns and item release command using existing PNG icons/styles.
- `Views/Scene3DToolbarUC.xaml.cs`: initialize component types, bind component list, attach/detach selection handlers and cancel inactive drags.
- `Views/Scene3DToolbarUC.Components.cs`: component import/add/style/remove/fit, avatar creation and release handlers.
- `Objects/CodeGenerators/SceneComponentGeneration.cs`: explicit component construction, paths and attachment code.
- `Objects/CodeGenerators/ModelSceneGeneration.cs`: generated avatar identity and WalkAction.
- `Objects/CodeGenerators/Scene3DGeneration.cs`: include dedicated component setup in native scene generation.

Reproducible checks and the generated fixture are under `C:\Development\Gaming\Catori2026\ImageLayoutTool\output\scene-components`. Existing files replaced in this phase were backed up in its `before` directory. No Git state was changed. The 2D designer, routes, path implementation, keyframe processor and original shared room editor sources remain unchanged.
