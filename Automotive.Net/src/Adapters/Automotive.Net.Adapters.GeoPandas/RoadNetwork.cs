using Automotive.Net.Fleet;
using Automotive.Net.Telematics;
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
    public static RoadNetwork Load(string path, double maxSnapKm = 1)
    {
        var roads = GeoIO.Read(path);
        if (roads.Crs is null) throw new InvalidDataException($"{path} has no coordinate reference system.");
        // Distances need metres; degrees differ in length with latitude.
        var metres = roads.EstimateUtmCrs();
        return new(NetworkGraph.FromLines(roads.ToCrs(metres), snapTolerance: 0.5), CoordinateTransformer.Create(CoordinateReferenceSystem.Wgs84, metres), maxSnapKm);
    }

    public int JunctionCount => _graph.NodeCount;

    /// <summary>Road distance in kilometres, or infinity when there is no route.</summary>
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
