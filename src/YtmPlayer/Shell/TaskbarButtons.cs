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

    /// <summary>Called each time Windows creates the taskbar button (also after the window was hidden).</summary>
    public void Created()
    {
        try
        {
            _list ??= Native.CreateTaskbarList();
            var b = Buttons();
            var result = _list?.ThumbBarAddButtons(hwnd, (uint)b.Length, b) ?? -1;
            _added = result >= 0;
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
