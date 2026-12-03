Visual Street Designer prototype

This standalone prototype references the existing Studio ModelDesignerSharpDX binary.
It does not modify Studio source or replace the street geometry engine.
Build Studio's ModelDesignerSharpDX first, then build this project. Override StudioRoot
with an MSBuild property if the source checkout is elsewhere.

Enhancement 1: visual component toolbox and independent placement
- Seven PNG overhead icons, including all existing geometry presets.
- Extensible StreetToolboxCatalog; add a preset entry and PNG for future components.
- Drag a component to the SharpDX viewport; Studio's WorldPathDrawing projects to Z=0.
- Fresh StreetPresets definitions and world instance IDs on every drop.
- Existing world selection, transformations, street property editing, duplication,
  path generation, path transformation and keyframes are reused.
- Coordinates are displayed during dragging. No geometry preview yet.

Run the executable with --check for automated initial enhancement checks.
These checks do not replace interactive drag/drop and visual acceptance testing.

Pending enhancements: in-place property controls, snapping and disconnect,
network persistence including cross-component connections, owned-path deletion,
and the full requested interactive acceptance demonstration.

Each enhancement must be built, tested, committed and pushed before work on the next.
Repository: CatoriStudio. Prototype development only; Studio integration requires separate authorization.
