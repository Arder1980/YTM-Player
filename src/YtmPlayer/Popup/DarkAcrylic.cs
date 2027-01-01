using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace YtmPlayer.Popup;

/// <summary>
/// Dark acrylic that stays on. The built-in one turns solid in an inactive window, and the mini player is never active.
/// With transparency effects switched off in Windows it is a plain dark background.
/// </summary>
internal sealed partial class DarkAcrylic : SystemBackdrop
{
    private DesktopAcrylicController? _acrylic;

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop target, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(target, xamlRoot);
        _acrylic = new()
        {
            TintColor = Color.FromArgb(255, 18, 18, 18),
            TintOpacity = 0.35f,
            LuminosityOpacity = 0.62f,
            FallbackColor = Color.FromArgb(255, 24, 24, 24),
        };
        _acrylic.SetSystemBackdropConfiguration(new() { IsInputActive = true, Theme = SystemBackdropTheme.Dark });
        _acrylic.AddSystemBackdropTarget(target);
    }

    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop target)
    {
        base.OnTargetDisconnected(target);
        _acrylic?.RemoveSystemBackdropTarget(target);
        _acrylic?.Dispose();
        _acrylic = null;
    }
}