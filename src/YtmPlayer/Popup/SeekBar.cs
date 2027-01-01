using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace YtmPlayer.Popup;

/// <summary>A thin line in the YouTube Music manner: it thickens and grows a handle under the pointer.</summary>
public sealed partial class SeekBar : Grid
{
    private readonly Border _track = new() { Background = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)) };
    private readonly Border _fill = new() { HorizontalAlignment = HorizontalAlignment.Left };
    private readonly Border _thumb = new()
    {
        Width = 12, Height = 12, CornerRadius = new(6), HorizontalAlignment = HorizontalAlignment.Left, Opacity = 0,
    };
    private bool _hover, _drag;
    private double _value;

    public SeekBar()
    {
        Height = 18;
        Background = new SolidColorBrush(Colors.Transparent); // the whole strip reacts, not only the line
        foreach (var b in new[] { _track, _fill, _thumb }) { b.VerticalAlignment = VerticalAlignment.Center; Children.Add(b); }
        Accent = Color.FromArgb(255, 255, 0, 51);
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.Hand);

        SizeChanged += (_, _) => Draw();
        PointerEntered += (_, _) => { _hover = true; Draw(); };
        PointerExited += (_, _) => { _hover = false; Draw(); };
        PointerPressed += (_, e) => { if (!IsSeekable) return; _drag = CapturePointer(e.Pointer); Move(e); e.Handled = true; };
        PointerMoved += (_, e) => { if (_drag) Move(e); };
        PointerReleased += (_, e) =>
        {
            if (!_drag) return;
            Move(e);
            _drag = false;
            ReleasePointerCapture(e.Pointer);
            Committed?.Invoke(_value);
            Draw();
            e.Handled = true;
        };
        PointerCaptureLost += (_, _) => { _drag = false; Draw(); };
        Draw();
    }

    /// <summary>Raised while dragging, with a value from 0 to 1.</summary>
    public event Action<double>? Changing;
    /// <summary>Raised once, when the pointer is released.</summary>
    public event Action<double>? Committed;

    public bool IsSeekable { get; set; } = true;
    public bool IsDragging => _drag;

    public Color Accent
    {
        set { _fill.Background = new SolidColorBrush(value); _thumb.Background = new SolidColorBrush(value); }
    }

    /// <summary>0 to 1. Ignored while the user holds the handle.</summary>
    public double Value
    {
        get => _value;
        set { if (_drag) return; _value = Math.Clamp(double.IsFinite(value) ? value : 0, 0, 1); Draw(); }
    }

    private void Move(PointerRoutedEventArgs e)
    {
        if (ActualWidth <= 0) return;
        _value = Math.Clamp(e.GetCurrentPoint(this).Position.X / ActualWidth, 0, 1);
        Draw();
        Changing?.Invoke(_value);
    }

    private void Draw()
    {
        var active = IsSeekable && (_hover || _drag);
        var h = active ? 4.0 : 2.0;
        _track.Height = _fill.Height = h;
        _track.CornerRadius = _fill.CornerRadius = new(h / 2);
        _fill.Width = ActualWidth * _value;
        _thumb.Opacity = active ? 1 : 0;
        _thumb.Margin = new(Math.Clamp(ActualWidth * _value - 6, 0, Math.Max(0, ActualWidth - 12)), 0, 0, 0);
    }
}
