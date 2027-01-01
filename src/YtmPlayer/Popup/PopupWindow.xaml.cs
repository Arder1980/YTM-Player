using System.Diagnostics;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using YtmPlayer.Player;
using Windows.Graphics;
using Windows.UI;

namespace YtmPlayer.Popup;

/// <summary>
/// The mini player above the taskbar. It never takes the keyboard focus. Unpinned it slides away after a few
/// seconds; pinned it stays on top and can be dragged anywhere (a double click sends it back to the corner).
/// </summary>
public sealed partial class PopupWindow : Window
{
    private const int WidthDip = 420, HeightDip = 142, MarginDip = 12, SlideDip = 28;

    private readonly Settings _settings;
    private readonly nint _hwnd;
    private readonly Native.SubclassProc _proc; // kept alive for as long as Windows may call it
    private readonly DispatcherQueueTimer _hide;
    private PlayerState _state = PlayerState.Empty;
    private string _art = "";
    private bool _dragging, _leaving, _animating;
    private Native.Point _grab;
    private PointInt32 _origin;
    private readonly Stopwatch _clock = new();

    public PopupWindow(Settings settings)
    {
        _settings = settings;
        InitializeComponent();
        Title = "YTM Player";
        _hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);

        var p = OverlappedPresenter.Create();
        p.SetBorderAndTitleBar(true, false);
        p.IsResizable = p.IsMaximizable = p.IsMinimizable = false;
        p.IsAlwaysOnTop = true;
        AppWindow.SetPresenter(p);
        AppWindow.IsShownInSwitchers = false;
        var style = (long)Native.GetWindowLongPtr(_hwnd, Native.GWL_EXSTYLE);
        Native.SetWindowLongPtr(_hwnd, Native.GWL_EXSTYLE,
            (nint)(style | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_LAYERED));
        int round = 2, dark = 1;
        _ = Native.DwmSetWindowAttribute(_hwnd, 33, ref round, 4);
        Native.SetFrameColor(_hwnd, 0x262626);
        SystemBackdrop = new DarkAcrylic();
        _ = Native.DwmSetWindowAttribute(_hwnd, 20, ref dark, 4);

        _proc = (h, msg, w, l, _, _) => msg == Native.WM_MOUSEACTIVATE ? 3 /* MA_NOACTIVATE */ : Native.DefSubclassProc(h, msg, w, l);
        Native.SetWindowSubclass(_hwnd, _proc, 1, 0);

        ToolTipService.SetToolTip(PreviousButton, S.Previous);
        ToolTipService.SetToolTip(NextButton, S.Next);
        ToolTipService.SetToolTip(LikeButton, S.Like);
        ToolTipService.SetToolTip(DislikeButton, S.Dislike);
        ToolTipService.SetToolTip(MuteButton, S.Mute);
        ToolTipService.SetToolTip(CloseButton, S.Close);
        ToolTipService.SetToolTip(Cover, S.Open);
        ShowPin();

        ProgressLine.Changing += v => PositionText.Text = PlayerState.Time(v * _state.Duration);
        ProgressLine.Committed += v => App.Current.Send("seek", v * _state.Duration);
        VolumeBar.Accent = Colors.White;
        VolumeBar.Changing += v => App.Current.Send("volume", Math.Round(v * 100));

        _hide = DispatcherQueue.CreateTimer();
        _hide.IsRepeating = false;
        _hide.Tick += (_, _) => { if (!_settings.PopupPinned && !PointerInside() && !ProgressLine.IsDragging && !VolumeBar.IsDragging) Dismiss(); else Countdown(); };

        Root.PointerEntered += (_, _) => { if (_leaving) Reveal(); };
        Root.PointerExited += (_, _) => Countdown();
        Root.PointerPressed += OnPress;
        Root.DoubleTapped += (_, _) => { if (_settings.PopupPinned) ToCorner(); };
    }

    public bool IsShown => AppWindow.IsVisible && !_leaving;

    // ---- Content ----

    public void Update(PlayerState s)
    {
        _state = s;
        TitleText.Text = s.Ad ? S.Ad : s.HasTrack ? s.Title : S.Nothing;
        SubtitleText.Text = s.Ad ? "" : s.Subtitle;
        PlayButton.Content = s.Playing ? "\uF8AE" : "\uF5B0";
        ToolTipService.SetToolTip(PlayButton, s.Playing ? S.Pause : S.Play);
        LikeFilled.Visibility = s.Liked ? Visibility.Visible : Visibility.Collapsed;
        LikeOutline.Visibility = s.Liked ? Visibility.Collapsed : Visibility.Visible;
        DislikeFilled.Visibility = s.Disliked ? Visibility.Visible : Visibility.Collapsed;
        DislikeOutline.Visibility = s.Disliked ? Visibility.Collapsed : Visibility.Visible;
        MuteButton.Content = s.Muted || s.Volume == 0 ? "\uE74F" : "\uE767";
        VolumeBar.Value = s.Muted ? 0 : s.Volume / 100.0;
        ProgressLine.IsSeekable = s is { Ad: false, Duration: > 0 };
        ProgressLine.Value = s.Duration > 0 ? s.Position / s.Duration : 0;
        if (!ProgressLine.IsDragging) PositionText.Text = PlayerState.Time(s.Position);
        DurationText.Text = PlayerState.Time(s.Duration);
        foreach (var b in new[] { PreviousButton, PlayButton, NextButton, LikeButton, DislikeButton }) b.IsEnabled = s.HasTrack;
        if (s.Art != _art) _ = LoadCoverAsync(s.Art);
    }

    private async Task LoadCoverAsync(string url)
    {
        _art = url;
        var art = url.Length > 0 ? await CoverArt.LoadAsync(url) : null;
        if (_art != url) return; // a newer song overtook this download
        CoverBrush.ImageSource = art?.Image;
        TintStop.Color = (art?.Tint ?? CoverArt.DefaultTint) with { A = 150 }; // the blurred desktop shows through
    }

    // ---- Coming and going ----

    private double Scale => Native.GetDpiForWindow(_hwnd) / 96.0;

    private RectInt32 Corner()
    {
        var area = DisplayArea.Primary.WorkArea;
        if (!AppWindow.IsVisible) AppWindow.Move(new(area.X + area.Width / 2, area.Y + area.Height / 2)); // take that screen's DPI
        var s = Scale;
        int w = (int)(WidthDip * s), h = (int)(HeightDip * s), m = (int)(MarginDip * s);
        return new(area.X + area.Width - w - m, area.Y + area.Height - h - m, w, h);
    }

    private RectInt32 Place()
    {
        var r = Corner();
        if (_settings is not { PopupPinned: true, PopupX: { } x, PopupY: { } y }) return r;
        var area = DisplayArea.GetFromPoint(new(x, y), DisplayAreaFallback.Nearest).WorkArea;
        r.X = Math.Clamp(x, area.X, Math.Max(area.X, area.X + area.Width - r.Width));
        r.Y = Math.Clamp(y, area.Y, Math.Max(area.Y, area.Y + area.Height - r.Height));
        return r;
    }

    public void Reveal()
    {
        Countdown();
        if (IsShown) return;
        var fresh = !AppWindow.IsVisible;
        _leaving = false;
        if (fresh)
        {
            var place = Place();
            AppWindow.MoveAndResize(place);
            _origin = new(place.X, place.Y);
            Native.SetLayeredWindowAttributes(_hwnd, 0, 0, 2);
            AppWindow.Show(false);
        }
        Animate();
    }

    public void Dismiss()
    {
        _hide.Stop();
        if (!IsShown) return;
        _origin = AppWindow.Position;
        _leaving = true;
        Animate();
    }

    private void Countdown()
    {
        _hide.Stop();
        if (_settings.PopupPinned) return;
        _hide.Interval = TimeSpan.FromSeconds(Math.Clamp(_settings.PopupSeconds, 2, 120));
        _hide.Start();
    }

    /// <summary>Asks Windows, because a pointer that jumps away does not always report leaving.</summary>
    private bool PointerInside()
    {
        Native.GetCursorPos(out var p);
        var (at, size) = (AppWindow.Position, AppWindow.Size);
        return p.X >= at.X && p.Y >= at.Y && p.X < at.X + size.Width && p.Y < at.Y + size.Height;
    }

    private void Animate()
    {
        _clock.Restart();
        if (_animating) return;
        _animating = true;
        CompositionTarget.Rendering += OnFrame;
    }

    private void OnFrame(object? sender, object e)
    {
        var t = Math.Min(1, _clock.Elapsed.TotalMilliseconds / (_leaving ? 160 : 260));
        var eased = 1 - Math.Pow(1 - t, 3);
        var shown = _leaving ? 1 - eased : eased;
        AppWindow.Move(new(_origin.X, _origin.Y + (int)((1 - shown) * SlideDip * Scale)));
        Native.SetLayeredWindowAttributes(_hwnd, 0, (byte)(255 * shown), 2);
        if (t < 1) return;
        CompositionTarget.Rendering -= OnFrame;
        _animating = false;
        if (!_leaving) return;
        AppWindow.Hide();
        _leaving = false;
    }

    // ---- Pin and drag ----

    private void ShowPin()
    {
        PinStuck.Visibility = _settings.PopupPinned ? Visibility.Visible : Visibility.Collapsed;
        PinLoose.Visibility = _settings.PopupPinned ? Visibility.Collapsed : Visibility.Visible;
        ToolTipService.SetToolTip(PinButton, _settings.PopupPinned ? S.Unpin : S.Pin);
    }

    private void OnPin(object sender, RoutedEventArgs e)
    {
        _settings.PopupPinned = !_settings.PopupPinned;
        ShowPin();
        if (!_settings.PopupPinned) ToCorner();
        _settings.Save();
        Countdown();
    }

    private void ToCorner()
    {
        CompositionTarget.Rendering -= OnDrag; // a double click ends with the button still down
        _dragging = false;
        _settings.PopupX = _settings.PopupY = null;
        _settings.Save();
        AppWindow.MoveAndResize(Corner());
    }

    // Follows the real pointer frame by frame: pointer events get lost when the window moves under them.
    private void OnPress(object sender, PointerRoutedEventArgs e)
    {
        if (!_settings.PopupPinned || _animating || _dragging || !e.GetCurrentPoint(Root).Properties.IsLeftButtonPressed) return;
        Native.GetCursorPos(out _grab);
        _origin = AppWindow.Position;
        _dragging = true;
        CompositionTarget.Rendering += OnDrag;
    }

    private void OnDrag(object? sender, object e)
    {
        var held = Native.GetAsyncKeyState(Native.GetSystemMetrics(23 /* SM_SWAPBUTTON */) != 0 ? 2 : 1) < 0;
        if (held)
        {
            Native.GetCursorPos(out var p);
            AppWindow.Move(new(_origin.X + p.X - _grab.X, _origin.Y + p.Y - _grab.Y));
            return;
        }
        CompositionTarget.Rendering -= OnDrag;
        _dragging = false;
        var at = AppWindow.Position;
        if (at.X == _origin.X && at.Y == _origin.Y) return;
        // Another screen can have another scale.
        AppWindow.Resize(new((int)(WidthDip * Scale), (int)(HeightDip * Scale)));
        (_settings.PopupX, _settings.PopupY) = (at.X, at.Y);
        _settings.Save();
    }

    // ---- Buttons ----

    private void OnClose(object sender, RoutedEventArgs e) => Dismiss();
    private void OnCover(object sender, TappedRoutedEventArgs e) => App.Current.ShowMain();
    private void OnPrevious(object sender, RoutedEventArgs e) => App.Current.Send("previous");
    private void OnPlay(object sender, RoutedEventArgs e) => App.Current.Send("toggle");
    private void OnNext(object sender, RoutedEventArgs e) => App.Current.Send("next");
    private void OnLike(object sender, RoutedEventArgs e) => App.Current.Send("like");
    private void OnDislike(object sender, RoutedEventArgs e) => App.Current.Send("dislike");
    private void OnMute(object sender, RoutedEventArgs e) => App.Current.Send("mute");
}
