using System;
using UnityEngine;
using UnityEngine.Tilemaps;

[Serializable]
public sealed class IslandBiomeTileSet
{
    public int terrainId;
    public string terrainName;
    public TileBase groundTile;
    public TileBase[] groundVariants = Array.Empty<TileBase>();
    public TileBase[] transitionMasks = new TileBase[16];
}

[Serializable]
public sealed class BiomeDecorationSet
{
    public int terrainId;
    [Range(0f, 1f)] public float density;
    public TileBase[] tiles = Array.Empty<TileBase>();
}

[CreateAssetMenu(fileName = "IslandBiomeCatalog", menuName = "Echi/Island Biome Catalog")]
public sealed class IslandBiomeCatalog : ScriptableObject
{
    [SerializeField] private IslandBiomeTileSet[] biomes = Array.Empty<IslandBiomeTileSet>();
    [SerializeField] private BiomeDecorationSet[] decorations = Array.Empty<BiomeDecorationSet>();

    public int BiomeCount => biomes == null ? 0 : biomes.Length;

    public IslandBiomeTileSet GetBiome(int terrainId)
    {
        if (biomes == null || terrainId < 0 || terrainId >= biomes.Length)
            return null;

        var biome = biomes[terrainId];
        return biome != null && biome.terrainId == terrainId ? biome : null;
    }

    public void SetBiomes(IslandBiomeTileSet[] definitions)
    {
        biomes = definitions ?? Array.Empty<IslandBiomeTileSet>();
    }

    public BiomeDecorationSet GetDecorations(int terrainId)
    {
        if (decorations == null)
            return null;

        foreach (var definition in decorations)
        {
            if (definition != null && definition.terrainId == terrainId)
                return definition;
        }
        return null;
    }

    public void SetDecorations(BiomeDecorationSet[] definitions)
    {
        decorations = definitions ?? Array.Empty<BiomeDecorationSet>();
    }
}
