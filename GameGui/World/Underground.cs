using System;

namespace GameGui.World;

public partial class ChunkManager
{
    internal const ushort WaterFloor = 3;
    internal const ushort CaveFloor = 5;
    internal const ushort MineFloor = 6;
    internal const ushort LavaFloor = 7;
    private const byte MineGuardMarker = 4;

    private void GenerateUnderground(Chunk chunk)
    {
        for (int y = 0; y < CHUNK_SIZE_TILES; y++)
        for (int x = 0; x < CHUNK_SIZE_TILES; x++)
        {
            int tx = chunk.CX * CHUNK_SIZE_TILES + x;
            int ty = chunk.CY * CHUNK_SIZE_TILES + y;
            var tile = GenerateCaveTile(tx, ty);
            chunk.Tiles[y * CHUNK_SIZE_TILES + x] = tile;
            if (tile.Type == MineFloor && tile.Decoration == MineGuardMarker)
                chunk.EnemySpawns.Add(new ChunkEnemySpawn { X = TileCenter(tx), Y = TileCenter(ty), EnemyKind = 6 });
        }

        uint seed = Hash(chunk.CX, chunk.CY, 918);
        if (chunk.EnemySpawns.Count > 0 || seed % 5 != 0) return;

        for (int attempt = 0; attempt < 16; attempt++)
        {
            uint roll = Hash(unchecked((int)seed), attempt, 919);
            int x = 1 + (int)(roll % 14), y = 1 + (int)(roll / 14 % 14);
            var tile = chunk.Tiles[y * CHUNK_SIZE_TILES + x];
            if (tile.Block != BlockKind.Empty || tile.Type != CaveFloor) continue;
            bool clear = true;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                clear &= chunk.Tiles[(y + dy) * CHUNK_SIZE_TILES + x + dx].Block == BlockKind.Empty;
            if (!clear) continue;

            float wx = TileCenter(chunk.CX * CHUNK_SIZE_TILES + x);
            float wy = TileCenter(chunk.CY * CHUNK_SIZE_TILES + y);
            if (wx * wx + wy * wy < 220 * 220) continue;
            chunk.EnemySpawns.Add(new ChunkEnemySpawn
            {
                X = wx,
                Y = wy,
                EnemyKind = 4 + (int)(roll / 196 % 2)
            });
            break;
        }
    }

    private static TileData GenerateCaveTile(int x, int y)
    {
        if (TryGenerateMineTile(x, y, out var mineTile)) return mineTile;

        float warpX = x + (SmoothNoise(x * 0.058f, y * 0.058f, 801) - 0.5f) * 15f;
        float warpY = y + (SmoothNoise(x * 0.058f, y * 0.058f, 802) - 0.5f) * 15f;
        float chamber = SmoothNoise(warpX * 0.083f, warpY * 0.083f, 806);
        float tunnel = SmoothNoise(warpX * 0.045f, warpY * 0.045f, 807);
        float distanceFromEntrance = x * (float)x + y * (float)y;
        bool nearEntrance = distanceFromEntrance < 81f;
        bool floor = chamber > 0.58f ||
                     MathF.Abs(tunnel - 0.5f) < 0.052f ||
                     distanceFromEntrance < 31f + chamber * 24f;

        if (floor)
        {
            float basin = SmoothNoise(warpX * 0.11f, warpY * 0.11f, 871);
            float heat = SmoothNoise(x * 0.037f, y * 0.037f, 872);
            if (!nearEntrance && chamber > 0.57f && basin > 0.65f)
            {
                if (heat > 0.68f && basin > 0.72f) return new TileData { Type = LavaFloor };
                if (heat < 0.57f) return new TileData { Type = WaterFloor };
            }
            return new TileData { Type = CaveFloor };
        }

        float ironVein = SmoothNoise(warpX * 0.22f, warpY * 0.22f, 881);
        float crystalVein = SmoothNoise(warpX * 0.18f, warpY * 0.18f, 882);
        float goldVein = SmoothNoise(warpX * 0.19f, warpY * 0.19f, 883);
        float diamondVein = SmoothNoise(warpX * 0.24f, warpY * 0.24f, 884);
        var block = distanceFromEntrance > 400f && diamondVein > 0.965f ? BlockKind.Diamond :
            goldVein > 0.93f ? BlockKind.Gold :
            ironVein > 0.83f ? BlockKind.Iron :
            crystalVein > 0.87f ? BlockKind.Crystal :
            chamber < 0.24f ? BlockKind.Dirt :
            tunnel > 0.54f ? BlockKind.Slate : BlockKind.Stone;
        return new TileData { Type = CaveFloor, Block = block };
    }

    private static bool TryGenerateMineTile(int x, int y, out TileData tile)
    {
        const int sectorSize = 48;
        int sectorX = (int)Math.Floor((double)x / sectorSize);
        int sectorY = (int)Math.Floor((double)y / sectorSize);
        uint seed = Hash(sectorX, sectorY, 942);
        tile = default;
        if (seed % 8 != 0) return false;

        int centerX = sectorX * sectorSize + 14 + (int)(seed / 8 % 20);
        int centerY = sectorY * sectorSize + 14 + (int)(seed / 160 % 20);
        if (Math.Abs(centerX) + Math.Abs(centerY) < 30) return false;
        int along = x - centerX, across = y - centerY;
        bool vertical = (seed & 0x80000000u) != 0;
        if (vertical) (along, across) = (across, along);

        bool gallery = Math.Abs(along) <= 12 && Math.Abs(across) <= 1;
        bool branch = (Math.Abs(along + 5) <= 1 || Math.Abs(along - 5) <= 1) && across is >= -6 and <= 5;
        bool storeRoom = along is >= 3 and <= 8 && across is >= 5 and <= 8;
        if (!gallery && !branch && !storeRoom) return false;

        tile.Type = MineFloor;
        if (gallery && across == 0) tile.Decoration = vertical ? (byte)2 : (byte)1;
        if (gallery && across != 0 && along % 5 == 0 && !branch) tile.Decoration = 3;
        if (storeRoom && along == 7 && across == 7) tile.Block = BlockKind.Cache;
        if (storeRoom && along == 5 && across == 6) tile.Decoration = MineGuardMarker;
        return true;
    }
}
