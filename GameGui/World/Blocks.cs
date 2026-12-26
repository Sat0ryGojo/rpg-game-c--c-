using System;
using System.Collections.Generic;
using GameGui.Models;

namespace GameGui.World;

public enum BlockKind : byte
{
    Empty, Dirt, Stone, Wood, DarkWood, Slate, Crystal, Brick, Iron, Gold, Cache, Diamond
}

internal static class Blocks
{
    public static readonly BlockKind[] BuildPalette =
    {
        BlockKind.Wood, BlockKind.Stone, BlockKind.Dirt, BlockKind.DarkWood,
        BlockKind.Slate, BlockKind.Crystal, BlockKind.Brick, BlockKind.Iron, BlockKind.Gold, BlockKind.Diamond
    };

    public static ItemId Material(BlockKind block) => block switch
    {
        BlockKind.Dirt => ItemId.Dirt,
        BlockKind.Wood => ItemId.Wood,
        BlockKind.DarkWood => ItemId.DarkWood,
        BlockKind.Slate => ItemId.Slate,
        BlockKind.Crystal => ItemId.Crystal,
        BlockKind.Brick => ItemId.Brick,
        BlockKind.Iron => ItemId.IronOre,
        BlockKind.Gold => ItemId.GoldOre,
        BlockKind.Diamond => ItemId.Diamond,
        _ => ItemId.Stone
    };

    public static ItemId? RequiredPickaxe(BlockKind block) => block switch
    {
        BlockKind.Stone or BlockKind.Slate or BlockKind.Brick => ItemId.PickaxeWooden,
        BlockKind.Iron or BlockKind.Crystal => ItemId.PickaxeStone,
        BlockKind.Gold or BlockKind.Diamond => ItemId.PickaxeIron,
        _ => null
    };
}

public partial class ChunkManager
{
    private readonly Dictionary<(int X, int Y), Dictionary<int, BlockKind>> blockEdits = new();
    public bool Underground { get; }

    public ChunkManager(bool underground = false) => Underground = underground;

    public static int WorldToTile(float value) => (int)MathF.Floor(value / TILE_SIZE);
    public static float TileCenter(int tile) => (tile + 0.5f) * TILE_SIZE;

    public TileData GetTile(int x, int y)
    {
        GetTileAddress(x, y, out int cx, out int cy, out int index);
        return GetChunk(cx, cy).Tiles[index];
    }

    public void SetBlock(int x, int y, BlockKind block)
    {
        GetTileAddress(x, y, out int cx, out int cy, out int index);
        var chunk = GetChunk(cx, cy);
        if (!Underground && block == BlockKind.Empty)
        {
            if (blockEdits.TryGetValue((cx, cy), out var surfaceEdits))
            {
                surfaceEdits.Remove(index);
                if (surfaceEdits.Count == 0) blockEdits.Remove((cx, cy));
            }
            chunk.Tiles[index].Block = BlockKind.Empty;
            return;
        }

        if (!blockEdits.TryGetValue((cx, cy), out var edits))
        {
            edits = new Dictionary<int, BlockKind>();
            blockEdits.Add((cx, cy), edits);
        }
        edits[index] = block;
        chunk.Tiles[index].Block = block;
    }

    private static void GetTileAddress(int x, int y, out int cx, out int cy, out int index)
    {
        cx = x >> 4;
        cy = y >> 4;
        index = (y - cy * CHUNK_SIZE_TILES) * CHUNK_SIZE_TILES + x - cx * CHUNK_SIZE_TILES;
    }

    public bool IsBlocked(float x, float y, float radius)
    {
        if (!Underground && blockEdits.Count == 0) return false;
        for (int ty = WorldToTile(y - radius); ty <= WorldToTile(y + radius); ty++)
        for (int tx = WorldToTile(x - radius); tx <= WorldToTile(x + radius); tx++)
        {
            if (GetTile(tx, ty).Block != BlockKind.Empty) return true;
        }
        return false;
    }

}
