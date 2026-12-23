namespace SmashIt.Core.Imaging;

/// <summary>
/// Images to show on screen, for the macOS and Linux app: decoded by the same codec as the compression, so every format
/// it reads can be displayed, upright and in sRGB.
/// </summary>
public static class ImagePreview
{
    /// <summary>The first frame of <paramref name="path"/> as a PNG, at full size.</summary>
    public static Task<byte[]> ReadPngAsync(string path, CancellationToken cancellationToken) =>
        ReadPngAsync(path, scale: null, cancellationToken);

    /// <summary>The same, scaled down so its short side is <paramref name="shortSide"/> pixels at most (never enlarged).</summary>
    public static async Task<byte[]> ReadThumbnailPngAsync(string path, int shortSide, CancellationToken cancellationToken)
    {
        var size = await Platform.ImageCodec.ReadSizeAsync(path, cancellationToken).ConfigureAwait(false);
        double? scale = size is var (width, height) && Math.Min(width, height) > shortSide
            ? (double)shortSide / Math.Min(width, height)
            : null;
        return await ReadPngAsync(path, scale, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<byte[]> ReadPngAsync(string path, double? scale, CancellationToken cancellationToken)
    {
        var png = Path.Combine(Path.GetTempPath(), $"smashit-{Guid.NewGuid():N}.png");
        try
        {
            await Platform.ImageCodec.WritePngAsync(
                path, png, new PngConversion(ApplyOrientation: true, ConvertToSrgb: true, scale, Fast: true), cancellationToken)
                .ConfigureAwait(false);
            return await File.ReadAllBytesAsync(png, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            File.Delete(png);
        }
    }
}
