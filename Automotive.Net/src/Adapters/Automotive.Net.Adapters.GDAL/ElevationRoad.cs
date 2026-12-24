using Automotive.Net.Simulation;
using Automotive.Net.Telematics;
using GDAL.Net;
using GDAL.Net.Srs;

namespace Automotive.Net.Adapters.GDAL;

/// <summary>Builds a simulation road with real gradients from an elevation map and a driven or planned path.</summary>
public static class ElevationRoad
{
    /// <param name="elevationFile">Any raster GDAL reads, with heights in metres in band 1.</param>
    /// <param name="stepMetres">Length of a road segment. Values below the pixel size only add noise.</param>
    /// <exception cref="InvalidDataException">The path leaves the map or crosses pixels without data.</exception>
    public static SegmentedRoad FromPath(string elevationFile, IReadOnlyList<GeoPoint> path, double friction = 1, double stepMetres = 100)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(path.Count, 2);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepMetres);
        using var map = Gdal.OpenRaster(elevationFile);
        var points = Resample(path, stepMetres);
        var heights = Heights(map, [.. points.Select(p => p.Point)]);
        var segments = new List<(double, double, double)>();
        for (int i = 1; i < points.Count; i++)
        {
            double length = points[i].At - points[i - 1].At;
            segments.Add((length, (heights[i] - heights[i - 1]) / length, friction));
        }
        return new(segments);
    }

    private static List<(GeoPoint Point, double At)> Resample(IReadOnlyList<GeoPoint> path, double step)
    {
        var result = new List<(GeoPoint, double)> { (path[0], 0) };
        double at = 0, next = step;
        for (int i = 1; i < path.Count; i++)
        {
            double length = path[i - 1].DistanceKm(path[i]) * 1000;
            for (; next < at + length; next += step)
            {
                double t = (next - at) / length;
                result.Add((new(path[i - 1].Latitude + t * (path[i].Latitude - path[i - 1].Latitude), path[i - 1].Longitude + t * (path[i].Longitude - path[i - 1].Longitude)), next));
            }
            at += length;
        }
        if (at <= 0) throw new ArgumentException("The path has no length.", nameof(path));
        // Join a very short last piece to the one before, where rounding would dominate the gradient.
        if (at - result[^1].Item2 < step / 4 && result.Count > 1) result.RemoveAt(result.Count - 1);
        result.Add((path[^1], at));
        return result;
    }

    private static double[] Heights(Dataset map, GeoPoint[] points)
    {
        using var wgs84 = SpatialReference.FromEpsg(4326);
        using var target = map.SpatialReference ?? throw new InvalidDataException("The elevation map has no coordinate reference system.");
        using var transform = CoordinateTransformation.Create(wgs84, target);
        var inverse = map.GeoTransform.Invert();
        var band = map.GetBand(1); double? empty = band.NoDataValue;
        Span<double> pixels = stackalloc double[4];
        var heights = new double[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            var (x, y) = transform.Transform(points[i].Longitude, points[i].Latitude);
            // Pixel values belong to pixel centres.
            double column = inverse.OriginX + x * inverse.PixelWidth + y * inverse.RotationX - 0.5, row = inverse.OriginY + x * inverse.RotationY + y * inverse.PixelHeight - 0.5;
            if (column < -0.5 || row < -0.5 || column > map.RasterWidth - 0.5 || row > map.RasterHeight - 0.5) throw new InvalidDataException($"The path leaves the elevation map at {points[i].Latitude:0.#####}, {points[i].Longitude:0.#####}.");
            int c = Math.Clamp((int)Math.Floor(column), 0, map.RasterWidth - 2), r = Math.Clamp((int)Math.Floor(row), 0, map.RasterHeight - 2);
            band.Read(c, r, 2, 2, pixels);
            foreach (double v in pixels) if (v == empty || !double.IsFinite(v)) throw new InvalidDataException($"The elevation map has no data at {points[i].Latitude:0.#####}, {points[i].Longitude:0.#####}.");
            double u = Math.Clamp(column - c, 0, 1), w = Math.Clamp(row - r, 0, 1);
            heights[i] = (pixels[0] * (1 - u) + pixels[1] * u) * (1 - w) + (pixels[2] * (1 - u) + pixels[3] * u) * w;
        }
        return heights;
    }
}
