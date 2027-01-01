using System.Globalization;
using System.Text.Json;

namespace YtmPlayer;

/// <summary>
/// The languages that are kept in files: Languages/xx.json, each "English text": "translation".
/// A text missing there is shown in English. A new file is picked up by the build without touching the code.
/// </summary>
internal static class Languages
{
    /// <summary>The translations for a two-letter code, or null when there is no such file.</summary>
    public static Dictionary<string, string>? Load(string code)
    {
        using var file = typeof(Languages).Assembly.GetManifestResourceStream($"Languages.{code.ToLowerInvariant()}.json");
        if (file is null) return null;
        using var json = JsonDocument.Parse(file);
        return json.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? p.Name);
    }

    public static string OfWindows => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
}
