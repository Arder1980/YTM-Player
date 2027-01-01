<img src="src/Tacet/Assets/Tacet.png" width="72" alt="">

# Tacet

A quiet home for YouTube Music on Windows: the full site in its own window, an icon in the notification area, and a mini player above the taskbar. *Tacet* is what a score says when an instrument stays silent.

[Polska wersja poniżej](#po-polsku)

## What it does

- **The whole of YouTube Music** in a window with its own dark title bar. Closing the window hides it and the music keeps playing.
- **Mini player** in the bottom right corner when a song starts: cover, title, artist, album, a seek bar, previous / play / next, like and volume. Its background takes its colour from the cover. It does not pop up while a full-screen game or film is running.
- **Pin it** and it stays on top of other windows. A pinned mini player can be dragged anywhere; a double click sends it back to the corner.
- **Notification area icon**: one click for the mini player, two for the main window, right click for the menu.
- **Start with Windows**, straight to the notification area. The browser engine is not loaded until you open the window.
- **Buttons under the taskbar thumbnail**, media keys, and optional shortcuts:

  | Shortcut | Action |
  | --- | --- |
  | Ctrl+Alt+Home | play / pause |
  | Ctrl+Alt+Page Up, Page Down | previous, next |
  | Ctrl+Alt+Insert | mini player |

- **Sleep timer**: after 15 to 90 minutes, or at the end of the song.

The interface is in Polish on a Polish Windows and in English elsewhere.

## Install

Get `Tacet-…-setup.exe` from [Releases](https://github.com/Arder1980/Tacet/releases/latest). It installs for the current user and needs no administrator rights. There is also a portable zip.

The files are not signed with a paid certificate, so SmartScreen may warn you: *More info*, then *Run anyway*. Each release is built by [GitHub Actions](.github/workflows/build.yml) from this source and comes with checksums.

You need 64-bit Windows 10 (2004) or 11 with the Microsoft Edge WebView2 Runtime, which Windows 11 already has.

## Privacy

You sign in on Google's own page. Tacet does not see your password, has no server and collects nothing. Settings and the browser profile, with its cookies, stay in `%LocalAppData%\Tacet`; uninstalling leaves that folder, so delete it if you want to be rid of everything.

## Limits

- Tacet shows the website as it is. It does not block ads or download music.
- The mini player reads the web page. When Google rebuilds the page, some buttons (most likely *like*) may stop working until an update.

## Build

.NET 10 SDK on Windows:

```powershell
dotnet test tests/Tacet.Tests
dotnet publish src/Tacet/Tacet.csproj -c Release -o artifacts/app
```

C#, WinUI 3 and WebView2. The icons are drawn by [`build/icons.ps1`](build/icons.ps1).

## Po polsku

Tacet to YouTube Music w osobnym oknie z własną ciemną belką, ikoną w zasobniku i miniodtwarzaczem nad paskiem zadań. Nazwa pochodzi z nut: tak oznacza się partię, w której instrument milczy.

- Zamknięcie okna chowa je, a muzyka gra dalej.
- Miniodtwarzacz pojawia się przy starcie utworu: okładka, tytuł, wykonawca, album, przewijany pasek postępu, sterowanie, polubienie i głośność. Pinezka zostawia go na wierzchu, przypięty można przeciągnąć w dowolne miejsce, a podwójne kliknięcie odsyła go do rogu.
- Ikona w zasobniku: jedno kliknięcie pokazuje miniodtwarzacz, dwa otwierają okno, prawy przycisk rozwija menu.
- Do tego autostart, wyłącznik czasowy, przyciski pod miniaturą na pasku zadań, klawisze multimedialne i skróty z tabeli powyżej.

Instalator jest w [Releases](https://github.com/Arder1980/Tacet/releases/latest) i nie wymaga uprawnień administratora. Pliki nie mają płatnego podpisu, więc SmartScreen może ostrzec: *Więcej informacji*, potem *Uruchom mimo to*. Logujesz się na stronie Google, program nie widzi hasła i niczego nie zbiera.

## Authors

- [Arder1980](https://github.com/Arder1980): idea, direction and testing
- Claude (Anthropic): design and code

## Licence

[MIT](LICENSE). Tacet is an independent project, not affiliated with or endorsed by Google or YouTube. YouTube Music is a trademark of Google LLC. The thumb icon comes from Material Icons by Google (Apache 2.0).
