# Founding sprites

Created with built-in ImageGen using the existing house as a style reference,
then exported to the native grid with `Tools/Art/Export-FoundingSprites.ps1`.
The exact generation prompts are in `prompts.txt`; the transparent AI masters
remain here, outside Unity runtime assets.

- Campfire: 16x16, 16 pixels per unit, centered pivot (preserving the existing import). Replaces the existing
  PNG while preserving its GUID and scene references. Six colors: the house's
  four earth colors plus amber and orange for the flame.
- Temporary storage: four 24x24 PNGs, 16 pixels per unit, centered pivot,
  using the same four colors as the wooden house. A shared crop and baseline
  keep the cart stationary; rows 14–23 are copied from the empty cart to lock
  the lower chassis, wheels and shafts. Only the cargo changes.

All exports use nearest-neighbor sampling, binary transparency, no dithering
and no terrain base. `*_preview.png` enlarges the actual runtime pixels 12x.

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
