using System.Globalization;
using ColorManager.Models;

namespace ColorManager.Services;

public sealed class PaletteExportService : IPaletteExportService
{
    private const string Indent = "  ";

    public string CreateCssVariables(ColorPalette palette)
    {
        var lines = new List<string> { ":root {" };

        for (var index = 0; index < palette.Colors.Count; index++)
        {
            var color = palette.Colors[index];
            var name = BuildVariableName(index);

            lines.Add($"{Indent}--{name}: {color.Hex};");
            lines.Add($"{Indent}--{name}-rgb: {color.Red}, {color.Green}, {color.Blue};");
            lines.Add($"{Indent}--{name}-hsl: {FormatHslComponents(color)};");
            lines.Add(string.Empty);
        }

        RemoveTrailingEmptyLine(lines);
        lines.Add("}");

        return string.Join(Environment.NewLine, lines);
    }

    public string CreateScssVariables(ColorPalette palette)
    {
        var lines = new List<string>();

        for (var index = 0; index < palette.Colors.Count; index++)
        {
            var color = palette.Colors[index];
            var name = BuildVariableName(index);

            lines.Add($"${name}: {color.Hex};");
            lines.Add($"${name}-rgb: {color.Red}, {color.Green}, {color.Blue};");
            lines.Add($"${name}-hsl: {FormatHslComponents(color)};");
            lines.Add(string.Empty);
        }

        RemoveTrailingEmptyLine(lines);

        return string.Join(Environment.NewLine, lines);
    }

    private static string BuildVariableName(int index)
    {
        return $"color-{index + 1}";
    }

    private static string FormatHslComponents(ExtractedColor color)
    {
        var (hue, saturation, lightness) = ColorMath.ToHsl(color.Red, color.Green, color.Blue);

        return string.Create(CultureInfo.InvariantCulture, $"{hue:0}, {saturation:0}%, {lightness:0}%");
    }

    private static void RemoveTrailingEmptyLine(List<string> lines)
    {
        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }
    }
}
