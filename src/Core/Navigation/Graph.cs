using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SmartHospital.Core.Navigation;

public class Graph
{
    private const double GeometricToleranceMetres = 1e-6;

    public Guid GraphId { get; }
    public IReadOnlyDictionary<Guid, Node> Nodes { get; }
    public IReadOnlyDictionary<Guid, Edge> Edges { get; }

    public Graph(Guid graphId, IEnumerable<Node> nodes, IEnumerable<Edge> edges)
    {
        if (graphId == Guid.Empty)
        {
            throw new ArgumentException("Graf kimliği (GraphId) boş olamaz.", nameof(graphId));
        }

        if (nodes is null)
        {
            throw new ArgumentNullException(nameof(nodes));
        }

        if (edges is null)
        {
            throw new ArgumentNullException(nameof(edges));
        }

        var nodeMap = new Dictionary<Guid, Node>();
        foreach (var node in nodes)
        {
            if (node is null)
            {
                throw new ArgumentException("Düğüm koleksiyonu null eleman içeremez.", nameof(nodes));
            }

            if (!nodeMap.TryAdd(node.NodeId, node))
            {
                throw new ArgumentException($"Yinelenen düğüm kimliği tespit edildi: {node.NodeId}", nameof(nodes));
            }
        }

        var edgeMap = new Dictionary<Guid, Edge>();
        foreach (var edge in edges)
        {
            if (edge is null)
            {
                throw new ArgumentException("Kenar koleksiyonu null eleman içeremez.", nameof(edges));
            }

            if (!edgeMap.TryAdd(edge.EdgeId, edge))
            {
                throw new ArgumentException($"Yinelenen kenar kimliği tespit edildi: {edge.EdgeId}", nameof(edges));
            }

            if (!nodeMap.TryGetValue(edge.FromNodeId, out var fromNode))
            {
                throw new ArgumentException($"Kenarın başlangıç düğümü grafta bulunamadı: {edge.FromNodeId}", nameof(edges));
            }

            if (!nodeMap.TryGetValue(edge.ToNodeId, out var toNode))
            {
                throw new ArgumentException($"Kenarın bitiş düğümü grafta bulunamadı: {edge.ToNodeId}", nameof(edges));
            }

            double euclideanDistance = CalculateEuclideanDistance(fromNode.Position, toNode.Position);
            if (edge.LengthMetres + GeometricToleranceMetres < euclideanDistance)
            {
                throw new ArgumentException(
                    $"Kenar uzunluğu ({edge.LengthMetres} m), uçlar arasındaki kuş uçuşu mesafeden ({euclideanDistance:F2} m) kısa olamaz.",
                    nameof(edges));
            }
        }

        GraphId = graphId;
        Nodes = new ReadOnlyDictionary<Guid, Node>(nodeMap);
        Edges = new ReadOnlyDictionary<Guid, Edge>(edgeMap);
    }

    private static double CalculateEuclideanDistance(MapPoint a, MapPoint b)
    {
        double dx = b.XMetres - a.XMetres;
        double dy = b.YMetres - a.YMetres;
        // Hypot kareleri doğrudan almadan Öklid mesafesini hesaplar; büyük koordinatlarda gereksiz taşmayı önler.
        return double.Hypot(dx, dy);
    }
}