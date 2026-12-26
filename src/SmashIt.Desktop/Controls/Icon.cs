using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace SmashIt.Desktop.Controls;

/// <summary>
/// A line icon (<see cref="Icons"/>), drawn in the color of the text around it, so it follows the theme and the state
/// of its button. Decorative: the button or the row carries the name screen readers announce.
/// </summary>
public sealed class Icon : Control
{
    /// <summary>The side of the square the icons are drawn in.</summary>
    private const double DesignSize = 16;

    public static readonly StyledProperty<Geometry?> DataProperty = AvaloniaProperty.Register<Icon, Geometry?>(nameof(Data));

    static Icon()
    {
        AffectsRender<Icon>(DataProperty, TextElement.ForegroundProperty);
        WidthProperty.OverrideDefaultValue<Icon>(DesignSize);
        HeightProperty.OverrideDefaultValue<Icon>(DesignSize);
    }

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Data is not { } data) return;
        var pen = new Pen(TextElement.GetForeground(this), 1.25, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        using (context.PushTransform(Matrix.CreateScale(Bounds.Width / DesignSize, Bounds.Height / DesignSize)))
            context.DrawGeometry(null, pen, data);
    }
}
