using YtmPlayer.Player;
using YtmPlayer.Popup;
using Xunit;

namespace YtmPlayer.Tests;

public class CoreTests
{
    private static PlayerState Song(string title, bool playing) => new() { Title = title, HasTrack = true, Playing = playing };

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(187.9, "3:07")]
    [InlineData(3765, "1:02:45")]
    [InlineData(-5, "0:00")]
    [InlineData(double.NaN, "0:00")]
    public void Time(double seconds, string text) => Assert.Equal(text, PlayerState.Time(seconds));

    [Fact]
    public void Music_started()
    {
        Assert.True(Song("A", true).StartedSince(PlayerState.Empty));
        Assert.True(Song("A", true).StartedSince(Song("A", false)));
        Assert.True(Song("B", true).StartedSince(Song("A", true)));
        Assert.False(Song("A", true).StartedSince(Song("A", true)));
        Assert.False(Song("B", false).StartedSince(Song("A", true)));
    }

    [Fact]
    public void Parses_what_the_page_sends()
    {
        var s = PlayerState.Parse("""{"title":"Song","artist":"Band","album":"Album","art":"https://a/b.jpg","playing":true,"position":12.5,"duration":200,"volume":37,"muted":false,"like":"LIKE","ad":false,"hasTrack":true}""")!;
        Assert.Equal("Band • Album", s.Subtitle);
        Assert.Equal(37, s.Volume);
        Assert.True(s.Liked && !s.Disliked && s.Playing && s.HasTrack);
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData("null")]
    [InlineData("[]")]
    public void Rejects_rubbish(string json) => Assert.Null(PlayerState.Parse(json));

    [Fact]
    public void Limits_odd_values()
    {
        var s = PlayerState.Parse("""{"title":null,"artist":null,"album":null,"like":null,"art":"file:///c:/x.png","position":500,"duration":200,"volume":900}""")!;
        Assert.Equal("", s.Art);
        Assert.Equal("", s.Title);
        Assert.Equal(200, s.Position);
        Assert.Equal(100, s.Volume);
    }

    [Theory]
    [InlineData(255, 255, 255)]
    [InlineData(255, 240, 0)]
    [InlineData(0, 90, 255)]
    [InlineData(0, 0, 0)]
    public void Background_is_dark_enough_for_white_text(byte r, byte g, byte b)
    {
        var (x, y, z) = Palette.Background([r, g, b, 255]);
        Assert.InRange(0.2126 * x + 0.7152 * y + 0.0722 * z, 0, 60);
    }
}
