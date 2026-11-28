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
