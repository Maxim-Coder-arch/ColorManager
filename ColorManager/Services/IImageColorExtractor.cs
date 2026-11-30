using ColorManager.Models;

namespace ColorManager.Services;

public interface IImageColorExtractor
{
    Task<ColorPalette> ExtractAsync(string imagePath, int maxColors, CancellationToken cancellationToken = default);
}
