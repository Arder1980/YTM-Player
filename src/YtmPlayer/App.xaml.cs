using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using YtmPlayer.Player;
using YtmPlayer.Popup;
using YtmPlayer.Shell;

namespace YtmPlayer;

/// <summary>Ties the parts together: the page, the mini player, the tray icon and the shortcuts.</summary>
public partial class App : Application
{
    private const int KeyToggle = 1, KeyPrevious = 2, KeyNext = 3, KeyPopup = 4;

    private MainWindow _main = null!;
    private PopupWindow _popup = null!;
    private TrayIcon _tray = null!;
    private TaskbarButtons _taskbar = null!;
    private ProgressIcon _progress = null!;
    private Native.SubclassProc _proc = null!; // kept alive for as long as Windows may call it
    private uint _taskbarCreated, _buttonCreated;
    private DispatcherQueueTimer _sleep = null!;
    private DateTime? _sleepAt;
    private bool _ready, _quitting;

    public static new App Current => (App)Application.Current;
    public Settings Settings { get; } = Settings.Load();
    public PlayerState State { get; private set; } = PlayerState.Empty;
    public bool SleepAfterTrack { get; private set; }
    public int SleepMinutes { get; private set; }

    public App()
    {
        InitializeComponent();
        S.Use(Settings.Language);
        UnhandledException += (_, e) => { Log.Write(e.Exception); e.Handled = _ready; }; // a failed start must end, not linger unseen
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown;
        _main = new MainWindow(Settings);
        _main.StateChanged += OnState;
        _popup = new PopupWindow(Settings);

        var hwnd = _main.Handle;
        _taskbarCreated = Native.RegisterWindowMessageW("TaskbarCreated");
        _buttonCreated = Native.RegisterWindowMessageW("TaskbarButtonCreated");
        _taskbar = new TaskbarButtons(hwnd);
        _proc = OnMessage;
        Native.SetWindowSubclass(hwnd, _proc, 1, 0);
        _tray = new TrayIcon(hwnd);
        _progress = new ProgressIcon(hwnd, _main.AppWindow, _tray);
        ApplyHotkeys();

        _sleep = DispatcherQueue.GetForCurrentThread().CreateTimer();
        _sleep.Interval = TimeSpan.FromSeconds(1);
        _sleep.Tick += (_, _) => { if (_sleepAt is { } t && DateTime.UtcNow >= t) { SetSleep(0); Send("pause"); } };

        ListenForSignals(DispatcherQueue.GetForCurrentThread());
        _ready = true;
        if (!Program.StartInTray) _main.Reveal();
    }

    private void ListenForSignals(DispatcherQueue queue) => new Thread(() =>
    {
        while (true)
        {
            var n = WaitHandle.WaitAny([Program.ShowSignal, Program.QuitSignal]);
            queue.TryEnqueue(() => { if (n == 0) _main.Reveal(); else Quit(); });
        }
    }) { IsBackground = true, Name = "Signals" }.Start();

    /// <summary>Sends a command to the page (see bridge.js).</summary>
    public void Send(string command, double? value = null) => _main.Send(command, value);

    public void ShowMain() => _main.Reveal();

    private void OnState(PlayerState s)
    {
        var old = State;
        State = s;

        if (SleepAfterTrack && old.HasTrack && s.HasTrack && !s.Ad && !old.Ad && !s.SameTrack(old))
        {
            SetSleep(0);
            Send("pause");
            return;
        }

        _popup.Update(s);
        _taskbar.Update(s.Playing, s.HasTrack);
        UpdateIcon();
        _tray.SetTip(s.HasTrack ? (s.Artist.Length > 0 ? $"{s.Title}\n{s.Artist}" : s.Title) : "YTM Player");
        if (Settings.PopupOnPlay && s.StartedSince(old) && !Native.FullScreenAppRunning()) _popup.Reveal();
    }

    public void UpdateIcon()
    {
        _progress.Update(State, Settings.IconProgress);
        _taskbar.Progress(State, Settings.IconProgress && TaskbarPin.IconIsFixed);
    }

    public void TogglePopup()
    {
        if (_popup.IsShown) _popup.Dismiss();
        else if (State.HasTrack) _popup.Reveal();
        else ShowMain();
    }

    /// <summary>0 turns the timer off; -1 means "after this song".</summary>
    public void SetSleep(int minutes)
    {
        SleepAfterTrack = minutes < 0;
        SleepMinutes = Math.Max(0, minutes);
        _sleepAt = minutes > 0 ? DateTime.UtcNow.AddMinutes(minutes) : null;
        if (minutes > 0) _sleep.Start(); else _sleep.Stop();
    }

    public void ApplyHotkeys()
    {
        var hwnd = _main.Handle;
        for (var id = KeyToggle; id <= KeyPopup; id++) Native.UnregisterHotKey(hwnd, id);
        if (!Settings.Hotkeys) return;
        const uint ctrlAlt = 1 | 2, noRepeat = 0x4000;
        foreach (var (id, key) in new[] { (KeyToggle, 0x24u), (KeyPrevious, 0x21u), (KeyNext, 0x22u), (KeyPopup, 0x2Du) })
            if (!Native.RegisterHotKey(hwnd, id, ctrlAlt | noRepeat, key)) Log.Write($"Shortcut {id} is taken by another program.");
    }

    public void HintAboutTray()
    {
        if (Settings.TrayHintShown) return;
        Settings.TrayHintShown = true;
        _tray.Balloon(S.HintTitle, S.Hint);
    }

    private nint OnMessage(nint hwnd, uint msg, nint w, nint l, nuint id, nuint data)
    {
        try
        {
            switch (msg)
            {
                case TrayIcon.Callback:
                    switch ((int)(l & 0xFFFF))
                    {
                        case Native.WM_LBUTTONUP: TogglePopup(); break;
                        case Native.WM_LBUTTONDBLCLK: _popup.Dismiss(); ShowMain(); break;
                        case Native.WM_RBUTTONUP: ShowTrayMenu(hwnd); break;
                    }
                    return 0;
                case Native.WM_HOTKEY:
                    if (w == KeyPopup) TogglePopup();
                    else Send(w == KeyToggle ? "toggle" : w == KeyPrevious ? "previous" : "next");
                    return 0;
                case Native.WM_COMMAND when ((w >> 16) & 0xFFFF) == TaskbarButtons.Clicked:
                    Send((int)(w & 0xFFFF) switch { TaskbarButtons.Previous => "previous", TaskbarButtons.Next => "next", _ => "toggle" });
                    return 0;
                case Native.WM_ENDSESSION when w != 0:
                    _main.RememberPlace();
                    Settings.Save();
                    break;
            }
            if (msg == _taskbarCreated) _tray.Restore();
            if (msg == _buttonCreated) _taskbar.Created();
        }
        catch (Exception e) { Log.Write(e); } // must not escape into Windows
        return Native.DefSubclassProc(hwnd, msg, w, l);
    }

    private void ShowTrayMenu(nint hwnd)
    {
        var s = State;
        var sleep = new TrayMenu().Item(S.SleepOff, () => SetSleep(0), SleepMinutes == 0 && !SleepAfterTrack);
        foreach (var m in MainWindow.SleepChoices) sleep.Item(S.Minutes(m), () => SetSleep(m), SleepMinutes == m);
        sleep.Item(S.SleepEnd, () => SetSleep(-1), SleepAfterTrack, enabled: s.HasTrack);

        new TrayMenu()
            .Item(S.Open, ShowMain, bold: true)
            .Item(S.ShowPopup, () => _popup.Reveal(), enabled: s.HasTrack)
            .Line()
            .Item(s.Playing ? S.Pause : S.Play, () => Send("toggle"), enabled: s.HasTrack)
            .Item(S.Previous, () => Send("previous"), enabled: s.HasTrack)
            .Item(S.Next, () => Send("next"), enabled: s.HasTrack)
            .Line()
            .Sub(S.Sleep, sleep)
            .Item(S.Autostart, () => Autostart.Enabled = !Autostart.Enabled, Autostart.Enabled)
            .Line()
            .Item(S.Quit, Quit)
            .Show(hwnd);
    }

    public void Quit()
    {
        if (_quitting) return;
        _quitting = true;
        _main.RememberPlace();
        Settings.Save();
        _tray.Dispose();
        _popup.Close();
        _main.Shut();
        Exit();
    }
}
