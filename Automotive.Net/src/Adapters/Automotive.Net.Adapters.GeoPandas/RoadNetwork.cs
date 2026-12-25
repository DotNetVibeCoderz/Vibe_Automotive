using System.Globalization;
using Automotive.Net.Fleet;
using Automotive.Net.Telematics;
using GeoPandas.Net;
using GeoPandas.Net.Data;
using GeoPandas.Net.Geometry;
using GeoPandas.Net.Geometry.Crs;
using GeoPandas.Net.Network;

namespace Automotive.Net.Adapters.GeoPandas;

/// <summary>Shortest distances over road lines, for <see cref="RoutePlanner"/>.</summary>
public sealed class RoadNetwork
{
    private readonly NetworkGraph _graph;
    private readonly CoordinateTransformer _toMetres;
    private readonly double _maxSnapKm;

    private RoadNetwork(NetworkGraph graph, CoordinateTransformer toMetres, double maxSnapKm) => (_graph, _toMetres, _maxSnapKm) = (graph, toMetres, maxSnapKm);

    /// <summary>Reads roads from GeoJSON, Shapefile, GeoPackage and other files. Lines are connected where their ends meet.</summary>
    /// <param name="maxSnapKm">A place further than this from any road has no route.</param>
    /// <param name="oneWayColumn">
    /// Column that marks one-way roads as in OpenStreetMap: <c>yes</c>, <c>true</c> or <c>1</c> along the line and <c>-1</c> against it.
    /// When omitted, a column named <c>oneway</c> is used if the file has one.
    /// </param>
    public static RoadNetwork Load(string path, double maxSnapKm = 1, string? oneWayColumn = null)
    {
        var roads = GeoIO.Read(path);
        if (roads.Crs is null) throw new InvalidDataException($"{path} has no coordinate reference system.");
        if (oneWayColumn is null) oneWayColumn = roads.HasColumn("oneway") ? "oneway" : null;
        else if (!roads.HasColumn(oneWayColumn)) throw new ArgumentException($"{path} has no column '{oneWayColumn}'.", nameof(oneWayColumn));
        if (oneWayColumn is not null) roads = WithDirection(roads, oneWayColumn);
        // Distances need metres; degrees differ in length with latitude.
        var metres = roads.EstimateUtmCrs();
        return new(NetworkGraph.FromLines(roads.ToCrs(metres), onewayColumn: oneWayColumn is null ? null : Direction, snapTolerance: 0.5), CoordinateTransformer.Create(CoordinateReferenceSystem.Wgs84, metres), maxSnapKm);
    }

    private const string Direction = "automotive_one_way";

    private static GeoDataFrame WithDirection(GeoDataFrame roads, string column)
    {
        string[] marks = [.. Enumerable.Range(0, roads.RowCount).Select(r => Convert.ToString(roads[column].GetValue(r), CultureInfo.InvariantCulture)?.Trim().ToLowerInvariant() ?? "")];
        // A road that is open against its line becomes one that is open along it.
        var lines = marks.Select((m, r) => m is "-1" or "reverse" ? roads.Geometry[r]?.Reverse() : roads.Geometry[r]).ToArray();
        return roads.WithGeometry(new(roads.Geometry.Name, lines, roads.Crs)).WithColumn<bool>(Direction, row => marks[row.Index] is "yes" or "true" or "1" or "-1" or "reverse");
    }

    public int JunctionCount => _graph.NodeCount;

    /// <summary>Road distance in kilometres in the direction of travel, or infinity when there is no route.</summary>
    public double DistanceKm(GeoPoint from, GeoPoint to)
    {
        var (a, startKm) = Snap(from); var (b, endKm) = Snap(to);
        if (startKm > _maxSnapKm || endKm > _maxSnapKm) return double.PositiveInfinity;
        if (a == b) return startKm + endKm;
        var route = _graph.ShortestPath(a, b);
        return route.Found ? startKm + route.Length / 1000 + endKm : double.PositiveInfinity;
    }

    private (int Node, double Km) Snap(GeoPoint p)
    {
        var (x, y) = _toMetres.Transform(p.Longitude, p.Latitude);
        int node = _graph.NearestNode(x, y);
        return (node, Math.Sqrt(Math.Pow(_graph.NodeX[node] - x, 2) + Math.Pow(_graph.NodeY[node] - y, 2)) / 1000);
    }
}
