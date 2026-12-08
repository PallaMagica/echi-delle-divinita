OMINO - REFINED PROPOSAL

omino-original.ase is an unchanged copy of the user's attached Omino.ase.
omino-refined.ase is a separate, editable LibreSprite/Aseprite proposal, not a
replacement for the game's existing directional animation set.

Retained idea: brown tousled hair, bare torso, green shorts, small village resident.
Refinement: a more compact silhouette, narrower shoulders and distinguishable
legs. Facial microdetails are removed in accordance with ART_DIRECTION.md.
The 16x16 canvas contains a 6x10 visible figure using three existing world colors:
hair #704B39, skin #E2BE88 and shorts #3C654C. Transparent background.
Both original animation frames and their 100ms durations remain present, with
slightly different arm poses. Feet are aligned on the same baseline in both poses.

The files ending in -sheet.png contain both 16x16 frames side by side. The
-preview.png images enlarge those exact pixels 16x without smoothing. No extra
detail is introduced by zooming. JSON files hold export metadata.

Editing was performed in native LibreSprite using Tools/Art/Refine-Omino.js,
not AI generation. From the project root, run LibreSprite in batch mode, open
omino-original.ase, execute that script, then save as a NEW omino-refined.ase.
Never save over the original. The script validates dimensions and frame count.

This proposal is deliberately outside Game/Assets. Choosing its appearance and
developing matching left/right walk cycles are separate from this visual draft.
