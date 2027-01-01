namespace YtmPlayer.Popup;

/// <summary>Picks a background colour from a cover: its most vivid tone, darkened so that white text stays readable.</summary>
public static class Palette
{
    public static (byte R, byte G, byte B) Background(ReadOnlySpan<byte> rgba)
    {
        double r = 0, g = 0, b = 0, sum = 0;
        for (var i = 0; i + 3 < rgba.Length; i += 4)
        {
            int max = Math.Max(rgba[i], Math.Max(rgba[i + 1], rgba[i + 2])), min = Math.Min(rgba[i], Math.Min(rgba[i + 1], rgba[i + 2]));
            var saturation = max == 0 ? 0 : (max - min) / (double)max;
            var weight = 0.02 + saturation * saturation * (max / 255.0);
            r += rgba[i] * weight; g += rgba[i + 1] * weight; b += rgba[i + 2] * weight; sum += weight;
        }
        if (sum == 0) return (33, 33, 33);
        (r, g, b) = (r / sum, g / sum, b / sum);

        const double target = 52; // perceived brightness, 0 to 255
        var brightness = 0.2126 * r + 0.7152 * g + 0.0722 * b;
        if (brightness < 8) return (33, 33, 33);
        var k = Math.Min(target / brightness, 1.6);
        static byte Clamp(double v) => (byte)Math.Clamp(Math.Round(v), 0, 150);
        return (Clamp(r * k), Clamp(g * k), Clamp(b * k));
    }
}
