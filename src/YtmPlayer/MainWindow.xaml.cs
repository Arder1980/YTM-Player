using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using YtmPlayer.Player;
using Windows.Graphics;
using Windows.UI;

namespace YtmPlayer;

/// <summary>YouTube Music under our own title bar. Closing only hides it; the music goes on.</summary>
public sealed partial class MainWindow : Window
{
    private const string Home = "https://music.youtube.com/";
    public static readonly int[] SleepChoices = [15, 30, 45, 60, 90];

    private readonly Settings _settings;
    private WebView2? _web;
    private bool _placed;

    public MainWindow(Settings settings)
    {
        _settings = settings;
        InitializeComponent();
        Title = "YTM Player";
        Handle = WinRT.Interop.WindowNative.GetWindowHandle(this);

        ExtendsContentIntoTitleBar = true;
        Native.SetFrameColor(Handle, 0x212121); // as the title bar
        SetTitleBar(DragArea);
        var bar = AppWindow.TitleBar;
        bar.PreferredHeightOption = TitleBarHeightOption.Tall;
        bar.ButtonBackgroundColor = bar.ButtonInactiveBackgroundColor = Colors.Transparent;
        bar.ButtonForegroundColor = bar.ButtonHoverForegroundColor = bar.ButtonPressedForegroundColor = Colors.White;
        bar.ButtonInactiveForegroundColor = Color.FromArgb(255, 120, 120, 120);
        bar.ButtonHoverBackgroundColor = Color.FromArgb(26, 255, 255, 255);
        bar.ButtonPressedBackgroundColor = Color.FromArgb(51, 255, 255, 255);
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "App.ico"));
        Mark.Source = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", "App.png"))) { DecodePixelWidth = 48 };

        ToolTipService.SetToolTip(BackButton, S.Back);
        ToolTipService.SetToolTip(ReloadButton, S.Reload);
        ToolTipService.SetToolTip(PopupButton, S.ShowPopup);
        ToolTipService.SetToolTip(MenuButton, S.Menu);
        ProblemTitle.Text = S.Offline;
        ProblemText.Text = S.OfflineHelp;
        RetryButton.Content = S.Retry;

        Root.Loaded += (_, _) => FitCaptionButtons();
        AppWindow.Changed += (_, e) => { if (e.DidSizeChange) FitCaptionButtons(); };
        AppWindow.Closing += (_, e) =>
        {
            e.Cancel = true;
            RememberPlace();
            _settings.Save();
            AppWindow.Hide();
            App.Current.HintAboutTray();
        };
    }

    public nint Handle { get; }
    public event Action<PlayerState>? StateChanged;

    // ---- Window ----

    public void Reveal()
    {
        if (!_placed) { _placed = true; RestorePlace(); }
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } p) p.Restore();
        AppWindow.Show();
        Activate();
        Native.SetForegroundWindow(Handle);
        if (_web is null) _ = StartWebAsync();
    }

    private void FitCaptionButtons()
    {
        if (Root.XamlRoot is { RasterizationScale: > 0 } x)
            CaptionSpace.Width = new(Math.Max(148, AppWindow.TitleBar.RightInset / x.RasterizationScale)); // the inset is sometimes reported as 0
    }

    private void RestorePlace()
    {
        var scale = Native.GetDpiForWindow(Handle) / 96.0;
        if (AppWindow.Presenter is OverlappedPresenter p)
        {
            p.PreferredMinimumWidth = (int)(520 * scale);
            p.PreferredMinimumHeight = (int)(400 * scale);
        }

        if (_settings is { X: { } x, Y: { } y, Width: > 200, Height: > 200 })
        {
            var rect = new RectInt32(x, y, _settings.Width, _settings.Height);
            var area = DisplayArea.GetFromRect(rect, DisplayAreaFallback.Nearest).WorkArea;
            rect.Width = Math.Min(rect.Width, area.Width);
            rect.Height = Math.Min(rect.Height, area.Height);
            rect.X = Math.Clamp(rect.X, area.X, area.X + area.Width - rect.Width);
            rect.Y = Math.Clamp(rect.Y, area.Y, area.Y + area.Height - rect.Height);
            AppWindow.MoveAndResize(rect);
        }
        else
        {
            var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
            int w = Math.Min((int)(1280 * scale), area.Width * 9 / 10), h = Math.Min((int)(820 * scale), area.Height * 9 / 10);
            AppWindow.MoveAndResize(new(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h));
        }
        if (_settings.Maximized && AppWindow.Presenter is OverlappedPresenter o) o.Maximize();
    }

    public void RememberPlace()
    {
        if (!_placed || AppWindow.Presenter is not OverlappedPresenter p) return;
        if (p.State == OverlappedPresenterState.Minimized) return;
        _settings.Maximized = p.State == OverlappedPresenterState.Maximized;
        if (_settings.Maximized) return;
        (_settings.X, _settings.Y) = (AppWindow.Position.X, AppWindow.Position.Y);
        (_settings.Width, _settings.Height) = (AppWindow.Size.Width, AppWindow.Size.Height);
    }

    public void Shut()
    {
        _web?.Close();
        _web = null;
        Close();
    }

    // ---- The page ----

    private async Task StartWebAsync()
    {
        var web = _web = new WebView2 { DefaultBackgroundColor = Color.FromArgb(255, 3, 3, 3), Opacity = 0 };
        Host.Children.Add(web);
        Ring.IsActive = true;
        Problem.Visibility = Visibility.Collapsed;
        try
        {
            var options = new CoreWebView2EnvironmentOptions
            {
                // The next song has to start also while the window is hidden.
                AdditionalBrowserArguments = "--autoplay-policy=no-user-gesture-required --disable-background-timer-throttling "
                    + "--disable-renderer-backgrounding --disable-backgrounding-occluded-windows",
            };
            var env = await CoreWebView2Environment.CreateWithOptionsAsync(null, Path.Combine(Settings.Folder, "WebView2"), options);
            await web.EnsureCoreWebView2Async(env);
        }
        catch (Exception e)
        {
            Log.Write(e);
            _web = null;
            Host.Children.Remove(web);
            ShowProblem(S.Offline, S.NoWebView);
            return;
        }

        var core = web.CoreWebView2;
        core.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Dark;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.HistoryChanged += (_, _) => BackButton.IsEnabled = core.CanGoBack;
        core.NewWindowRequested += OnNewWindow;
        core.NavigationStarting += (_, e) => { if (!e.IsRedirected) Publish(PlayerState.Empty); };
        core.DOMContentLoaded += (_, _) => { Ring.IsActive = false; if (Problem.Visibility == Visibility.Collapsed) web.Opacity = 1; };
        core.NavigationCompleted += (_, e) =>
        {
            Ring.IsActive = false;
            if (e.IsSuccess) { Problem.Visibility = Visibility.Collapsed; web.Opacity = 1; }
            else if (e.WebErrorStatus is not (CoreWebView2WebErrorStatus.OperationCanceled or CoreWebView2WebErrorStatus.Unknown or CoreWebView2WebErrorStatus.ConnectionAborted))
            {
                web.Opacity = 0;
                ShowProblem(S.Offline, S.OfflineHelp);
            }
        };
        core.WebMessageReceived += (_, e) =>
        {
            // Only YouTube Music itself may tell us what is playing.
            if (Uri.TryCreate(e.Source, UriKind.Absolute, out var u) && u is { Scheme: "https", Host: "music.youtube.com" }
                && PlayerState.Parse(e.WebMessageAsJson) is { } s) Publish(s);
        };
        core.ProcessFailed += (_, e) =>
        {
            Log.Write($"WebView2 process failed: {e.ProcessFailedKind}");
            if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) core.Reload();
            else if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
            {
                Publish(PlayerState.Empty);
                Host.Children.Remove(web);
                _web = null;
                ShowProblem(S.Offline, S.OfflineHelp);
            }
        };

        using (var script = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("bridge.js")!))
            await core.AddScriptToExecuteOnDocumentCreatedAsync(await script.ReadToEndAsync());
        core.Navigate(Home);
    }

    private void ShowProblem(string title, string text)
    {
        Ring.IsActive = false;
        (ProblemTitle.Text, ProblemText.Text) = (title, text);
        Problem.Visibility = Visibility.Visible;
    }

    private void OnNewWindow(CoreWebView2 core, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var u) || u.Scheme is not ("https" or "http")) return;
        if (u.Host is "music.youtube.com" or "accounts.google.com") core.Navigate(e.Uri);
        else _ = Windows.System.Launcher.LaunchUriAsync(u); // everything else belongs in the normal browser
    }

    private void Publish(PlayerState s)
    {
        Title = s.HasTrack ? s.Title + (s.Artist.Length > 0 ? " • " + s.Artist : "") : "YTM Player";
        Caption.Text = Title;
        StateChanged?.Invoke(s);
    }

    public async void Send(string command, double? value)
    {
        if (_web?.CoreWebView2 is not { } core) return;
        var arg = value?.ToString("R", CultureInfo.InvariantCulture) ?? "undefined";
        try { await core.ExecuteScriptAsync($"window.__ytmPlayer?.cmd({JsonSerializer.Serialize(command)}, {arg})"); }
        catch (Exception e) { Log.Write(e); }
    }

    // ---- Title bar ----

    private void OnBack(object sender, RoutedEventArgs e) { if (_web?.CoreWebView2 is { CanGoBack: true } c) c.GoBack(); }

    private void OnReload(object sender, RoutedEventArgs e)
    {
        if (_web?.CoreWebView2 is { } c)
        {
            Problem.Visibility = Visibility.Collapsed;
            Ring.IsActive = true;
            if (c.Source.StartsWith("http", StringComparison.Ordinal)) c.Reload(); else c.Navigate(Home);
        }
        else if (_web is null) _ = StartWebAsync();
    }

    private void OnPopup(object sender, RoutedEventArgs e) => App.Current.TogglePopup();

    private void OnMenu(object sender, RoutedEventArgs e)
    {
        var app = App.Current;
        var menu = new MenuFlyout();

        menu.Items.Add(Toggle(S.Autostart, Autostart.Enabled, on => Autostart.Enabled = on));
        menu.Items.Add(Toggle(S.PopupOnPlay, _settings.PopupOnPlay, on => _settings.PopupOnPlay = on));

        var time = new MenuFlyoutSubItem { Text = S.PopupTime };
        foreach (var n in new[] { 4, 6, 10, 20 })
            time.Items.Add(Radio(S.Seconds(n), "time", _settings.PopupSeconds == n, () => _settings.PopupSeconds = n));
        menu.Items.Add(time);

        menu.Items.Add(Toggle(S.IconProgress, _settings.IconProgress, on => { _settings.IconProgress = on; app.UpdateIcon(); }));
        var keys = Toggle(S.Hotkeys, _settings.Hotkeys, on => { _settings.Hotkeys = on; app.ApplyHotkeys(); });
        ToolTipService.SetToolTip(keys, S.HotkeysHelp);
        menu.Items.Add(keys);
        menu.Items.Add(new MenuFlyoutSeparator());

        var sleep = new MenuFlyoutSubItem { Text = S.Sleep };
        sleep.Items.Add(Radio(S.SleepOff, "sleep", app.SleepMinutes == 0 && !app.SleepAfterTrack, () => app.SetSleep(0)));
        foreach (var m in SleepChoices)
            sleep.Items.Add(Radio(S.Minutes(m), "sleep", app.SleepMinutes == m, () => app.SetSleep(m)));
        sleep.Items.Add(Radio(S.SleepEnd, "sleep", app.SleepAfterTrack, () => app.SetSleep(-1)));
        menu.Items.Add(sleep);
        menu.Items.Add(new MenuFlyoutSeparator());

        var about = new MenuFlyoutItem { Text = S.About };
        about.Click += (_, _) => _ = ShowAboutAsync();
        menu.Items.Add(about);
        var quit = new MenuFlyoutItem { Text = S.Quit };
        quit.Click += (_, _) => app.Quit();
        menu.Items.Add(quit);

        menu.Placement = FlyoutPlacementMode.BottomEdgeAlignedRight;
        menu.ShowAt(MenuButton);
    }

    private async Task ShowAboutAsync()
    {
        static TextBlock Line(string text, double size = 14, double opacity = 1) =>
            new() { Text = text, FontSize = size, Opacity = opacity, TextWrapping = TextWrapping.Wrap };

        var authors = Line(S.Authors);
        authors.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        authors.Margin = new(0, 14, 0, 0);
        var small = Line(S.AboutSmall, 12, 0.65);
        small.Margin = new(0, 14, 0, 0);
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(new Image { Source = Mark.Source, Width = 48, Height = 48, HorizontalAlignment = HorizontalAlignment.Left });
        panel.Children.Add(Line(S.Version(Assembly.GetExecutingAssembly().GetName().Version!.ToString(3)), opacity: 0.65));
        panel.Children.Add(authors);
        panel.Children.Add(Line(S.AuthorIdea));
        panel.Children.Add(Line(S.AuthorCode));
        panel.Children.Add(small);
        const string page = "https://github.com/Arder1980/YTM-Player";
        var coffee = LinkButton("\uEC32", S.Coffee, "https://ko-fi.com/arder1980");
        coffee.Margin = new(0, 14, 0, 0);
        panel.Children.Add(coffee);
        panel.Children.Add(LinkButton("\uE71B", S.Project, page));
        panel.Children.Add(LinkButton("\uED15", S.Report, page + "/issues"));
        if (S.RightToLeft) panel.FlowDirection = FlowDirection.RightToLeft;
        var round = new Style(typeof(Button)) { BasedOn = (Style)Application.Current.Resources["DefaultButtonStyle"] };
        round.Setters.Add(new Setter(Control.CornerRadiusProperty, new CornerRadius(18)));
        var dialog = new ContentDialog { XamlRoot = Root.XamlRoot, RequestedTheme = ElementTheme.Dark, Title = "YTM Player", Content = panel, CloseButtonText = S.Close, CloseButtonStyle = round };
        try { await dialog.ShowAsync(); }
        catch (System.Runtime.InteropServices.COMException e) { Log.Write(e); } // one is already open
    }

    /// <summary>A wide button that opens a page in the browser.</summary>
    private static Button LinkButton(string glyph, string text, string url)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        row.Children.Add(new FontIcon { Glyph = glyph, FontSize = 16 });
        row.Children.Add(new TextBlock { Text = text });
        var button = new Button { Content = row, CornerRadius = new(18), Padding = new(16, 8, 16, 8), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
        button.Click += async (_, _) => await Windows.System.Launcher.LaunchUriAsync(new(url));
        return button;
    }

    private ToggleMenuFlyoutItem Toggle(string text, bool on, Action<bool> set)
    {
        var i = new ToggleMenuFlyoutItem { Text = text, IsChecked = on };
        i.Click += (_, _) => { set(i.IsChecked); _settings.Save(); };
        return i;
    }

    private RadioMenuFlyoutItem Radio(string text, string group, bool on, Action choose)
    {
        var i = new RadioMenuFlyoutItem { Text = text, GroupName = group, IsChecked = on };
        i.Click += (_, _) => { choose(); _settings.Save(); };
        return i;
    }
}
