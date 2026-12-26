using System;
using System.Collections.Generic;
using GameGui.Models;

namespace GameGui.World;

public struct TileData
{
    public BlockKind Block;
    public ushort Type;     // 0=трава, 1=земля, 2=камень, 3=вода, 4=песок
    public byte Decoration; // 0=нет, 1=травинка, 2=цветок, 3=камушек
}

public class WorldObject
{
    public float X, Y;
    public int TypeId; // 0=Дерево, 1=Камень, 2=Железо, 3=Золото, 4=Куст, 5=Гриб, 6=Тёмное дерево
    public float Scale;
    public float Health;
    public int MaxHealth;
    public bool Broken;
}

public class ChunkEnemySpawn
{
    public float X, Y;
    public int EnemyKind; // 0=слайм, 1=гоблин, 2=висп, 3=трент
    public bool Killed;
    public bool IsActive;
}

public class Chunk
{
    public int CX, CY;
    public TileData[] Tiles = new TileData[ChunkManager.CHUNK_SIZE_TILES * ChunkManager.CHUNK_SIZE_TILES];
    public List<WorldObject> Objects = new();
    public List<ChunkEnemySpawn> EnemySpawns = new();
    public long LastTouchedTick;
}

public partial class ChunkManager
{
    public const int CHUNK_SIZE_TILES = 16;
    public const int TILE_SIZE = 16;
    public const int CHUNK_PX = CHUNK_SIZE_TILES * TILE_SIZE; // 256px
    public const int MAX_CACHED_CHUNKS = 500;
    public const int PRELOAD_MARGIN_CHUNKS = 2;

    private readonly Dictionary<(int cx, int cy), Chunk> chunks = new();
    private long tickCounter;

    public static int WorldToChunk(float worldCoord) =>
        (int)MathF.Floor(worldCoord / CHUNK_PX);

    public void Clear()
    {
        chunks.Clear();
        blockEdits.Clear();
        tickCounter = 0;
    }

    public void Update(float playerX, float playerY, float viewW, float viewH)
    {
        tickCounter++;

        int minCx = WorldToChunk(playerX - viewW * 0.5f) - PRELOAD_MARGIN_CHUNKS;
        int maxCx = WorldToChunk(playerX + viewW * 0.5f) + PRELOAD_MARGIN_CHUNKS;
        int minCy = WorldToChunk(playerY - viewH * 0.5f) - PRELOAD_MARGIN_CHUNKS;
        int maxCy = WorldToChunk(playerY + viewH * 0.5f) + PRELOAD_MARGIN_CHUNKS;

        for (int cy = minCy; cy <= maxCy; cy++)
        {
            for (int cx = minCx; cx <= maxCx; cx++)
            {
                var c = GetChunk(cx, cy);
                c.LastTouchedTick = tickCounter;
            }
        }

        EvictIfNeeded(playerX, playerY);
    }

    public Chunk GetChunk(int cx, int cy)
    {
        if (chunks.TryGetValue((cx, cy), out var existing))
        {
            existing.LastTouchedTick = tickCounter;
            return existing;
        }

        var chunk = GenerateChunk(cx, cy);
        if (blockEdits.TryGetValue((cx, cy), out var edits))
        {
            foreach (var (index, block) in edits)
                chunk.Tiles[index].Block = block;
        }
        chunk.LastTouchedTick = tickCounter;
        chunks[(cx, cy)] = chunk;
        return chunk;
    }

    public IEnumerable<Chunk> VisibleChunks(float camX, float camY, float vw, float vh)
    {
        int minCx = WorldToChunk(camX) - 1;
        int maxCx = WorldToChunk(camX + vw) + 1;
        int minCy = WorldToChunk(camY) - 1;
        int maxCy = WorldToChunk(camY + vh) + 1;

        for (int cy = minCy; cy <= maxCy; cy++)
        {
            for (int cx = minCx; cx <= maxCx; cx++)
            {
                yield return GetChunk(cx, cy);
            }
        }
    }

    public WorldObject? FindNearestObject(float x, float y, float radius)
    {
        int minCx = WorldToChunk(x - radius);
        int maxCx = WorldToChunk(x + radius);
        int minCy = WorldToChunk(y - radius);
        int maxCy = WorldToChunk(y + radius);

        WorldObject? best = null;
        float bestDistSq = radius * radius;

        for (int cy = minCy; cy <= maxCy; cy++)
        {
            for (int cx = minCx; cx <= maxCx; cx++)
            {
                if (chunks.TryGetValue((cx, cy), out var chunk) == false) continue;
                foreach (var obj in chunk.Objects)
                {
                    if (obj.Broken) continue;
                    float dx = obj.X - x;
                    float dy = obj.Y - y;
                    float d2 = dx * dx + dy * dy;
                    if (d2 <= bestDistSq)
                    {
                        bestDistSq = d2;
                        best = obj;
                    }
                }
            }
        }

        return best;
    }

    public IEnumerable<Chunk> GetLoadedChunksNear(float x, float y, float radius)
    {
        int minCx = WorldToChunk(x - radius);
        int maxCx = WorldToChunk(x + radius);
        int minCy = WorldToChunk(y - radius);
        int maxCy = WorldToChunk(y + radius);

        for (int cy = minCy; cy <= maxCy; cy++)
        {
            for (int cx = minCx; cx <= maxCx; cx++)
            {
                if (chunks.TryGetValue((cx, cy), out var chunk))
                    yield return chunk;
            }
        }
    }

    private void EvictIfNeeded(float playerX, float playerY)
    {
        if (chunks.Count <= MAX_CACHED_CHUNKS) return;

        int pcx = WorldToChunk(playerX);
        int pcy = WorldToChunk(playerY);

        var toRemove = new List<(int cx, int cy)>();
        foreach (var kv in chunks)
        {
            int dist = Math.Max(Math.Abs(kv.Key.cx - pcx), Math.Abs(kv.Key.cy - pcy));
            if (dist > 8 && tickCounter - kv.Value.LastTouchedTick > 120)
                toRemove.Add(kv.Key);
        }

        foreach (var key in toRemove)
        {
            chunks.Remove(key);
            if (chunks.Count <= MAX_CACHED_CHUNKS) break;
        }
    }

    public static uint Hash(int a, int b = 0, int salt = 0)
    {
        unchecked
        {
            uint h = (uint)(a * 73856093 ^ b * 19349663 ^ salt * 83492791);
            h ^= h >> 16;
            h *= 0x7feb352du;
            h ^= h >> 15;
            h *= 0x846ca68bu;
            h ^= h >> 16;
            return h;
        }
    }

    private static float HashFloat(int a, int b, int salt) =>
        (Hash(a, b, salt) & 0x00FFFFFF) / 16777216f;

    private static int HashRange(int a, int b, int salt, int minInclusive, int maxExclusive) =>
        minInclusive + (int)(Hash(a, b, salt) % (uint)(maxExclusive - minInclusive));

    private static float SmoothNoise(float x, float y, int salt)
    {
        int x0 = (int)MathF.Floor(x);
        int y0 = (int)MathF.Floor(y);
        float fx = x - x0;
        float fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);

        float v00 = HashFloat(x0, y0, salt);
        float v10 = HashFloat(x0 + 1, y0, salt);
        float v01 = HashFloat(x0, y0 + 1, salt);
        float v11 = HashFloat(x0 + 1, y0 + 1, salt);

        float nx0 = v00 + (v10 - v00) * fx;
        float nx1 = v01 + (v11 - v01) * fx;
        return nx0 + (nx1 - nx0) * fy;
    }

    private Chunk GenerateChunk(int cx, int cy)
    {
        var chunk = new Chunk { CX = cx, CY = cy };
        if (Underground)
        {
            GenerateUnderground(chunk);
            return chunk;
        }

        int seed = unchecked(cx * 73856093 ^ cy * 19349663);

        float biomeVal = SmoothNoise(cx * 0.25f, cy * 0.25f, 101);
        int biome = biomeVal < 0.42f ? 0 : biomeVal < 0.65f ? 1 : biomeVal < 0.85f ? 2 : 3;

        for (int ty = 0; ty < CHUNK_SIZE_TILES; ty++)
        {
            for (int tx = 0; tx < CHUNK_SIZE_TILES; tx++)
            {
                int wx = cx * CHUNK_SIZE_TILES + tx;
                int wy = cy * CHUNK_SIZE_TILES + ty;

                float elev = SmoothNoise(wx * 0.08f, wy * 0.08f, 7);
                ushort tileType;

                if (elev < 0.16f && (cx is not 0 || cy is not 0))
                    tileType = 3; // вода
                else if (elev < 0.22f && biome == 3)
                    tileType = 4; // песок
                else if (biome == 2 && elev > 0.58f)
                    tileType = 2; // камень
                else if (elev > 0.72f)
                    tileType = 1; // земля
                else
                    tileType = 0; // трава

                byte deco = 0;
                if (tileType == 0)
                {
                    uint dh = Hash(wx, wy, 555) % 100;
                    if (dh < 10) deco = 1;
                    else if (dh < 15) deco = 2;
                }
                else if (tileType is 1 or 2)
                {
                    if (Hash(wx, wy, 556) % 100 < 8) deco = 3;
                }

                chunk.Tiles[ty * CHUNK_SIZE_TILES + tx] = new TileData
                {
                    Type = tileType,
                    Decoration = deco
                };
            }
        }

        int objCount = HashRange(seed, 1, 202, 5, 13);
        for (int i = 0; i < objCount; i++)
        {
            float lx = 16f + HashFloat(seed, i, 301) * (CHUNK_PX - 32f);
            float ly = 16f + HashFloat(seed, i, 302) * (CHUNK_PX - 32f);
            float wx = cx * CHUNK_PX + lx;
            float wy = cy * CHUNK_PX + ly;

            if (wx * wx + wy * wy < 64f * 64f) continue;

            int tx = Math.Clamp((int)(lx / TILE_SIZE), 0, CHUNK_SIZE_TILES - 1);
            int ty = Math.Clamp((int)(ly / TILE_SIZE), 0, CHUNK_SIZE_TILES - 1);
            if (chunk.Tiles[ty * CHUNK_SIZE_TILES + tx].Type == 3) continue;

            int roll = HashRange(seed, i, 303, 0, 100);
            int typeId = biome switch
            {
                1 => roll < 45 ? 6 : roll < 65 ? 0 : roll < 80 ? 5 : roll < 92 ? 4 : 1,
                2 => roll < 35 ? 1 : roll < 60 ? 2 : roll < 75 ? 3 : roll < 90 ? 0 : 4,
                _ => roll < 36 ? 0 : roll < 52 ? 4 : roll < 66 ? 1 : roll < 78 ? 5 : roll < 88 ? 2 : roll < 95 ? 6 : 3
            };

            int maxHp = GetObjectMaxHp(typeId);
            chunk.Objects.Add(new WorldObject
            {
                X = wx,
                Y = wy,
                TypeId = typeId,
                Scale = 0.9f + HashFloat(seed, i, 304) * 0.25f,
                Health = maxHp,
                MaxHealth = maxHp,
                Broken = false
            });
        }

        if (Math.Abs(cx) + Math.Abs(cy) > 0)
        {
            int enemyCount = HashRange(seed, biome, 401, 0, 100) < 55 ? 1 : 0;
            for (int i = 0; i < enemyCount; i++)
            {
                float lx = 20f + HashFloat(seed, i, 402) * (CHUNK_PX - 40f);
                float ly = 20f + HashFloat(seed, i, 403) * (CHUNK_PX - 40f);

                int tx = Math.Clamp((int)(lx / TILE_SIZE), 0, CHUNK_SIZE_TILES - 1);
                int ty = Math.Clamp((int)(ly / TILE_SIZE), 0, CHUNK_SIZE_TILES - 1);
                if (chunk.Tiles[ty * CHUNK_SIZE_TILES + tx].Type == 3) continue;

                int eroll = HashRange(seed, i, 404, 0, 100);
                int kind = biome switch
                {
                    1 => eroll < 35 ? 3 : eroll < 70 ? 2 : 1,
                    2 => eroll < 45 ? 1 : eroll < 75 ? 2 : 0,
                    _ => eroll < 45 ? 0 : eroll < 75 ? 1 : eroll < 90 ? 2 : 3
                };

                chunk.EnemySpawns.Add(new ChunkEnemySpawn
                {
                    X = cx * CHUNK_PX + lx,
                    Y = cy * CHUNK_PX + ly,
                    EnemyKind = kind,
                    Killed = false,
                    IsActive = false
                });
            }
        }

        return chunk;
    }

    public static int GetObjectMaxHp(int typeId) => typeId switch
    {
        0 => 3,
        1 => 4,
        2 => 5,
        3 => 7,
        4 => 1,
        5 => 1,
        6 => 4,
        _ => 3
    };

    public static List<(ItemId Item, int Count)> RollObjectDrops(WorldObject obj, Random rng)
    {
        var drops = new List<(ItemId, int)>();
        switch (obj.TypeId)
        {
            case 0: drops.Add((ItemId.Wood, rng.Next(2, 5))); break;
            case 1: drops.Add((ItemId.Stone, rng.Next(1, 4))); break;
            case 2: drops.Add((ItemId.IronOre, rng.Next(1, 3))); break;
            case 3: drops.Add((ItemId.GoldOre, rng.Next(1, 3))); break;
            case 4: drops.Add((ItemId.Fiber, rng.Next(1, 3))); break;
            case 5: drops.Add((ItemId.Mushroom, 1)); break;
            case 6: drops.Add((ItemId.DarkWood, rng.Next(3, 6))); break;
        }
        return drops;
    }

    public static List<(ItemId Item, int Count)> RollEnemyDrops(int enemyKind, Random rng)
    {
        var drops = new List<(ItemId, int)>();
        switch (enemyKind)
        {
            case 0:
                if (rng.NextDouble() < 0.60) drops.Add((ItemId.Fiber, rng.Next(1, 3)));
                if (rng.NextDouble() < 0.30) drops.Add((ItemId.Mushroom, 1));
                break;
            case 1:
                if (rng.NextDouble() < 0.40) drops.Add((ItemId.Stone, rng.Next(1, 3)));
                if (rng.NextDouble() < 0.20) drops.Add((ItemId.Wood, 1));
                if (rng.NextDouble() < 0.05) drops.Add((ItemId.PotionHP, 1));
                break;
            case 2:
                if (rng.NextDouble() < 0.25) drops.Add((ItemId.GoldOre, 1));
                if (rng.NextDouble() < 0.35) drops.Add((ItemId.IronOre, 1));
                break;
            case 4:
                drops.Add((ItemId.Slate, rng.Next(2, 4)));
                break;
            case 5:
                drops.Add((ItemId.Crystal, rng.Next(1, 4)));
                break;
            case 6:
                drops.Add((ItemId.Brick, rng.Next(2, 5)));
                drops.Add((ItemId.GoldOre, 2));
                break;
            case 3:
                if (rng.NextDouble() < 0.70) drops.Add((ItemId.DarkWood, rng.Next(2, 5)));
                if (rng.NextDouble() < 0.40) drops.Add((ItemId.Mushroom, rng.Next(1, 3)));
                break;
        }
        return drops;
    }
}
