using System.Security.Cryptography;
using System.Text;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace Tacet;

internal static class Program
{
    /// <summary>Set by a second start: show the window, or quit (used by the installer).</summary>
    public static EventWaitHandle ShowSignal { get; private set; } = null!;
    public static EventWaitHandle QuitSignal { get; private set; } = null!;
    public static bool StartInTray { get; private set; }

    [STAThread]
    private static void Main(string[] args)
    {
        // One instance per data folder, so a test profile can run beside the real one.
        var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Settings.Folder.ToUpperInvariant())))[..16];
        using var mutex = new Mutex(true, $@"Local\Tacet-{id}", out var first);
        ShowSignal = new(false, EventResetMode.AutoReset, $@"Local\Tacet-{id}-show");
        QuitSignal = new(false, EventResetMode.AutoReset, $@"Local\Tacet-{id}-quit");
        var quit = args.Contains("--quit");
        if (!first)
        {
            Native.AllowSetForegroundWindow(-1);
            (quit ? QuitSignal : ShowSignal).Set();
            return;
        }
        if (quit) return;

        StartInTray = args.Contains("--tray");
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write(e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => Log.Write(e.Exception);
        _ = Native.SetCurrentProcessExplicitAppUserModelID("Arder1980.Tacet");
        Native.UseDarkMenus();

        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(p =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            _ = new App();
        });
    }
}
