using Avalonia.Media.Imaging;
using SmashIt.Core.Formats;
using SmashIt.Core.Imaging;

namespace SmashIt.Desktop;

/// <summary>Turns image files into Avalonia bitmaps, off the UI thread.</summary>
internal static class ImageLoader
{
    /// <summary>The whole image. Throws when it can't be read.</summary>
    public static Task<Bitmap> LoadAsync(string path, CancellationToken cancellationToken) =>
        LoadAsync(path, () => ImagePreview.ReadPngAsync(path, cancellationToken), cancellationToken);

    /// <summary>A small version, its short side at most <paramref name="shortSide"/> pixels. Throws when it can't be read.</summary>
    public static Task<Bitmap> LoadThumbnailAsync(string path, int shortSide, CancellationToken cancellationToken) =>
        LoadAsync(path, () => ImagePreview.ReadThumbnailPngAsync(path, shortSide, cancellationToken), cancellationToken);

    private static Task<Bitmap> LoadAsync(string path, Func<Task<byte[]>> readPng, CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            // libvips has no BMP reader in this build; Avalonia's own decoder (Skia) does.
            if (MediaFormatInfo.FromExtension(path) == MediaFormat.Bmp) return new Bitmap(path);
            using var png = new MemoryStream(await readPng().ConfigureAwait(false));
            return new Bitmap(png);
        }, cancellationToken);
}
