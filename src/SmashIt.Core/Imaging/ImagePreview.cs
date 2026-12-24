using SmashIt.Core.Formats;

namespace SmashIt.Core.Imaging;

/// <summary>
/// Images to show on screen, for the macOS and Linux app: decoded by the same codec as the compression, so every format
/// it reads can be displayed, upright and in sRGB.
/// </summary>
public static class ImagePreview
{
    /// <summary>A thumbnail's long side, at most this many times its short side (a very long, thin image).</summary>
    private const int MaxThumbnailRatio = 8;

    /// <summary>No thumbnail beyond this: a tiny file can declare a huge image, and a list decodes many at once.</summary>
    private const long MaxThumbnailSourcePixels = 200_000_000;

    /// <summary>The first frame of <paramref name="path"/> as a PNG, at full size.</summary>
    public static Task<byte[]> ReadPngAsync(string path, CancellationToken cancellationToken)
    {
        CheckFormat(path);
        return ReadPngAsync(path, scale: null, cancellationToken);
    }

    /// <summary>
    /// The same, scaled down so its short side is <paramref name="shortSide"/> pixels at most (never enlarged), and its
    /// long side stays in proportion to a thumbnail. Throws for an image too large to decode for that.
    /// </summary>
    public static async Task<byte[]> ReadThumbnailPngAsync(string path, int shortSide, CancellationToken cancellationToken)
    {
        CheckFormat(path);
        if (await Platform.ImageCodec.ReadSizeAsync(path, cancellationToken).ConfigureAwait(false) is not var (width, height))
            throw new InvalidDataException(L10n.T("This image can't be read.", "Cette image est illisible."));
        if ((long)width * height > MaxThumbnailSourcePixels)
            throw new InvalidDataException(L10n.T("This image is too large for a thumbnail.", "Cette image est trop grande pour une vignette."));

        var scale = Math.Min(
            (double)shortSide / Math.Min(width, height),
            (double)shortSide * MaxThumbnailRatio / Math.Max(width, height));
        return await ReadPngAsync(path, scale < 1 ? scale : null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The content decides, not the extension: only the formats the codec is meant to read reach it.</summary>
    private static void CheckFormat(string path)
    {
        if (!Platform.ImageCodec.CanRead(FormatDetector.DetectFile(path)))
            throw new InvalidDataException(L10n.T("This image format can't be displayed.", "Ce format d'image ne peut pas être affiché."));
    }

    private static async Task<byte[]> ReadPngAsync(string path, double? scale, CancellationToken cancellationToken)
    {
        // In a folder only this user can open: on Linux, the temporary folder is shared by every account.
        var folder = Directory.CreateTempSubdirectory("smashit-");
        try
        {
            var png = Path.Combine(folder.FullName, "preview.png");
            await Platform.ImageCodec.WritePngAsync(
                path, png, new PngConversion(ApplyOrientation: true, ConvertToSrgb: true, scale, Fast: true), cancellationToken)
                .ConfigureAwait(false);
            return await File.ReadAllBytesAsync(png, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
