using System.Text.Json;
using Microsoft.Win32;

namespace YtmPlayer;

/// <summary>User settings, kept as JSON in %LocalAppData%\YTM Player (or in YTMPLAYER_DATA, for tests).</summary>
public sealed class Settings
{
    /// <summary>en, pl, de, fr, es or it; empty means the language of Windows.</summary>
    public string Language { get; set; } = "";
    public bool IconProgress { get; set; } = true;
    public bool PopupOnPlay { get; set; } = true;
    public int PopupSeconds { get; set; } = 6;
    public bool PopupPinned { get; set; }
    public int? PopupX { get; set; }
    public int? PopupY { get; set; }
    public bool Hotkeys { get; set; } = true;
    public bool TrayHintShown { get; set; }
    public int? X { get; set; }
    public int? Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool Maximized { get; set; }

    public static string Folder { get; } =
        Environment.GetEnvironmentVariable("YTMPLAYER_DATA") is { Length: > 0 } custom
            ? Path.GetFullPath(custom)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YTM Player");

    private static string FilePath => Path.Combine(Folder, "settings.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Write(e); }
        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this, Json));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Write(e); }
    }
}

/// <summary>Start with Windows: a per-user Run entry, which the installer writes too.</summary>
public static class Autostart
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private static string Command => $"\"{Environment.ProcessPath}\" --tray";

    public static bool Enabled
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Key);
            return string.Equals(k?.GetValue("YTM Player") as string, Command, StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Key);
            if (value) k.SetValue("YTM Player", Command);
            else k.DeleteValue("YTM Player", throwOnMissingValue: false);
        }
    }
}

public static class Log
{
    private static readonly Lock Gate = new();

    public static void Write(object what)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Settings.Folder);
                var file = Path.Combine(Settings.Folder, "ytm-player.log");
                if (File.Exists(file) && new FileInfo(file).Length > 512 * 1024) File.Delete(file);
                File.AppendAllText(file, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {what}{Environment.NewLine}");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
