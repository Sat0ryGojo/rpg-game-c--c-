using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace GameGui;

public sealed partial class GameWindow : Window
{
    private const int VW = 480;
    private const int VH = 270;
    private const int WorldSize = 1800;

    private readonly GameSettings settings;
    private readonly GameCanvas canvas;
    private readonly DispatcherTimer gameTimer;
    private readonly Stopwatch clock = new();
    private readonly Random rng = new();

    private readonly HashSet<Key> keysDown = new();
    private Point mouseClientPos = new(VW / 2.0, VH / 2.0);
    private bool mouseLeftDown;
    private bool useVirtualMouse;
    private float virtualMouseX = VW / 2f;
    private float virtualMouseY = VH / 2f;
    private bool hideHud;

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

    // Мир и мобы
    private readonly List<TreeProp> trees = new();
    private readonly List<MushroomProp> mushrooms = new();
    private readonly List<Firefly> fireflies = new();
    private readonly List<Enemy> enemies = new();
    private readonly List<Projectile> projectiles = new();
    private readonly List<Particle> particles = new();
    private readonly List<Pickup> pickups = new();
    private readonly List<FloatingText> texts = new();

    // спрайты
    private readonly WriteableBitmap sprHero;
    private readonly WriteableBitmap sprHeroLeft;
    private readonly WriteableBitmap sprSlime;
    private readonly WriteableBitmap sprGoblin;
    private readonly WriteableBitmap sprWisp;
    private readonly WriteableBitmap sprTreant;
    private readonly WriteableBitmap sprTree;
    private readonly WriteableBitmap sprMushroom;
    private readonly WriteableBitmap sprPotion;
    private readonly WriteableBitmap sprArmor;

    // кэш перьев, шрифтов com:fernarmagellan
    private readonly Dictionary<uint, SolidColorBrush> brushCache = new();
    private readonly SolidColorBrush bgBrush = new(Color.FromRgb(24, 52, 40));
    private readonly SolidColorBrush grassLightBrush = new(Color.FromRgb(32, 68, 50));
    private readonly SolidColorBrush grassDarkBrush = new(Color.FromRgb(19, 43, 33));
    private readonly SolidColorBrush flowerCyanBrush = new(Color.FromRgb(114, 239, 221));
    private readonly SolidColorBrush flowerGoldBrush = new(Color.FromRgb(255, 209, 102));
    private readonly SolidColorBrush heroShadowBrush = new(Color.FromArgb(95, 0, 0, 0));
    private readonly SolidColorBrush enemyShadowBrush = new(Color.FromArgb(90, 0, 0, 0));
    private readonly SolidColorBrush treeShadowBrush = new(Color.FromArgb(80, 0, 0, 0));
    private readonly SolidColorBrush hitFlashBrush = new(Color.FromArgb(150, 255, 255, 255));
    private readonly SolidColorBrush hpBarBrush = new(Color.FromRgb(230, 57, 70));
    private readonly SolidColorBrush orbBrush = new(Color.FromRgb(199, 125, 255));
    private readonly SolidColorBrush orbOuterBrush = new(Color.FromArgb(160, 199, 125, 255));
    private readonly SolidColorBrush wispShotBrush = new(Color.FromRgb(255, 70, 180));
    private readonly SolidColorBrush hudBgBrush = new(Color.FromArgb(165, 14, 18, 22));
    private readonly SolidColorBrush overlayDimBrush = new(Color.FromArgb(175, 10, 12, 16));
    private readonly SolidColorBrush slotActiveBrush = new(Color.FromRgb(60, 145, 95));
    private readonly SolidColorBrush slotIdleBrush = new(Color.FromRgb(35, 42, 50));
    private readonly SolidColorBrush cdOverlayBrush = new(Color.FromArgb(160, 0, 0, 0));
    private readonly SolidColorBrush hpFillBrush = new(Color.FromRgb(220, 55, 65));
    private readonly SolidColorBrush armorFillBrush = new(Color.FromRgb(0, 180, 216));
    private readonly SolidColorBrush xpFillBrush = new(Color.FromRgb(245, 190, 55));
    private readonly SolidColorBrush goldBrush = new(Color.FromRgb(255, 215, 0));
    private readonly SolidColorBrush lightGreenBrush = new(Color.FromRgb(144, 238, 144));
    private readonly SolidColorBrush lightGrayBrush = new(Color.FromRgb(211, 211, 211));
    private readonly SolidColorBrush pauseTitleBrush = new(Color.FromRgb(114, 239, 221));
    private readonly SolidColorBrush deadTitleBrush = new(Color.FromRgb(255, 85, 85));

    private readonly Pen swordPen = new(new SolidColorBrush(Color.FromRgb(225, 235, 245)), 2);
    private readonly Pen bowPen = new(new SolidColorBrush(Color.FromRgb(190, 130, 70)), 2);
    private readonly Pen staffPen = new(new SolidColorBrush(Color.FromRgb(120, 75, 40)), 2);
    private readonly Pen slashPen = new(new SolidColorBrush(Color.FromArgb(210, 230, 255, 255)), 3);
    private readonly Pen arrowPen = new(new SolidColorBrush(Color.FromRgb(245, 225, 185)), 2);
    private readonly Pen arrowCritPen = new(new SolidColorBrush(Color.FromRgb(255, 215, 0)), 2);
    private readonly Pen hudBorderPen = new(Brushes.DimGray, 1);
    private readonly Pen slotActivePen = new(new SolidColorBrush(Color.FromRgb(255, 215, 0)), 1);
    private readonly Pen slotIdlePen = new(Brushes.Gray, 1);

    private readonly Typeface hudTypeface = new(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);

    public GameWindow(GameSettings settings)
    {
        this.settings = settings;

        Title = "RPG IGRA — Лесочек";
        Background = Brushes.Black;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Cursor = new Cursor(StandardCursorType.Cross);

        if (settings.ResolutionIndex == 2)
        {
            WindowState = WindowState.FullScreen;
        }
        else if (settings.ResolutionIndex == 1)
        {
            Width = 1280;
            Height = 720;
        }
        else
        {
            Width = 960;
            Height = 540;
        }

        var heroRows = new[] // "рендер" спрайта, гл герой com:fernarmagellan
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
        };
        var heroPalette = new Dictionary<char, Color>
        {
            ['d'] = Color.FromRgb(24, 72, 42),
            ['g'] = Color.FromRgb(63, 163, 77),
            ['s'] = Color.FromRgb(242, 201, 160),
            ['e'] = Color.FromRgb(30, 30, 35),
            ['b'] = Color.FromRgb(92, 58, 33),
            ['y'] = Color.FromRgb(255, 209, 102)
        };
        sprHero = CreateSprite(heroRows, heroPalette, false);
        sprHeroLeft = CreateSprite(heroRows, heroPalette, true);

        sprSlime = CreateSprite(new[] // рендер слайма com:fernarmagellan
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
            ['d'] = Color.FromRgb(22, 105, 62),
            ['g'] = Color.FromRgb(76, 224, 122),
            ['l'] = Color.FromRgb(180, 255, 205),
            ['e'] = Color.FromRgb(20, 20, 20)
        });

        sprGoblin = CreateSprite(new[] // рендер гоблина com:fernarmagellan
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
            ['d'] = Color.FromRgb(44, 74, 30),
            ['g'] = Color.FromRgb(94, 140, 49),
            ['r'] = Color.FromRgb(255, 59, 48),
            ['b'] = Color.FromRgb(110, 66, 38),
            ['m'] = Color.FromRgb(205, 215, 225)
        });

        sprWisp = CreateSprite(new[] // мне было лень дальше писать комменты, так что извини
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
            ['o'] = Color.FromRgb(106, 13, 173),
            ['p'] = Color.FromRgb(199, 125, 255),
            ['w'] = Colors.White,
            ['c'] = Color.FromRgb(0, 245, 212)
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
            ['k'] = Color.FromRgb(59, 35, 20),
            ['b'] = Color.FromRgb(107, 66, 38),
            ['g'] = Color.FromRgb(45, 106, 79),
            ['l'] = Color.FromRgb(82, 183, 136),
            ['y'] = Color.FromRgb(255, 183, 3)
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
            ['d'] = Color.FromRgb(13, 43, 36),
            ['m'] = Color.FromRgb(27, 77, 62),
            ['g'] = Color.FromRgb(46, 125, 91),
            ['l'] = Color.FromRgb(82, 183, 136),
            ['c'] = Color.FromRgb(114, 239, 221),
            ['k'] = Color.FromRgb(59, 35, 20),
            ['b'] = Color.FromRgb(92, 58, 33)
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
            ['d'] = Color.FromRgb(36, 0, 70),
            ['p'] = Color.FromRgb(123, 44, 191),
            ['c'] = Color.FromRgb(0, 245, 212),
            ['s'] = Color.FromRgb(224, 225, 221)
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
            ['k'] = Color.FromRgb(30, 30, 35),
            ['c'] = Color.FromRgb(200, 159, 114),
            ['r'] = Color.FromRgb(230, 57, 70),
            ['w'] = Color.FromRgb(255, 179, 193)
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
            ['k'] = Color.FromRgb(29, 53, 87),
            ['b'] = Color.FromRgb(0, 180, 216),
            ['l'] = Color.FromRgb(202, 240, 248)
        });

        canvas = new GameCanvas(this) { Focusable = true };
        RenderOptions.SetBitmapInterpolationMode(canvas, BitmapInterpolationMode.None);
        Content = canvas;

        InitWorld();

        canvas.PointerMoved += (_, e) => mouseClientPos = e.GetPosition(canvas);
        canvas.PointerPressed += (_, e) =>
        {
            var pt = e.GetCurrentPoint(canvas);
            mouseClientPos = pt.Position;
            if (pt.Properties.IsLeftButtonPressed)
            {
                mouseLeftDown = true;
            }
            canvas.Focus();
        };
        canvas.PointerReleased += (_, e) =>
        {
            if (e.GetCurrentPoint(canvas).Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased)
            {
                mouseLeftDown = false;
            }
        };
        canvas.PointerWheelChanged += (_, e) =>
        {
            if (isPaused || isGameOver) return;
            if (e.Delta.Y != 0)
            {
                weapon = (weapon + (e.Delta.Y > 0 ? 2 : 1)) % 3;
            }
        };

        KeyDown += OnGameKeyDown;
        KeyUp += OnGameKeyUp;
        Deactivated += (_, _) =>
        {
            keysDown.Clear();
            mouseLeftDown = false;
        };
        Opened += (_, _) => canvas.Focus();

        clock.Start();
        gameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        gameTimer.Tick += (_, _) =>
        {
            float dt = MathF.Min(0.05f, (float)clock.Elapsed.TotalSeconds);
            clock.Restart();
            UpdateGame(dt);
            canvas.InvalidateVisual();
        };
        gameTimer.Start();

        Closed += (_, _) =>
        {
            gameTimer.Stop();
            sprHero.Dispose();
            sprHeroLeft.Dispose();
            sprSlime.Dispose();
            sprGoblin.Dispose();
            sprWisp.Dispose();
            sprTreant.Dispose();
            sprTree.Dispose();
            sprMushroom.Dispose();
            sprPotion.Dispose();
            sprArmor.Dispose();
        };
    }

    private static WriteableBitmap CreateSprite(string[] rows, Dictionary<char, Color> palette, bool flipX = false)
    {
        int h = rows.Length;
        int w = rows[0].Length;
        var bmp = new WriteableBitmap(
            new PixelSize(w, h),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Premul);

        using var fb = bmp.Lock();
        var rowBuf = new byte[w * 4];
        for (int y = 0; y < h; y++)
        {
            Array.Clear(rowBuf, 0, rowBuf.Length);
            string row = rows[y];
            for (int x = 0; x < w; x++)
            {
                int sx = flipX ? (w - 1 - x) : x;
                char ch = row[sx];
                if (ch != '.' && palette.TryGetValue(ch, out Color col))
                {
                    int i = x * 4;
                    rowBuf[i] = (byte)(col.B * col.A / 255);
                    rowBuf[i + 1] = (byte)(col.G * col.A / 255);
                    rowBuf[i + 2] = (byte)(col.R * col.A / 255);
                    rowBuf[i + 3] = col.A;
                }
            }
            Marshal.Copy(rowBuf, 0, IntPtr.Add(fb.Address, y * fb.RowBytes), rowBuf.Length);
        }

        return bmp;
    }

    private SolidColorBrush GetBrush(byte a, byte r, byte g, byte b)
    {
        byte qa = (byte)(a & 0xF8);
        uint key = ((uint)qa << 24) | ((uint)r << 16) | ((uint)g << 8) | b;
        if (!brushCache.TryGetValue(key, out var brush))
        {
            if (brushCache.Count > 512)
            {
                brushCache.Clear();
            }
            brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            brushCache[key] = brush;
        }
        return brush;
    }

    private void InitWorld() // инициализация мира com:fernarmagellan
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

        for (int i = 0; i < 150; i++)
        {
            float tx = rng.Next(60, WorldSize - 60);
            float ty = rng.Next(60, WorldSize - 60);
            if (Dist(tx, ty, px, py) < 110) continue;
            if (trees.Any(t => Dist(t.X, t.Y, tx, ty) < 38)) continue;
            trees.Add(new TreeProp(tx, ty, rng.Next(0, 2) == 0 ? 1.5f : 2.0f));
        }

        for (int i = 0; i < 85; i++)
        {
            mushrooms.Add(new MushroomProp(
                rng.Next(40, WorldSize - 40),
                rng.Next(40, WorldSize - 40),
                (float)(rng.NextDouble() * Math.PI * 2)));
        }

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

        camX = Math.Clamp(px - VW / 2f, 0, WorldSize - VW);
        camY = Math.Clamp(py - VH / 2f, 0, WorldSize - VH);
    }

    private void OnGameKeyDown(object? sender, KeyEventArgs e)
    {
        keysDown.Add(e.Key);

        if (e.Key == Key.Escape && !isGameOver)
        {
            isPaused = !isPaused;
            keysDown.Clear();
            mouseLeftDown = false;
            e.Handled = true;
            return;
        }

        if (isPaused || isGameOver)
        {
            if (e.Key == Key.R) InitWorld();
            if (e.Key == Key.M) Close();
            return;
        }

        if (e.Key is Key.D1 or Key.NumPad1) weapon = 0;
        else if (e.Key is Key.D2 or Key.NumPad2) weapon = 1;
        else if (e.Key is Key.D3 or Key.NumPad3) weapon = 2;
        else if (e.Key == Key.Space)
        {
            TryDash();
            e.Handled = true;
        }
        else if (e.Key == Key.Q) TryHeal();
        else if (e.Key == Key.E) TryNova();
    }

    private void OnGameKeyUp(object? sender, KeyEventArgs e)
    {
        keysDown.Remove(e.Key);
    }

    private (float wx, float wy) GetWorldMouse()
    {
        if (useVirtualMouse) return (camX + virtualMouseX, camY + virtualMouseY);
        float cw = MathF.Max(1f, (float)canvas.Bounds.Width);
        float ch = MathF.Max(1f, (float)canvas.Bounds.Height);
        float mx = (float)mouseClientPos.X * VW / cw;
        float my = (float)mouseClientPos.Y * VH / ch;
        return (camX + mx, camY + my);
    }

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
        if (potions <= 0 || (hp >= maxHp && armor >= maxArmor)) return;
        potions--;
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
            if (Dist(px, py, e.X, e.Y) < 85f)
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

        if (weapon == 0)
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

    private void UpdateGame(float dt) // основной цикл(таймеры, движения, границы карты)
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
            if (ix != 0 || iy != 0)
            {
                float len = MathF.Sqrt(ix * ix + iy * iy);
                moveX = (ix / len) * 105f * dt;
                moveY = (iy / len) * 105f * dt;
            }
        }

        px = Math.Clamp(px + moveX, 24, WorldSize - 24);
        py = Math.Clamp(py + moveY, 24, WorldSize - 24);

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

        if (mouseLeftDown && attackCd <= 0) PerformAttack();

        float targetCamX = Math.Clamp(px - VW / 2f, 0, WorldSize - VW);
        float targetCamY = Math.Clamp(py - VH / 2f, 0, WorldSize - VH);
        camX += (targetCamX - camX) * MathF.Min(1f, dt * 10f);
        camY += (targetCamY - camY) * MathF.Min(1f, dt * 10f);

        wave = 1 + kills / 8;
        float diffMult = settings.Difficulty == 0 ? 0.75f : (settings.Difficulty == 2 ? 1.35f : 1.0f);
        spawnTimer -= dt;
        int maxEnemies = Math.Min(26, 6 + wave * 2);
        if (spawnTimer <= 0 && enemies.Count < maxEnemies)
        {
            SpawnEnemy();
            spawnTimer = MathF.Max(0.55f, (2.2f - wave * 0.12f) / diffMult);
        }

        foreach (var f in fireflies)
        {
            f.Phase += dt * 2.2f;
            f.X += MathF.Cos(f.Phase) * f.Speed * dt;
            f.Y += MathF.Sin(f.Phase * 0.7f) * f.Speed * dt;
        }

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
                if (e.Kind == 2 && dist < 115f)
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

            e.X += e.KnockX * dt;
            e.Y += e.KnockY * dt;
            e.KnockX *= MathF.Pow(0.05f, dt);
            e.KnockY *= MathF.Pow(0.05f, dt);

            e.X = Math.Clamp(e.X, 20, WorldSize - 20);
            e.Y = Math.Clamp(e.Y, 20, WorldSize - 20);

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
                {
                    pickups.Add(new Pickup(e.X, e.Y, rng.NextDouble() < 0.6 ? 0 : 1));
                }
                enemies.RemoveAt(i);
            }
        }

        for (int i = projectiles.Count - 1; i >= 0; i--)
        {
            var p = projectiles[i];
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Life -= dt;

            if (p.Kind == 2 && rng.NextDouble() < 0.6)
            {
                SpawnParticles(p.X, p.Y, Color.FromRgb(199, 125, 255), 1, 15f);
            }

            bool remove = p.Life <= 0 || p.X < 0 || p.Y < 0 || p.X > WorldSize || p.Y > WorldSize;

            if (!remove)
            {
                foreach (var t in trees)
                {
                    if (Dist(p.X, p.Y, t.X, t.Y) < 9f)
                    {
                        if (p.Kind == 2) ExplodeOrb(p);
                        else SpawnParticles(p.X, p.Y, Color.FromRgb(200, 200, 180), 4, 30f);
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

        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            var pk = pickups[i];
            if (Dist(px, py, pk.X, pk.Y) < 16f)
            {
                if (pk.Kind == 0)
                {
                    potions++;
                    AddText(px, py - 12, "+1 Зелье", Color.FromRgb(255, 110, 120));
                }
                else
                {
                    armor = MathF.Min(maxArmor, armor + 15);
                    AddText(px, py - 12, "+15 Броня", Color.FromRgb(100, 220, 255));
                }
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

    private void ExplodeOrb(Projectile p)
    {
        AddShake(0.14f, 2.5f);
        SpawnParticles(p.X, p.Y, Color.FromRgb(199, 125, 255), 16, 95f);
        SpawnParticles(p.X, p.Y, Color.FromRgb(255, 183, 3), 10, 65f);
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
            0 => new Enemy { Kind = 0, X = ex, Y = ey, Hp = 30 * scale, MaxHp = 30 * scale, Speed = 42f, Radius = 7f, ContactDamage = 10f, XpReward = 15, DeathColor = Color.FromRgb(76, 224, 122) },
            1 => new Enemy { Kind = 1, X = ex, Y = ey, Hp = 42 * scale, MaxHp = 42 * scale, Speed = 64f, Radius = 7f, ContactDamage = 14f, XpReward = 22, DeathColor = Color.FromRgb(130, 180, 60) },
            2 => new Enemy { Kind = 2, X = ex, Y = ey, Hp = 36 * scale, MaxHp = 36 * scale, Speed = 48f, Radius = 7f, ContactDamage = 12f, XpReward = 26, DeathColor = Color.FromRgb(199, 125, 255), ShootCd = 1.2f },
            _ => new Enemy { Kind = 3, X = ex, Y = ey, Hp = 115 * scale, MaxHp = 115 * scale, Speed = 28f, Radius = 11f, ContactDamage = 24f, XpReward = 55, DeathColor = Color.FromRgb(160, 110, 60) }
        });
    }

    private void DamageEnemy(Enemy e, float dmg, bool crit)
    {
        e.Hp -= dmg;
        e.HitFlash = 0.12f;
        var col = crit ? Color.FromRgb(255, 215, 0) : Colors.White;
        AddText(e.X, e.Y - 10, crit ? $"{(int)dmg}!" : $"{(int)dmg}", col);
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
            AddText(px, py - 18, $"LEVEL {level}!", Color.FromRgb(255, 215, 0));
            SpawnParticles(px, py, Color.FromRgb(255, 215, 0), 22, 85f);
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

    private void RenderGame(DrawingContext context, Rect bounds)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        using (context.PushClip(new Rect(0, 0, bounds.Width, bounds.Height)))
        using (context.PushTransform(Matrix.CreateScale(bounds.Width / VW, bounds.Height / VH)))
        {
            float ox = -camX + (shakeTime > 0 ? (float)(rng.NextDouble() * 2 - 1) * shakePower : 0);
            float oy = -camY + (shakeTime > 0 ? (float)(rng.NextDouble() * 2 - 1) * shakePower : 0);

            context.FillRectangle(bgBrush, new Rect(0, 0, VW, VH));

            int startTx = Math.Max(0, (int)(camX / 16) - 1);
            int endTx = Math.Min(WorldSize / 16, (int)((camX + VW) / 16) + 2);
            int startTy = Math.Max(0, (int)(camY / 16) - 1);
            int endTy = Math.Min(WorldSize / 16, (int)((camY + VH) / 16) + 2);

            for (int ty = startTy; ty < endTy; ty++)
            {
                for (int tx = startTx; tx < endTx; tx++)
                {
                    int hash = ((tx * 73856093) ^ (ty * 19349663)) & 0xFF;
                    double sx = (int)(tx * 16 + ox);
                    double sy = (int)(ty * 16 + oy);

                    if ((hash & 7) == 0) context.FillRectangle(grassLightBrush, new Rect(sx + 2, sy + 4, 3, 2));
                    else if ((hash & 7) == 1) context.FillRectangle(grassDarkBrush, new Rect(sx + 6, sy + 8, 4, 2));
                    else if (hash == 42) context.FillRectangle(flowerCyanBrush, new Rect(sx + 7, sy + 7, 2, 2));
                    else if (hash == 99) context.FillRectangle(flowerGoldBrush, new Rect(sx + 5, sy + 9, 2, 2));
                }
            }

            foreach (var m in mushrooms)
            {
                float sx = m.X + ox, sy = m.Y + oy;
                if (sx < -20 || sy < -20 || sx > VW + 20 || sy > VH + 20) continue;
                byte glowA = (byte)Math.Clamp((int)(35 + 20 * MathF.Sin(elapsedTotal * 3f + m.Phase)), 10, 90);
                context.DrawEllipse(GetBrush(glowA, 0, 245, 212), null, new Point(sx, sy), 8, 6);
                DrawSprite(context, sprMushroom, sx - 4, sy - 6, 8, 8);
            }

            foreach (var pk in pickups)
            {
                float bob = MathF.Sin(elapsedTotal * 5f + pk.X) * 2f;
                var spr = pk.Kind == 0 ? sprPotion : sprArmor;
                DrawSprite(context, spr, pk.X + ox - 5, pk.Y + oy - 6 + bob, 10, 10);
            }

            var drawList = new List<(float y, Action draw)>();

            drawList.Add((py, () =>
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
            }));

            foreach (var e in enemies)
            {
                float sx = e.X + ox, sy = e.Y + oy;
                if (sx < -30 || sy < -30 || sx > VW + 30 || sy > VH + 30) continue;
                var enemy = e;
                drawList.Add((enemy.Y, () =>
                {
                    float ex = enemy.X + ox, ey = enemy.Y + oy;
                    context.DrawEllipse(enemyShadowBrush, null, new Point(ex, ey + 5.5), enemy.Radius, 2.5);

                    var spr = enemy.Kind switch
                    {
                        0 => sprSlime,
                        1 => sprGoblin,
                        2 => sprWisp,
                        _ => sprTreant
                    };
                    float w = enemy.Kind == 3 ? 22 : 13;
                    float h = enemy.Kind == 3 ? 25 : 13;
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
                }));
            }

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
                    context.DrawEllipse(treeShadowBrush, null, new Point(tx, ty + 1), w * 0.4, 4);
                    DrawSprite(context, sprTree, tx - w / 2f, ty - h + 4, w, h);
                }));
            }

            drawList.Sort((a, b) => a.y.CompareTo(b.y));
            foreach (var item in drawList) item.draw();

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
                    context.DrawEllipse(wispShotBrush, null, new Point(sx, sy), 3, 3);
                }
            }

            foreach (var pt in particles)
            {
                byte a = (byte)Math.Clamp((int)(pt.Life * 400), 20, 255);
                context.FillRectangle(GetBrush(a, pt.Color.R, pt.Color.G, pt.Color.B), new Rect(pt.X + ox - 1, pt.Y + oy - 1, 2, 2));
            }

            foreach (var f in fireflies)
            {
                float sx = f.X + ox, sy = f.Y + oy;
                if (sx < 0 || sy < 0 || sx > VW || sy > VH) continue;
                byte a = (byte)Math.Clamp((int)(120 + 110 * MathF.Sin(f.Phase * 2f)), 20, 240);
                context.FillRectangle(GetBrush(a, 180, 255, 170), new Rect(sx, sy, 2, 2));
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

            if (!hideHud) DrawHud(context);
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
        context.DrawRectangle(hudBgBrush, hudBorderPen, new Rect(6, 6, 132, 44));

        DrawBar(context, 12, 12, 120, 8, hp / maxHp, hpFillBrush, $"HP {(int)hp}/{(int)maxHp}");
        DrawBar(context, 12, 23, 120, 7, armor / maxArmor, armorFillBrush, $"ARM {(int)armor}/{(int)maxArmor}");
        DrawBar(context, 12, 33, 120, 6, (float)xp / xpToNext, xpFillBrush, $"LVL {level}");

        context.DrawRectangle(hudBgBrush, hudBorderPen, new Rect(VW - 116, 6, 110, 26));
        context.DrawText(MakeText($"ВОЛНА: {wave}", 7.5, lightGreenBrush), new Point(VW - 110, 9));
        context.DrawText(MakeText($"УБИТО: {kills}", 7.5, Brushes.White), new Point(VW - 110, 19));

        int bx = (VW - 252) / 2;
        int by = VH - 30;
        context.DrawRectangle(hudBgBrush, hudBorderPen, new Rect(bx, by, 252, 24));

        DrawSlot(context, bx + 4, by + 3, 44, "1:Меч", weapon == 0, 0f);
        DrawSlot(context, bx + 52, by + 3, 44, "2:Лук", weapon == 1, 0f);
        DrawSlot(context, bx + 100, by + 3, 48, "3:Посох", weapon == 2, 0f);
        DrawSlot(context, bx + 152, by + 3, 30, $"Q:{potions}", false, 0f);
        DrawSlot(context, bx + 186, by + 3, 30, "Spc", false, dashCd / 1.6f);
        DrawSlot(context, bx + 220, by + 3, 28, "E", false, novaCd / 6.0f);

        if (isPaused || isGameOver)
        {
            context.FillRectangle(overlayDimBrush, new Rect(0, 0, VW, VH));

            string title = isGameOver ? "ТЫ ПАЛ В ЛЕСУ" : "ПАУЗА";
            var titleFt = MakeText(title, 16, isGameOver ? deadTitleBrush : pauseTitleBrush);
            context.DrawText(titleFt, new Point((VW - titleFt.Width) / 2.0, VH / 2.0 - 42));

            var statsFt = MakeText($"Волна: {wave}  |  Уровень: {level}  |  Убито: {kills}", 8, Brushes.White);
            context.DrawText(statsFt, new Point((VW - statsFt.Width) / 2.0, VH / 2.0 - 12));

            string hint = isGameOver ? "[R] Начать заново   [M] В меню" : "[ESC] Продолжить   [R] Рестарт   [M] В меню";
            var hintFt = MakeText(hint, 8, lightGrayBrush);
            context.DrawText(hintFt, new Point((VW - hintFt.Width) / 2.0, VH / 2.0 + 12));
        }
    }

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

    private sealed class GameCanvas : Control
    {
        private readonly GameWindow owner;
        public GameCanvas(GameWindow owner) => this.owner = owner;
        public override void Render(DrawingContext context) => owner.RenderGame(context, Bounds);
    }

    private record TreeProp(float X, float Y, float Scale);
    private record MushroomProp(float X, float Y, float Phase);
    private record Pickup(float X, float Y, int Kind);

    private sealed class Firefly { public float X, Y, Phase, Speed; }
    private sealed class Enemy
    {
        public int Kind;
        public float X, Y, Hp, MaxHp, Speed, Radius, ContactDamage, HitFlash, KnockX, KnockY, ShootCd;
        public int XpReward;
        public Color DeathColor;
    }
    private sealed class Projectile
    {
        public float X, Y, Vx, Vy, Damage, Life, Radius;
        public bool FromPlayer, Crit;
        public int Kind;
    }
    private sealed class Particle { public float X, Y, Vx, Vy, Life; public Color Color; }
    private sealed class FloatingText { public float X, Y, Life; public string Text = ""; public Color Color; }
}
