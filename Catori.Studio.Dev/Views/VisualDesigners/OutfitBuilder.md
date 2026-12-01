# Studio Outfit Builder

Open the Clothes Tree icon beside Avatar Visual Designer on Studio's main toolbar (tooltip **Outfit Builder**).

1. **Template**: choose an existing `.visualparts.json`, `.avatarproj.json`, or exported `avatar.json`. For the girl, use `C:/Development/Gaming/Images/Avatars/Primary/Parts/avatar.json`. Geometry, pivots, initial angles, and stacking order come from that definition. Exported definitions with no original image are assembled from their part PNGs. Projects with multiple source coordinate systems must first be exported and opened as `avatar.json`.
2. **Dressed image**: load a transparent PNG showing approximately the same pose. Drag to translate; mouse wheel scales around the pointer. Numeric Scale / Horizontal / Vertical fields provide exact adjustments. Gold regions stay fixed. Visibility sliders make comparisons easier.
3. Select the clothing parts you want. Head is excluded automatically; uncheck skin that should remain visible. **Extract** crops using the template's existing regions and extraction service. Polygon, rectangle, ellipse, and rotated regions are supported.
4. **Cleanup** opens this new working project in the existing Visual Part Editor. Inspect individual parts, erase background or overlapping skin, and save changes before closing. The original avatar is untouched. Working projects are retained under `%LOCALAPPDATA%/CatoriStudio/OutfitBuilder`.
5. Enter the garment name and Slot. Use Top, Bottom, or Shoes for mix-and-match components, or Outfit for a complete outfit. **Save package** creates a new package subfolder in the selected Components folder. The default is `%LOCALAPPDATA%/CatoriApp/Wardrobe/Components`.
6. In the game, **Refresh** Clothes Tree, create an outfit, drag the exported garment onto the hanger, then drag the hanger picture onto the person.

## Output

- `garment.json`: AvatarGarment with portable relative PNG paths, consumed by Clothes Tree.
- `outfit.json`: an array containing a complete AvatarOutfit, matching the wardrobe JSON structure. Import through the rack rather than replacing your existing `outfits.json`.
- `Body.png`, `LeftUpperArm.png`, `LeftForearm.png`, `LeftThigh.png`, etc.: names follow PersonUC's actual part names. No separate shoes joint is invented.
- `thumbnail.png`: the aligned image, scaled for the rack.
- `template.visualparts.json` and `template-original.json`: the rig geometry and original definition (including exported offsets).

Clothing part images retain the template drawing dimensions. Cleanup images with changed dimensions are resized back to those dimensions on export. The existing runtime controls the pivots, rotation, size, and placement; outfit JSON describes only the clothing images and layers.

## Artwork limits

This is geometric extraction, not automatic limb segmentation or pose warping. A different pose needs manual cleanup or matching artwork. A large skirt outside the existing leg regions will be clipped. Rectangles from `avatar.json` may include adjacent body pixels; editable visual-part projects retain their more precise polygon/ellipse selections. Existing background removal runs during extraction, and the Visual Part Editor can correct it. No images are generated and no existing avatar definition is overwritten.
