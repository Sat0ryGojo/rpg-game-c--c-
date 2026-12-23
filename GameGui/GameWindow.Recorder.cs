using System;
using System.IO;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace GameGui;

public sealed partial class GameWindow
{
    public void RecordGameplayFrames(string outDir, bool showHud = false)
    {
        gameTimer.Stop();
        Directory.CreateDirectory(outDir);

        useVirtualMouse = true;
        hideHud = !showHud;
        InitWorld();

        float cx = WorldSize / 2f;
        float cy = WorldSize / 2f;
        float fixedCamX = MathF.Round(cx - VW / 2f);
        float fixedCamY = MathF.Round(cy - VH / 2f);
        camX = fixedCamX;
        camY = fixedCamY;

        trees.RemoveAll(t =>
        {
            float nx = (t.X - cx) / 155f;
            float ny = (t.Y - cy) / 100f;
            return (nx * nx + ny * ny) < 1f;
        });

        enemies.Clear();
        projectiles.Clear();
        particles.Clear();
        pickups.Clear();
        texts.Clear();

        weapon = 1;
        mouseLeftDown = false;
        keysDown.Clear();

        SpawnCalmEnemy(0, cx + 145f, cy - 30f);
        SpawnCalmEnemy(0, cx - 140f, cy + 35f);
        SpawnCalmEnemy(1, cx + 115f, cy + 65f);

        const int totalFrames = 200;
        const int warmupFrames = 60;
        const int subSteps = 2;
        const float stepDt = 0.015f;

        float aimX = cx + 45f;
        float aimY = cy;
        int[] shotFrames = { 42, 105, 166 };

        for (int f = -warmupFrames; f < totalFrames; f++)
        {
            bool isShotFrame = false;
            bool isAimWindow = false;
            if (f >= 0)
            {
                for (int i = 0; i < shotFrames.Length; i++)
                {
                    if (f == shotFrames[i]) isShotFrame = true;
                    if (f >= shotFrames[i] - 8 && f <= shotFrames[i] + 5) isAimWindow = true;
                }
            }

            while (enemies.Count < 2)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2);
                float ex = Math.Clamp(cx + MathF.Cos(ang) * 165f, 60f, WorldSize - 60f);
                float ey = Math.Clamp(cy + MathF.Sin(ang) * 90f, 60f, WorldSize - 60f);
                SpawnCalmEnemy(rng.NextDouble() < 0.75 ? 0 : 1, ex, ey);
            }

            for (int s = 0; s < subSteps; s++)
            {
                float frameFloat = f + (s / (float)subSteps);
                float theta = (frameFloat / totalFrames) * (MathF.PI * 2f);

                px = cx + 64f * MathF.Sin(theta);
                py = cy + 22f * MathF.Sin(2f * theta);

                float vx = 64f * MathF.Cos(theta);
                float vy = 44f * MathF.Cos(2f * theta);
                float vlen = MathF.Max(0.01f, MathF.Sqrt(vx * vx + vy * vy));

                float desiredAimX = px + (vx / vlen) * 48f;
                float desiredAimY = py + (vy / vlen) * 48f;

                Enemy? target = FindClosestEnemy(190f);
                if (isAimWindow && target is not null)
                {
                    desiredAimX = target.X;
                    desiredAimY = target.Y;
                }

                float aimBlend = MathF.Min(1f, stepDt * 14f);
                aimX += (desiredAimX - aimX) * aimBlend;
                aimY += (desiredAimY - aimY) * aimBlend;

                virtualMouseX = aimX - fixedCamX;
                virtualMouseY = aimY - fixedCamY;

                for (int i = 0; i < enemies.Count; i++)
                {
                    var e = enemies[i];
                    float dx = e.X - px;
                    float dy = e.Y - py;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < 64f && d > 0.01f)
                    {
                        e.X = px + (dx / d) * 64f;
                        e.Y = py + (dy / d) * 64f;
                    }
                }

                spawnTimer = 999f;
                mouseLeftDown = false;
                keysDown.Clear();
                weapon = 1;

                UpdateGame(stepDt);

                camX = fixedCamX;
                camY = fixedCamY;
                hp = maxHp;
                armor = maxArmor;
                isGameOver = false;
                invulnTimer = 0f;
                hurtFlash = 0f;
                healFlash = 0f;
                shakeTime = 0f;
                shakePower = 0f;

                if (isShotFrame && s == 0 && target is not null)
                {
                    virtualMouseX = target.X - fixedCamX;
                    virtualMouseY = target.Y - fixedCamY;
                    attackCd = 0f;
                    PerformAttack();
                }
            }

            if (f >= 0)
            {
                using var rtb = new RenderTargetBitmap(new PixelSize(VW, VH), new Vector(96, 96));
                using (var dc = rtb.CreateDrawingContext())
                {
                    RenderGame(dc, new Rect(0, 0, VW, VH));
                }
                rtb.Save(Path.Combine(outDir, $"frame_{f:D3}.png"));
            }
        }

        keysDown.Clear();
        mouseLeftDown = false;
        useVirtualMouse = false;
        Console.WriteLine($"[OK] Отрендерено кадров со статичной камерой: {totalFrames} -> {outDir}");
    }

    private Enemy? FindClosestEnemy(float maxDist)
    {
        Enemy? best = null;
        float bestD = maxDist;
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            float d = Dist(px, py, e.X, e.Y);
            if (d < bestD)
            {
                bestD = d;
                best = e;
            }
        }
        return best;
    }

    private void SpawnCalmEnemy(int kind, float ex, float ey)
    {
        enemies.Add(kind == 0
            ? new Enemy { Kind = 0, X = ex, Y = ey, Hp = 30, MaxHp = 30, Speed = 24f, Radius = 7f, ContactDamage = 0f, XpReward = 15, DeathColor = Color.FromRgb(76, 224, 122) }
            : new Enemy { Kind = 1, X = ex, Y = ey, Hp = 42, MaxHp = 42, Speed = 34f, Radius = 7f, ContactDamage = 0f, XpReward = 22, DeathColor = Color.FromRgb(130, 180, 60) });
    }
}
