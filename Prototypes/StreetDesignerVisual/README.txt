Visual Street Designer prototype

Location: CatoriStudio/Prototypes/StreetDesignerVisual
Branch: codex/visual-street-designer
This standalone prototype reuses the current Studio ModelDesignerSharpDX binary.
No production Studio source is changed by this prototype.

Build and run
1. Build ModelDesignerSharpDX/ModelDesignerSharpDX.csproj in your existing Studio checkout.
2. dotnet build Prototypes/StreetDesignerVisual/StreetDesignerVisual.csproj
3. Run Prototypes/StreetDesignerVisual/bin/Debug/net10.0-windows10.0.19041.0/StreetDesignerVisual.exe
The default StudioRoot is the repository root. Override it with -p:StudioRoot=... when needed.
The prototype requires the existing ModelDesignerSharpDX and CatoriInterfaces build outputs.
It intentionally does not commit or modify those shared projects.

Designing
- Drag any of seven overhead PNG icons to the surface. Every drop creates a new independent component.
- An icon preview and world coordinates appear while dragging.
- Click a component and drag to move it. Properties appear in the right-hand panel.
- Change X/Y/Z or Rotation Z and leave the input to apply the transform.
- Choose an intersection arm to edit its dimensions and centerline coordinates; click Apply dimensions and points.
- Duplicate component includes its routes, keyframes and attached accessories, with fresh identities.
- Delete removes the selected component and all its owned routes, accessories and connection references.
- Existing right-click actions and Widgets transformation tools remain available.
- Open Paths to edit native Studio paths and keyframes. Close Paths to resume component-first dragging.
- Save/Open stores the complete arrangement as .streetnetwork.json, including native paths, keyframes and camera.
- Open also imports existing .street.json/.streetblock.json definitions and native scene JSON.

Connections
- Cyan markers show free compatible endpoints. A green line previews a nearby candidate.
- Move within 35 feet and release, or click Snap selected component now, to align and connect.
- Disable Snap compatible endpoints to place freely.
- Disconnect selected component removes its external connections without removing its geometry.
- Moving away or editing incompatible dimensions disconnects affected endpoints.
- Snapping currently supports level, unscaled, two-way streets with matching road/lane/shoulder/sidewalk dimensions and elevations.
- Internal intersection junctions stay inside their component; only outer mouths can snap.
- Connections reuse Studio's existing street validation and path generation; no second geometry engine exists.

Extending
Add an entry to Services/StreetToolboxCatalog.cs and a PNG to Images for another existing geometry preset.
The toolbox scrolls when additional components are added.
Controllers coordinate interaction; Services handle ownership, endpoint geometry and document persistence.
All window UI and interactive controls are declared in XAML. No extra partial-class fragments or reflection are used.

Verification
Run StreetDesignerVisual.exe --check from the prototype folder.
64 automated checks cover independent placement, properties, duplicate/delete ownership, vehicle and pedestrian
movement/rotation, snapping/disconnect/realignment, accessory attachment, legacy imports, and persistence of IDs/paths/keyframes.
Acceptance/ contains the interactive acceptance report, saved arrangements and screenshots.

Integration into the production Street Designer remains a separate step requiring explicit authorization.
