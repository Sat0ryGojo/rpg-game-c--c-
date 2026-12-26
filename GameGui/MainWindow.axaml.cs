using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace GameGui;

public partial class MainWindow : Window
{
    private readonly GameSettings settings = new();
    private readonly IBrush normalBg = new SolidColorBrush(Color.FromArgb(135, 30, 35, 45));
    private readonly IBrush hoverBg = new SolidColorBrush(Color.FromArgb(200, 65, 130, 95));

    private readonly BgCanvas bgCanvas;
    private readonly List<(string Path, int EndMs)> bgFrames = new();
    private readonly Stopwatch bgClock = new();
    private int totalBgDurationMs;
    private int bgFrameIndex;
    private Bitmap? bgBitmap;
    private bool bgLoopRunning;
    private bool bgFramePending;
    private bool bgDisposed;

    public MainWindow()
    {
        InitializeComponent();
        BtnMultiplayer?.AddHandler(Avalonia.Input.InputElement.PointerPressedEvent, async (_, e) => { e.Handled = true; Console.WriteLine("[MP] CLICK"); try { var c = new System.Net.Sockets.TcpClient(); AppDomain.CurrentDomain.SetData("mp_client", c); await c.ConnectAsync("edu-humiliation.tun.ply.gg", 52097); await c.GetStream().WriteAsync(System.Text.Encoding.UTF8.GetBytes("JOIN\n")); await OpenGameWindow(); Console.WriteLine("[MP] CONNECTED"); Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (BtnMultiplayer?.Child is Avalonia.Controls.TextBlock tb) tb.Text = "ОНЛАЙН"; }); } catch (Exception ex) { Console.WriteLine("[MP] ERR: " + ex.Message); } }, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);

        bgCanvas = new BgCanvas(this);
        RenderOptions.SetBitmapInterpolationMode(bgCanvas, BitmapInterpolationMode.None);
        BgHost.Children.Add(bgCanvas);

        LoadBackground();
        SetupMenu();

        Opened += (_, _) =>
        {
            SetBackgroundFrame(0);
            StartBgLoop();
        };
        Closed += (_, _) =>
        {
            bgDisposed = true;
            StopBgLoop();
            ReleaseBackgroundFrame();
        };
    }

    private void LoadBackground()
    {
        var assetsDir = Path.Combine(AppContext.BaseDirectory, "Assets");
        if (!Directory.Exists(assetsDir))
        {
            return;
        }

        var framesDir = Path.Combine(assetsDir, "bg_frames");
        var delaysPath = Path.Combine(framesDir, "delays.txt");

        if (File.Exists(delaysPath))
        {
            int acc = 0;
            foreach (var line in File.ReadAllLines(delaysPath))
            {
                var parts = line.Split('|', 2);
                if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0]))
                {
                    continue;
                }

                var framePath = Path.Combine(framesDir, parts[0].Trim());
                if (!File.Exists(framePath))
                {
                    continue;
                }

                var delayMs = parts.Length == 2 && int.TryParse(parts[1].Trim(), out var parsed)
                    ? Math.Max(16, parsed)
                    : 30;

                acc += delayMs;
                bgFrames.Add((framePath, acc));
            }
            totalBgDurationMs = acc;
        }

        if (bgFrames.Count == 0)
        {
            var bgPath = Directory.EnumerateFiles(assetsDir, "menu_bg.*").FirstOrDefault();
            if (bgPath is not null && File.Exists(bgPath))
            {
                bgFrames.Add((bgPath, 100));
                totalBgDurationMs = 100;
            }
        }
    }

    private void StartBgLoop()
    {
        if (bgDisposed || bgLoopRunning || bgFrames.Count <= 1 || totalBgDurationMs <= 0)
        {
            return;
        }

        bgLoopRunning = true;
        bgClock.Start();
        RequestBgFrame();
    }

    private void StopBgLoop()
    {
        bgLoopRunning = false;
        bgClock.Stop();
    }

    private void RequestBgFrame()
    {
        if (bgFramePending) return;

        bgFramePending = true;
        RequestAnimationFrame(OnBgAnimationFrame);
    }

    private void OnBgAnimationFrame(TimeSpan _)
    {
        bgFramePending = false;
        if (bgDisposed || !bgLoopRunning)
        {
            return;
        }

        double t = bgClock.Elapsed.TotalMilliseconds % totalBgDurationMs;
        int nextIdx = bgFrames.Count - 1;
        for (int i = 0; i < bgFrames.Count; i++)
        {
            if (t < bgFrames[i].EndMs)
            {
                nextIdx = i;
                break;
            }
        }

        if (nextIdx != bgFrameIndex)
        {
            SetBackgroundFrame(nextIdx);
        }

        RequestBgFrame();
    }

    private void SetBackgroundFrame(int index)
    {
        if (bgFrames.Count == 0) return;

        var nextFrame = new Bitmap(bgFrames[index].Path);
        bgBitmap?.Dispose();
        bgBitmap = nextFrame;
        bgFrameIndex = index;
        bgCanvas.InvalidateVisual();
    }

    private void ReleaseBackgroundFrame()
    {
        bgBitmap?.Dispose();
        bgBitmap = null;
    }

    private void RenderBackground(DrawingContext context, Rect bounds)
    {
        if (bgBitmap is not { } bmp || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        context.DrawImage(
            bmp,
            new Rect(0, 0, bmp.PixelSize.Width, bmp.PixelSize.Height),
            new Rect(0, 0, bounds.Width, bounds.Height));
    }

    private void SetupMenu()
    {
        AttachHover(BtnPlay);
        AttachHover(BtnSettings);
        AttachHover(BtnExit);
        AttachHover(BtnMultiplayer);

        BtnPlay.PointerPressed += async (_, e) =>
        {
            if (e.GetCurrentPoint(BtnPlay).Properties.IsLeftButtonPressed)
            {
                await OpenGameWindow();
            }
        };

        BtnSettings.PointerPressed += async (_, e) =>
        {
            if (e.GetCurrentPoint(BtnSettings).Properties.IsLeftButtonPressed)
            {
                await OpenSettingsDialog();
            }
        };

        BtnExit.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(BtnExit).Properties.IsLeftButtonPressed)
            {
                Close();
            }
        };
    }

    private void AttachHover(Border btn)
    {
        btn.PointerEntered += (_, _) => btn.Background = hoverBg;
        btn.PointerExited += (_, _) => btn.Background = normalBg;
    }

    private async Task OpenGameWindow()
    {
        var game = new GameWindow(settings);
        var closed = new TaskCompletionSource();
        game.Closed += (_, _) => closed.TrySetResult();

        StopBgLoop();
        Hide();
        ReleaseBackgroundFrame();
        game.Show();
        await closed.Task;
        SetBackgroundFrame(bgFrameIndex);
        Show();
        StartBgLoop();
        Activate();
    }

    private async Task OpenSettingsDialog()
    {
        var cmbDiff = new ComboBox
        {
            Width = 280,
            ItemsSource = new[] { "Лёгкая", "Нормальная", "Хардкор" },
            SelectedIndex = settings.Difficulty
        };

        var cmbRes = new ComboBox
        {
            Width = 280,
            ItemsSource = new[] { "960 x 540", "1280 x 720", "На весь экран" },
            SelectedIndex = settings.ResolutionIndex
        };

        var btnSave = new Button
        {
            Content = "Сохранить",
            Width = 280,
            Height = 36,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = new SolidColorBrush(Color.FromRgb(46, 125, 91)),
            Foreground = Brushes.White,
            Cursor = new Cursor(StandardCursorType.Hand),
            Margin = new Thickness(0, 8, 0, 0)
        };

        var dlg = new Window
        {
            Title = "Настройки",
            Width = 340,
            Height = 330,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = new SolidColorBrush(Color.FromRgb(24, 30, 34)),
            Content = new StackPanel
            {
                Margin = new Thickness(24, 18),
                Spacing = 8,
                Children =
                {
                    new TextBlock { Text = "Сложность:", Foreground = Brushes.White, FontSize = 14 },
                    cmbDiff,
                    new TextBlock { Text = "Окно игры:", Foreground = Brushes.White, FontSize = 14, Margin = new Thickness(0, 8, 0, 0) },
                    cmbRes,
                    new TextBlock
                    {
                        Text = "WASD — ход | ЛКМ — атака | 1/2/3 — оружие\nSpace — рывок | Q — хил | E — волна | Esc — пауза\nG — спуск в пещеры | F — добыча\nB — стройка | колесо — выбор | ПКМ — поставить",
                        Foreground = Brushes.LightGray,
                        FontSize = 11.5,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 8, 0, 0)
                    },
                    btnSave
                }
            }
        };

        btnSave.Click += (_, _) =>
        {
            settings.Difficulty = Math.Max(0, cmbDiff.SelectedIndex);
            settings.ResolutionIndex = Math.Max(0, cmbRes.SelectedIndex);
            dlg.Close();
        };

        await dlg.ShowDialog(this);
    }

    private sealed class BgCanvas : Control
    {
        private readonly MainWindow owner;
        public BgCanvas(MainWindow owner) => this.owner = owner;
        public override void Render(DrawingContext context) => owner.RenderBackground(context, Bounds);
    }
}
