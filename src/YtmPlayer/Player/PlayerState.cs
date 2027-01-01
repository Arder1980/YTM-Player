using System.Text.Json;

namespace YtmPlayer.Player;

/// <summary>What the page says is playing right now.</summary>
public sealed record PlayerState
{
    public static readonly PlayerState Empty = new();

    public string Title { get; init; } = "";
    public string Artist { get; init; } = "";
    public string Album { get; init; } = "";
    public string Art { get; init; } = "";
    public bool Playing { get; init; }
    public double Position { get; init; }
    public double Duration { get; init; }
    public int Volume { get; init; } = 100;
    public bool Muted { get; init; }
    public string Like { get; init; } = "";
    public bool Ad { get; init; }
    public bool HasTrack { get; init; }

    public bool Liked => Like == "LIKE";
    public bool Disliked => Like == "DISLIKE";

    /// <summary>"Artist • Album", without an empty half.</summary>
    public string Subtitle => string.Join(" • ", new[] { Artist, Album }.Where(s => s.Length > 0));

    public bool SameTrack(PlayerState other) => Title == other.Title && Artist == other.Artist;

    /// <summary>True when going from <paramref name="old"/> to this state means "music has just started".</summary>
    public bool StartedSince(PlayerState old) =>
        HasTrack && Playing && (!old.Playing || !old.HasTrack || !SameTrack(old));

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static PlayerState? Parse(string json)
    {
        try
        {
            var s = JsonSerializer.Deserialize<PlayerState>(json, Json);
            if (s is null) return null;
            return s with
            {
                Title = s.Title ?? "",
                Artist = s.Artist ?? "",
                Album = s.Album ?? "",
                Art = IsHttps(s.Art) ? s.Art : "",
                Like = s.Like ?? "",
                Duration = Math.Max(0, s.Duration),
                Position = Math.Clamp(s.Position, 0, Math.Max(0, s.Duration)),
                Volume = Math.Clamp(s.Volume, 0, 100),
            };
        }
        catch (JsonException) { return null; }
    }

    private static bool IsHttps(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps;

    /// <summary>3:07 or 1:02:45.</summary>
    public static string Time(double seconds)
    {
        var t = TimeSpan.FromSeconds(double.IsFinite(seconds) ? Math.Max(0, seconds) : 0);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
    }
}
