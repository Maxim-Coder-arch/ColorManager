namespace ColorManager.Models;

public sealed class ColorPalette
{
    public ColorPalette(string sourceName, int pixelWidth, int pixelHeight, IReadOnlyList<ExtractedColor> colors)
    {
        SourceName = sourceName;
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
        Colors = colors;
    }

    public string SourceName { get; }

    public int PixelWidth { get; }

    public int PixelHeight { get; }

    public IReadOnlyList<ExtractedColor> Colors { get; }
}
