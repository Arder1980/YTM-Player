using System.Security.Cryptography;
using System.Text;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace YtmPlayer;

internal static class Program
{
    /// <summary>Set by a second start: show the window, or quit (used by the installer).</summary>
    public static EventWaitHandle ShowSignal { get; private set; } = null!;
    public static EventWaitHandle QuitSignal { get; private set; } = null!;
    public static bool StartInTray { get; private set; }

    /// <summary>Version 1.0 was called Tacet: take over its settings and the signed-in profile.</summary>
    private static void MoveOldFolder()
    {
        var old = Path.Combine(Path.GetDirectoryName(Settings.Folder)!, "Tacet");
        if (Directory.Exists(Settings.Folder) || !Directory.Exists(Path.Combine(old, "WebView2"))) return;
        try { Directory.Move(old, Settings.Folder); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Write(e); }
    }

    [STAThread]
    private static void Main(string[] args)
    {
        // One instance per data folder, so a test profile can run beside the real one.
        var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Settings.Folder.ToUpperInvariant())))[..16];
        using var mutex = new Mutex(true, $@"Local\YtmPlayer-{id}", out var first);
        ShowSignal = new(false, EventResetMode.AutoReset, $@"Local\YtmPlayer-{id}-show");
        QuitSignal = new(false, EventResetMode.AutoReset, $@"Local\YtmPlayer-{id}-quit");
        var quit = args.Contains("--quit");
        if (!first)
        {
            Native.AllowSetForegroundWindow(-1);
            (quit ? QuitSignal : ShowSignal).Set();
            return;
        }
        if (quit) return;

        MoveOldFolder();
        StartInTray = args.Contains("--tray");
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write(e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => Log.Write(e.Exception);
        // Deliberately different from any shortcut: for an ID that it knows from a shortcut the taskbar shows
        // the shortcut's icon, and the ring would stand still.
        _ = Native.SetCurrentProcessExplicitAppUserModelID("Arder1980.YtmPlayer.Live");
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
