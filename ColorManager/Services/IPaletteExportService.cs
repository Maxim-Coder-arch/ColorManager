using ColorManager.Models;

namespace ColorManager.Services;

public interface IPaletteExportService
{
    string CreateCssVariables(ColorPalette palette);

    string CreateScssVariables(ColorPalette palette);
}
