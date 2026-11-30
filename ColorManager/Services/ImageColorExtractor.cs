using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ColorManager.Models;

namespace ColorManager.Services;

public sealed class ImageColorExtractor : IImageColorExtractor
{
    private const int AnalysisSize = 320;
    private const int BucketShift = 3;
    private const int ClusterIterations = 14;
    private const int MergeDistance = 26;
    private const byte MinimumAlpha = 128;

    public Task<ColorPalette> ExtractAsync(string imagePath, int maxColors, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Extract(imagePath, maxColors, cancellationToken), cancellationToken);
    }

    private static ColorPalette Extract(string imagePath, int maxColors, CancellationToken cancellationToken)
    {
        var sample = ReadSample(imagePath);
        var points = CollectPoints(sample.Pixels, cancellationToken);

        if (points.Count == 0)
        {
            throw new InvalidOperationException("На изображении не удалось найти подходящие цвета.");
        }

        var clusters = BuildClusters(points, maxColors, cancellationToken);
        var totalWeight = points.Sum(point => point.Weight);

        var colors = clusters
            .OrderByDescending(cluster => cluster.Weight)
            .Select(cluster => new ExtractedColor(
                ToChannel(cluster.Red),
                ToChannel(cluster.Green),
                ToChannel(cluster.Blue),
                cluster.Weight / totalWeight))
            .ToList();

        return new ColorPalette(Path.GetFileName(imagePath), sample.Width, sample.Height, colors);
    }

    private static ImageSample ReadSample(string imagePath)
    {
        using var stream = File.OpenRead(imagePath);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];

        var source = ConvertToBgra32(frame);
        var scale = Math.Min(1.0, (double)AnalysisSize / Math.Max(source.PixelWidth, source.PixelHeight));

        if (scale < 1.0)
        {
            source = new TransformedBitmap(source, new ScaleTransform(scale, scale));
        }

        var stride = source.PixelWidth * 4;
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);

        return new ImageSample(pixels, frame.PixelWidth, frame.PixelHeight);
    }

    private static BitmapSource ConvertToBgra32(BitmapSource source)
    {
        return source.Format == PixelFormats.Bgra32
            ? source
            : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
    }

    private static List<ColorPoint> CollectPoints(byte[] pixels, CancellationToken cancellationToken)
    {
        var buckets = new Dictionary<int, ColorBucket>();
        var pixelCount = pixels.Length / 4;

        for (var pixelIndex = 0; pixelIndex < pixelCount; pixelIndex++)
        {
            if ((pixelIndex & 0x3FFF) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var offset = pixelIndex * 4;
            if (pixels[offset + 3] < MinimumAlpha)
            {
                continue;
            }

            var blue = pixels[offset];
            var green = pixels[offset + 1];
            var red = pixels[offset + 2];
            var key = ((red >> BucketShift) << 10) | ((green >> BucketShift) << 5) | (blue >> BucketShift);

            if (!buckets.TryGetValue(key, out var bucket))
            {
                bucket = new ColorBucket();
                buckets.Add(key, bucket);
            }

            bucket.Add(red, green, blue);
        }

        return buckets.Values.Select(bucket => bucket.ToPoint()).ToList();
    }

    private static List<ColorPoint> BuildClusters(List<ColorPoint> points, int maxColors, CancellationToken cancellationToken)
    {
        var clusterCount = Math.Clamp(maxColors, 1, points.Count);
        var centers = CreateInitialCenters(points, clusterCount);
        var assignments = new int[points.Count];

        for (var iteration = 0; iteration < ClusterIterations; iteration++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var changed = AssignPoints(points, centers, assignments);
            RecalculateCenters(points, centers, assignments);

            if (!changed)
            {
                break;
            }
        }

        return MergeSimilarCenters(centers);
    }

    private static List<ColorPoint> CreateInitialCenters(List<ColorPoint> points, int clusterCount)
    {
        var orderedPoints = points.OrderByDescending(point => point.Weight).ToList();
        var centers = new List<ColorPoint> { orderedPoints[0].Copy() };

        while (centers.Count < clusterCount)
        {
            var candidate = orderedPoints
                .Where(point => centers.All(center => !center.HasSamePosition(point)))
                .OrderByDescending(point => point.Weight * DistanceToNearestCenter(point, centers))
                .FirstOrDefault();

            if (candidate is null)
            {
                break;
            }

            centers.Add(candidate.Copy());
        }

        return centers;
    }

    private static bool AssignPoints(List<ColorPoint> points, List<ColorPoint> centers, int[] assignments)
    {
        var changed = false;

        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        {
            var point = points[pointIndex];
            var closestIndex = 0;
            var closestDistance = double.MaxValue;

            for (var centerIndex = 0; centerIndex < centers.Count; centerIndex++)
            {
                var distance = SquaredDistance(point, centers[centerIndex]);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestIndex = centerIndex;
                }
            }

            if (assignments[pointIndex] != closestIndex)
            {
                assignments[pointIndex] = closestIndex;
                changed = true;
            }
        }

        return changed;
    }

    private static void RecalculateCenters(List<ColorPoint> points, List<ColorPoint> centers, int[] assignments)
    {
        var redSums = new double[centers.Count];
        var greenSums = new double[centers.Count];
        var blueSums = new double[centers.Count];
        var weightSums = new double[centers.Count];

        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        {
            var point = points[pointIndex];
            var centerIndex = assignments[pointIndex];

            redSums[centerIndex] += point.Red * point.Weight;
            greenSums[centerIndex] += point.Green * point.Weight;
            blueSums[centerIndex] += point.Blue * point.Weight;
            weightSums[centerIndex] += point.Weight;
        }

        for (var centerIndex = 0; centerIndex < centers.Count; centerIndex++)
        {
            if (weightSums[centerIndex] == 0)
            {
                continue;
            }

            var center = centers[centerIndex];
            center.Red = redSums[centerIndex] / weightSums[centerIndex];
            center.Green = greenSums[centerIndex] / weightSums[centerIndex];
            center.Blue = blueSums[centerIndex] / weightSums[centerIndex];
            center.Weight = weightSums[centerIndex];
        }
    }

    private static List<ColorPoint> MergeSimilarCenters(List<ColorPoint> centers)
    {
        var merged = new List<ColorPoint>();

        foreach (var center in centers.OrderByDescending(center => center.Weight))
        {
            var target = merged.FirstOrDefault(existing => SquaredDistance(existing, center) < MergeDistance * MergeDistance);

            if (target is null)
            {
                merged.Add(center.Copy());
                continue;
            }

            var combinedWeight = target.Weight + center.Weight;
            target.Red = (target.Red * target.Weight + center.Red * center.Weight) / combinedWeight;
            target.Green = (target.Green * target.Weight + center.Green * center.Weight) / combinedWeight;
            target.Blue = (target.Blue * target.Weight + center.Blue * center.Weight) / combinedWeight;
            target.Weight = combinedWeight;
        }

        return merged;
    }

    private static double DistanceToNearestCenter(ColorPoint point, List<ColorPoint> centers)
    {
        return centers.Min(center => SquaredDistance(point, center));
    }

    private static double SquaredDistance(ColorPoint first, ColorPoint second)
    {
        var redDelta = first.Red - second.Red;
        var greenDelta = first.Green - second.Green;
        var blueDelta = first.Blue - second.Blue;

        return redDelta * redDelta + greenDelta * greenDelta + blueDelta * blueDelta;
    }

    private static byte ToChannel(double value)
    {
        return (byte)Math.Clamp(Math.Round(value), 0, 255);
    }

    private readonly record struct ImageSample(byte[] Pixels, int Width, int Height);

    private sealed class ColorBucket
    {
        private long _redSum;
        private long _greenSum;
        private long _blueSum;
        private int _count;

        public void Add(byte red, byte green, byte blue)
        {
            _redSum += red;
            _greenSum += green;
            _blueSum += blue;
            _count++;
        }

        public ColorPoint ToPoint()
        {
            return new ColorPoint(
                _redSum / (double)_count,
                _greenSum / (double)_count,
                _blueSum / (double)_count,
                _count);
        }
    }

    private sealed class ColorPoint
    {
        public ColorPoint(double red, double green, double blue, double weight)
        {
            Red = red;
            Green = green;
            Blue = blue;
            Weight = weight;
        }

        public double Red { get; set; }

        public double Green { get; set; }

        public double Blue { get; set; }

        public double Weight { get; set; }

        public ColorPoint Copy()
        {
            return new ColorPoint(Red, Green, Blue, Weight);
        }

        public bool HasSamePosition(ColorPoint other)
        {
            return Red == other.Red && Green == other.Green && Blue == other.Blue;
        }
    }
}
