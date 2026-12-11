VILLAGER PNG ANIMATIONS

Generated with the built-in image_gen tool, following the user's request to use
the house workflow and not edit Aseprite files. The five *-master.png files are
the original generated sheets (idle:3x2; other clips:2x2). Each matching *-prompt.txt contains the exact
generation prompt. The walking master was the character reference for the
other actions. The original Omino and its native editable draft are untouched.

Tools/Art/Export-VillagerAnimations.ps1 exports 22 individual 16x16 RGBA PNGs to
Game/Assets/Art/Characters/Resources/VillagerPng. It uses a common scale, green
shorts as the body anchor, a fixed feet baseline, binary alpha and five existing
world colors. It never uses an opaque terrain base. No AI masters ship at runtime.

Runtime clips:
- idle_0..5: the approved six-frame breathing loop, 2.4 seconds total.
  Frame durations:450,350,300,350,250,700 milliseconds. The upper body and
  unchanged head cluster rise together while feet stay fixed. Neutral-to-peak
  motion changes16 pixels across head/neck and torso/arms. See idle-review.txt
  for the independent review performed before this version was integrated.
  idle-approved-sheet.png is the canonical native16x16 sheet: the exporter copies
  its six frames exactly and never overwrites them by resampling the AI master.
  Each villager keeps a different idle phase, including after returning from work.
- walk_0..3: four-frame right-facing walk, 120ms/frame; mirrored to walk left.
- wood_0..3: four-frame chopping loop, 200ms/frame.
- stone_0..1: two-frame hand gathering for loose pebbles, 200ms/frame.
- stone_2..3: two-frame pick loop for rock extraction, 200ms/frame.
- food_0..3: four-frame reach/crouch/pick/recover loop, 200ms/frame.
- Building has no dedicated animation; stationary builders use idle.

Tools/Art/Preview-VillagerAnimations.cjs packages the exported pixels into six
transparent animated PNG review files. It enlarges the pixels 12x without smoothing.
The *-sheet.png files contain the exported frames in reading order;
*-preview.png enlarges those exact sheet pixels 12x.

VillagerVisual uses these PNGs directly. Movement selects walking. Actual work
state selects chopping, food, pebble or rock gestures. Travelling, carrying cargo,
unloaded sources and released reservations do not trigger gathering gestures.
The pick animation is reached through normal rock gathering after tools unlock;
it does not unlock mining or change harvesting timing, stock or job priorities.
Work gestures mirror toward their target. Animation clocks stop when paused.

Import: 16 PPU, point filtering, uncompressed, no mipmaps, custom pivot (8,1)px.
That pivot places the common feet baseline at the worker's existing world position.
Old Aseprite assets are preserved, but the updated renderer loads only PNG frames.

Unity validation menu: Echi > Check Villager Animations.
It checks frame import, feet pivots, job vs actual work, cargo, unloaded/released
sources, pebble vs rock gestures, tree clearance, animation timing and mirroring.
The check can also be requested using Temp/validate-villager-animations while
the editor is outside Play mode; result is Temp/villager-animation-result.txt.
