using SmashIt.Core.Formats;
using SmashIt.Core.Shell;

namespace SmashIt.Desktop;

/// <summary>The macOS and Linux pieces of the shared view-models: row thumbnails, and no file manager entry yet.</summary>
internal sealed class AvaloniaDesktop : IDesktopIntegration
{
    /// <summary>Twice the size of the row's square, for high-density screens.</summary>
    private const int ThumbnailSide = 80;

    /// <summary>A few at a time: dropping a folder adds hundreds of rows at once, and each image is decoded whole.</summary>
    private static readonly SemaphoreSlim Slots = new(Math.Clamp(Environment.ProcessorCount / 2, 1, 4));

    /// <summary>Finder and Nautilus actions come with phase 3 (distribution).</summary>
    public IContextMenu? ContextMenu => null;

    public async Task<object?> LoadThumbnailAsync(string path)
    {
        if (MediaFormatInfo.KindOf(MediaFormatInfo.FromExtension(path)) != MediaKind.Image) return null;
        await Slots.WaitAsync();
        try
        {
            return await ImageLoader.LoadThumbnailAsync(path, ThumbnailSide, CancellationToken.None);
        }
        catch (Exception)
        {
            return null; // unreadable, or no decoder for it here: the kind icon stays, whatever the reason
        }
        finally
        {
            Slots.Release();
        }
    }
}
