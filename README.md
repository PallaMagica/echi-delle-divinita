# echi-delle-divinita
2d top-down fantasy god simulator built with unity

Research progression and the agreed implementation phases are documented in
[Research design](RESEARCH_DESIGN.md) (Italian; implementation status and planned features).

Open `Game` in the Unity version listed in `Game/ProjectSettings/ProjectVersion.txt`.
After changing the terrain catalog or campfire art, save the scene and run
**Echi → Check Island Scene**. The same references are checked when building
the island scene. For an end-to-end check, enter Play mode and place a campfire
on clear green ground. Five villagers should appear.

Keep `IslandBiomeCatalog.cs` and its Unity-generated `.meta` file together.
The art importer treats the campfire PNG as a single sprite. If its import
mode changes, reassign the imported sprite in the scene before sharing it.

## Primitive food gathering

In IslandBiomeDemo, place the campfire and assign **Raccoglitori** with the work
panel. Workers gather the existing mushroom and berry-bush props and carry food
to the shared depot. Mushrooms provide 3 food and berry bushes 6; sources are
exclusive to one gatherer at a time and disappear when depleted. Partial stocks
survive chunk unloading/reloading within the current world session. Clearing a
prop for construction removes its food source too. There is no regrowth yet.

The village starts with 15 food, stores up to 40, and consumes one food per
resident every 30 seconds. Insufficient food pauses population arrivals; it does
not kill residents. These are initial prototype balance values. Food gathering
currently targets the biome world, not the isolated forest fallback scene.
Resource distribution still follows the existing biome decoration catalog;
a guaranteed food supply near every chosen campfire is not implemented yet.

Run **Echi ? Check Foraging Rules** in Unity to check resource ownership,
depletion, retained stock, depot capacity, workforce assignments and hunger.

## Stone gathering

Assign **Ciottoli** workers in the same panel. They collect loose pebbles by
hand, then bring stone to the shared depot. Rocks, sandstone, mossy rocks,
boulders and snowy rocks require **Utensili primitivi**. Once it is discovered,
the same workers can extract them automatically and the job label becomes
**Pietra**. Debug-placed resources obey
the same rule. Menhirs, crystals and other special props remain excluded.
Each source retains its kind and finite stock across chunk streaming during
the current session; depletion removes it from the world. Pebbles still deposit
the shared stone resource, separately from wood and food, with no crafting use yet.
This step does not change pebble spawn frequency or guarantee a starting supply.

Run **Echi → Check Foraging Rules** to verify that a nearby locked rock does
not hide farther pebbles and that rocks cannot be extracted before tools, even if reserved.
For a Play-mode smoke test, use F3 to place pebbles and a rock near the depot,
assign a Ciottoli worker, and confirm only pebbles are depleted and deposited.
Before tools, the worker searches for more pebbles without mining the rock.
After unlocking tools, the same worker can reserve and mine the rock without
being reassigned. Source selection still uses the nearest available eligible
source, so pebbles remain gatherable after tools.

## Primitive tools research

At village founding, **Utensili primitivi** starts automatically. Deliver a
cumulative **8 wood and 6 pebbles** to unlock it without consuming any stock.
These are provisional balance values: configure **Primitive Tools Wood Required**
and **Primitive Tools Pebbles Required** on the scene's `PrototypeBootstrap`
before entering Play mode. Totals survive resource spending within the session;
there is no cross-session research save yet.

Only accepted deliveries count. Stone cargo preserves its source kind until
deposit, so generic stone supplies and rock-origin deliveries do not count as
pebbles. F3 shows both delivery totals, requirements and completion state.
The existing debug **+4 wood** command uses the normal wood delivery path and
advances its total; **+5 stone** has no source kind and does not advance pebbles.
For a smoke test, assign lumberjacks and pebble gatherers (or place pebbles with
F3), reach both targets, and confirm that tools become discovered with no stock
deduction. Confirm that rocks can now be mined and delivered to the same stone
stock without increasing the pebble delivery total. The research screen and
the extracted-stone counter for masonry follow later.

**Echi → Check Foraging Rules** also checks exact thresholds, retroactive
deliveries, partial/full deposits, origin filtering, retained progress after
spending, single completion notifications, and the transition from pebble-only
gathering to rock extraction after the research completes.

## Automatic housing

After placing the campfire, assign at least one builder and lumberjack.
When every bed is occupied, villagers automatically plan one house using the
existing connected-lot planner. Each pending house counts toward the housing
need, so construction does not consume wood for unnecessary houses. The HUD
reports missing builders, missing wood, active construction, or unavailable
connected lots. The construction order menu has been removed.

Campfire placement now requires at least 5 food and 4 wood in loaded sources
within 18 world units. This protects the first gathering cycle; it does not
guarantee long-term food supply or stone near the starting village.

## Play-mode debug tools

After placing the campfire, press **F3** or use the small Debug button at the
bottom left. Select a resource (tree, mushrooms, berries, pebbles, rock), a
resident, or a house construction site, then click a valid map cell to place it.
The panel reports whether placement succeeded. Resources use the regular
collection/reservation systems. Food and stone placed through the panel survive
chunk unloading and reloading for this play session; debug trees remain active
until harvested. A house site still needs a builder and 4 wood. The panel also
shows village state, offers temporary depot supplies, and pauses or changes
simulation speed. Close the panel with F3 to stop placement.

To smoke test: place a fal?; open F3; add one of each resource and a villager;
assign the corresponding jobs; confirm stock moves to the depot and depleted
props disappear; add a house site and a builder, then supply 4 wood; pan away
and back to confirm placed food and stone return with their remaining stock.

## Debug tools

In Play mode, press **F3** or click **F3 Debug** at the bottom left.
Before normal campfire placement, choose **Villaggio** and click walkable land
to start a test settlement without the usual starter-resource rule. After
founding the village, the panel can place gatherable trees, mushrooms, berries,
pebbles and rocks, add a resident, or create a house construction site at the
clicked cell. It also shows village status, fills resource stocks for testing,
and pauses or changes simulation speed. Debug placement exists for experiments,
not as a player construction control.

**Echi ? Check Worker Movement** verifies a land detour, blocked destination,
and distance bound. The UI panel was verified at the current Game view size;
its placement tools should be checked in a manual Play session after changes.
