using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace SmashIt.Desktop;

/// <summary>Value converters for the windows' bindings.</summary>
public static class Converters
{
    /// <summary>
    /// The view-models name icons by their Segoe Fluent Icons glyph (the Windows app's font). That font only exists on
    /// Windows: here each one becomes a symbol every system has.
    /// </summary>
    public static readonly IValueConverter Glyph = new FuncValueConverter<string?, string>(glyph => glyph switch
    {
        "" => "📊", // Slideshow
        "" => "🖼", // Photo
        "" => "📄", // PDF
        "" => "🎬", // Video
        "" => "🎵", // Audio
        "" => "📄", // Page
        "" => "✓",  // CheckMark
        "" => "–",  // Remove
        "" => "⚠",  // Error
        _ => string.Empty,
    });

    /// <summary>The row thumbnail, loaded by <see cref="AvaloniaDesktop"/> as an Avalonia image.</summary>
    public static readonly IValueConverter Image = new FuncValueConverter<object?, IImage?>(value => value as IImage);

    /// <summary>A radio button for one value of an index ("0" or "1" as the parameter): checked when they match.</summary>
    public static readonly IValueConverter IndexIs = new IndexConverter();

    private sealed class IndexConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is int index && int.TryParse(parameter as string, out var expected) && index == expected;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is true && int.TryParse(parameter as string, out var index) ? index : Avalonia.Data.BindingOperations.DoNothing;
    }
}
