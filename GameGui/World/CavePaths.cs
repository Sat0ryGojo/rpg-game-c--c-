using System;
using System.Collections.Generic;

namespace GameGui.World;

internal sealed class CavePaths
{
    private const int Radius = 18;
    private const int Side = Radius * 2 + 1;
    private readonly byte[] directions = new byte[Side * Side];
    private readonly Queue<int> frontier = new();
    private static readonly (int X, int Y)[] Steps = { (1, 0), (-1, 0), (0, 1), (0, -1) };
    private int originX, originY;
    private bool valid;

    public void Invalidate() => valid = false;

    public void Update(ChunkManager world, int playerX, int playerY)
    {
        if (valid && originX == playerX && originY == playerY) return;
        originX = playerX;
        originY = playerY;
        valid = true;
        Array.Clear(directions);
        int center = Radius * Side + Radius;
        directions[center] = 5;
        frontier.Enqueue(center);

        while (frontier.TryDequeue(out int current))
        {
            int localX = current % Side, localY = current / Side;
            for (int i = 0; i < Steps.Length; i++)
            {
                var (dx, dy) = Steps[i];
                int x = localX + dx, y = localY + dy;
                if ((uint)x >= Side || (uint)y >= Side) continue;
                int next = y * Side + x;
                if (directions[next] != 0 || world.GetTile(originX + x - Radius, originY + y - Radius).Block != BlockKind.Empty)
                    continue;
                directions[next] = (byte)(i + 1);
                frontier.Enqueue(next);
            }
        }
    }

    public bool IsReachable(int x, int y) => Direction(x, y) != 0;

    public bool TryNextTile(int x, int y, out int nextX, out int nextY)
    {
        int direction = Direction(x, y);
        nextX = x;
        nextY = y;
        if (direction is < 1 or > 4) return false;
        var (dx, dy) = Steps[direction - 1];
        nextX -= dx;
        nextY -= dy;
        return true;
    }

    private int Direction(int x, int y)
    {
        int localX = x - originX + Radius, localY = y - originY + Radius;
        return valid && (uint)localX < Side && (uint)localY < Side ? directions[localY * Side + localX] : 0;
    }
}
