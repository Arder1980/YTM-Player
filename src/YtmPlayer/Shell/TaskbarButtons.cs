using System.Runtime.InteropServices;

namespace YtmPlayer.Shell;

/// <summary>Previous / play / next under the taskbar thumbnail of the main window.</summary>
internal sealed class TaskbarButtons(nint hwnd)
{
    public const int Previous = 101, Toggle = 102, Next = 103;
    public const int Clicked = 0x1800; // THBN_CLICKED

    private readonly Dictionary<string, nint> _icons = [];
    private Native.ITaskbarList3? _list;
    private bool _added, _playing, _enabled;
    private (int State, ulong Done) _bar;

    /// <summary>Called each time Windows creates the taskbar button (also after the window was hidden).</summary>
    public void Created()
    {
        try
        {
            _list ??= Native.CreateTaskbarList();
            var b = Buttons();
            var result = _list?.ThumbBarAddButtons(hwnd, (uint)b.Length, b) ?? -1;
            _added = result >= 0;
            ShowBar();
            if (!_added) Log.Write($"Taskbar buttons: 0x{result:x8}");
        }
        catch (COMException e) { Log.Write(e); }
    }

    public void Update(bool playing, bool enabled)
    {
        if (playing == _playing && enabled == _enabled) return;
        (_playing, _enabled) = (playing, enabled);
        if (!_added) return;
        var b = Buttons();
        _list!.ThumbBarUpdateButtons(hwnd, (uint)b.Length, b);
    }

    /// <summary>
    /// The song as a line along the taskbar button. Windows draws the icon of a pinned app from its shortcut, so the
    /// moving ring is not seen there. Red is meant for errors, but it is also the colour of this app; paused is yellow.
    /// </summary>
    public void Progress(Player.PlayerState s, bool enabled)
    {
        const ulong steps = 200;
        var bar = enabled && s is { HasTrack: true, Ad: false, Duration: > 0 }
            ? (s.Playing ? 4 : 8, (ulong)Math.Round(Math.Clamp(s.Position / s.Duration, 0, 1) * steps))
            : (0, 0ul);
        if (bar == _bar) return;
        _bar = bar;
        ShowBar();
    }

    private void ShowBar()
    {
        if (_list is null) return;
        try
        {
            if (_bar.State != 0) _list.SetProgressValue(hwnd, Math.Max(1, _bar.Done), 200);
            _list.SetProgressState(hwnd, _bar.State);
        }
        catch (COMException) { } // no button while the window is hidden
    }

    private Native.ThumbButton[] Buttons() =>
    [
        Button(Previous, "prev.ico", S.Previous),
        Button(Toggle, _playing ? "pause.ico" : "play.ico", _playing ? S.Pause : S.Play),
        Button(Next, "next.ico", S.Next),
    ];

    private Native.ThumbButton Button(uint id, string icon, string tip)
    {
        if (!_icons.TryGetValue(icon, out var h)) _icons[icon] = h = Native.LoadIcon(icon, Native.GetDpiForWindow(hwnd));
        return new() { dwMask = 2 | 4 | 8, iId = id, hIcon = h, szTip = tip, dwFlags = _enabled ? 0u : 1u };
    }
}
