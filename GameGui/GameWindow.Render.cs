using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GameGui.Models;
using GameGui.Systems;
using GameGui.World;

namespace GameGui;

public sealed partial class GameWindow
{
    private readonly List<(float Y, object? Entity)> drawList = new();

    private void RenderGame(DrawingContext context, Rect bounds)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        using (context.PushClip(new Rect(0, 0, bounds.Width, bounds.Height)))
        using (context.PushTransform(Matrix.CreateScale(bounds.Width / VW, bounds.Height / VH)))
        {
            float ox = -camX + (shakeTime > 0 ? (float)(rng.NextDouble() * 2 - 1) * shakePower : 0);
            float oy = -camY + (shakeTime > 0 ? (float)(rng.NextDouble() * 2 - 1) * shakePower : 0);

            context.FillRectangle(bgBrush, new Rect(0, 0, VW, VH));

            drawList.Clear();
            drawList.Add((py, null));
            foreach (var enemy in enemies)
            {
                float sx = enemy.X + ox, sy = enemy.Y + oy;
                if (sx < -30 || sy < -30 || sx > VW + 30 || sy > VH + 30) continue;
                drawList.Add((enemy.Y, enemy));
            }

            foreach (var chunk in chunkManager.VisibleChunks(camX, camY, VW, VH))
            {
                DrawTerrain(context, chunk, ox, oy);
                foreach (var obj in chunk.Objects)
                {
                    if (obj.Broken) continue;
                    float sx = obj.X + ox, sy = obj.Y + oy;
                    if (sx < -44 || sy < -54 || sx > VW + 44 || sy > VH + 54) continue;
                    drawList.Add((obj.Y, obj));
                }
            }

            DrawEntrance(context, ox, oy);

            // Выпавшие предметы (Pickup)
            foreach (var pk in pickups)
            {
                float sx = pk.X + ox, sy = pk.Y + oy;
                if (sx < -20 || sy < -20 || sx > VW + 20 || sy > VH + 20) continue;
                float bob = MathF.Sin(elapsedTotal * 5f + pk.X) * 2f;
                var spr = GetItemSprite(pk.ItemId);
                DrawSprite(context, spr, sx - 5, sy - 6 + bob, 10, 10);
            }

            drawList.Sort(static (a, b) => a.Y.CompareTo(b.Y));
            foreach (var item in drawList)
            {
                switch (item.Entity)
                {
                    case Enemy enemy: DrawEnemy(context, enemy, ox, oy); break;
                    case WorldObject obj: DrawWorldObject(context, obj, ox, oy); break;
                    case null: DrawHero(context, ox, oy); break;
                }
            }
            drawList.Clear();

            // Снаряды
            foreach (var p in projectiles)
            {
                float sx = p.X + ox, sy = p.Y + oy;
                if (p.Kind == 1)
                {
                    float a = MathF.Atan2(p.Vy, p.Vx);
                    context.DrawLine(p.Crit ? arrowCritPen : arrowPen,
                        new Point(sx - MathF.Cos(a) * 5, sy - MathF.Sin(a) * 5),
                        new Point(sx + MathF.Cos(a) * 4, sy + MathF.Sin(a) * 4));
                }
                else if (p.Kind == 2)
                {
                    context.DrawEllipse(orbOuterBrush, null, new Point(sx, sy), 5, 5);
                    context.FillRectangle(Brushes.White, new Rect(sx - 2, sy - 2, 4, 4));
                }
                else
                {
                    context.DrawEllipse(p.Kind == 4 ? crystalShotBrush : wispShotBrush, null, new Point(sx, sy), 3, 3);
                }
            }

            foreach (var pt in particles)
            {
                byte a = (byte)Math.Clamp((int)(pt.Life * 400), 20, 255);
                context.FillRectangle(GetBrush(a, pt.Color.R, pt.Color.G, pt.Color.B), new Rect(pt.X + ox - 1, pt.Y + oy - 1, 2, 2));
            }

            float nightA = underground ? 0f : GetNightDarkness();
            if (nightA > 0.01f) context.FillRectangle(GetBrush((byte)Math.Clamp((int)(nightA * 135), 0, 140), 10, 18, 48), new Rect(0, 0, VW, VH));

            if (!underground)
            {
                foreach (var f in fireflies)
                {
                    float sx = f.X + ox, sy = f.Y + oy;
                    if (sx < 0 || sy < 0 || sx > VW || sy > VH) continue;
                    byte a = (byte)Math.Clamp((int)(120 + 110 * MathF.Sin(f.Phase * 2f)), 20, 240);
                    context.FillRectangle(GetBrush(a, 180, 255, 170), new Rect(sx, sy, 2, 2));
                }
            }

            foreach (var tx in texts)
            {
                var shadowFt = MakeText(tx.Text, 7.5, Brushes.Black);
                var mainFt = MakeText(tx.Text, 7.5, GetBrush(255, tx.Color.R, tx.Color.G, tx.Color.B));
                context.DrawText(shadowFt, new Point(tx.X + ox - 7, tx.Y + oy + 1));
                context.DrawText(mainFt, new Point(tx.X + ox - 8, tx.Y + oy));
            }

            if (hurtFlash > 0)
            {
                byte a = (byte)Math.Clamp((int)(hurtFlash * 220), 0, 100);
                context.FillRectangle(GetBrush(a, 255, 30, 30), new Rect(0, 0, VW, VH));
            }
            if (healFlash > 0)
            {
                byte a = (byte)Math.Clamp((int)(healFlash * 160), 0, 80);
                context.FillRectangle(GetBrush(a, 60, 255, 130), new Rect(0, 0, VW, VH));
            }

            if (hideHud == false)
            {
                DrawBuildingOverlay(context, ox, oy);
                DrawHud(context);
            }
        }
    }

    private void DrawTerrain(DrawingContext context, Chunk chunk, float ox, float oy)
    {
        const int tileSize = ChunkManager.TILE_SIZE;
        const int tilesPerSide = ChunkManager.CHUNK_SIZE_TILES;
        int chunkX = chunk.CX * ChunkManager.CHUNK_PX;
        int chunkY = chunk.CY * ChunkManager.CHUNK_PX;

        if (chunkX + ox > VW + 2 || chunkX + ChunkManager.CHUNK_PX + ox < 0)
            return;

        for (int y = 0; y < tilesPerSide; y++)
        {
            float ty = chunkY + y * tileSize + oy;
            if (ty < -tileSize || ty > VH + 2) continue;

            for (int x = 0; x < tilesPerSide; x++)
            {
                float tx = chunkX + x * tileSize + ox;
                if (tx < -tileSize || tx > VW + 2) continue;

                var tile = chunk.Tiles[y * tilesPerSide + x];
                float sx = MathF.Floor(tx), sy = MathF.Floor(ty);
                if (tile.Block != BlockKind.Empty)
                    DrawSprite(context, blockSprites[tile.Block], sx, sy, tileSize, tileSize);
                else if (underground)
                    DrawSprite(context, UndergroundSprite(tile), sx, sy, tileSize, tileSize);
                else
                {
                    context.FillRectangle(GetTileBrush(tile.Type), new Rect(sx, sy, tileSize + 0.5, tileSize + 0.5));
                    DrawDecoration(context, tile.Decoration, tx, ty);
                }
            }
        }
    }

    private void DrawHero(DrawingContext context, float ox, float oy)
    {
        float sx = px + ox, sy = py + oy;
        context.DrawEllipse(heroShadowBrush, null, new Point(sx, sy + 5.5), 6, 2.5);

        if (invulnTimer <= 0 || ((int)(elapsedTotal * 20) % 2 == 0))
        {
            DrawSprite(context, facingLeft ? sprHeroLeft : sprHero, sx - 6, sy - 10, 12, 15);
        }

        var (wmx, wmy) = GetWorldMouse();
        float ang = MathF.Atan2(wmy - py, wmx - px);
        float wx2 = sx + MathF.Cos(ang) * 11f;
        float wy2 = sy + MathF.Sin(ang) * 11f;

        if (weapon == 0)
        {
            context.DrawLine(swordPen,
                new Point(sx + MathF.Cos(ang) * 3, sy + MathF.Sin(ang) * 3),
                new Point(wx2, wy2));
        }
        else if (weapon == 1)
        {
            context.DrawLine(bowPen,
                new Point(sx + MathF.Cos(ang - 0.7f) * 7, sy + MathF.Sin(ang - 0.7f) * 7),
                new Point(sx + MathF.Cos(ang + 0.7f) * 7, sy + MathF.Sin(ang + 0.7f) * 7));
        }
        else
        {
            context.DrawLine(staffPen, new Point(sx, sy), new Point(wx2, wy2));
            context.FillRectangle(orbBrush, new Rect(wx2 - 2, wy2 - 2, 4, 4));
        }

        if (swingTimer > 0)
        {
            var geo = new StreamGeometry();
            using (var sg = geo.Open())
            {
                const int steps = 10;
                double a0 = swingAngle - (55.0 * Math.PI / 180.0);
                double da = (110.0 * Math.PI / 180.0) / steps;
                sg.BeginFigure(new Point(sx + Math.Cos(a0) * 26, sy + Math.Sin(a0) * 26), false);
                for (int s = 1; s <= steps; s++)
                {
                    double a = a0 + s * da;
                    sg.LineTo(new Point(sx + Math.Cos(a) * 26, sy + Math.Sin(a) * 26));
                }
                sg.EndFigure(false);
            }
            context.DrawGeometry(null, slashPen, geo);
        }
    }

    private void DrawEnemy(DrawingContext context, Enemy enemy, float ox, float oy)
    {
        float ex = enemy.X + ox, ey = enemy.Y + oy;
        context.DrawEllipse(enemyShadowBrush, null, new Point(ex, ey + 5.5), enemy.Radius, 2.5);

        var spr = enemy.Kind switch
        {
            0 => sprSlime,
            1 => sprGoblin,
            2 => sprWisp,
            3 => sprTreant,
            4 => slateMite,
            5 => crystalRay,
            _ => vaultWarden
        };
        float w = enemy.Kind is 3 or 6 ? 22 : 13;
        float h = enemy.Kind is 3 or 6 ? 25 : 13;
        float hop = enemy.Kind == 0 ? MathF.Abs(MathF.Sin(elapsedTotal * 6f + enemy.X)) * 3f : 0f;

        DrawSprite(context, spr, ex - w / 2, ey - h + 6 - hop, w, h);

        if (enemy.HitFlash > 0)
        {
            context.FillRectangle(hitFlashBrush, new Rect(ex - w / 2, ey - h + 6 - hop, w, h));
        }

        if (enemy.Hp < enemy.MaxHp)
        {
            float pct = Math.Clamp(enemy.Hp / enemy.MaxHp, 0f, 1f);
            context.FillRectangle(Brushes.Black, new Rect(ex - 9, ey - h + 1, 18, 3));
            context.FillRectangle(hpBarBrush, new Rect(ex - 8, ey - h + 2, 16 * pct, 1.5));
        }
    }

    private void DrawDecoration(DrawingContext context, byte decoration, float tx, float ty)
    {
        if (decoration == 1)
            context.FillRectangle(grassLightBrush, new Rect(tx + 3, ty + 5, 3, 2));
        else if (decoration == 2)
            context.FillRectangle(((int)tx & 16) == 0 ? flowerCyanBrush : flowerGoldBrush, new Rect(tx + 7, ty + 7, 2, 2));
        else if (decoration == 3)
            context.FillRectangle(pebbleBrush, new Rect(tx + 6, ty + 8, 3, 2));
    }

    private void DrawWorldObject(DrawingContext context, WorldObject obj, float ox, float oy)
    {
        float sx = obj.X + ox, sy = obj.Y + oy;
        switch (obj.TypeId)
        {
            case 0:
            {
                float w = 16 * obj.Scale;
                float h = 20 * obj.Scale;
                context.DrawEllipse(treeShadowBrush, null, new Point(sx, sy + 1), w * 0.4, 4);
                DrawSprite(context, sprTree, sx - w / 2f, sy - h + 4, w, h);
                break;
            }
            case 6:
            {
                float w = 16 * obj.Scale;
                float h = 20 * obj.Scale;
                context.DrawEllipse(treeShadowBrush, null, new Point(sx, sy + 1), w * 0.4, 4);
                DrawSprite(context, sprDarkTree, sx - w / 2f, sy - h + 4, w, h);
                break;
            }
            case 1:
            {
                float w = 14 * obj.Scale;
                float h = 11 * obj.Scale;
                context.DrawEllipse(enemyShadowBrush, null, new Point(sx, sy + 2), w * 0.42, 2.5);
                DrawSprite(context, sprRock, sx - w / 2f, sy - h + 4, w, h);
                break;
            }
            case 2:
            {
                float w = 14 * obj.Scale;
                float h = 11 * obj.Scale;
                context.DrawEllipse(enemyShadowBrush, null, new Point(sx, sy + 2), w * 0.42, 2.5);
                DrawSprite(context, sprIronOre, sx - w / 2f, sy - h + 4, w, h);
                break;
            }
            case 3:
            {
                float w = 14 * obj.Scale;
                float h = 11 * obj.Scale;
                context.DrawEllipse(enemyShadowBrush, null, new Point(sx, sy + 2), w * 0.42, 2.5);
                DrawSprite(context, sprGoldOre, sx - w / 2f, sy - h + 4, w, h);
                break;
            }
            case 4:
            {
                float w = 12 * obj.Scale;
                float h = 10 * obj.Scale;
                context.DrawEllipse(enemyShadowBrush, null, new Point(sx, sy + 2), w * 0.4, 2);
                DrawSprite(context, sprBush, sx - w / 2f, sy - h + 3, w, h);
                break;
            }
            case 5:
            {
                byte glowA = (byte)Math.Clamp((int)(35 + 20 * MathF.Sin(elapsedTotal * 3f + obj.X)), 10, 90);
                context.DrawEllipse(GetBrush(glowA, 0, 245, 212), null, new Point(sx, sy), 8, 6);
                DrawSprite(context, sprMushroom, sx - 4, sy - 6, 8, 8);
                break;
            }
        }

        if (obj.Health < obj.MaxHealth && obj.MaxHealth > 0)
        {
            float pct = Math.Clamp(obj.Health / obj.MaxHealth, 0f, 1f);
            float barY = obj.TypeId is 0 or 6 ? sy - 20 * obj.Scale - 2 : sy - 13;
            context.FillRectangle(Brushes.Black, new Rect(sx - 8, barY, 16, 3));
            context.FillRectangle(objHpBarBrush, new Rect(sx - 7, barY + 0.75, 14 * pct, 1.5));
        }
    }

    private static void DrawSprite(DrawingContext context, WriteableBitmap bmp, double x, double y, double w, double h)
    {
        context.DrawImage(bmp, new Rect(0, 0, bmp.PixelSize.Width, bmp.PixelSize.Height), new Rect(x, y, w, h));
    }

    private FormattedText MakeText(string text, double size, IBrush brush) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, hudTypeface, size, brush);

    private void DrawHud(DrawingContext context)
    {
        // Левый верхний угол: статы игрока
        context.DrawRectangle(hudBgBrush, hudBorderPen, new Rect(6, 6, 132, 44));
        DrawBar(context, 12, 12, 120, 8, maxHp > 0 ? hp / maxHp : 0f, hpFillBrush, $"HP {(int)hp}/{(int)maxHp}");
        DrawBar(context, 12, 23, 120, 7, maxArmor > 0 ? armor / maxArmor : 0f, armorFillBrush, $"ARM {(int)armor}/{(int)maxArmor}");
        DrawBar(context, 12, 33, 120, 6, xpToNext > 0 ? (float)xp / xpToNext : 0f, xpFillBrush, $"LVL {level}");

        // Статистика рядом с миникартой
        context.DrawRectangle(hudBgBrush, hudBorderPen, new Rect(VW - 170, 6, 98, 38));
        string location = underground
            ? PlayerFloor == ChunkManager.MineFloor ? "СТАРАЯ ШАХТА" : "ПЕЩЕРЫ"
            : IsNight ? "НОЧЬ" : "ДЕНЬ";
        context.DrawText(MakeText(location, 7, underground || IsNight ? orbBrush : goldBrush), new Point(VW - 165, 9));
        context.DrawText(MakeText($"ВРЕМЯ: {(int)elapsedTotal}с", 7, lightGreenBrush), new Point(VW - 165, 20));
        context.DrawText(MakeText($"УБИТО: {kills}", 7, Brushes.White), new Point(VW - 165, 31));

        // Миникарта 60x60 в правом верхнем углу
        DrawMinimap(context, VW - 66, 6, 60);

        // Тулбар оружия + индикатор инструмента
        int bx = (VW - 294) / 2;
        int by = VH - 35;
        context.DrawRectangle(hudBgBrush, hudBorderPen, new Rect(bx, by, 294, 24));

        DrawSlot(context, bx + 4, by + 3, 44, "1:Меч", weapon == 0, 0f);
        DrawSlot(context, bx + 52, by + 3, 44, "2:Лук", weapon == 1, 0f);
        DrawSlot(context, bx + 100, by + 3, 48, "3:Посох", weapon == 2, 0f);
        DrawSlot(context, bx + 152, by + 3, 30, $"Q:{potions}", false, 0f);
        DrawSlot(context, bx + 186, by + 3, 30, "Spc", false, dashCd / 1.6f);
        DrawSlot(context, bx + 220, by + 3, 28, "E", false, novaCd / 6.0f);
        DrawToolIndicator(context, bx + 252, by + 3, 38, 18);

        if (buildMode && !inventoryOpen && !isPaused && !isGameOver) DrawBuildBar(context);
        var hintFt = MakeText("[I] Инвентарь   [F] Добыть   [T] Инструмент   [B] Стройка", 6.5, lightGrayBrush);
        context.DrawText(hintFt, new Point((VW - hintFt.Width) / 2.0, VH - 9));

        if (inventoryOpen)
        {
            DrawInventoryAndCrafting(context);
        }
        else if (isPaused || isGameOver)
        {
            context.FillRectangle(overlayDimBrush, new Rect(0, 0, VW, VH));

            string title = isGameOver ? "ТЫ ПАЛ" : "ПАУЗА";
            var titleFt = MakeText(title, 16, isGameOver ? deadTitleBrush : pauseTitleBrush);
            context.DrawText(titleFt, new Point((VW - titleFt.Width) / 2.0, VH / 2.0 - 42));

            var statsFt = MakeText($"Волна: {wave}  |  Уровень: {level}  |  Убито: {kills}", 8, Brushes.White);
            context.DrawText(statsFt, new Point((VW - statsFt.Width) / 2.0, VH / 2.0 - 12));

            string hint = isGameOver ? "[R] Начать заново   [M] В меню" : "[ESC] Продолжить   [R] Рестарт   [M] В меню";
            var pauseHintFt = MakeText(hint, 8, lightGrayBrush);
            context.DrawText(pauseHintFt, new Point((VW - pauseHintFt.Width) / 2.0, VH / 2.0 + 12));
        }
    }

    private void DrawMinimap(DrawingContext context, double x, double y, double size)
    {
        context.DrawRectangle(hudBgBrush, hudBorderPen, new Rect(x, y, size, size));
        const float range = 260f;
        double half = size / 2.0;
        double scale = (half - 3.0) / range;

        foreach (var chunk in chunkManager.GetLoadedChunksNear(px, py, range))
        {
            foreach (var obj in chunk.Objects)
            {
                if (obj.Broken || obj.TypeId == 5) continue;
                float dx = obj.X - px;
                float dy = obj.Y - py;
                if (MathF.Abs(dx) > range || MathF.Abs(dy) > range) continue;
                var br = obj.TypeId is 1 or 2 or 3 ? minimapOreBrush : minimapTreeBrush;
                context.FillRectangle(br, new Rect(x + half + dx * scale - 0.8, y + half + dy * scale - 0.8, 1.6, 1.6));
            }
        }

        foreach (var e in enemies)
        {
            float dx = e.X - px;
            float dy = e.Y - py;
            if (MathF.Abs(dx) > range || MathF.Abs(dy) > range) continue;
            context.FillRectangle(minimapEnemyBrush, new Rect(x + half + dx * scale - 1, y + half + dy * scale - 1, 2, 2));
        }

        double exitX = Math.Clamp((EntranceX - px) * scale, 3 - half, half - 3);
        double exitY = Math.Clamp((EntranceY - py) * scale, 3 - half, half - 3);
        context.FillRectangle(goldBrush, new Rect(x + half + exitX - 1.5, y + half + exitY - 1.5, 3, 3));
        context.FillRectangle(minimapPlayerBrush, new Rect(x + half - 1.5, y + half - 1.5, 3, 3));
    }

    private void DrawToolIndicator(DrawingContext context, double x, double y, double w, double h)
    {
        context.DrawRectangle(slotIdleBrush, slotIdlePen, new Rect(x, y, w, h));
        if (activeTool.HasValue)
        {
            DrawSprite(context, GetItemSprite(activeTool.Value), x + 3, y + 2, 13, 13);
            var tFt = MakeText("T", 6.5, lightGrayBrush);
            context.DrawText(tFt, new Point(x + w - 9, y + 2));

            int idx = ItemDatabase.GetToolDurabilityIndex(activeTool.Value);
            float maxD = ItemDatabase.GetMaxDurability(activeTool.Value);
            if (idx >= 0 && idx < toolDurability.Length && maxD > 0f)
            {
                float pct = Math.Clamp(toolDurability[idx] / maxD, 0f, 1f);
                context.FillRectangle(Brushes.Black, new Rect(x + 17, y + h - 5, w - 20, 3));
                context.FillRectangle(durFillBrush, new Rect(x + 17, y + h - 5, (w - 20) * pct, 3));
            }
        }
        else
        {
            var noneFt = MakeText("T:-", 6.5, lightGrayBrush);
            context.DrawText(noneFt, new Point(x + (w - noneFt.Width) / 2.0, y + (h - noneFt.Height) / 2.0));
        }
    }

    private void DrawInventoryAndCrafting(DrawingContext context)
    {
        context.FillRectangle(overlayDimBrush, new Rect(0, 0, VW, VH));

        // Панель инвентаря
        context.DrawRectangle(hudBgBrush, hudBorderPen, new Rect(INV_PANEL_X, INV_PANEL_Y, INV_PANEL_W, INV_PANEL_H));
        context.DrawText(MakeText("ИНВЕНТАРЬ [I / Tab]", 8, pauseTitleBrush), new Point(INV_PANEL_X + 8, INV_PANEL_Y + 4));

        for (int r = 0; r < INV_ROWS; r++)
        {
            for (int c = 0; c < INV_COLS; c++)
            {
                int idx = r * INV_COLS + c;
                double sx = INV_GRID_X + c * (INV_SLOT_SIZE + INV_SLOT_GAP);
                double sy = INV_GRID_Y + r * (INV_SLOT_SIZE + INV_SLOT_GAP);
                bool isSel = idx == selectedSlot;

                bool isEquipped = false;
                if (idx < inventory.Count && activeTool.HasValue && inventory[idx].ItemId == activeTool.Value)
                    isEquipped = true;

                context.DrawRectangle(
                    isEquipped ? slotActiveBrush : slotIdleBrush,
                    isSel ? slotActivePen : slotIdlePen,
                    new Rect(sx, sy, INV_SLOT_SIZE, INV_SLOT_SIZE));

                if (idx < inventory.Count)
                {
                    var slot = inventory[idx];
                    DrawSprite(context, GetItemSprite(slot.ItemId), sx + 6, sy + 4, 20, 20);
                    var cntFt = MakeText($"{slot.Count}", 6.5, Brushes.White);
                    context.DrawText(cntFt, new Point(sx + INV_SLOT_SIZE - cntFt.Width - 2, sy + INV_SLOT_SIZE - cntFt.Height - 1));

                    int dIdx = ItemDatabase.GetToolDurabilityIndex(slot.ItemId);
                    if (dIdx >= 0 && dIdx < toolDurability.Length)
                    {
                        float maxD = ItemDatabase.GetMaxDurability(slot.ItemId);
                        if (maxD > 0f)
                        {
                            float pct = Math.Clamp(toolDurability[dIdx] / maxD, 0f, 1f);
                            context.FillRectangle(Brushes.Black, new Rect(sx + 3, sy + 2, 26, 2));
                            context.FillRectangle(durFillBrush, new Rect(sx + 3, sy + 2, 26 * pct, 2));
                        }
                    }
                }
            }
        }

        if (selectedSlot >= 0 && selectedSlot < inventory.Count)
        {
            var sel = inventory[selectedSlot];
            string info = $"{ItemDatabase.GetName(sel.ItemId)} x{sel.Count}";
            context.DrawText(MakeText(info, 7, goldBrush), new Point(INV_PANEL_X + 8, INV_PANEL_Y + INV_PANEL_H - 14));
        }

        // Панель крафта
        context.DrawRectangle(hudBgBrush, hudBorderPen, new Rect(CRAFT_PANEL_X, CRAFT_PANEL_Y, CRAFT_PANEL_W, CRAFT_PANEL_H));
        context.DrawText(MakeText("КРАФТ (Клик / Enter)", 8, lightGreenBrush), new Point(CRAFT_PANEL_X + 8, CRAFT_PANEL_Y + 4));

        for (int i = 0; i < CraftingSystem.Recipes.Count; i++)
        {
            var rec = CraftingSystem.Recipes[i];
            bool can = CraftingSystem.CanCraft(inventory, rec);
            bool hl = i == hoveredRecipeIndex || (hoveredRecipeIndex < 0 && i == selectedRecipeIndex);
            double ry = CRAFT_LIST_Y + i * CRAFT_ROW_H;

            context.DrawRectangle(
                can ? craftableRowBrush : slotIdleBrush,
                hl ? slotActivePen : slotIdlePen,
                new Rect(CRAFT_LIST_X, ry, CRAFT_ROW_W, CRAFT_ROW_H - 1));

            DrawSprite(context, GetItemSprite(rec.Result), CRAFT_LIST_X + 2, ry + 1, 11, 11);
            string line = $"{GetShortItemName(rec.Result)} x{rec.ResultCount}  ({FormatRecipeIngredients(rec)})";
            var ft = MakeText(line, 6.3, can ? lightGreenBrush : lightGrayBrush);
            context.DrawText(ft, new Point(CRAFT_LIST_X + 16, ry + (CRAFT_ROW_H - 1 - ft.Height) / 2.0));
        }
    }

    private static string FormatRecipeIngredients(Recipe rec)
    {
        var sb = new StringBuilder();
        bool first = true;
        foreach (var kv in rec.Ingredients)
        {
            if (first == false) sb.Append(' ');
            first = false;
            sb.Append(GetShortItemName(kv.Key)).Append(':').Append(kv.Value);
        }
        return sb.ToString();
    }

    private static string GetShortItemName(ItemId id) => id switch
    {
        ItemId.Wood => "Дер",
        ItemId.DarkWood => "Т.дер",
        ItemId.Stone => "Кам",
        ItemId.IronOre => "Жел",
        ItemId.GoldOre => "Зол",
        ItemId.Fiber => "Вол",
        ItemId.Mushroom => "Гриб",
        ItemId.AxeWooden => "Д.топор",
        ItemId.AxeStone => "К.топор",
        ItemId.AxeIron => "Ж.топор",
        ItemId.PickaxeWooden => "Д.кирка",
        ItemId.PickaxeStone => "К.кирка",
        ItemId.PickaxeIron => "Ж.кирка",
        ItemId.SwordWooden => "Д.меч",
        ItemId.SwordStone => "К.меч",
        ItemId.SwordIron => "Ж.меч",
        ItemId.PotionHP => "Зелье",
        ItemId.ArmorShard => "Броня",
        _ => ItemDatabase.GetName(id)
    };

    private void DrawBar(DrawingContext context, double x, double y, double w, double h, float pct, IBrush fill, string label)
    {
        context.FillRectangle(Brushes.Black, new Rect(x, y, w, h));
        context.FillRectangle(fill, new Rect(x + 1, y + 1, (w - 2) * Math.Clamp(pct, 0f, 1f), h - 2));
        var ft = MakeText(label, 6.5, Brushes.White);
        context.DrawText(ft, new Point(x + 3, y + (h - ft.Height) / 2.0 - 0.5));
    }

    private void DrawSlot(DrawingContext context, double x, double y, double w, string text, bool active, float cdPct)
    {
        context.DrawRectangle(active ? slotActiveBrush : slotIdleBrush, active ? slotActivePen : slotIdlePen, new Rect(x, y, w, 18));

        if (cdPct > 0.01f)
        {
            context.FillRectangle(cdOverlayBrush, new Rect(x + 1, y + 1, (w - 2) * Math.Clamp(cdPct, 0f, 1f), 16));
        }
        var ft = MakeText(text, 7, active ? Brushes.White : lightGrayBrush);
        context.DrawText(ft, new Point(x + (w - ft.Width) / 2.0, y + (18 - ft.Height) / 2.0));
    }
}
