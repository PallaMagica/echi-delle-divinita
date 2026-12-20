# Founding sprites

Created with built-in ImageGen using the existing house as a style reference,
then exported to the native grid with `Tools/Art/Export-FoundingSprites.ps1`.
The exact generation prompts are in `prompts.txt`; the transparent AI masters
remain here, outside Unity runtime assets.

- Campfire: 16x16, 16 pixels per unit, centered pivot (preserving the existing import). Replaces the existing
  PNG while preserving its GUID and scene references. Six colors: the house's
  four earth colors plus amber and orange for the flame.
- Temporary storage: four 24x24 PNGs, 16 pixels per unit, centered pivot,
  using the same four colors as the wooden house. The current master is
  `storage_cart_front_ai.png`: front-facing with an elevated view into the bed,
  matching the existing house and granary sprites. A small front plank panel,
  paired wheels and shafts replace the earlier diagonal isometric presentation.
  A shared crop and baseline keep the cart stationary. Only the interior cargo
  changes; the rim, chassis, wheels and shafts are copied from the empty cart.
  The earlier `storage_cart_ai.png` is retained as the superseded angled concept.

All exports use nearest-neighbor sampling, binary transparency, no dithering
and no terrain base. `*_preview.png` enlarges the actual runtime pixels 12x.
Run the export with `-Only StorageCart` to update the cart independently of the
approved campfire. Sprite filenames, GUIDs and load-state behavior are preserved.

## Campfire idle

`campfire_idle_ai.png` supplies flame color variations. `Tools/Art/Export-CampfireIdle.ps1`
maps them onto the approved 16x16 sprite, with one-pixel tip corrections.
The original ring and logs remain unchanged. The original sprite is frame zero;
three additional PNGs live in `Resources/Buildings/campfire_idle_1..3`.
`CampfireVisual` plays four frames at 0.2 seconds each, follows simulation time
and pauses with the game. Both ordinary and debug founding attach the animation;
loading a village recreates it through the same ordinary founding path.
The placement preview remains the original still sprite.

`node Tools/Art/Preview-VillagerAnimations.cjs --campfire` creates
`campfire-idle-animated.png`, a transparent 12x animated PNG preview.

The cart replaces the existing depot marker created automatically when the
village is founded. It keeps the delivery point, capacities and behavior.
Its stage uses `(wood + stone + food) / (wood capacity + stone capacity + food capacity)`:
empty at zero, low through one third, medium through two thirds, loaded above
two thirds. The highest stage includes completely full storage. Initial
provisions appear as a low load. Spending, capacity upgrades and save loading
are reflected on the next visual update; no visual stage is saved separately.

Unity validation: **Echi → Check Founding Art** checks import settings, palettes,
binary alpha, campfire scene references and cart changes at fill boundaries,
after spending resources, after capacity increases and after ledger restoration.
