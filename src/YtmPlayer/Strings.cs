namespace YtmPlayer;

/// <summary>
/// Interface texts. The language follows Windows. Six languages are here, the others in Languages/xx.json;
/// for any other language English is used. To add one, copy such a file and translate it.
/// </summary>
internal static class S
{
    private static readonly string[] Codes = ["en", "pl", "de", "fr", "es", "it"];
    private static int _lang;
    private static Dictionary<string, string>? _file;

    static S() => Use(Languages.OfWindows);

    /// <summary>Arabic reads from right to left.</summary>
    public static bool RightToLeft { get; private set; }

    /// <summary>Overrides the language of Windows ("" keeps it).</summary>
    public static void Use(string? code)
    {
        code = code?.ToLowerInvariant() ?? "";
        var i = Array.IndexOf(Codes, code);
        var file = i < 0 && code.Length == 2 ? Languages.Load(code) : null;
        if (i < 0 && file is null) return;
        (_lang, _file, RightToLeft) = (Math.Max(0, i), file, code == "ar");
    }

    private static string T(params string[] t) => _file is null ? t[_lang < t.Length ? _lang : 0] : _file.GetValueOrDefault(t[0], t[0]);

    public static string Open => T("Open YTM Player", "Otwórz YTM Player", "YTM Player öffnen", "Ouvrir YTM Player", "Abrir YTM Player", "Apri YTM Player");
    public static string ShowPopup => T("Show mini player", "Pokaż miniodtwarzacz", "Mini-Player anzeigen", "Afficher le mini-lecteur", "Mostrar el minirreproductor", "Mostra il mini player");
    public static string Play => T("Play", "Odtwarzaj", "Wiedergabe", "Lecture", "Reproducir", "Riproduci");
    public static string Pause => T("Pause", "Wstrzymaj", "Pause", "Pause", "Pausar", "Pausa");
    public static string Next => T("Next", "Następny", "Nächster Titel", "Suivant", "Siguiente", "Successivo");
    public static string Previous => T("Previous", "Poprzedni", "Vorheriger Titel", "Précédent", "Anterior", "Precedente");
    public static string Like => T("Like", "Podoba mi się", "Mag ich", "J'aime", "Me gusta", "Mi piace");
    public static string Dislike => T("Dislike", "Nie podoba mi się", "Mag ich nicht", "Je n'aime pas", "No me gusta", "Non mi piace");
    public static string Mute => T("Mute", "Wycisz", "Stummschalten", "Couper le son", "Silenciar", "Disattiva audio");
    public static string Quit => T("Quit", "Zakończ", "Beenden", "Quitter", "Salir", "Esci");
    public static string Back => T("Back", "Wstecz", "Zurück", "Retour", "Atrás", "Indietro");
    public static string Reload => T("Reload", "Odśwież", "Neu laden", "Actualiser", "Recargar", "Ricarica");
    public static string Menu => T("Settings", "Ustawienia", "Einstellungen", "Paramètres", "Ajustes", "Impostazioni");
    public static string Autostart => T("Start with Windows", "Uruchamiaj z systemem Windows", "Mit Windows starten", "Lancer au démarrage de Windows", "Iniciar con Windows", "Avvia con Windows");
    public static string PopupOnPlay => T("Mini player when music starts", "Miniodtwarzacz przy starcie utworu", "Mini-Player beim Start eines Titels",
        "Mini-lecteur au début d'un titre", "Minirreproductor al empezar una canción", "Mini player all'inizio di un brano");
    public static string PopupTime => T("Mini player stays for", "Miniodtwarzacz znika po", "Mini-Player ausblenden nach", "Masquer le mini-lecteur après", "Ocultar el minirreproductor tras", "Nascondi il mini player dopo");
    public static string IconProgress => T("Song progress on the icon", "Postęp utworu na ikonie", "Titelfortschritt im Symbol", "Progression du titre sur l'icône", "Progreso de la canción en el icono", "Avanzamento del brano sull'icona");
    public static string Hotkeys => T("Keyboard shortcuts", "Skróty klawiszowe", "Tastenkürzel", "Raccourcis clavier", "Atajos de teclado", "Scorciatoie da tastiera");
    public static string HotkeysHelp => T(
        "Ctrl+Alt+Home: play/pause\nCtrl+Alt+Page Up / Page Down: previous / next\nCtrl+Alt+Insert: mini player",
        "Ctrl+Alt+Home: odtwarzaj/wstrzymaj\nCtrl+Alt+Page Up / Page Down: poprzedni / następny\nCtrl+Alt+Insert: miniodtwarzacz",
        "Strg+Alt+Pos1: Wiedergabe/Pause\nStrg+Alt+Bild auf / Bild ab: vorheriger / nächster Titel\nStrg+Alt+Einfg: Mini-Player",
        "Ctrl+Alt+Début : lecture/pause\nCtrl+Alt+Page préc. / suiv. : titre précédent / suivant\nCtrl+Alt+Inser : mini-lecteur",
        "Ctrl+Alt+Inicio: reproducir/pausar\nCtrl+Alt+Re Pág / Av Pág: anterior / siguiente\nCtrl+Alt+Insert: minirreproductor",
        "Ctrl+Alt+Home: riproduci/pausa\nCtrl+Alt+Pag su / Pag giù: precedente / successivo\nCtrl+Alt+Ins: mini player");
    public static string Sleep => T("Sleep timer", "Wyłącznik czasowy", "Einschlaftimer", "Minuteur de veille", "Temporizador de apagado", "Timer di spegnimento");
    public static string SleepOff => T("Off", "Wyłączony", "Aus", "Désactivé", "Desactivado", "Disattivato");
    public static string SleepEnd => T("At the end of this song", "Po tym utworze", "Nach diesem Titel", "À la fin de ce titre", "Al terminar esta canción", "Alla fine di questo brano");
    public static string Seconds(int n) => $"{n} s";
    public static string Minutes(int n) => $"{n} min";
    public static string Coffee => T("Buy me a coffee on Ko-fi", "Postaw mi kawę na Ko-fi", "Spendier mir einen Kaffee auf Ko-fi", "Offrez-moi un café sur Ko-fi", "Invítame a un café en Ko-fi", "Offrimi un caffè su Ko-fi");
    public static string Report => T("Report a problem", "Zgłoś problem", "Problem melden", "Signaler un problème", "Informar de un problema", "Segnala un problema");
    public static string Project => T("Project page on GitHub", "Strona projektu na GitHubie", "Projektseite auf GitHub", "Page du projet sur GitHub", "Página del proyecto en GitHub", "Pagina del progetto su GitHub");
    public static string About => T("About YTM Player", "O programie YTM Player", "Über YTM Player", "À propos de YTM Player", "Acerca de YTM Player", "Informazioni su YTM Player");
    public static string Authors => T("Authors", "Autorzy", "Autoren", "Auteurs", "Autores", "Autori");
    public static string AuthorIdea => "Adam Lemanowicz: " + T("idea, direction and testing", "pomysł, kierunek i testy", "Idee, Leitung und Tests", "idée, direction et tests", "idea, dirección y pruebas", "idea, direzione e test");
    public static string AuthorCode => "Claude (Anthropic): " + T("design and code", "projekt i kod", "Entwurf und Code", "conception et code", "diseño y código", "progetto e codice");
    public static string AboutSmall => T(
        "MIT licence. Thumb icon: Material Icons by Google, Apache 2.0.\nAn independent project, not affiliated with Google or YouTube.",
        "Licencja MIT. Ikona kciuka: Material Icons, Google, Apache 2.0.\nProjekt niezależny, niezwiązany z Google ani YouTube.",
        "MIT-Lizenz. Daumensymbol: Material Icons, Google, Apache 2.0.\nUnabhängiges Projekt, nicht mit Google oder YouTube verbunden.",
        "Licence MIT. Icône du pouce : Material Icons, Google, Apache 2.0.\nProjet indépendant, sans lien avec Google ni YouTube.",
        "Licencia MIT. Icono del pulgar: Material Icons, Google, Apache 2.0.\nProyecto independiente, sin relación con Google ni YouTube.",
        "Licenza MIT. Icona del pollice: Material Icons, Google, Apache 2.0.\nProgetto indipendente, non affiliato a Google o YouTube.");
    public static string Version(string v) => T("Version", "Wersja", "Version", "Version", "Versión", "Versione") + " " + v;
    public static string Pin => T("Keep on top", "Przypnij na wierzchu", "Im Vordergrund halten", "Garder au premier plan", "Mantener visible", "Tieni in primo piano");
    public static string Unpin => T("Unpin", "Odepnij", "Lösen", "Détacher", "Desanclar", "Sblocca");
    public static string Close => T("Close", "Zamknij", "Schließen", "Fermer", "Cerrar", "Chiudi");
    public static string Ad => T("Advertisement", "Reklama", "Werbung", "Publicité", "Anuncio", "Pubblicità");
    public static string Nothing => T("Nothing is playing", "Nic nie gra", "Keine Wiedergabe", "Aucune lecture en cours", "No se reproduce nada", "Nessuna riproduzione");
    public static string HintTitle => T("YTM Player is still here", "YTM Player działa dalej", "YTM Player läuft weiter", "YTM Player est toujours là", "YTM Player sigue activo", "YTM Player è ancora attivo");
    public static string Hint => T("The music keeps playing. Quit from the icon's menu.", "Muzyka gra dalej. Zakończysz z menu tej ikony.",
        "Die Musik spielt weiter. Beenden über das Menü des Symbols.", "La musique continue. Quittez depuis le menu de l'icône.",
        "La música sigue sonando. Para salir, usa el menú del icono.", "La musica continua. Esci dal menu dell'icona.");
    public static string Offline => T("YouTube Music did not load", "Nie udało się wczytać YouTube Music", "YouTube Music wurde nicht geladen",
        "YouTube Music ne s'est pas chargé", "No se ha podido cargar YouTube Music", "Impossibile caricare YouTube Music");
    public static string OfflineHelp => T("Check your internet connection and try again.", "Sprawdź połączenie z internetem i spróbuj ponownie.",
        "Prüfe die Internetverbindung und versuche es noch einmal.", "Vérifiez votre connexion internet et réessayez.",
        "Comprueba la conexión a internet e inténtalo de nuevo.", "Controlla la connessione a internet e riprova.");
    public static string Retry => T("Try again", "Spróbuj ponownie", "Erneut versuchen", "Réessayer", "Reintentar", "Riprova");
    public static string NoWebView => T(
        "YTM Player needs the Microsoft Edge WebView2 Runtime. Install it from microsoft.com and start YTM Player again.",
        "YTM Player wymaga składnika Microsoft Edge WebView2 Runtime. Zainstaluj go ze strony microsoft.com i uruchom YTM Player ponownie.",
        "YTM Player benötigt die Microsoft Edge WebView2 Runtime. Installiere sie von microsoft.com und starte YTM Player neu.",
        "YTM Player nécessite Microsoft Edge WebView2 Runtime. Installez-le depuis microsoft.com, puis relancez YTM Player.",
        "YTM Player necesita Microsoft Edge WebView2 Runtime. Instálalo desde microsoft.com y vuelve a abrir YTM Player.",
        "YTM Player richiede Microsoft Edge WebView2 Runtime. Installalo da microsoft.com e riavvia YTM Player.");
}
