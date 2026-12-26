using System;
using System.Collections.Generic;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using GameGui.Models;
using GameGui.Systems;
using GameGui.World;

namespace GameGui;

public sealed partial class GameWindow : Window
{
    private const int VW = 480;
    private const int VH = 270;
    private const int WorldSize = 1800;

    private const int INVENTORY_SIZE = 24;
    private const int INV_COLS = 6;
    private const int INV_ROWS = 4;
    private const int INV_SLOT_SIZE = 32;
    private const int INV_SLOT_GAP = 2;
    private const int INV_PANEL_X = 18;
    private const int INV_PANEL_Y = 46;
    private const int INV_PANEL_W = 214;
    private const int INV_PANEL_H = 166;
    private const int INV_GRID_X = 24;
    private const int INV_GRID_Y = 62;

    private const int CRAFT_PANEL_X = 240;
    private const int CRAFT_PANEL_Y = 46;
    private const int CRAFT_PANEL_W = 222;
    private const int CRAFT_PANEL_H = 166;
    private const int CRAFT_LIST_X = 246;
    private const int CRAFT_LIST_Y = 62;
    private const int CRAFT_ROW_W = 210;
    private const int CRAFT_ROW_H = 14;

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
    private int kills = 0, wave = 1, potions = 0;
    private int weapon = 0; // 0 = Меч, 1 = Лук, 2 = Посох
    private bool facingLeft;
    private float attackCd, dashCd, dashTimer, invulnTimer, novaCd, healFlash, hurtFlash;
    private float dashDirX, dashDirY;
    private float swingTimer, swingAngle;

    // Добыча и инструменты
    private float mineTimer;
    private float[] toolDurability = new float[6];
    private ItemId? activeTool = ItemId.AxeWooden;

    // Инвентарь и крафт
    private readonly List<InventorySlot> inventory = new();
    private bool inventoryOpen;
    private int selectedSlot;
    private int selectedRecipeIndex;
    private int hoveredRecipeIndex = -1;

    private bool isPaused;
    private bool isGameOver;
    private float elapsedTotal;
    private const float DayCycleSeconds = 120f;
    private const int MaxActiveEnemies = 6;
    private float dayTime;
    private float caveSpawnCooldown;
    private bool IsNight => dayTime >= 0.55f && dayTime < 0.95f;
    private float GetNightDarkness() => dayTime < 0.48f ? 0f : dayTime < 0.55f ? (dayTime - 0.48f) / 0.07f : dayTime < 0.95f ? 1f : (1f - dayTime) / 0.05f;

    // Мир и мобы
    private readonly List<Firefly> fireflies = new();
    private readonly List<Enemy> enemies = new();
    private readonly List<Projectile> projectiles = new();
    private readonly List<Particle> particles = new();
    private readonly List<FloatingText> texts = new();

    // Кэш кистей и шрифтов
    private readonly Dictionary<uint, SolidColorBrush> brushCache = new();
    private readonly SolidColorBrush bgBrush = new(Color.FromRgb(24, 52, 40));
    private readonly SolidColorBrush dirtBrush = new(Color.FromRgb(78, 56, 38));
    private readonly SolidColorBrush stoneTileBrush = new(Color.FromRgb(82, 86, 94));
    private readonly SolidColorBrush waterBrush = new(Color.FromRgb(26, 78, 128));
    private readonly SolidColorBrush sandBrush = new(Color.FromRgb(186, 162, 102));
    private readonly SolidColorBrush grassLightBrush = new(Color.FromRgb(32, 68, 50));
    private readonly SolidColorBrush grassDarkBrush = new(Color.FromRgb(19, 43, 33));
    private readonly SolidColorBrush pebbleBrush = new(Color.FromRgb(130, 134, 142));
    private readonly SolidColorBrush flowerCyanBrush = new(Color.FromRgb(114, 239, 221));
    private readonly SolidColorBrush flowerGoldBrush = new(Color.FromRgb(255, 209, 102));
    private readonly SolidColorBrush heroShadowBrush = new(Color.FromArgb(95, 0, 0, 0));
    private readonly SolidColorBrush enemyShadowBrush = new(Color.FromArgb(90, 0, 0, 0));
    private readonly SolidColorBrush treeShadowBrush = new(Color.FromArgb(80, 0, 0, 0));
    private readonly SolidColorBrush hitFlashBrush = new(Color.FromArgb(150, 255, 255, 255));
    private readonly SolidColorBrush hpBarBrush = new(Color.FromRgb(230, 57, 70));
    private readonly SolidColorBrush objHpBarBrush = new(Color.FromRgb(255, 196, 61));
    private readonly SolidColorBrush orbBrush = new(Color.FromRgb(199, 125, 255));
    private readonly SolidColorBrush orbOuterBrush = new(Color.FromArgb(160, 199, 125, 255));
    private readonly SolidColorBrush wispShotBrush = new(Color.FromRgb(255, 70, 180));
    private readonly SolidColorBrush hudBgBrush = new(Color.FromArgb(180, 14, 18, 22));
    private readonly SolidColorBrush overlayDimBrush = new(Color.FromArgb(175, 10, 12, 16));
    private readonly SolidColorBrush slotActiveBrush = new(Color.FromRgb(60, 145, 95));
    private readonly SolidColorBrush slotIdleBrush = new(Color.FromRgb(35, 42, 50));
    private readonly SolidColorBrush craftableRowBrush = new(Color.FromArgb(115, 45, 120, 68));
    private readonly SolidColorBrush cdOverlayBrush = new(Color.FromArgb(160, 0, 0, 0));
    private readonly SolidColorBrush hpFillBrush = new(Color.FromRgb(220, 55, 65));
    private readonly SolidColorBrush armorFillBrush = new(Color.FromRgb(0, 180, 216));
    private readonly SolidColorBrush xpFillBrush = new(Color.FromRgb(245, 190, 55));
    private readonly SolidColorBrush durFillBrush = new(Color.FromRgb(114, 239, 160));
    private readonly SolidColorBrush goldBrush = new(Color.FromRgb(255, 215, 0));
    private readonly SolidColorBrush lightGreenBrush = new(Color.FromRgb(144, 238, 144));
    private readonly SolidColorBrush lightGrayBrush = new(Color.FromRgb(211, 211, 211));
    private readonly SolidColorBrush pauseTitleBrush = new(Color.FromRgb(114, 239, 221));
    private readonly SolidColorBrush deadTitleBrush = new(Color.FromRgb(255, 85, 85));
    private readonly SolidColorBrush minimapPlayerBrush = new(Color.FromRgb(80, 255, 120));
    private readonly SolidColorBrush minimapEnemyBrush = new(Color.FromRgb(255, 70, 70));
    private readonly SolidColorBrush minimapTreeBrush = new(Color.FromRgb(140, 96, 56));
    private readonly SolidColorBrush minimapOreBrush = new(Color.FromRgb(165, 195, 220));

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

        Title = "RPG IGRA — Лесочек (Open World)";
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

        InitSprites();

        canvas = new GameCanvas(this) { Focusable = true };
        RenderOptions.SetBitmapInterpolationMode(canvas, BitmapInterpolationMode.None);
        Content = canvas;

        InitWorld();

        canvas.PointerMoved += (_, e) =>
        {
            mouseClientPos = e.GetPosition(canvas);
            if (inventoryOpen)
            {
                var (mx, my) = GetVirtualMouse();
                hoveredRecipeIndex = GetRecipeIndexAt(mx, my);
            }
        };
        canvas.PointerPressed += (_, e) =>
        {
            var pt = e.GetCurrentPoint(canvas);
            mouseClientPos = pt.Position;
            canvas.Focus();

            if (inventoryOpen)
            {
                var (mx, my) = GetVirtualMouse();
                HandleInventoryClick(mx, my, pt.Properties.IsRightButtonPressed);
                return;
            }

            if (isPaused || isGameOver) return;
            if (buildMode && pt.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed)
            {
                PlaceBlock();
                e.Handled = true;
            }
            if (pt.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonPressed)
                mouseLeftDown = true;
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
            if (isPaused || isGameOver || inventoryOpen) return;
            if (e.Delta.Y > 0 || e.Delta.Y < 0)
            {
                if (buildMode)
                {
                    int count = Blocks.BuildPalette.Length;
                    selectedBlock = (selectedBlock + (e.Delta.Y > 0 ? count - 1 : 1)) % count;
                }
                else
                {
                    weapon = (weapon + (e.Delta.Y > 0 ? 2 : 1)) % 3;
                }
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
            DisposeSprites();
        };
    }

    private SolidColorBrush GetBrush(byte a, byte r, byte g, byte b)
    {
        byte qa = (byte)(a & 0xF8);
        uint key = ((uint)qa << 24) | ((uint)r << 16) | ((uint)g << 8) | b;
        if (brushCache.TryGetValue(key, out var brush) == false)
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

    private SolidColorBrush GetTileBrush(ushort tileType) => tileType switch
    {
        1 => dirtBrush,
        2 => stoneTileBrush,
        3 => waterBrush,
        4 => sandBrush,
        _ => bgBrush
    };

    private void InitWorld()
    {
        underground = false;
        buildMode = false;
        selectedBlock = 0;
        px = 0f;
        py = 0f;
        maxHp = 100;
        hp = maxHp;
        maxArmor = 50;
        armor = maxArmor;
        level = 1;
        xp = 0;
        xpToNext = 60;
        kills = 0;
        wave = 1;
        elapsedTotal = 0f;
        dayTime = 0f;
        weapon = 0;
        attackCd = dashCd = dashTimer = invulnTimer = novaCd = swingTimer = healFlash = hurtFlash = mineTimer = 0f;
        isPaused = false;
        isGameOver = false;
        inventoryOpen = false;
        selectedSlot = 0;
        selectedRecipeIndex = 0;
        hoveredRecipeIndex = -1;

        fireflies.Clear();
        enemies.Clear();
        projectiles.Clear();
        particles.Clear();
        surfacePickups.Clear();
        cavePickups.Clear();
        texts.Clear();

        surface.Clear();
        caves.Clear();
        chunkManager.Update(px, py, VW, VH);

        // Стартовый инвентарь
        inventory.Clear();
        for (int i = 0; i < toolDurability.Length; i++) toolDurability[i] = 0f;
        AddToInventory(ItemId.AxeWooden, 1);
        AddToInventory(ItemId.PickaxeWooden, 1);
        AddToInventory(ItemId.Fiber, 5);
        AddToInventory(ItemId.Wood, 8);
        ResetToolDurabilityIfTool(ItemId.AxeWooden);
        ResetToolDurabilityIfTool(ItemId.PickaxeWooden);
        activeTool = ItemId.AxeWooden;

        for (int i = 0; i < 90; i++)
        {
            fireflies.Add(new Firefly
            {
                X = px + (float)(rng.NextDouble() * 560 - 280),
                Y = py + (float)(rng.NextDouble() * 380 - 190),
                Phase = (float)(rng.NextDouble() * Math.PI * 2),
                Speed = 8f + (float)rng.NextDouble() * 12f
            });
        }

        camX = px - VW / 2f;
        camY = py - VH / 2f;
        SyncChunkEnemies();
    }

    internal void AddToInventory(ItemId id, int count)
    {
        if (count <= 0) return;

        int remaining = count;
        for (int i = 0; i < inventory.Count && remaining > 0; i++)
        {
            var slot = inventory[i];
            if (slot.ItemId == id && slot.Count < 99)
            {
                int space = 99 - slot.Count;
                int add = Math.Min(space, remaining);
                inventory[i] = slot with { Count = slot.Count + add };
                remaining -= add;
            }
        }

        while (remaining > 0 && inventory.Count < INVENTORY_SIZE)
        {
            int add = Math.Min(99, remaining);
            inventory.Add(new InventorySlot(id, add));
            remaining -= add;
        }

        SyncPotionCount();
    }

    internal bool RemoveFromInventory(ItemId id, int count)
    {
        if (HasInInventory(id, count) == false) return false;

        int remaining = count;
        for (int i = inventory.Count - 1; i >= 0 && remaining > 0; i--)
        {
            var slot = inventory[i];
            if (slot.ItemId == id)
            {
                int take = Math.Min(slot.Count, remaining);
                int left = slot.Count - take;
                remaining -= take;
                if (left <= 0) inventory.RemoveAt(i);
                else inventory[i] = slot with { Count = left };
            }
        }

        if (selectedSlot >= inventory.Count && inventory.Count > 0)
            selectedSlot = inventory.Count - 1;

        SyncPotionCount();
        return true;
    }

    internal bool HasInInventory(ItemId id, int count) => CountInInventory(id) >= count;

    internal int CountInInventory(ItemId id)
    {
        int total = 0;
        for (int i = 0; i < inventory.Count; i++)
        {
            if (inventory[i].ItemId == id)
                total += inventory[i].Count;
        }
        return total;
    }

    internal void ResetToolDurabilityIfTool(ItemId id)
    {
        int idx = ItemDatabase.GetToolDurabilityIndex(id);
        if (idx >= 0 && idx < toolDurability.Length)
        {
            toolDurability[idx] = ItemDatabase.GetMaxDurability(id);
            activeTool = id;
        }
    }

    private void SyncPotionCount() => potions = CountInInventory(ItemId.PotionHP);

    private int GetBestSwordBonus()
    {
        int best = 0;
        for (int i = 0; i < inventory.Count; i++)
        {
            int bonus = ItemDatabase.GetSwordBonusDamage(inventory[i].ItemId);
            if (bonus > best) best = bonus;
        }
        return best;
    }

    private void EnsureValidActiveTool()
    {
        if (activeTool.HasValue && HasInInventory(activeTool.Value, 1))
            return;

        activeTool = null;
        for (int i = 0; i < inventory.Count; i++)
        {
            if (ItemDatabase.IsGatheringTool(inventory[i].ItemId))
            {
                activeTool = inventory[i].ItemId;
                break;
            }
        }
    }

    private void CycleActiveTool()
    {
        var tools = new List<ItemId>();
        for (int i = 0; i < inventory.Count; i++)
        {
            var id = inventory[i].ItemId;
            if (ItemDatabase.IsGatheringTool(id) && tools.Contains(id) == false)
                tools.Add(id);
        }

        if (tools.Count == 0)
        {
            activeTool = null;
            AddText(px, py - 14, "Нет инструмента", lightGrayBrush.Color);
            return;
        }

        int cur = activeTool.HasValue ? tools.IndexOf(activeTool.Value) : -1;
        activeTool = tools[(cur + 1) % tools.Count];
        AddText(px, py - 14, ItemDatabase.GetName(activeTool.Value), Color.FromRgb(180, 235, 255));
    }

    private int GetRecipeIndexAt(float mx, float my)
    {
        if (mx < CRAFT_LIST_X || mx > CRAFT_LIST_X + CRAFT_ROW_W) return -1;
        if (my < CRAFT_LIST_Y || my >= CRAFT_LIST_Y + CraftingSystem.Recipes.Count * CRAFT_ROW_H) return -1;
        return (int)((my - CRAFT_LIST_Y) / CRAFT_ROW_H);
    }

    private void HandleInventoryClick(float mx, float my, bool isRightClick)
    {
        // Сетка инвентаря 6x4
        for (int r = 0; r < INV_ROWS; r++)
        {
            for (int c = 0; c < INV_COLS; c++)
            {
                float sx = INV_GRID_X + c * (INV_SLOT_SIZE + INV_SLOT_GAP);
                float sy = INV_GRID_Y + r * (INV_SLOT_SIZE + INV_SLOT_GAP);
                if (mx >= sx && mx <= sx + INV_SLOT_SIZE && my >= sy && my <= sy + INV_SLOT_SIZE)
                {
                    int idx = r * INV_COLS + c;
                    selectedSlot = idx;
                    if (idx < inventory.Count)
                    {
                        var item = inventory[idx].ItemId;
                        if (ItemDatabase.IsGatheringTool(item))
                        {
                            activeTool = item;
                            AddText(px, py - 14, ItemDatabase.GetName(item), Color.FromRgb(180, 235, 255));
                        }
                        else if (isRightClick && item == ItemId.PotionHP)
                        {
                            TryHeal();
                        }
                    }
                    return;
                }
            }
        }

        // Список рецептов крафта
        int rIdx = GetRecipeIndexAt(mx, my);
        if (rIdx >= 0 && rIdx < CraftingSystem.Recipes.Count)
        {
            selectedRecipeIndex = rIdx;
            hoveredRecipeIndex = rIdx;
            TryCraftRecipe(rIdx);
        }
    }

    private void TryCraftRecipe(int index)
    {
        if (index < 0 || index >= CraftingSystem.Recipes.Count) return;
        var recipe = CraftingSystem.Recipes[index];
        if (CraftingSystem.Craft(this, recipe))
        {
            AddText(px, py - 16, $"+{recipe.ResultCount} {ItemDatabase.GetName(recipe.Result)}", Color.FromRgb(120, 255, 140));
            SpawnParticles(px, py, Color.FromRgb(120, 255, 140), 10, 45f);
        }
    }

    private void OnGameKeyDown(object? sender, KeyEventArgs e)
    {
        bool firstPress = keysDown.Add(e.Key);

        if (e.Key == Key.Escape && isGameOver == false)
        {
            if (inventoryOpen)
            {
                inventoryOpen = false;
                e.Handled = true;
                return;
            }
            isPaused = isPaused == false;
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

        if (e.Key is Key.I or Key.Tab)
        {
            inventoryOpen = inventoryOpen == false;
            keysDown.Clear();
            mouseLeftDown = false;
            hoveredRecipeIndex = -1;
            e.Handled = true;
            return;
        }

        if (inventoryOpen)
        {
            if (e.Key == Key.Up)
            {
                selectedRecipeIndex = (selectedRecipeIndex - 1 + CraftingSystem.Recipes.Count) % CraftingSystem.Recipes.Count;
                e.Handled = true;
            }
            else if (e.Key == Key.Down)
            {
                selectedRecipeIndex = (selectedRecipeIndex + 1) % CraftingSystem.Recipes.Count;
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                int target = hoveredRecipeIndex >= 0 ? hoveredRecipeIndex : selectedRecipeIndex;
                if (CraftingSystem.CanCraft(inventory, CraftingSystem.Recipes[target]))
                {
                    TryCraftRecipe(target);
                }
                else
                {
                    for (int i = 0; i < CraftingSystem.Recipes.Count; i++)
                    {
                        if (CraftingSystem.CanCraft(inventory, CraftingSystem.Recipes[i]))
                        {
                            selectedRecipeIndex = i;
                            TryCraftRecipe(i);
                            break;
                        }
                    }
                }
                e.Handled = true;
            }
            else if (e.Key == Key.Q)
            {
                TryHeal();
            }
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
        else if (e.Key == Key.F)
        {
            MineAtCursor();
            e.Handled = true;
        }
        else if (e.Key == Key.G && firstPress) ChangeLayer();
        else if (e.Key == Key.B && firstPress) buildMode = !buildMode;
        else if (e.Key == Key.T) CycleActiveTool();
        else if (e.Key == Key.N) { dayTime = IsNight ? 0f : 0.55f; AddText(px, py - 14, IsNight ? "НОЧЬ" : "ДЕНЬ", IsNight ? orbBrush.Color : goldBrush.Color); }
    }

    private void OnGameKeyUp(object? sender, KeyEventArgs e)
    {
        keysDown.Remove(e.Key);
    }

    private (float mx, float my) GetVirtualMouse()
    {
        if (useVirtualMouse) return (virtualMouseX, virtualMouseY);
        float cw = MathF.Max(1f, (float)canvas.Bounds.Width);
        float ch = MathF.Max(1f, (float)canvas.Bounds.Height);
        return ((float)mouseClientPos.X * VW / cw, (float)mouseClientPos.Y * VH / ch);
    }

    private (float wx, float wy) GetWorldMouse()
    {
        var (mx, my) = GetVirtualMouse();
        return (camX + mx, camY + my);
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
}
