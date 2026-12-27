using Avalonia.Media;

namespace SmashIt.Desktop;

/// <summary>The brand's painted shapes, filled and with rough edges (assets/branding/DESIGN.md, "Texture and shapes").</summary>
public static class Paint
{
    /// <summary>A brush stroke, to put under a title.</summary>
    public static readonly Geometry Stroke = Geometry.Parse(
        "M 0,5 L 3,2.6 L 9,3 L 14,1.6 L 30,2 L 46,0.8 L 70,1.2 L 96,0 L 118,0.8 L 131,0.2 L 128,1.6 L 140,1.8 L 133,3 " +
        "L 137,4 L 120,4.2 L 124,5.4 L 98,5.2 L 72,6.6 L 50,6.2 L 28,7.8 L 12,7.2 L 15,8.4 L 4,8 L 7,6.4 Z");

    /// <summary>The slash behind the mascot, with the shards that fly off it.</summary>
    public static readonly Geometry Slash = Geometry.Parse(
        "M 6,150 L 30,132 L 22,128 L 62,106 L 52,102 L 118,72 L 110,68 L 190,38 L 184,33 L 262,12 L 250,20 L 300,8 L 276,24 " +
        "L 314,20 L 280,38 L 298,40 L 250,62 L 262,66 L 196,94 L 206,98 L 130,124 L 138,130 L 74,146 L 82,152 L 34,158 L 44,150 Z " +
        "M 20,84 L 38,70 L 34,88 Z M 48,58 L 56,44 L 62,56 Z M 8,112 L 18,104 L 17,114 Z " +
        "M 292,84 L 312,76 L 302,94 Z M 268,108 L 282,104 L 274,118 Z M 304,118 L 312,110 L 314,120 Z");
}
