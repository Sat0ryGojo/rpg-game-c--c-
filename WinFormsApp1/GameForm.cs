using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace WinFormsApp1
{
    public class GameSettings
    {
        public int Difficulty { get; set; } = 1;       // 0 = Easy, 1 = Normal, 2 = Hardcore
        public int ResolutionIndex { get; set; } = 0;  // 0 = 960x540, 1 = 1280x720, 2 = Fullscreen
    }

    public class GameForm : Form
    {
        // Виртуальное пиксельное разрешение (масштабируется без мыла)
        private const int VW = 480;
        private const int VH = 270;
        private const int WorldSize = 1800;

        private readonly GameSettings settings;
        private readonly Bitmap frameBuffer;
        private readonly System.Windows.Forms.Timer gameTimer;
        private readonly Stopwatch clock = new();
        private readonly Random rng = new();

        private readonly HashSet<Keys> keysDown = new();
        private Point mouseClientPos = new(VW / 2, VH / 2);
        private bool mouseLeftDown;

        private float camX, camY;
        private float shakeTime, shakePower;

        // Игрок
        private float px, py;
        private float hp, maxHp = 100;
        private float armor, maxArmor = 50;
        private int level = 1, xp = 0, xpToNext = 60;
        private int kills = 0, wave = 1, potions = 3;
        private int weapon = 0; // 0 = Меч, 1 = Лук, 2 = Посох
        private bool facingLeft;
        private float attackCd, dashCd, dashTimer, invulnTimer, novaCd, healFlash, hurtFlash;
        private float dashDirX, dashDirY;
        private float swingTimer, swingAngle;

        private bool isPaused;
        private bool isGameOver;
        private float spawnTimer;
        private float elapsedTotal;

        // Мир и сущности
        private readonly List<TreeProp> trees = new();
        private readonly List<MushroomProp> mushrooms = new();
        private readonly List<Firefly> fireflies = new();
        private readonly List<Enemy> enemies = new();
        private readonly List<Projectile> projectiles = new();
        private readonly List<Particle> particles = new();
        private readonly List<Pickup> pickups = new();
        private readonly List<FloatingText> texts = new();

        // Пиксельные спрайты
        private readonly Bitmap sprHero;
        private readonly Bitmap sprSlime;
        private readonly Bitmap sprGoblin;
        private readonly Bitmap sprWisp;
        private readonly Bitmap sprTreant;
        private readonly Bitmap sprTree;
        private readonly Bitmap sprMushroom;
        private readonly Bitmap sprPotion;
        private readonly Bitmap sprArmor;

        public GameForm(GameSettings settings)
        {
            this.settings = settings;

            Text = "RPG IGRA — Сказочный Лес";
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = Color.Black;
            StartPosition = FormStartPosition.CenterScreen;
            Cursor = Cursors.Cross;

            if (settings.ResolutionIndex == 2)
            {
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
            }
            else if (settings.ResolutionIndex == 1)
            {
                ClientSize = new Size(1280, 720);
            }
            else
            {
                ClientSize = new Size(960, 540);
            }

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            frameBuffer = new Bitmap(VW, VH);

            // Создаём пиксельные спрайты
            sprHero = CreateSprite(new[]
            {
                "....dd....",
                "...dggd...",
                "..dggggd..",
                "..dssssd..",
                "..dsesed..",
                "..dggggd..",
                ".dggggggd.",
                ".dgbyybgd.",
                ".dggggggd.",
                "..dd..dd..",
                "..bb..bb..",
                "..bb..bb.."
            }, new Dictionary<char, Color>
            {
                ['d'] = Color.FromArgb(24, 72, 42),
                ['g'] = Color.FromArgb(63, 163, 77),
                ['s'] = Color.FromArgb(242, 201, 160),
                ['e'] = Color.FromArgb(30, 30, 35),
                ['b'] = Color.FromArgb(92, 58, 33),
                ['y'] = Color.FromArgb(255, 209, 102)
            });

            sprSlime = CreateSprite(new[]
            {
                "...dddd...",
                "..dggggd..",
                ".dglggggd.",
                ".dggggggd.",
                "dggegggegd",
                "dggggggggd",
                "dggggggggd",
                ".dddddddd."
            }, new Dictionary<char, Color>
            {
                ['d'] = Color.FromArgb(22, 105, 62),
                ['g'] = Color.FromArgb(76, 224, 122),
                ['l'] = Color.FromArgb(180, 255, 205),
                ['e'] = Color.FromArgb(20, 20, 20)
            });

            sprGoblin = CreateSprite(new[]
            {
                "g..dddd..g",
                ".gdggggdg.",
                "..dgrrgd..",
                "..dggggd..",
                ".dbbbbbbd.",
                "gdbbbbbbdm",
                "g.dbbbbd.m",
                "..dggggd..",
                "..dd..dd..",
                "..bb..bb.."
            }, new Dictionary<char, Color>
            {
                ['d'] = Color.FromArgb(44, 74, 30),
                ['g'] = Color.FromArgb(94, 140, 49),
                ['r'] = Color.FromArgb(255, 59, 48),
                ['b'] = Color.FromArgb(110, 66, 38),
                ['m'] = Color.FromArgb(205, 215, 225)
            });

            sprWisp = CreateSprite(new[]
            {
                "....oo....",
                "..ooppoo..",
                ".oppppppo.",
                ".oppwwppo.",
                "opwcwwcwpo",
                "opwwwwwwpo",
                ".oppwwppo.",
                ".oppppppo.",
                "..oo..oo..",
                "..o....o.."
            }, new Dictionary<char, Color>
            {
                ['o'] = Color.FromArgb(106, 13, 173),
                ['p'] = Color.FromArgb(199, 125, 255),
                ['w'] = Color.White,
                ['c'] = Color.FromArgb(0, 245, 212)
            });

            sprTreant = CreateSprite(new[]
            {
                "....gggggg....",
                "..ggllllllgg..",
                ".ggllggggllgg.",
                ".gllgkkkkglgg.",
                "..ggkbbbbkgg..",
                "..kkbbbbbbkk..",
                ".kkbbybbybbkk.",
                "kkbbbbbbbbbbkk",
                "kbbkbbkkbbkbbk",
                "kbbkbbbbbbkbbk",
                "kk.kbbbbbbk.kk",
                "...kbbbbbbk...",
                "...kbbkkbbk...",
                "..kkbk..kbkk..",
                ".kkbbk..kbbkk.",
                ".kkkk....kkkk."
            }, new Dictionary<char, Color>
            {
                ['k'] = Color.FromArgb(59, 35, 20),
                ['b'] = Color.FromArgb(107, 66, 38),
                ['g'] = Color.FromArgb(45, 106, 79),
                ['l'] = Color.FromArgb(82, 183, 136),
                ['y'] = Color.FromArgb(255, 183, 3)
            });

            sprTree = CreateSprite(new[]
            {
                "......dddd......",
                "....ddmmmmdd....",
                "...dmmggggmmd...",
                "..dmggllllggmd..",
                "..dmglcgglggmd..",
                ".dmmggggggggmmd.",
                ".dmggllggllggmd.",
                "dmmggggcgggggmmd",
                "dmmggggggggggmmd",
                "ddmmmmggggmmmmdd",
                ".dmmggllllggmmd.",
                "dmmggggggcgggmmd",
                "dmmmggggggggmmmd",
                ".ddmmmmmmmmmmdd.",
                "..dddmmmmmmddd..",
                ".....kkbbkk.....",
                ".....kkbbkk.....",
                ".....kkbbkk.....",
                "....kkbbbbkk....",
                "....kkkkkkkk...."
            }, new Dictionary<char, Color>
            {
                ['d'] = Color.FromArgb(13, 43, 36),
                ['m'] = Color.FromArgb(27, 77, 62),
                ['g'] = Color.FromArgb(46, 125, 91),
                ['l'] = Color.FromArgb(82, 183, 136),
                ['c'] = Color.FromArgb(114, 239, 221),
                ['k'] = Color.FromArgb(59, 35, 20),
                ['b'] = Color.FromArgb(92, 58, 33)
            });

            sprMushroom = CreateSprite(new[]
            {
                "..dddd..",
                ".dppppd.",
                "dpcpppcd",
                "dppppppd",
                ".dddddd.",
                "..dssd..",
                "..dssd..",
                "..dddd.."
            }, new Dictionary<char, Color>
            {
                ['d'] = Color.FromArgb(36, 0, 70),
                ['p'] = Color.FromArgb(123, 44, 191),
                ['c'] = Color.FromArgb(0, 245, 212),
                ['s'] = Color.FromArgb(224, 225, 221)
            });

            sprPotion = CreateSprite(new[]
            {
                "..kkk..",
                "..kck..",
                ".kkwkk.",
                "krwrrrk",
                "krrrrrk",
                "krrrrrk",
                ".krrrk.",
                "..kkk.."
            }, new Dictionary<char, Color>
            {
                ['k'] = Color.FromArgb(30, 30, 35),
                ['c'] = Color.FromArgb(200, 159, 114),
                ['r'] = Color.FromArgb(230, 57, 70),
                ['w'] = Color.FromArgb(255, 179, 193)
            });

            sprArmor = CreateSprite(new[]
            {
                "...k...",
                "..klk..",
                ".klbbk.",
                "klbbbbk",
                ".kbbbk.",
                "..kbk..",
                "...k..."
            }, new Dictionary<char, Color>
            {
                ['k'] = Color.FromArgb(29, 53, 87),
                ['b'] = Color.FromArgb(0, 180, 216),
                ['l'] = Color.FromArgb(202, 240, 248)
            });

            InitWorld();

            MouseMove += (_, e) => mouseClientPos = e.Location;
            MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) mouseLeftDown = true; };
            MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) mouseLeftDown = false; };
            MouseWheel += (_, e) =>
            {
                if (isPaused || isGameOver) return;
                weapon = (weapon + (e.Delta > 0 ? 2 : 1)) % 3;
            };
            Deactivate += (_, _) => { keysDown.Clear(); mouseLeftDown = false; };

            clock.Start();
            gameTimer = new System.Windows.Forms.Timer { Interval = 16 };
            gameTimer.Tick += (_, _) =>
            {
                float dt = MathF.Min(0.05f, (float)clock.Elapsed.TotalSeconds);
                clock.Restart();
                UpdateGame(dt);
                Render();
                Invalidate();
            };
            gameTimer.Start();
        }

        private static Bitmap CreateSprite(string[] rows, Dictionary<char, Color> palette)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            var bmp = new Bitmap(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[y][x];
                    if (ch != '.' && palette.TryGetValue(ch, out Color col))
                        bmp.SetPixel(x, y, col);
                }
            }
            return bmp;
        }

        private void InitWorld()
        {
            px = WorldSize / 2f;
            py = WorldSize / 2f;
            maxHp = 100;
            hp = maxHp;
            maxArmor = 50;
            armor = maxArmor;
            level = 1;
            xp = 0;
            xpToNext = 60;
            kills = 0;
            wave = 1;
            potions = 3;
            weapon = 0;
            attackCd = dashCd = dashTimer = invulnTimer = novaCd = swingTimer = healFlash = hurtFlash = 0;
            isPaused = false;
            isGameOver = false;
            spawnTimer = 1.0f;

            trees.Clear();
            mushrooms.Clear();
            fireflies.Clear();
            enemies.Clear();
            projectiles.Clear();
            particles.Clear();
            pickups.Clear();
            texts.Clear();

            // Генерируем сказочный лес (поляна в центре свободна)
            for (int i = 0; i < 150; i++)
            {
                float tx = rng.Next(60, WorldSize - 60);
                float ty = rng.Next(60, WorldSize - 60);
                if (Dist(tx, ty, px, py) < 110) continue;
                if (trees.Any(t => Dist(t.X, t.Y, tx, ty) < 38)) continue;
                trees.Add(new TreeProp(tx, ty, rng.Next(0, 2) == 0 ? 1.5f : 2.0f));
            }

            // Светящиеся грибы
            for (int i = 0; i < 85; i++)
            {
                mushrooms.Add(new MushroomProp(
                    rng.Next(40, WorldSize - 40),
                    rng.Next(40, WorldSize - 40),
                    (float)(rng.NextDouble() * Math.PI * 2)));
            }

            // Лесные светлячки (атмосфера Dota Radiant)
            for (int i = 0; i < 90; i++)
            {
                fireflies.Add(new Firefly
                {
                    X = rng.Next(0, WorldSize),
                    Y = rng.Next(0, WorldSize),
                    Phase = (float)(rng.NextDouble() * Math.PI * 2),
                    Speed = 8f + (float)rng.NextDouble() * 12f
                });
            }

            for (int i = 0; i < 4; i++) SpawnEnemy();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            keysDown.Add(e.KeyCode);

            if (e.KeyCode == Keys.Escape && !isGameOver)
            {
                isPaused = !isPaused;
                keysDown.Clear();
                mouseLeftDown = false;
                return;
            }

            if (isPaused || isGameOver)
            {
                if (e.KeyCode == Keys.R) InitWorld();
                if (e.KeyCode == Keys.M) Close();
                return;
            }

            if (e.KeyCode == Keys.D1) weapon = 0;
            else if (e.KeyCode == Keys.D2) weapon = 1;
            else if (e.KeyCode == Keys.D3) weapon = 2;
            else if (e.KeyCode == Keys.Space) TryDash();
            else if (e.KeyCode == Keys.Q) TryHeal();
            else if (e.KeyCode == Keys.E) TryNova();
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            keysDown.Remove(e.KeyCode);
        }

        private (float wx, float wy) GetWorldMouse()
        {
            float mx = mouseClientPos.X * (float)VW / Math.Max(1, ClientSize.Width);
            float my = mouseClientPos.Y * (float)VH / Math.Max(1, ClientSize.Height);
            return (camX + mx, camY + my);
        }

        private void TryDash()
        {
            if (dashCd > 0) return;
            float dx = (keysDown.Contains(Keys.D) ? 1 : 0) - (keysDown.Contains(Keys.A) ? 1 : 0);
            float dy = (keysDown.Contains(Keys.S) ? 1 : 0) - (keysDown.Contains(Keys.W) ? 1 : 0);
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

            SpawnParticles(px, py, Color.FromArgb(114, 239, 221), 10, 50f);
        }

        private void TryHeal()
        {
            if (potions <= 0 || (hp >= maxHp && armor >= maxArmor)) return;
            potions--;
            hp = MathF.Min(maxHp, hp + 30);
            armor = MathF.Min(maxArmor, armor + 15);
            healFlash = 0.35f;
            AddText(px, py - 14, "+30 HP / +15 ARM", Color.FromArgb(120, 255, 160));
            SpawnParticles(px, py, Color.FromArgb(80, 255, 140), 14, 45f);
        }

        private void TryNova()
        {
            if (novaCd > 0) return;
            novaCd = 6.0f;
            AddShake(0.2f, 3.5f);
            SpawnParticles(px, py, Color.FromArgb(114, 239, 221), 28, 120f);
            SpawnParticles(px, py, Color.FromArgb(199, 125, 255), 18, 90f);

            float dmg = 26 + level * 5;
            foreach (var e in enemies)
            {
                float d = Dist(px, py, e.X, e.Y);
                if (d < 85f)
                {
                    DamageEnemy(e, dmg, false);
                    float ang = MathF.Atan2(e.Y - py, e.X - px);
                    e.KnockX += MathF.Cos(ang) * 180f;
                    e.KnockY += MathF.Sin(ang) * 180f;
                }
            }
        }

        private void PerformAttack()
        {
            var (wx, wy) = GetWorldMouse();
            float ang = MathF.Atan2(wy - py, wx - px);
            facingLeft = wx < px;

            float lvlBonus = 1f + (level - 1) * 0.12f;

            if (weapon == 0) // Меч
            {
                attackCd = 0.30f;
                swingTimer = 0.16f;
                swingAngle = ang;
                AddShake(0.06f, 1.2f);

                float dmg = 22f * lvlBonus;
                foreach (var e in enemies)
                {
                    float d = Dist(px, py, e.X, e.Y);
                    if (d <= 44f + e.Radius)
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
            else if (weapon == 1) // Лук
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
            else // Посох (огненный/магический шар с AoE)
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
                SpawnParticles(px + MathF.Cos(ang) * 10, py + MathF.Sin(ang) * 10, Color.FromArgb(199, 125, 255), 5, 30f);
            }
        }

        private void UpdateGame(float dt)
        {
            if (isPaused || isGameOver) return;

            elapsedTotal += dt;
            if (attackCd > 0) attackCd -= dt;
            if (dashCd > 0) dashCd -= dt;
            if (invulnTimer > 0) invulnTimer -= dt;
            if (novaCd > 0) novaCd -= dt;
            if (swingTimer > 0) swingTimer -= dt;
            if (healFlash > 0) healFlash -= dt;
            if (hurtFlash > 0) hurtFlash -= dt;
            if (shakeTime > 0) shakeTime -= dt;

            // Движение игрока
            float moveX = 0, moveY = 0;
            if (dashTimer > 0)
            {
                dashTimer -= dt;
                moveX = dashDirX * 310f * dt;
                moveY = dashDirY * 310f * dt;
                SpawnParticles(px, py, Color.FromArgb(114, 239, 221), 1, 15f);
            }
            else
            {
                float ix = (keysDown.Contains(Keys.D) ? 1 : 0) - (keysDown.Contains(Keys.A) ? 1 : 0);
                float iy = (keysDown.Contains(Keys.S) ? 1 : 0) - (keysDown.Contains(Keys.W) ? 1 : 0);
                if (ix != 0 || iy != 0)
                {
                    float len = MathF.Sqrt(ix * ix + iy * iy);
                    moveX = (ix / len) * 105f * dt;
                    moveY = (iy / len) * 105f * dt;
                }
            }

            px = Math.Clamp(px + moveX, 24, WorldSize - 24);
            py = Math.Clamp(py + moveY, 24, WorldSize - 24);

            // Коллизия с деревьями
            foreach (var t in trees)
            {
                float dx = px - t.X;
                float dy = py - t.Y;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                float minD = 12f;
                if (d < minD && d > 0.01f)
                {
                    px = t.X + dx / d * minD;
                    py = t.Y + dy / d * minD;
                }
            }

            var (wmx, _) = GetWorldMouse();
            facingLeft = wmx < px;

            if (mouseLeftDown && attackCd <= 0)
                PerformAttack();

            // Камера плавно следует за героем
            float targetCamX = Math.Clamp(px - VW / 2f, 0, WorldSize - VW);
            float targetCamY = Math.Clamp(py - VH / 2f, 0, WorldSize - VH);
            camX += (targetCamX - camX) * MathF.Min(1f, dt * 10f);
            camY += (targetCamY - camY) * MathF.Min(1f, dt * 10f);

            // Спавн монстров
            wave = 1 + kills / 8;
            float diffMult = settings.Difficulty == 0 ? 0.75f : (settings.Difficulty == 2 ? 1.35f : 1.0f);
            spawnTimer -= dt;
            int maxEnemies = Math.Min(26, 6 + wave * 2);
            if (spawnTimer <= 0 && enemies.Count < maxEnemies)
            {
                SpawnEnemy();
                spawnTimer = MathF.Max(0.55f, (2.2f - wave * 0.12f) / diffMult);
            }

            // Светлячки
            foreach (var f in fireflies)
            {
                f.Phase += dt * 2.2f;
                f.X += MathF.Cos(f.Phase) * f.Speed * dt;
                f.Y += MathF.Sin(f.Phase * 0.7f) * f.Speed * dt;
            }

            // Монстры
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e.HitFlash > 0) e.HitFlash -= dt;
                if (e.ShootCd > 0) e.ShootCd -= dt;

                float dx = px - e.X;
                float dy = py - e.Y;
                float dist = MathF.Sqrt(dx * dx + dy * dy);

                if (dist > 1f)
                {
                    if (e.Kind == 2 && dist < 115f) // Висп держит дистанцию и стреляет
                    {
                        if (dist < 75f)
                        {
                            e.X -= (dx / dist) * e.Speed * 0.6f * dt;
                            e.Y -= (dy / dist) * e.Speed * 0.6f * dt;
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
                                Kind = 3,
                                Life = 2.5f,
                                Radius = 4f
                            });
                        }
                    }
                    else
                    {
                        e.X += (dx / dist) * e.Speed * dt;
                        e.Y += (dy / dist) * e.Speed * dt;
                    }
                }

                // Отталкивание
                e.X += e.KnockX * dt;
                e.Y += e.KnockY * dt;
                e.KnockX *= MathF.Pow(0.05f, dt);
                e.KnockY *= MathF.Pow(0.05f, dt);

                e.X = Math.Clamp(e.X, 20, WorldSize - 20);
                e.Y = Math.Clamp(e.Y, 20, WorldSize - 20);

                // Контактный урон игроку
                if (dist < e.Radius + 7f && invulnTimer <= 0)
                {
                    DamagePlayer(e.ContactDamage * diffMult);
                }

                if (e.Hp <= 0)
                {
                    kills++;
                    GainXp(e.XpReward);
                    SpawnParticles(e.X, e.Y, e.DeathColor, 14, 70f);
                    if (rng.NextDouble() < 0.22)
                        pickups.Add(new Pickup(e.X, e.Y, rng.NextDouble() < 0.6 ? 0 : 1));
                    enemies.RemoveAt(i);
                }
            }

            // Снаряды
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var p = projectiles[i];
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                p.Life -= dt;

                if (p.Kind == 2 && rng.NextDouble() < 0.6)
                    SpawnParticles(p.X, p.Y, Color.FromArgb(199, 125, 255), 1, 15f);

                bool remove = p.Life <= 0 || p.X < 0 || p.Y < 0 || p.X > WorldSize || p.Y > WorldSize;

                // Столкновение с деревом
                if (!remove)
                {
                    foreach (var t in trees)
                    {
                        if (Dist(p.X, p.Y, t.X, t.Y) < 9f)
                        {
                            if (p.Kind == 2) ExplodeOrb(p);
                            else SpawnParticles(p.X, p.Y, Color.FromArgb(200, 200, 180), 4, 30f);
                            remove = true;
                            break;
                        }
                    }
                }

                if (!remove && p.FromPlayer)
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
                else if (!remove && !p.FromPlayer)
                {
                    if (Dist(p.X, p.Y, px, py) < 8f + p.Radius && invulnTimer <= 0)
                    {
                        DamagePlayer(p.Damage);
                        remove = true;
                    }
                }

                if (remove) projectiles.RemoveAt(i);
            }

            // Лут
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var pk = pickups[i];
                if (Dist(px, py, pk.X, pk.Y) < 16f)
                {
                    if (pk.Kind == 0)
                    {
                        potions++;
                        AddText(px, py - 12, "+1 Зелье", Color.FromArgb(255, 110, 120));
                    }
                    else
                    {
                        armor = MathF.Min(maxArmor, armor + 15);
                        AddText(px, py - 12, "+15 Броня", Color.FromArgb(100, 220, 255));
                    }
                    pickups.RemoveAt(i);
                }
            }

            // Частицы
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var pt = particles[i];
                pt.X += pt.Vx * dt;
                pt.Y += pt.Vy * dt;
                pt.Life -= dt;
                if (pt.Life <= 0) particles.RemoveAt(i);
            }

            // Всплывающие цифры урона
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                var tx = texts[i];
                tx.Y -= 22f * dt;
                tx.Life -= dt;
                if (tx.Life <= 0) texts.RemoveAt(i);
            }
        }

        private void ExplodeOrb(Projectile p)
        {
            AddShake(0.14f, 2.5f);
            SpawnParticles(p.X, p.Y, Color.FromArgb(199, 125, 255), 16, 95f);
            SpawnParticles(p.X, p.Y, Color.FromArgb(255, 183, 3), 10, 65f);
            foreach (var e in enemies)
            {
                if (Dist(p.X, p.Y, e.X, e.Y) < 42f + e.Radius)
                {
                    DamageEnemy(e, p.Damage, false);
                }
            }
        }

        private void SpawnEnemy()
        {
            float ang = (float)(rng.NextDouble() * Math.PI * 2);
            float dist = 230f + rng.Next(0, 80);
            float ex = Math.Clamp(px + MathF.Cos(ang) * dist, 40, WorldSize - 40);
            float ey = Math.Clamp(py + MathF.Sin(ang) * dist, 40, WorldSize - 40);

            float scale = 1f + (wave - 1) * 0.14f;
            int roll = rng.Next(0, 100);
            int kind = (wave >= 2 && roll > 84) ? 3 : (roll > 60 ? 2 : (roll > 32 ? 1 : 0));

            enemies.Add(kind switch
            {
                0 => new Enemy { Kind = 0, X = ex, Y = ey, Hp = 30 * scale, MaxHp = 30 * scale, Speed = 42f, Radius = 7f, ContactDamage = 10f, XpReward = 15, DeathColor = Color.FromArgb(76, 224, 122) },
                1 => new Enemy { Kind = 1, X = ex, Y = ey, Hp = 42 * scale, MaxHp = 42 * scale, Speed = 64f, Radius = 7f, ContactDamage = 14f, XpReward = 22, DeathColor = Color.FromArgb(130, 180, 60) },
                2 => new Enemy { Kind = 2, X = ex, Y = ey, Hp = 36 * scale, MaxHp = 36 * scale, Speed = 48f, Radius = 7f, ContactDamage = 12f, XpReward = 26, DeathColor = Color.FromArgb(199, 125, 255), ShootCd = 1.2f },
                _ => new Enemy { Kind = 3, X = ex, Y = ey, Hp = 115 * scale, MaxHp = 115 * scale, Speed = 28f, Radius = 11f, ContactDamage = 24f, XpReward = 55, DeathColor = Color.FromArgb(160, 110, 60) }
            });
        }

        private void DamageEnemy(Enemy e, float dmg, bool crit)
        {
            e.Hp -= dmg;
            e.HitFlash = 0.12f;
            AddText(e.X, e.Y - 10, crit ? $"{(int)dmg}!" : $"{(int)dmg}", crit ? Color.Gold : Color.White);
            SpawnParticles(e.X, e.Y, crit ? Color.Gold : e.DeathColor, 5, 45f);
        }

        private void DamagePlayer(float dmg)
        {
            invulnTimer = 0.55f;
            hurtFlash = 0.28f;
            AddShake(0.16f, 3.0f);

            // Броня поглощает половину урона (как в cpp-core)
            if (armor > 0)
            {
                float absorbed = MathF.Min(armor, dmg * 0.5f);
                armor -= absorbed;
                dmg -= absorbed;
            }
            hp -= dmg;
            AddText(px, py - 14, $"-{(int)dmg}", Color.FromArgb(255, 80, 80));

            if (hp <= 0)
            {
                hp = 0;
                isGameOver = true;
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
                potions++;
                AddText(px, py - 18, $"LEVEL {level}!", Color.Gold);
                SpawnParticles(px, py, Color.Gold, 22, 85f);
            }
        }

        private void SpawnParticles(float x, float y, Color c, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (float)(rng.NextDouble() * Math.PI * 2);
                float s = (0.3f + (float)rng.NextDouble() * 0.7f) * speed;
                particles.Add(new Particle
                {
                    X = x,
                    Y = y,
                    Vx = MathF.Cos(a) * s,
                    Vy = MathF.Sin(a) * s,
                    Life = 0.2f + (float)rng.NextDouble() * 0.35f,
                    Color = c
                });
            }
        }

        private void AddText(float x, float y, string text, Color c) =>
            texts.Add(new FloatingText { X = x, Y = y, Text = text, Color = c, Life = 0.75f });

        private void AddShake(float time, float power)
        {
            shakeTime = MathF.Max(shakeTime, time);
            shakePower = MathF.Max(shakePower, power);
        }

        private void Render()
        {
            using var g = Graphics.FromImage(frameBuffer);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.SmoothingMode = SmoothingMode.None;
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

            float ox = -camX + (shakeTime > 0 ? (float)(rng.NextDouble() * 2 - 1) * shakePower : 0);
            float oy = -camY + (shakeTime > 0 ? (float)(rng.NextDouble() * 2 - 1) * shakePower : 0);

            // Базовая трава сказочного леса
            g.Clear(Color.FromArgb(24, 52, 40));

            // Пиксельные тайлы земли, тропинок и травинок
            int startTx = Math.Max(0, (int)(camX / 16) - 1);
            int endTx = Math.Min(WorldSize / 16, (int)((camX + VW) / 16) + 2);
            int startTy = Math.Max(0, (int)(camY / 16) - 1);
            int endTy = Math.Min(WorldSize / 16, (int)((camY + VH) / 16) + 2);

            using var grassLight = new SolidBrush(Color.FromArgb(32, 68, 50));
            using var grassDark = new SolidBrush(Color.FromArgb(19, 43, 33));
            using var flowerCyan = new SolidBrush(Color.FromArgb(114, 239, 221));
            using var flowerGold = new SolidBrush(Color.FromArgb(255, 209, 102));

            for (int ty = startTy; ty < endTy; ty++)
            {
                for (int tx = startTx; tx < endTx; tx++)
                {
                    int hash = ((tx * 73856093) ^ (ty * 19349663)) & 0xFF;
                    int sx = (int)(tx * 16 + ox);
                    int sy = (int)(ty * 16 + oy);

                    if ((hash & 7) == 0) g.FillRectangle(grassLight, sx + 2, sy + 4, 3, 2);
                    else if ((hash & 7) == 1) g.FillRectangle(grassDark, sx + 6, sy + 8, 4, 2);
                    else if (hash == 42) g.FillRectangle(flowerCyan, sx + 7, sy + 7, 2, 2);
                    else if (hash == 99) g.FillRectangle(flowerGold, sx + 5, sy + 9, 2, 2);
                }
            }

            // Светящиеся грибы
            foreach (var m in mushrooms)
            {
                float sx = m.X + ox, sy = m.Y + oy;
                if (sx < -20 || sy < -20 || sx > VW + 20 || sy > VH + 20) continue;
                int glowA = (int)(35 + 20 * MathF.Sin(elapsedTotal * 3f + m.Phase));
                using var glow = new SolidBrush(Color.FromArgb(Math.Clamp(glowA, 10, 90), 0, 245, 212));
                g.FillEllipse(glow, sx - 8, sy - 6, 16, 12);
                g.DrawImage(sprMushroom, sx - 4, sy - 6, 8, 8);
            }

            // Лут
            foreach (var pk in pickups)
            {
                float bob = MathF.Sin(elapsedTotal * 5f + pk.X) * 2f;
                var spr = pk.Kind == 0 ? sprPotion : sprArmor;
                g.DrawImage(spr, pk.X + ox - 5, pk.Y + oy - 6 + bob, 10, 10);
            }

            // Сортируем по Y (герой, монстры, деревья) для эффекта глубины
            var drawList = new List<(float y, Action draw)>();

            // Герой
            drawList.Add((py, () =>
            {
                float sx = px + ox, sy = py + oy;
                using var shadow = new SolidBrush(Color.FromArgb(95, 0, 0, 0));
                g.FillEllipse(shadow, sx - 6, sy + 3, 12, 5);

                if (invulnTimer <= 0 || ((int)(elapsedTotal * 20) % 2 == 0))
                {
                    if (facingLeft)
                        g.DrawImage(sprHero, new RectangleF(sx + 6, sy - 10, -12, 15));
                    else
                        g.DrawImage(sprHero, new RectangleF(sx - 6, sy - 10, 12, 15));
                }

                // Оружие в руке по направлению мыши
                var (wmx, wmy) = GetWorldMouse();
                float ang = MathF.Atan2(wmy - py, wmx - px);
                float wx2 = sx + MathF.Cos(ang) * 11f;
                float wy2 = sy + MathF.Sin(ang) * 11f;

                if (weapon == 0)
                {
                    using var pSword = new Pen(Color.FromArgb(225, 235, 245), 2);
                    g.DrawLine(pSword, sx + MathF.Cos(ang) * 3, sy + MathF.Sin(ang) * 3, wx2, wy2);
                }
                else if (weapon == 1)
                {
                    using var pBow = new Pen(Color.FromArgb(190, 130, 70), 2);
                    g.DrawLine(pBow,
                        sx + MathF.Cos(ang - 0.7f) * 7, sy + MathF.Sin(ang - 0.7f) * 7,
                        sx + MathF.Cos(ang + 0.7f) * 7, sy + MathF.Sin(ang + 0.7f) * 7);
                }
                else
                {
                    using var pStaff = new Pen(Color.FromArgb(120, 75, 40), 2);
                    g.DrawLine(pStaff, sx, sy, wx2, wy2);
                    using var orb = new SolidBrush(Color.FromArgb(199, 125, 255));
                    g.FillRectangle(orb, wx2 - 2, wy2 - 2, 4, 4);
                }

                // Дуга взмаха меча
                if (swingTimer > 0)
                {
                    using var slashPen = new Pen(Color.FromArgb(210, 230, 255, 255), 3);
                    float deg = swingAngle * 180f / MathF.PI;
                    g.DrawArc(slashPen, sx - 26, sy - 26, 52, 52, deg - 55, 110);
                }
            }));

            // Монстры
            foreach (var e in enemies)
            {
                float sx = e.X + ox, sy = e.Y + oy;
                if (sx < -30 || sy < -30 || sx > VW + 30 || sy > VH + 30) continue;
                var enemy = e;
                drawList.Add((enemy.Y, () =>
                {
                    float ex = enemy.X + ox, ey = enemy.Y + oy;
                    using var shadow = new SolidBrush(Color.FromArgb(90, 0, 0, 0));
                    g.FillEllipse(shadow, ex - enemy.Radius, ey + 3, enemy.Radius * 2, 5);

                    Bitmap spr = enemy.Kind switch
                    {
                        0 => sprSlime,
                        1 => sprGoblin,
                        2 => sprWisp,
                        _ => sprTreant
                    };
                    float w = enemy.Kind == 3 ? 22 : 13;
                    float h = enemy.Kind == 3 ? 25 : 13;
                    float hop = enemy.Kind == 0 ? MathF.Abs(MathF.Sin(elapsedTotal * 6f + enemy.X)) * 3f : 0f;

                    g.DrawImage(spr, ex - w / 2, ey - h + 6 - hop, w, h);

                    if (enemy.HitFlash > 0)
                    {
                        using var flash = new SolidBrush(Color.FromArgb(150, 255, 255, 255));
                        g.FillRectangle(flash, ex - w / 2, ey - h + 6 - hop, w, h);
                    }

                    // Полоска HP над раненым монстром
                    if (enemy.Hp < enemy.MaxHp)
                    {
                        float pct = Math.Clamp(enemy.Hp / enemy.MaxHp, 0f, 1f);
                        g.FillRectangle(Brushes.Black, ex - 9, ey - h + 1, 18, 3);
                        using var hpB = new SolidBrush(Color.FromArgb(230, 57, 70));
                        g.FillRectangle(hpB, ex - 8, ey - h + 2, 16 * pct, 1.5f);
                    }
                }));
            }

            // Деревья
            foreach (var t in trees)
            {
                float sx = t.X + ox, sy = t.Y + oy;
                if (sx < -40 || sy < -50 || sx > VW + 40 || sy > VH + 50) continue;
                var tree = t;
                drawList.Add((tree.Y, () =>
                {
                    float tx = tree.X + ox, ty = tree.Y + oy;
                    float w = 16 * tree.Scale;
                    float h = 20 * tree.Scale;
                    using var shadow = new SolidBrush(Color.FromArgb(80, 0, 0, 0));
                    g.FillEllipse(shadow, tx - w * 0.4f, ty - 3, w * 0.8f, 8);
                    g.DrawImage(sprTree, tx - w / 2f, ty - h + 4, w, h);
                }));
            }

            drawList.Sort((a, b) => a.y.CompareTo(b.y));
            foreach (var item in drawList) item.draw();

            // Снаряды
            foreach (var p in projectiles)
            {
                float sx = p.X + ox, sy = p.Y + oy;
                if (p.Kind == 1) // Стрела
                {
                    float a = MathF.Atan2(p.Vy, p.Vx);
                    using var pen = new Pen(p.Crit ? Color.Gold : Color.FromArgb(245, 225, 185), 2);
                    g.DrawLine(pen, sx - MathF.Cos(a) * 5, sy - MathF.Sin(a) * 5, sx + MathF.Cos(a) * 4, sy + MathF.Sin(a) * 4);
                }
                else if (p.Kind == 2) // Магический шар посоха
                {
                    using var outer = new SolidBrush(Color.FromArgb(160, 199, 125, 255));
                    g.FillEllipse(outer, sx - 5, sy - 5, 10, 10);
                    g.FillRectangle(Brushes.White, sx - 2, sy - 2, 4, 4);
                }
                else // Вражеский заряд виспа
                {
                    using var b = new SolidBrush(Color.FromArgb(255, 70, 180));
                    g.FillEllipse(b, sx - 3, sy - 3, 6, 6);
                }
            }

            // Частицы
            foreach (var pt in particles)
            {
                int a = Math.Clamp((int)(pt.Life * 400), 20, 255);
                using var b = new SolidBrush(Color.FromArgb(a, pt.Color));
                g.FillRectangle(b, pt.X + ox - 1, pt.Y + oy - 1, 2, 2);
            }

            // Светлячки
            foreach (var f in fireflies)
            {
                float sx = f.X + ox, sy = f.Y + oy;
                if (sx < 0 || sy < 0 || sx > VW || sy > VH) continue;
                int a = Math.Clamp((int)(120 + 110 * MathF.Sin(f.Phase * 2f)), 20, 240);
                using var b = new SolidBrush(Color.FromArgb(a, 180, 255, 170));
                g.FillRectangle(b, sx, sy, 2, 2);
            }

            // Всплывающий текст урона
            using var dmgFont = new Font("Consolas", 7f, FontStyle.Bold);
            foreach (var tx in texts)
            {
                using var b = new SolidBrush(tx.Color);
                g.DrawString(tx.Text, dmgFont, Brushes.Black, tx.X + ox - 7, tx.Y + oy + 1);
                g.DrawString(tx.Text, dmgFont, b, tx.X + ox - 8, tx.Y + oy);
            }

            // Вспышки получения урона / хила
            if (hurtFlash > 0)
            {
                using var b = new SolidBrush(Color.FromArgb(Math.Clamp((int)(hurtFlash * 220), 0, 100), 255, 30, 30));
                g.FillRectangle(b, 0, 0, VW, VH);
            }
            if (healFlash > 0)
            {
                using var b = new SolidBrush(Color.FromArgb(Math.Clamp((int)(healFlash * 160), 0, 80), 60, 255, 130));
                g.FillRectangle(b, 0, 0, VW, VH);
            }

            DrawHud(g);
        }

        private void DrawHud(Graphics g)
        {
            using var hudBg = new SolidBrush(Color.FromArgb(165, 14, 18, 22));
            using var fSmall = new Font("Consolas", 7f, FontStyle.Bold);
            using var fBig = new Font("Consolas", 13f, FontStyle.Bold);

            // Левый верх — HP, Броня, XP
            g.FillRectangle(hudBg, 6, 6, 132, 44);
            g.DrawRectangle(Pens.DimGray, 6, 6, 132, 44);

            DrawBar(g, 12, 12, 120, 8, hp / maxHp, Color.FromArgb(220, 55, 65), $"HP {(int)hp}/{(int)maxHp}", fSmall);
            DrawBar(g, 12, 23, 120, 7, armor / maxArmor, Color.FromArgb(0, 180, 216), $"ARM {(int)armor}/{(int)maxArmor}", fSmall);
            DrawBar(g, 12, 33, 120, 6, (float)xp / xpToNext, Color.FromArgb(245, 190, 55), $"LVL {level}", fSmall);

            // Правый верх — Волна и Убийства
            g.FillRectangle(hudBg, VW - 116, 6, 110, 26);
            g.DrawRectangle(Pens.DimGray, VW - 116, 6, 110, 26);
            g.DrawString($"ВОЛНА: {wave}", fSmall, Brushes.LightGreen, VW - 110, 10);
            g.DrawString($"УБИТО: {kills}", fSmall, Brushes.White, VW - 110, 20);

            // Низ по центру — Панель оружия и скиллов
            int bx = (VW - 252) / 2;
            int by = VH - 30;
            g.FillRectangle(hudBg, bx, by, 252, 24);
            g.DrawRectangle(Pens.DimGray, bx, by, 252, 24);

            DrawSlot(g, bx + 4, by + 3, 44, "1:Меч", weapon == 0, 0f, fSmall);
            DrawSlot(g, bx + 52, by + 3, 44, "2:Лук", weapon == 1, 0f, fSmall);
            DrawSlot(g, bx + 100, by + 3, 48, "3:Посох", weapon == 2, 0f, fSmall);
            DrawSlot(g, bx + 152, by + 3, 30, $"Q:{potions}", false, 0f, fSmall);
            DrawSlot(g, bx + 186, by + 3, 30, "Spc", false, dashCd / 1.6f, fSmall);
            DrawSlot(g, bx + 220, by + 3, 28, "E", false, novaCd / 6.0f, fSmall);

            // Оверлей Паузы / Смерти
            if (isPaused || isGameOver)
            {
                using var dim = new SolidBrush(Color.FromArgb(175, 10, 12, 16));
                g.FillRectangle(dim, 0, 0, VW, VH);

                string title = isGameOver ? "ТЫ ПАЛ В ЛЕСУ" : "ПАУЗА";
                Color titleCol = isGameOver ? Color.FromArgb(255, 85, 85) : Color.FromArgb(114, 239, 221);
                using var tb = new SolidBrush(titleCol);

                g.DrawString(title, fBig, tb, VW / 2 - 72, VH / 2 - 42);
                g.DrawString($"Волна: {wave}  |  Уровень: {level}  |  Убито: {kills}", fSmall, Brushes.White, VW / 2 - 98, VH / 2 - 14);
                g.DrawString(isGameOver ? "[R] Начать заново   [M] В меню" : "[ESC] Продолжить   [R] Рестарт   [M] В меню", fSmall, Brushes.LightGray, VW / 2 - 115, VH / 2 + 12);
            }
        }

        private static void DrawBar(Graphics g, int x, int y, int w, int h, float pct, Color col, string label, Font f)
        {
            g.FillRectangle(Brushes.Black, x, y, w, h);
            using var b = new SolidBrush(col);
            g.FillRectangle(b, x + 1, y + 1, (int)((w - 2) * Math.Clamp(pct, 0f, 1f)), h - 2);
            g.DrawString(label, f, Brushes.White, x + 3, y - 1);
        }

        private static void DrawSlot(Graphics g, int x, int y, int w, string text, bool active, float cdPct, Font f)
        {
            using var bg = new SolidBrush(active ? Color.FromArgb(60, 145, 95) : Color.FromArgb(35, 42, 50));
            g.FillRectangle(bg, x, y, w, 18);
            g.DrawRectangle(active ? Pens.Gold : Pens.Gray, x, y, w, 18);

            if (cdPct > 0.01f)
            {
                using var cdB = new SolidBrush(Color.FromArgb(160, 0, 0, 0));
                g.FillRectangle(cdB, x + 1, y + 1, (int)((w - 2) * Math.Clamp(cdPct, 0f, 1f)), 16);
            }
            g.DrawString(text, f, active ? Brushes.White : Brushes.LightGray, x + 3, y + 4);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.DrawImage(frameBuffer, 0, 0, ClientSize.Width, ClientSize.Height);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            gameTimer.Stop();
            gameTimer.Dispose();
            frameBuffer.Dispose();
            sprHero.Dispose();
            sprSlime.Dispose();
            sprGoblin.Dispose();
            sprWisp.Dispose();
            sprTreant.Dispose();
            sprTree.Dispose();
            sprMushroom.Dispose();
            sprPotion.Dispose();
            sprArmor.Dispose();
            base.OnFormClosed(e);
        }

        private static float Dist(float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1, dy = y2 - y1;
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        private static float NormalizeAngle(float a)
        {
            while (a > MathF.PI) a -= MathF.PI * 2;
            while (a < -MathF.PI) a += MathF.PI * 2;
            return a;
        }

        private record TreeProp(float X, float Y, float Scale);
        private record MushroomProp(float X, float Y, float Phase);
        private record Pickup(float X, float Y, int Kind);

        private class Firefly { public float X, Y, Phase, Speed; }
        private class Enemy
        {
            public int Kind;
            public float X, Y, Hp, MaxHp, Speed, Radius, ContactDamage, HitFlash, KnockX, KnockY, ShootCd;
            public int XpReward;
            public Color DeathColor;
        }
        private class Projectile
        {
            public float X, Y, Vx, Vy, Damage, Life, Radius;
            public bool FromPlayer, Crit;
            public int Kind;
        }
        private class Particle { public float X, Y, Vx, Vy, Life; public Color Color; }
        private class FloatingText { public float X, Y, Life; public string Text = ""; public Color Color; }
    }
}