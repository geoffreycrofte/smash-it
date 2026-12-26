using Avalonia.Media;

namespace SmashIt.Desktop;

/// <summary>
/// The app's icons, as lines in a 16×16 square, shown by <see cref="Controls.Icon"/>. Drawn for Smash It: the Windows
/// app's icon font only exists on Windows.
/// </summary>
public static class Icons
{
    // Actions
    public static readonly Geometry Add = Geometry.Parse("M 8,2.5 V 13.5 M 2.5,8 H 13.5");
    public static readonly Geometry Settings = Geometry.Parse(
        "M 1.5,4.5 H 8.5 M 12.5,4.5 H 14.5 M 12.5,4.5 A 2,2 0 1 1 8.5,4.5 A 2,2 0 1 1 12.5,4.5 Z " +
        "M 1.5,11.5 H 3.5 M 7.5,11.5 H 14.5 M 7.5,11.5 A 2,2 0 1 1 3.5,11.5 A 2,2 0 1 1 7.5,11.5 Z");
    public static readonly Geometry Recompress = Geometry.Parse("M 13.5,8 A 5.5,5.5 0 1 1 11.9,4.1 M 12.3,1.5 V 4.5 H 9.3");
    public static readonly Geometry Clear = Geometry.Parse(
        "M 2.5,4 H 13.5 M 6,4 V 2 H 10 V 4 M 4,4 L 4.6,14 H 11.4 L 12,4 M 6.7,6.5 V 11.5 M 9.3,6.5 V 11.5");
    public static readonly Geometry Stop = Geometry.Parse("M 4,4 H 12 V 12 H 4 Z");
    public static readonly Geometry Compare = Geometry.Parse("M 1.5,2.5 H 14.5 V 13.5 H 1.5 Z M 8,2.5 V 13.5");
    public static readonly Geometry Drop = Geometry.Parse("M 8,1.5 V 10 M 4.5,6.5 L 8,10 L 11.5,6.5 M 2,10.5 V 14 H 14 V 10.5");

    // Status of a file
    public static readonly Geometry Done = Geometry.Parse("M 3,8.5 L 6.5,12 L 13,4.5");
    public static readonly Geometry Skipped = Geometry.Parse("M 4,8 H 12");
    public static readonly Geometry Error = Geometry.Parse(
        "M 14.2,8 A 6.2,6.2 0 1 1 1.8,8 A 6.2,6.2 0 1 1 14.2,8 Z M 8,4.7 V 8.7 M 8,11.1 V 11.3");

    // Kind of file
    public static readonly Geometry Image = Geometry.Parse(
        "M 1.5,3 H 14.5 V 13 H 1.5 Z M 1.5,11 L 5.5,7 L 9,10.5 L 11,8.5 L 14.5,12 M 11.8,5.8 A 0.8,0.8 0 1 1 10.2,5.8 A 0.8,0.8 0 1 1 11.8,5.8 Z");
    public static readonly Geometry Document = Geometry.Parse(
        "M 3.5,1.5 H 9.5 L 12.5,4.5 V 14.5 H 3.5 Z M 9.5,1.5 V 4.5 H 12.5 M 5.8,8 H 10.2 M 5.8,11 H 10.2");
    public static readonly Geometry Slides = Geometry.Parse(
        "M 1.5,2.5 H 14.5 M 2.5,2.5 V 10.5 H 13.5 V 2.5 M 8,10.5 V 12.5 M 5,14.5 L 8,12.5 L 11,14.5");
    public static readonly Geometry Video = Geometry.Parse("M 1.5,3.5 H 10.5 V 12.5 H 1.5 Z M 10.5,7 L 14.5,4.5 V 11.5 L 10.5,9");
    public static readonly Geometry Audio = Geometry.Parse(
        "M 6,12 V 3.5 L 13,2 V 10.5 M 6,12 A 2,2 0 1 1 2,12 A 2,2 0 1 1 6,12 Z M 13,10.5 A 2,2 0 1 1 9,10.5 A 2,2 0 1 1 13,10.5 Z");
}
