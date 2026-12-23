using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace GameGui;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var cmdArgs = System.Environment.GetCommandLineArgs();
            var recIdx = System.Array.IndexOf(cmdArgs, "--record-bg");
            if (recIdx >= 0 && recIdx + 1 < cmdArgs.Length)
            {
                try
                {
                    var showHud = System.Array.IndexOf(cmdArgs, "--with-hud") >= 0;
                    var recorder = new GameWindow(new GameSettings());
                    recorder.RecordGameplayFrames(cmdArgs[recIdx + 1], showHud);
                    System.Environment.Exit(0);
                }
                catch (System.Exception ex)
                {
                    System.Console.Error.WriteLine(ex);
                    System.Environment.Exit(1);
                }
                return;
            }
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}