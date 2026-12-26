using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using GameGui.Models;
using GameGui.World;

namespace GameGui;

public sealed partial class GameWindow
{
    private const float EntranceX = 8f;
    private const float EntranceY = 8f;
    private const float InteractionReach = 64f;
    private readonly ChunkManager surface = new();
    private readonly ChunkManager caves = new(underground: true);
    private readonly CavePaths cavePaths = new();
    private readonly List<Pickup> surfacePickups = new();
    private readonly List<Pickup> cavePickups = new();
    private bool underground;
    private bool buildMode;
    private int selectedBlock;
    private ChunkManager chunkManager => underground ? caves : surface;
    private List<Pickup> pickups => underground ? cavePickups : surfacePickups;
    private BlockKind SelectedBlock => Blocks.BuildPalette[selectedBlock];

    private bool AtEntrance => Dist(px, py, EntranceX, EntranceY) <= 28f;

    private void ChangeLayer()
    {
        if (!AtEntrance) return;
        foreach (var enemy in enemies)
        {
            if (enemy.SourceSpawn is { } spawn) spawn.IsActive = false;
        }

        underground = !underground;
        caveSpawnCooldown = 8f;
        cavePaths.Invalidate();
        enemies.Clear();
        projectiles.Clear();
        particles.Clear();
        texts.Clear();
        mouseLeftDown = false;
        dashTimer = swingTimer = shakeTime = 0f;
        px = EntranceX;
        py = EntranceY;
        camX = px - VW / 2f;
        camY = py - VH / 2f;
        chunkManager.Update(px, py, VW, VH);
    }

    private ushort PlayerFloor => chunkManager.GetTile(
        ChunkManager.WorldToTile(px), ChunkManager.WorldToTile(py)).Type;

    private (int X, int Y) TargetTile()
    {
        var (x, y) = GetWorldMouse();
        return (ChunkManager.WorldToTile(x), ChunkManager.WorldToTile(y));
    }

    private bool HasClearPath(float x1, float y1, float x2, float y2, float radius = 0f, bool includeEnd = true)
    {
        int steps = Math.Max(1, (int)MathF.Ceiling(MathF.Max(MathF.Abs(x2 - x1), MathF.Abs(y2 - y1)) / 4f));
        int lastStep = includeEnd ? steps : steps - 1;
        for (int i = 1; i <= lastStep; i++)
        {
            float t = (float)i / steps;
            if (!includeEnd &&
                ChunkManager.WorldToTile(x1 + (x2 - x1) * t) == ChunkManager.WorldToTile(x2) &&
                ChunkManager.WorldToTile(y1 + (y2 - y1) * t) == ChunkManager.WorldToTile(y2))
                return true;
            if (chunkManager.IsBlocked(x1 + (x2 - x1) * t, y1 + (y2 - y1) * t, radius))
                return false;
        }
        return true;
    }

    private void MovePastBlocks(ref float x, ref float y, float dx, float dy, float radius)
    {
        if (dx != 0 && !chunkManager.IsBlocked(x + dx, y, radius)) x += dx;
        if (dy != 0 && !chunkManager.IsBlocked(x, y + dy, radius)) y += dy;
    }

    private bool CanReachTile(int x, int y)
    {
        float wx = ChunkManager.TileCenter(x), wy = ChunkManager.TileCenter(y);
        return Dist(px, py, wx, wy) <= InteractionReach &&
            HasClearPath(px, py, wx, wy, includeEnd: false);
    }

    private bool CanPlaceBlock(int x, int y)
    {
        if (!CanReachTile(x, y) || !HasInInventory(Blocks.Material(SelectedBlock), 1)) return false;
        var tile = chunkManager.GetTile(x, y);
        if (tile.Block != BlockKind.Empty || tile.Type is ChunkManager.WaterFloor or ChunkManager.LavaFloor) return false;
        float wx = ChunkManager.TileCenter(x), wy = ChunkManager.TileCenter(y);
        if (Dist(wx, wy, EntranceX, EntranceY) < 32f ||
            MathF.Abs(px - wx) <= 14f && MathF.Abs(py - wy) <= 14f ||
            chunkManager.FindNearestObject(wx, wy, 18f) is not null)
            return false;
        foreach (var enemy in enemies)
        {
            if (MathF.Abs(enemy.X - wx) <= enemy.Radius + 8f && MathF.Abs(enemy.Y - wy) <= enemy.Radius + 8f)
                return false;
        }
        return true;
    }

    private void PlaceBlock()
    {
        var (x, y) = TargetTile();
        if (!CanPlaceBlock(x, y)) return;
        if (RemoveFromInventory(Blocks.Material(SelectedBlock), 1))
        {
            chunkManager.SetBlock(x, y, SelectedBlock);
            cavePaths.Invalidate();
        }
    }

    private void MineAtCursor()
    {
        if (mineTimer > 0) return;
        var (x, y) = TargetTile();
        var block = chunkManager.GetTile(x, y).Block;
        if (block == BlockKind.Empty)
        {
            if (!buildMode) TryMineObject();
            return;
        }
        if (!CanReachTile(x, y)) return;

        float wx = ChunkManager.TileCenter(x), wy = ChunkManager.TileCenter(y);
        EnsureValidActiveTool();
        var requiredPickaxe = Blocks.RequiredPickaxe(block);
        if (!CheckMiningTool(requiredPickaxe, wx, wy)) return;

        bool suitedTool = block is BlockKind.Wood or BlockKind.DarkWood
            ? activeTool is >= ItemId.AxeWooden and <= ItemId.AxeIron
            : requiredPickaxe.HasValue;
        mineTimer = suitedTool ? 0.22f : 0.42f;
        if (suitedTool) WearActiveTool();
        chunkManager.SetBlock(x, y, BlockKind.Empty);
        cavePaths.Invalidate();
        if (block == BlockKind.Cache)
        {
            pickups.Add(new Pickup(wx - 4, wy, ItemId.Crystal, 6));
            pickups.Add(new Pickup(wx + 4, wy, ItemId.GoldOre, 5));
            pickups.Add(new Pickup(wx, wy + 4, ItemId.PotionHP, 2));
        }
        else
        {
            pickups.Add(new Pickup(wx, wy, Blocks.Material(block), 1));
        }
        SpawnParticles(wx, wy, Color.FromRgb(160, 149, 179), 7, 40f);
    }

    private bool CheckMiningTool(ItemId? required, float x, float y)
    {
        if (required is not ItemId pickaxe || ItemDatabase.MeetsPickaxeRequirement(activeTool, pickaxe)) return true;

        mineTimer = 0.7f;
        AddText(x + 5, y - 9, ItemDatabase.GetName(pickaxe) + " нужна", Color.FromRgb(255, 196, 106));
        return false;
    }

    private void DrawEntrance(DrawingContext context, float ox, float oy)
    {
        float sx = EntranceX + ox, sy = EntranceY + oy;
        if (sx >= -8 && sy >= -8 && sx <= VW + 8 && sy <= VH + 8)
            DrawSprite(context, entranceSprite, sx - 8, sy - 8, 16, 16);
    }

    private void DrawBuildingOverlay(DrawingContext context, float ox, float oy)
    {
        if (inventoryOpen || isPaused || isGameOver) return;
        float sx = EntranceX + ox, sy = EntranceY + oy;
        if (AtEntrance)
        {
            string prompt = underground ? "[G] На поверхность" : "[G] Спуститься в пещеры";
            var text = MakeText(prompt, 8, Brushes.White);
            context.DrawRectangle(hudBgBrush, null, new Rect(sx - text.Width / 2 - 4, sy - 25, text.Width + 8, 13));
            context.DrawText(text, new Point(sx - text.Width / 2, sy - 24));
        }
        if (!buildMode) return;

        var (x, y) = TargetTile();
        var rect = new Rect(x * ChunkManager.TILE_SIZE + ox, y * ChunkManager.TILE_SIZE + oy, 16, 16);
        bool valid = CanPlaceBlock(x, y);
        if (valid)
        {
            using (context.PushOpacity(0.6))
                DrawSprite(context, blockSprites[SelectedBlock], rect.X, rect.Y, rect.Width, rect.Height);
        }
        context.DrawRectangle(null, valid ? buildValidPen : buildInvalidPen, rect);
    }

    private void DrawBuildBar(DrawingContext context)
    {
        int width = 5 + Blocks.BuildPalette.Length * 25;
        int x = (VW - width) / 2;
        const int y = VH - 67;
        context.DrawRectangle(hudBgBrush, hudBorderPen, new Rect(x, y, width, 29));
        for (int i = 0; i < Blocks.BuildPalette.Length; i++)
        {
            var block = Blocks.BuildPalette[i];
            int slotX = x + 4 + i * 25;
            context.DrawRectangle(slotIdleBrush, i == selectedBlock ? slotActivePen : slotIdlePen,
                new Rect(slotX, y + 3, 22, 15));
            DrawSprite(context, blockSprites[block], slotX + 2, y + 4, 12, 12);
            context.DrawText(MakeText(CountInInventory(Blocks.Material(block)).ToString(), 6, Brushes.White),
                new Point(slotX + 13, y + 9));
        }
        var label = MakeText(ItemDatabase.GetName(Blocks.Material(SelectedBlock)) + " · колесо: выбор · ПКМ: поставить", 6.5, Brushes.White);
        context.DrawText(label, new Point((VW - label.Width) / 2, y + 19));
    }
}
