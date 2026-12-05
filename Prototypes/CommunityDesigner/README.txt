Community Designer

Standalone project:
CommunityDesigner/CommunityDesigner.csproj (relative to this directory)

Build:
dotnet build CommunityDesigner.sln

Run:
CommunityDesigner\bin\Debug\net10.0-windows10.0.19041.0\CommunityDesigner.exe

Checks:
CommunityDesigner.exe --check

The project, executable, assembly, namespaces, application entry point, windows,
controllers, models, services, XAML class/control/resource names and resource URIs
use Community Designer naming. RENAME-MAP.json records every source/type rename.

New designs save as .community.json with CommunityDesigner metadata. Existing
.streetnetwork.json/.streetnetworktest.json files remain readable, including their
saved connections. Saving an imported legacy document asks for a new community file,
so the original document is preserved.

The road presets, StreetDefinition and other shared road-geometry types retain
their domain names in the copied ModelDesignerSharpDX dependency. Their source and
CatoriInterfaces are physically inside this solution tree; there are no source
links or project references into Studio.

Studio integration, its launcher names, and the previously promoted designer have
been left for the later Studio work requested by the user. No production Studio or
game files were changed for this standalone rename.

Create Community now provides automatic editable layouts, isolated preview and
industrial lots. See CREATE-COMMUNITY.txt for behavior, verification, changed-file
inventory and architect-controlled Studio integration instructions.

Street network toolbar controls (all-street paths, connected outside perimeter,
edge selection and click-to-place) are documented in STREET-NETWORK-CONTROLS.txt.

Spacing for new/existing layouts, smart straight-road intersection insertion,
building population and Modern house furniture: see COMMUNITY-SPACING-BUILDINGS.txt.
That file also lists remaining Building Designer and 3D keyframe architecture work.
