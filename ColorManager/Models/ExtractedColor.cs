using System.Globalization;
using System.Windows.Media;

namespace ColorManager.Models;

public sealed class ExtractedColor
{
    private static readonly Brush DarkLabelBrush = CreateFrozenBrush(Color.FromRgb(0x0C, 0x0E, 0x13));
    private static readonly Brush LightLabelBrush = CreateFrozenBrush(Color.FromRgb(0xF6, 0xF8, 0xFF));

    public ExtractedColor(byte red, byte green, byte blue, double share)
    {
        Red = red;
        Green = green;
        Blue = blue;
        Share = share;
        PreviewBrush = CreateFrozenBrush(Color.FromRgb(red, green, blue));
    }

    public byte Red { get; }

    public byte Green { get; }

    public byte Blue { get; }

    public double Share { get; }

    public SolidColorBrush PreviewBrush { get; }

    public string Hex => string.Create(CultureInfo.InvariantCulture, $"#{Red:X2}{Green:X2}{Blue:X2}");

    public string Rgb => string.Create(CultureInfo.InvariantCulture, $"rgb({Red}, {Green}, {Blue})");

    public string Hsl
    {
        get
        {
            var (hue, saturation, lightness) = ColorMath.ToHsl(Red, Green, Blue);
            return string.Create(CultureInfo.InvariantCulture, $"hsl({hue:0}, {saturation:0}%, {lightness:0}%)");
        }
    }

    public string ShareText => string.Create(CultureInfo.InvariantCulture, $"{Math.Round(Share * 100)}%");

    public bool IsLight => ColorMath.RelativeLuminance(Red, Green, Blue) > 0.5;

    public Brush LabelBrush => IsLight ? DarkLabelBrush : LightLabelBrush;

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
