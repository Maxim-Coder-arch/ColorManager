namespace ColorManager.Models;

public static class ColorMath
{
    public static (double Hue, double Saturation, double Lightness) ToHsl(byte red, byte green, byte blue)
    {
        var redShare = red / 255.0;
        var greenShare = green / 255.0;
        var blueShare = blue / 255.0;

        var maximum = Math.Max(redShare, Math.Max(greenShare, blueShare));
        var minimum = Math.Min(redShare, Math.Min(greenShare, blueShare));
        var delta = maximum - minimum;
        var lightness = (maximum + minimum) / 2;

        var hue = 0.0;
        if (delta > 0)
        {
            if (maximum == redShare)
            {
                hue = 60 * (((greenShare - blueShare) / delta) % 6);
            }
            else if (maximum == greenShare)
            {
                hue = 60 * ((blueShare - redShare) / delta + 2);
            }
            else
            {
                hue = 60 * ((redShare - greenShare) / delta + 4);
            }
        }

        if (hue < 0)
        {
            hue += 360;
        }

        var saturation = delta == 0 ? 0 : delta / (1 - Math.Abs(2 * lightness - 1));

        return (hue, saturation * 100, lightness * 100);
    }

    public static double RelativeLuminance(byte red, byte green, byte blue)
    {
        return 0.2126 * ToLinearChannel(red) + 0.7152 * ToLinearChannel(green) + 0.0722 * ToLinearChannel(blue);
    }

    private static double ToLinearChannel(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
