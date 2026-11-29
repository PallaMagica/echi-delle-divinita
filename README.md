# echi-delle-divinita
2d top-down fantasy god simulator built with unity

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

Assign **Pietra** workers in the same panel. They collect the existing pebble,
rock, sandstone, mossy rock, boulder and snowy rock decorations, then bring
stone to the shared depot. Each prop has finite stock; depletion removes it
from the world and survives chunk streaming during the current session.
Menhirs, crystals and other special props are excluded. Stone is stored
separately from wood and food and has no crafting use yet.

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
