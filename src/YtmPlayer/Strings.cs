using System.Globalization;

namespace YtmPlayer;

/// <summary>Interface texts: Polish on a Polish Windows, English everywhere else.</summary>
internal static class S
{
    private static readonly bool Pl = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl";
    private static string T(string en, string pl) => Pl ? pl : en;

    public static string Open => T("Open YTM Player", "Otwórz YTM Player");
    public static string ShowPopup => T("Show mini player", "Pokaż miniodtwarzacz");
    public static string Play => T("Play", "Odtwarzaj");
    public static string Pause => T("Pause", "Wstrzymaj");
    public static string Next => T("Next", "Następny");
    public static string Previous => T("Previous", "Poprzedni");
    public static string Like => T("Like", "Podoba mi się");
    public static string Dislike => T("Dislike", "Nie podoba mi się");
    public static string Mute => T("Mute", "Wycisz");
    public static string Quit => T("Quit", "Zakończ");
    public static string Back => T("Back", "Wstecz");
    public static string Reload => T("Reload", "Odśwież");
    public static string Menu => T("Settings", "Ustawienia");
    public static string Autostart => T("Start with Windows", "Uruchamiaj z systemem Windows");
    public static string PopupOnPlay => T("Mini player when music starts", "Miniodtwarzacz przy starcie utworu");
    public static string PopupTime => T("Mini player stays for", "Miniodtwarzacz znika po");
    public static string Hotkeys => T("Keyboard shortcuts", "Skróty klawiszowe");
    public static string HotkeysHelp => T(
        "Ctrl+Alt+Home: play/pause\nCtrl+Alt+Page Up / Page Down: previous / next\nCtrl+Alt+Insert: mini player",
        "Ctrl+Alt+Home: odtwarzaj/wstrzymaj\nCtrl+Alt+Page Up / Page Down: poprzedni / następny\nCtrl+Alt+Insert: miniodtwarzacz");
    public static string Sleep => T("Sleep timer", "Wyłącznik czasowy");
    public static string SleepOff => T("Off", "Wyłączony");
    public static string SleepEnd => T("At the end of this song", "Po tym utworze");
    public static string Seconds(int n) => T($"{n} seconds", $"{n} s");
    public static string Minutes(int n) => T($"{n} minutes", $"{n} min");
    public static string Project => T("Project page on GitHub", "Strona projektu na GitHubie");
    public static string About => T("About YTM Player", "O programie YTM Player");
    public static string Authors => T("Authors", "Autorzy");
    public static string AuthorIdea => T("Adam Lemanowicz: idea, direction and testing", "Adam Lemanowicz: pomysł, kierunek i testy");
    public static string AuthorCode => T("Claude (Anthropic): design and code", "Claude (Anthropic): projekt i kod");
    public static string AboutSmall => T(
        "MIT licence. Thumb icon: Material Icons by Google, Apache 2.0.\nAn independent project, not affiliated with Google or YouTube.",
        "Licencja MIT. Ikona kciuka: Material Icons, Google, Apache 2.0.\nProjekt niezależny, niezwiązany z Google ani YouTube.");
    public static string Version(string v) => T($"Version {v}", $"Wersja {v}");
    public static string Pin => T("Keep on top", "Przypnij na wierzchu");
    public static string Unpin => T("Unpin", "Odepnij");
    public static string Close => T("Close", "Zamknij");
    public static string Ad => T("Advertisement", "Reklama");
    public static string Nothing => T("Nothing is playing", "Nic nie gra");
    public static string HintTitle => T("YTM Player is still here", "YTM Player działa dalej");
    public static string Hint => T("The music keeps playing. Quit from the icon's menu.", "Muzyka gra dalej. Zakończysz z menu tej ikony.");
    public static string Offline => T("YouTube Music did not load", "Nie udało się wczytać YouTube Music");
    public static string OfflineHelp => T("Check your internet connection and try again.", "Sprawdź połączenie z internetem i spróbuj ponownie.");
    public static string Retry => T("Try again", "Spróbuj ponownie");
    public static string NoWebView => T(
        "YTM Player needs the Microsoft Edge WebView2 Runtime. Install it from microsoft.com and start YTM Player again.",
        "YTM Player wymaga składnika Microsoft Edge WebView2 Runtime. Zainstaluj go ze strony microsoft.com i uruchom YTM Player ponownie.");
}
