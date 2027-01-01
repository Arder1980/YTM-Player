namespace YtmPlayer.Shell;

/// <summary>The notification-area icon. Messages arrive through the main window's subclass.</summary>
internal sealed class TrayIcon : IDisposable
{
    public const int Callback = Native.WM_APP + 1;
    private const uint Add = 0, Modify = 1, Delete = 2, FlagMessage = 1, FlagIcon = 2, FlagTip = 4, FlagInfo = 0x10, FlagShowTip = 0x80;

    private readonly nint _hwnd;
    private nint _icon;
    private string _tip = "YTM Player";

    public TrayIcon(nint hwnd)
    {
        _hwnd = hwnd;
        _icon = Native.LoadIcon("App.ico", Native.GetDpiForWindow(hwnd));
        Restore();
    }

    private Native.NotifyIconData Data(uint flags) => new()
    {
        cbSize = System.Runtime.InteropServices.Marshal.SizeOf<Native.NotifyIconData>(),
        hWnd = _hwnd,
        uID = 1,
        uFlags = flags,
        uCallbackMessage = Callback,
        hIcon = _icon,
        szTip = _tip,
        szInfo = "",
        szInfoTitle = "",
    };

    /// <summary>Adds the icon; called again when Explorer restarts.</summary>
    public void Restore()
    {
        var d = Data(FlagMessage | FlagIcon | FlagTip | FlagShowTip);
        if (!Native.Shell_NotifyIconW(Add, ref d)) Native.Shell_NotifyIconW(Modify, ref d);
    }

    /// <summary>Shows another icon and takes ownership of it.</summary>
    public void SetIcon(nint icon)
    {
        var old = _icon;
        _icon = icon;
        var d = Data(FlagIcon);
        Native.Shell_NotifyIconW(Modify, ref d);
        if (old != 0) Native.DestroyIcon(old);
    }

    public void SetTip(string tip)
    {
        tip = tip.Length > 127 ? tip[..126] + "…" : tip;
        if (tip == _tip) return;
        _tip = tip;
        var d = Data(FlagTip | FlagShowTip);
        Native.Shell_NotifyIconW(Modify, ref d);
    }

    public void Balloon(string title, string text)
    {
        var d = Data(FlagInfo);
        d.szInfoTitle = title;
        d.szInfo = text;
        d.dwInfoFlags = 0x10; // no sound
        Native.Shell_NotifyIconW(Modify, ref d);
    }

    public void Dispose()
    {
        var d = Data(0);
        Native.Shell_NotifyIconW(Delete, ref d);
        if (_icon != 0) Native.DestroyIcon(_icon);
        _icon = 0;
    }
}

/// <summary>A native context menu at the mouse pointer.</summary>
internal sealed class TrayMenu
{
    private readonly List<(string? Text, Action? Run, bool Checked, bool Bold, bool Enabled, TrayMenu? Sub)> _items = [];

    public TrayMenu Item(string text, Action run, bool isChecked = false, bool bold = false, bool enabled = true)
    { _items.Add((text, run, isChecked, bold, enabled, null)); return this; }
    public TrayMenu Sub(string text, TrayMenu sub) { _items.Add((text, null, false, false, true, sub)); return this; }
    public TrayMenu Line() { _items.Add((null, null, false, false, true, null)); return this; }

    private nint Build(List<Action> actions)
    {
        var menu = Native.CreatePopupMenu();
        foreach (var i in _items)
        {
            if (i.Text is null) { Native.AppendMenuW(menu, 0x800, 0, null); continue; }
            var text = i.Text.Replace("&", "&&");
            if (i.Sub is not null) { Native.AppendMenuW(menu, 0x10, (nuint)i.Sub.Build(actions), text); continue; }
            actions.Add(i.Run!);
            Native.AppendMenuW(menu, (i.Checked ? 8u : 0) | (i.Enabled ? 0u : 1), (nuint)actions.Count, text);
            if (i.Bold) Native.SetMenuDefaultItem(menu, (uint)actions.Count, 0);
        }
        return menu;
    }

    public void Show(nint hwnd)
    {
        var actions = new List<Action>();
        var menu = Build(actions);
        Native.GetCursorPos(out var p);
        Native.SetForegroundWindow(hwnd); // otherwise the menu would not close on a click elsewhere
        var id = Native.TrackPopupMenuEx(menu, 0x0100 | 0x0080 | 0x0002, p.X, p.Y, hwnd, 0);
        Native.PostMessageW(hwnd, 0, 0, 0);
        Native.DestroyMenu(menu);
        if (id > 0 && id <= actions.Count) actions[(int)id - 1]();
    }
}
