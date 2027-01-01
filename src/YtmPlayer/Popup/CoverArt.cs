using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.UI;

namespace YtmPlayer.Popup;

/// <summary>An album cover and the dark background colour that goes with it.</summary>
internal sealed record CoverArt(BitmapImage Image, Color Tint)
{
    public static readonly Color DefaultTint = Color.FromArgb(255, 33, 33, 33);
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 8 << 20 };

    public static async Task<CoverArt?> LoadAsync(string url)
    {
        try
        {
            var bytes = await Http.GetByteArrayAsync(new Uri(url));
            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(bytes.AsBuffer());

            stream.Seek(0);
            var decoder = await BitmapDecoder.CreateAsync(stream);
            var pixels = await decoder.GetPixelDataAsync(BitmapPixelFormat.Rgba8, BitmapAlphaMode.Ignore,
                new BitmapTransform { ScaledWidth = 24, ScaledHeight = 24, InterpolationMode = BitmapInterpolationMode.Fant },
                ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage);

            stream.Seek(0);
            var image = new BitmapImage { DecodePixelWidth = 320 };
            await image.SetSourceAsync(stream);
            var (r, g, b) = Palette.Background(pixels.DetachPixelData());
            return new(image, Color.FromArgb(255, r, g, b));
        }
        catch (Exception e) { Log.Write($"Cover: {e.Message}"); return null; }
    }
}
