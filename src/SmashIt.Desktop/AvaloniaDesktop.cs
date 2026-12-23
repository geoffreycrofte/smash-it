using Avalonia.Media.Imaging;
using SmashIt.Core.Formats;
using SmashIt.Core.Shell;

namespace SmashIt.Desktop;

/// <summary>The macOS and Linux pieces of the shared view-models: row thumbnails, and no file manager entry yet.</summary>
internal sealed class AvaloniaDesktop : IDesktopIntegration
{
    /// <summary>Formats Avalonia's own decoder (Skia) reads; the others keep their kind icon.</summary>
    private static readonly HashSet<MediaFormat> Decodable =
        [MediaFormat.Jpeg, MediaFormat.Png, MediaFormat.WebP, MediaFormat.Gif, MediaFormat.Bmp];

    /// <summary>Finder and Nautilus actions come with phase 3 (distribution).</summary>
    public IContextMenu? ContextMenu => null;

    public async Task<object?> LoadThumbnailAsync(string path)
    {
        if (!Decodable.Contains(MediaFormatInfo.FromExtension(path))) return null;
        try
        {
            // Decoded off the UI thread, at the size the row shows (twice, for high-density screens).
            return await Task.Run(() =>
            {
                using var stream = File.OpenRead(path);
                return Bitmap.DecodeToWidth(stream, 80, BitmapInterpolationMode.MediumQuality);
            });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            return null; // unreadable or not really an image: the kind icon stays
        }
    }
}
