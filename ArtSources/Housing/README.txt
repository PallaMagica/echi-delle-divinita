WOOD AND STRAW STARTER HOUSE

Current revision (2026-12-17): wood_straw_house_v2_ai.png is a newly generated
concept. Export-WoodStrawHouse.ps1 maps it to the same 24x24 canvas and four
approved world colors. The door, roof and supports were redesigned while keeping
the house on its original logical lot and 16 PPU scale. The earlier master files
below remain for provenance.

ImageGen prompt: Use the existing house as a style and scale reference; create
one humble ancient Mediterranean wooden and thatch village house from the same
top-down slight-front perspective, with a square footprint, warm four-color
straw/taupe/brown/dark palette, organic straw roof, centered wooden doorway and
simple timber supports. Isolated, transparent, no ground, text, people, shadows,
gradients or antialiasing; simple forms suitable for a real 24x24 grid.

Approved direction: the user's wood-and-straw house concept, using the existing
world's warm straw and brown timber. Human village housing. The user subsequently
requested removal of the green ground patch: only the building is now opaque.

Earlier source: wood_straw_house_no_ground_ai.png, generated with the built-in image_gen
tool by removing the green base from the approved master. The prior master
wood_straw_house_ai.png is retained for provenance. Kept outside Game/Assets so the
high-resolution draft does not ship in the runtime build.

Original cleanup prompt:
Edit the supplied approved house sprite design into a clean game pixel-art master.
Preserve the SAME house silhouette, roof shape, south-facing centered doorway,
roof/wall proportions and restrained warm straw/brown timber colors. Only clean
rendering: strictly flat solid color areas, remove gradients, blur, halos and tiny
edge artifacts. Use FIVE colors only: straw highlight #E2BE88, straw shadow
#A08A72, wood #704B39, dark doorway #282536, contact shadow #3C654C. Retain the big
simple stepped roof ridges and blocky straw edges. Exact uniform logical24x24pixel
grid, scaled up nearest-neighbor for presentation, axis aligned crisp square
pixels. Two pixel transparent margin. Do not redesign, add objects, change camera
angle, add fine detail or add text. Background truly transparent. Output one
isolated house; a technical cleanup of the supplied approved design.

Latest edit prompt (built-in image_gen):
Edit this approved wooden straw-roof house. REMOVE ONLY the entire green
ground/grass/contact shadow area around and beneath the wooden walls. Replace
every green pixel with true transparency. Keep the house itself exactly unchanged:
same straw roof silhouette, same colors and shading, brown wooden walls, dark
centered doorway, same positions, dimensions and camera angle. Do not invent a
plinth, outline, new shadow, ground patch or grass. Roof and wooden walls must
end directly on transparent alpha. No text. Transparent background.

Production export:
Run Tools/Art/Export-WoodStrawHouse.ps1 from PowerShell. It samples the source
without smoothing onto a centered 24x24 grid, maps opaque pixels to the four
approved colors, and removes semi-transparent edge pixels (alpha threshold128).
The export is reproducible and leaves the master unchanged.

Runtime: Game/Assets/Art/Resources/Buildings/wood_straw_house.png
24x24 RGBA PNG, 16 PPU, center pivot, point filtering, no mipmaps/compression.
The visible house fits the existing single-cell logical lot without changing the
planner. The center pivot is intentional: ConstructionSite stays at the lot center.
The bottom of the entrance lies at pixel22 from the top of the canvas.

wood_straw_house_preview.png is the same runtime sprite enlarged16x, with no
additional detail. This is a review image, not a Unity runtime asset.

Construction remains the existing marked plot until completion, when the final
sprite appears at native scale and full color. Both normal and debug houses use
the same sprite. Wood cost, timing, housing capacity and path planning are unchanged.

Validation: Echi > Check House Art. Check Tutorial Play Loop also verifies that a
house completed by real workers uses the production sprite, white tint and native
scale. No new dependency or art package is required.
