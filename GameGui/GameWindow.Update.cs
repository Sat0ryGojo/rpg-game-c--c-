using System;
using Avalonia.Input;
using Avalonia.Media;
using GameGui.Models;
using GameGui.World;

namespace GameGui;

public sealed partial class GameWindow
{
    private void TryDash()
    {
        if (dashCd > 0) return;
        float dx = (keysDown.Contains(Key.D) ? 1 : 0) - (keysDown.Contains(Key.A) ? 1 : 0);
        float dy = (keysDown.Contains(Key.S) ? 1 : 0) - (keysDown.Contains(Key.W) ? 1 : 0);
        if (dx == 0 && dy == 0)
        {
            var (wx, wy) = GetWorldMouse();
            dx = wx - px;
            dy = wy - py;
        }
        float len = MathF.Sqrt(dx * dx + dy * dy);
        if (len < 0.01f) return;

        dashDirX = dx / len;
        dashDirY = dy / len;
        dashTimer = 0.14f;
        invulnTimer = 0.25f;
        dashCd = 1.6f;

        SpawnParticles(px, py, Color.FromRgb(114, 239, 221), 10, 50f);
    }

    private void TryHeal()
    {
        if (HasInInventory(ItemId.PotionHP, 1) == false || (hp >= maxHp && armor >= maxArmor)) return;
        RemoveFromInventory(ItemId.PotionHP, 1);
        hp = MathF.Min(maxHp, hp + 30);
        armor = MathF.Min(maxArmor, armor + 15);
        healFlash = 0.35f;
        AddText(px, py - 14, "+30 HP / +15 ARM", Color.FromRgb(120, 255, 160));
        SpawnParticles(px, py, Color.FromRgb(80, 255, 140), 14, 45f);
    }

    private void TryNova()
    {
        if (novaCd > 0) return;
        novaCd = 6.0f;
        AddShake(0.2f, 3.5f);
        SpawnParticles(px, py, Color.FromRgb(114, 239, 221), 28, 120f);
        SpawnParticles(px, py, Color.FromRgb(199, 125, 255), 18, 90f);

        float dmg = 26 + level * 5;
        foreach (var e in enemies)
        {
            if (Dist(px, py, e.X, e.Y) < 85f && HasClearPath(px, py, e.X, e.Y))
            {
                DamageEnemy(e, dmg, false);
                float ang = MathF.Atan2(e.Y - py, e.X - px);
                e.KnockX += MathF.Cos(ang) * 180f;
                e.KnockY += MathF.Sin(ang) * 180f;
            }
        }
    }

    private bool TryMineObject()
    {
        if (mineTimer > 0) return false;
        var obj = chunkManager.FindNearestObject(px, py, 34f);
        if (obj is null || !HasClearPath(px, py, obj.X, obj.Y)) return false;
        HitWorldObject(obj);
        return true;
    }

    private void HitWorldObject(WorldObject obj)
    {
        EnsureValidActiveTool();
        var required = obj.TypeId switch
        {
            2 => Blocks.RequiredPickaxe(BlockKind.Iron),
            3 => Blocks.RequiredPickaxe(BlockKind.Gold),
            _ => null
        };
        if (!CheckMiningTool(required, obj.X, obj.Y))
        {
            attackCd = MathF.Max(attackCd, mineTimer);
            return;
        }
        mineTimer = 0.28f;
        attackCd = MathF.Max(attackCd, 0.24f);

        float ang = MathF.Atan2(obj.Y - py, obj.X - px);
        facingLeft = obj.X < px;
        swingTimer = 0.14f;
        swingAngle = ang;

        float dmg = ItemDatabase.GetMiningDamage(activeTool, obj.TypeId);
        obj.Health -= dmg;

        Color fxColor = obj.TypeId switch
        {
            0 => Color.FromRgb(145, 95, 50),
            1 => Color.FromRgb(165, 172, 182),
            2 => Color.FromRgb(140, 190, 225),
            3 => Color.FromRgb(255, 215, 70),
            4 => Color.FromRgb(95, 195, 85),
            5 => Color.FromRgb(195, 100, 235),
            _ => Color.FromRgb(85, 65, 78)
        };
        SpawnParticles(obj.X, obj.Y, fxColor, 6, 42f);
        AddText(obj.X, obj.Y - 12, $"-{dmg:0.#}", Color.FromRgb(245, 230, 180));
        AddShake(0.05f, 1.0f);

        WearActiveTool();

        if (obj.Health <= 0f)
        {
            obj.Broken = true;
            AddShake(0.09f, 1.8f);
            SpawnParticles(obj.X, obj.Y, fxColor, 14, 70f);
            var drops = ChunkManager.RollObjectDrops(obj, rng);
            foreach (var d in drops)
            {
                float jx = (float)(rng.NextDouble() * 16 - 8);
                float jy = (float)(rng.NextDouble() * 16 - 8);
                pickups.Add(new Pickup(obj.X + jx, obj.Y + jy, d.Item, d.Count));
            }
        }
    }

    private void WearActiveTool()
    {
        if (activeTool.HasValue)
        {
            int idx = ItemDatabase.GetToolDurabilityIndex(activeTool.Value);
            if (idx >= 0 && idx < toolDurability.Length)
            {
                toolDurability[idx] -= 1f;
                if (toolDurability[idx] <= 0f)
                {
                    var brokenTool = activeTool.Value;
                    RemoveFromInventory(brokenTool, 1);
                    AddText(px, py - 18, "Инструмент сломался\u0021", Color.FromRgb(255, 120, 90));
                    if (HasInInventory(brokenTool, 1))
                        toolDurability[idx] = ItemDatabase.GetMaxDurability(brokenTool);
                    else
                        EnsureValidActiveTool();
                }
            }
        }
    }

    private void PerformAttack()
    {
        var (wx, wy) = GetWorldMouse();
        float ang = MathF.Atan2(wy - py, wx - px);
        facingLeft = wx < px;

        float lvlBonus = 1f + (level - 1) * 0.12f;

        if (weapon == 0)
        {
            bool enemyNearby = false;
            foreach (var e in enemies)
            {
                if (Dist(px, py, e.X, e.Y) <= 46f + e.Radius && HasClearPath(px, py, e.X, e.Y))
                {
                    float eAng = MathF.Atan2(e.Y - py, e.X - px);
                    if (MathF.Abs(NormalizeAngle(eAng - ang)) <= 1.25f)
                    {
                        enemyNearby = true;
                        break;
                    }
                }
            }

            if (enemyNearby == false)
            {
                var nearObj = chunkManager.FindNearestObject(px, py, 32f);
                if (nearObj is not null && HasClearPath(px, py, nearObj.X, nearObj.Y))
                {
                    HitWorldObject(nearObj);
                    return;
                }
            }

            attackCd = 0.30f;
            swingTimer = 0.16f;
            swingAngle = ang;
            AddShake(0.06f, 1.2f);

            float dmg = (22f + GetBestSwordBonus()) * lvlBonus;
            foreach (var e in enemies)
            {
                float d = Dist(px, py, e.X, e.Y);
                if (d <= 44f + e.Radius && HasClearPath(px, py, e.X, e.Y))
                {
                    float eAng = MathF.Atan2(e.Y - py, e.X - px);
                    float diff = MathF.Abs(NormalizeAngle(eAng - ang));
                    if (diff <= 1.15f)
                    {
                        bool crit = rng.NextDouble() < 0.2;
                        DamageEnemy(e, crit ? dmg * 1.6f : dmg, crit);
                        e.KnockX += MathF.Cos(eAng) * 120f;
                        e.KnockY += MathF.Sin(eAng) * 120f;
                    }
                }
            }
        }
        else if (weapon == 1)
        {
            attackCd = 0.26f;
            bool crit = rng.NextDouble() < 0.28;
            projectiles.Add(new Projectile
            {
                X = px + MathF.Cos(ang) * 8,
                Y = py + MathF.Sin(ang) * 8,
                Vx = MathF.Cos(ang) * 320f,
                Vy = MathF.Sin(ang) * 320f,
                Damage = (crit ? 26f : 16f) * lvlBonus,
                Crit = crit,
                FromPlayer = true,
                Kind = 1,
                Life = 1.2f,
                Radius = 3f
            });
        }
        else
        {
            attackCd = 0.48f;
            projectiles.Add(new Projectile
            {
                X = px + MathF.Cos(ang) * 10,
                Y = py + MathF.Sin(ang) * 10,
                Vx = MathF.Cos(ang) * 200f,
                Vy = MathF.Sin(ang) * 200f,
                Damage = 28f * lvlBonus,
                FromPlayer = true,
                Kind = 2,
                Life = 1.5f,
                Radius = 5f
            });
            SpawnParticles(px + MathF.Cos(ang) * 10, py + MathF.Sin(ang) * 10, Color.FromRgb(199, 125, 255), 5, 30f);
        }
    }

    private void UpdateGame(float dt)
    {
        if (isPaused || isGameOver || inventoryOpen) return;

        elapsedTotal += dt;
        dayTime = (dayTime + dt / DayCycleSeconds) % 1f;
        wave = 1 + (int)(elapsedTotal / 30f);

        if (attackCd > 0) attackCd -= dt;
        if (mineTimer > 0) mineTimer -= dt;
        if (underground && caveSpawnCooldown > 0) caveSpawnCooldown -= dt;
        if (dashCd > 0) dashCd -= dt;
        if (invulnTimer > 0) invulnTimer -= dt;
        if (novaCd > 0) novaCd -= dt;
        if (swingTimer > 0) swingTimer -= dt;
        if (healFlash > 0) healFlash -= dt;
        if (hurtFlash > 0) hurtFlash -= dt;
        if (shakeTime > 0) shakeTime -= dt;

        float moveX = 0, moveY = 0;
        if (dashTimer > 0)
        {
            dashTimer -= dt;
            moveX = dashDirX * 310f * dt;
            moveY = dashDirY * 310f * dt;
            SpawnParticles(px, py, Color.FromRgb(114, 239, 221), 1, 15f);
        }
        else
        {
            float ix = (keysDown.Contains(Key.D) ? 1 : 0) - (keysDown.Contains(Key.A) ? 1 : 0);
            float iy = (keysDown.Contains(Key.S) ? 1 : 0) - (keysDown.Contains(Key.W) ? 1 : 0);
            if ((ix == 0 && iy == 0) == false)
            {
                float len = MathF.Sqrt(ix * ix + iy * iy);
                moveX = (ix / len) * 105f * dt;
                moveY = (iy / len) * 105f * dt;
            }
        }

        if (underground && PlayerFloor == ChunkManager.WaterFloor)
        {
            moveX *= 0.58f;
            moveY *= 0.58f;
        }
        MovePastBlocks(ref px, ref py, moveX, moveY, 5f);
        if (underground && PlayerFloor == ChunkManager.LavaFloor && invulnTimer <= 0)
        {
            DamagePlayer(18f);
            SpawnParticles(px, py, Color.FromRgb(255, 125, 42), 8, 45f);
            if (isGameOver) return;
        }

        // Подгрузка чанков вокруг игрока
        chunkManager.Update(px, py, VW, VH);

        // Коллизии с твёрдыми объектами мира (деревья, камни, руды)
        foreach (var chunk in chunkManager.GetLoadedChunksNear(px, py, 96f))
        {
            foreach (var obj in chunk.Objects)
            {
                if (obj.Broken || obj.TypeId is 4 or 5) continue;
                float dx = px - obj.X;
                float dy = py - obj.Y;
                float distanceSquared = dx * dx + dy * dy;
                float minD = obj.TypeId is 0 or 6 ? 11f * obj.Scale : 9f * obj.Scale;
                if (distanceSquared < minD * minD && distanceSquared > 0.01f * 0.01f)
                {
                    float d = MathF.Sqrt(distanceSquared);
                    float targetX = obj.X + dx / d * minD;
                    float targetY = obj.Y + dy / d * minD;
                    MovePastBlocks(ref px, ref py, targetX - px, targetY - py, 5f);
                }
            }
        }

        var (wmx, _) = GetWorldMouse();
        facingLeft = wmx < px;

        if (mouseLeftDown && attackCd <= 0) PerformAttack();
        if (keysDown.Contains(Key.F)) MineAtCursor();

        float targetCamX = px - VW / 2f;
        float targetCamY = py - VH / 2f;
        camX += (targetCamX - camX) * MathF.Min(1f, dt * 10f);
        camY += (targetCamY - camY) * MathF.Min(1f, dt * 10f);

        if (underground)
            cavePaths.Update(chunkManager, ChunkManager.WorldToTile(px), ChunkManager.WorldToTile(py));
        SyncChunkEnemies();

        float diffMult = settings.Difficulty == 0 ? 0.75f : (settings.Difficulty == 2 ? 1.35f : 1.0f);

        foreach (var f in fireflies)
        {
            f.Phase += dt * 2.2f;
            f.X += MathF.Cos(f.Phase) * f.Speed * dt;
            f.Y += MathF.Sin(f.Phase * 0.7f) * f.Speed * dt;

            if (f.X < px - 300f) f.X = px + 300f;
            else if (f.X > px + 300f) f.X = px - 300f;
            if (f.Y < py - 210f) f.Y = py + 210f;
            else if (f.Y > py + 210f) f.Y = py - 210f;
        }

        float knockbackDecay = MathF.Pow(0.05f, dt);
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            var e = enemies[i];
            if (e.HitFlash > 0) e.HitFlash -= dt;
            if (e.ShootCd > 0) e.ShootCd -= dt;

            float dx = px - e.X;
            float dy = py - e.Y;
            float dist = MathF.Sqrt(dx * dx + dy * dy);

            if (!underground && !IsNight) { if (e.SourceSpawn is not null) e.SourceSpawn.IsActive = false; SpawnParticles(e.X, e.Y, e.DeathColor, 6, 35f); enemies.RemoveAt(i); continue; }

            // Despawn врагов дальше ~420px с сохранением позиции для респавна
            if (dist > 420f && e.SourceSpawn is not null)
            {
                if (!underground)
                {
                    e.SourceSpawn.X = e.X;
                    e.SourceSpawn.Y = e.Y;
                }
                e.SourceSpawn.IsActive = false;
                enemies.RemoveAt(i);
                continue;
            }

            if (dist > 1f)
            {
                if ((e.Kind is 2 or 5) && dist < 115f && HasClearPath(e.X, e.Y, px, py))
                {
                    if (dist < 75f)
                    {
                        float retreat = -e.Speed * 0.6f * dt / dist;
                        MovePastBlocks(ref e.X, ref e.Y, dx * retreat, dy * retreat, e.Radius);
                    }
                    if (e.ShootCd <= 0)
                    {
                        e.ShootCd = 2.0f / diffMult;
                        float ang = MathF.Atan2(dy, dx);
                        projectiles.Add(new Projectile
                        {
                            X = e.X,
                            Y = e.Y,
                            Vx = MathF.Cos(ang) * 115f,
                            Vy = MathF.Sin(ang) * 115f,
                            Damage = 10f * diffMult,
                            FromPlayer = false,
                            Kind = e.Kind == 5 ? 4 : 3,
                            Life = 2.5f,
                            Radius = 4f
                        });
                    }
                }
                else
                {
                    MoveEnemyTowardPlayer(e, dx, dy, dist, dt);
                }
            }

            MovePastBlocks(ref e.X, ref e.Y, e.KnockX * dt, e.KnockY * dt, e.Radius);
            e.KnockX *= knockbackDecay;
            e.KnockY *= knockbackDecay;

            if (dist < e.Radius + 7f && invulnTimer <= 0 && HasClearPath(e.X, e.Y, px, py))
            {
                DamagePlayer(e.ContactDamage * diffMult);
            }

            if (e.Hp <= 0)
            {
                kills++;
                GainXp(e.XpReward);
                SpawnParticles(e.X, e.Y, e.DeathColor, 14, 70f);
                if (e.SourceSpawn is not null)
                {
                    e.SourceSpawn.Killed = true;
                    e.SourceSpawn.IsActive = false;
                }
                var drops = ChunkManager.RollEnemyDrops(e.Kind, rng);
                foreach (var d in drops)
                {
                    float jx = (float)(rng.NextDouble() * 14 - 7);
                    float jy = (float)(rng.NextDouble() * 14 - 7);
                    pickups.Add(new Pickup(e.X + jx, e.Y + jy, d.Item, d.Count));
                }
                enemies.RemoveAt(i);
            }
        }

        for (int i = projectiles.Count - 1; i >= 0; i--)
        {
            var p = projectiles[i];
            float oldX = p.X, oldY = p.Y;
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Life -= dt;

            if (p.Kind == 2 && rng.NextDouble() < 0.6)
            {
                SpawnParticles(p.X, p.Y, Color.FromRgb(199, 125, 255), 1, 15f);
            }

            bool remove = p.Life <= 0;

            if (remove == false)
            {
                var hitObj = chunkManager.FindNearestObject(p.X, p.Y, 10f);
                if (!HasClearPath(oldX, oldY, p.X, p.Y, p.Radius))
                {
                    p.X = oldX;
                    p.Y = oldY;
                    if (p.Kind == 2) ExplodeOrb(p);
                    else SpawnParticles(p.X, p.Y, Color.FromRgb(170, 155, 180), 4, 30f);
                    remove = true;
                }
                else if (hitObj is not null && hitObj.TypeId is not 4 and not 5)
                {
                    if (p.Kind == 2) ExplodeOrb(p);
                    else SpawnParticles(p.X, p.Y, Color.FromRgb(200, 200, 180), 4, 30f);
                    remove = true;
                }
            }

            if (remove == false && p.FromPlayer)
            {
                foreach (var e in enemies)
                {
                    if (Dist(p.X, p.Y, e.X, e.Y) < e.Radius + p.Radius)
                    {
                        if (p.Kind == 2)
                        {
                            ExplodeOrb(p);
                        }
                        else
                        {
                            DamageEnemy(e, p.Damage, p.Crit);
                            e.KnockX += p.Vx * 0.25f;
                            e.KnockY += p.Vy * 0.25f;
                        }
                        remove = true;
                        break;
                    }
                }
            }
            else if (remove == false && p.FromPlayer == false)
            {
                if (Dist(p.X, p.Y, px, py) < 8f + p.Radius && invulnTimer <= 0)
                {
                    DamagePlayer(p.Damage);
                    remove = true;
                }
            }

            if (remove) projectiles.RemoveAt(i);
        }

        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            var pk = pickups[i];
            if (Dist(px, py, pk.X, pk.Y) < 18f && CanStorePickup(pk))
            {
                AddToInventory(pk.ItemId, pk.Count);
                AddText(px, py - 12, $"+{pk.Count} {GetShortItemName(pk.ItemId)}", Color.FromRgb(165, 255, 195));
                pickups.RemoveAt(i);
            }
        }

        for (int i = particles.Count - 1; i >= 0; i--)
        {
            var pt = particles[i];
            pt.X += pt.Vx * dt;
            pt.Y += pt.Vy * dt;
            pt.Life -= dt;
            if (pt.Life <= 0) particles.RemoveAt(i);
        }

        for (int i = texts.Count - 1; i >= 0; i--)
        {
            var tx = texts[i];
            tx.Y -= 22f * dt;
            tx.Life -= dt;
            if (tx.Life <= 0) texts.RemoveAt(i);
        }
    }

    private void MoveEnemyTowardPlayer(Enemy enemy, float dx, float dy, float distance, float dt)
    {
        float radius = enemy.Radius;
        if (underground && !HasClearPath(enemy.X, enemy.Y, px, py, radius) &&
            cavePaths.TryNextTile(ChunkManager.WorldToTile(enemy.X), ChunkManager.WorldToTile(enemy.Y), out int x, out int y))
        {
            dx = ChunkManager.TileCenter(x) - enemy.X;
            dy = ChunkManager.TileCenter(y) - enemy.Y;
            distance = MathF.Sqrt(dx * dx + dy * dy);
        }
        float approach = MathF.Min(1f, enemy.Speed * dt / MathF.Max(distance, 0.01f));
        MovePastBlocks(ref enemy.X, ref enemy.Y, dx * approach, dy * approach, radius);
    }

    private bool CanStorePickup(Pickup pickup)
    {
        int space = (INVENTORY_SIZE - inventory.Count) * 99;
        foreach (var slot in inventory)
        {
            if (slot.ItemId == pickup.ItemId) space += 99 - slot.Count;
        }
        return space >= pickup.Count;
    }

    private void SyncChunkEnemies()
    {
        int limit = underground ? 2 : MaxActiveEnemies;
        if ((!underground && !IsNight) || (underground && caveSpawnCooldown > 0) || enemies.Count >= limit)
            return;
        float maxDistance = underground ? 180f : 340f;
        foreach (var chunk in chunkManager.GetLoadedChunksNear(px, py, maxDistance))
        {
            foreach (var sp in chunk.EnemySpawns)
            {
                if (sp.Killed || sp.IsActive) continue;
                if (enemies.Count >= limit) return;
                float sd = Dist(px, py, sp.X, sp.Y);
                if (sd < (underground ? 72f : 110f) || sd > maxDistance) continue;
                if (underground && !cavePaths.IsReachable(ChunkManager.WorldToTile(sp.X), ChunkManager.WorldToTile(sp.Y)))
                    continue;
                if (chunkManager.IsBlocked(sp.X, sp.Y, underground ? 10f : 11f)) continue;
                SpawnEnemyFromChunk(sp);
                if (underground)
                {
                    caveSpawnCooldown = 18f;
                    return;
                }
            }
        }
    }

    private void SpawnEnemyFromChunk(ChunkEnemySpawn sp)
    {
        sp.IsActive = true;
        float distFromOrigin = MathF.Sqrt(sp.X * sp.X + sp.Y * sp.Y);
        float scale = 1f + (int)(distFromOrigin / 650f) * 0.14f;

        enemies.Add(sp.EnemyKind switch
        {
            0 => new Enemy { Kind = 0, X = sp.X, Y = sp.Y, Hp = 30 * scale, MaxHp = 30 * scale, Speed = 42f, Radius = 7f, ContactDamage = 10f, XpReward = 15, DeathColor = Color.FromRgb(76, 224, 122), SourceSpawn = sp },
            1 => new Enemy { Kind = 1, X = sp.X, Y = sp.Y, Hp = 42 * scale, MaxHp = 42 * scale, Speed = 64f, Radius = 7f, ContactDamage = 14f, XpReward = 22, DeathColor = Color.FromRgb(130, 180, 60), SourceSpawn = sp },
            2 => new Enemy { Kind = 2, X = sp.X, Y = sp.Y, Hp = 36 * scale, MaxHp = 36 * scale, Speed = 48f, Radius = 7f, ContactDamage = 12f, XpReward = 26, DeathColor = Color.FromRgb(199, 125, 255), ShootCd = 1.2f, SourceSpawn = sp },
            3 => new Enemy { Kind = 3, X = sp.X, Y = sp.Y, Hp = 115 * scale, MaxHp = 115 * scale, Speed = 28f, Radius = 11f, ContactDamage = 24f, XpReward = 55, DeathColor = Color.FromRgb(160, 110, 60), SourceSpawn = sp },
            4 => new Enemy { Kind = 4, X = sp.X, Y = sp.Y, Hp = 28 * scale, MaxHp = 28 * scale, Speed = 82f, Radius = 6f, ContactDamage = 9f, XpReward = 20, DeathColor = Color.FromRgb(219, 146, 96), SourceSpawn = sp },
            5 => new Enemy { Kind = 5, X = sp.X, Y = sp.Y, Hp = 44 * scale, MaxHp = 44 * scale, Speed = 54f, Radius = 7f, ContactDamage = 12f, XpReward = 30, DeathColor = Color.FromRgb(92, 222, 212), ShootCd = 0.8f, SourceSpawn = sp },
            _ => new Enemy { Kind = 6, X = sp.X, Y = sp.Y, Hp = 138 * scale, MaxHp = 138 * scale, Speed = 38f, Radius = 10f, ContactDamage = 28f, XpReward = 70, DeathColor = Color.FromRgb(224, 161, 81), SourceSpawn = sp }
        });
    }

    private void ExplodeOrb(Projectile p)
    {
        AddShake(0.14f, 2.5f);
        SpawnParticles(p.X, p.Y, Color.FromRgb(199, 125, 255), 16, 95f);
        SpawnParticles(p.X, p.Y, Color.FromRgb(255, 183, 3), 10, 65f);
        foreach (var e in enemies)
        {
            if (Dist(p.X, p.Y, e.X, e.Y) < 42f + e.Radius && HasClearPath(p.X, p.Y, e.X, e.Y))
            {
                DamageEnemy(e, p.Damage, false);
            }
        }
    }

    private void DamageEnemy(Enemy e, float dmg, bool crit)
    {
        e.Hp -= dmg;
        e.HitFlash = 0.12f;
        var col = crit ? Color.FromRgb(255, 215, 0) : Colors.White;
        AddText(e.X, e.Y - 10, crit ? $"{(int)dmg}\u0021" : $"{(int)dmg}", col);
        SpawnParticles(e.X, e.Y, crit ? Color.FromRgb(255, 215, 0) : e.DeathColor, 5, 45f);
    }

    private void DamagePlayer(float dmg)
    {
        invulnTimer = 0.55f;
        hurtFlash = 0.28f;
        AddShake(0.16f, 3.0f);

        if (armor > 0)
        {
            float absorbed = MathF.Min(armor, dmg * 0.5f);
            armor -= absorbed;
            dmg -= absorbed;
        }
        hp -= dmg;
        AddText(px, py - 14, $"-{(int)dmg}", Color.FromRgb(255, 80, 80));

        if (hp <= 0)
        {
            hp = 0;
            isGameOver = true;
            inventoryOpen = false;
            keysDown.Clear();
            mouseLeftDown = false;
        }
    }

    private void GainXp(int amount)
    {
        xp += amount;
        while (xp >= xpToNext)
        {
            xp -= xpToNext;
            level++;
            xpToNext = (int)(xpToNext * 1.35f);
            maxHp += 15;
            hp = maxHp;
            armor = maxArmor;
            AddToInventory(ItemId.PotionHP, 1);
            AddText(px, py - 18, $"LEVEL {level}\u0021", Color.FromRgb(255, 215, 0));
            SpawnParticles(px, py, Color.FromRgb(255, 215, 0), 22, 85f);
        }
    }
}
