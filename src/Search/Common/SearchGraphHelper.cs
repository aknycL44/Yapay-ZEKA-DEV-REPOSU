using System;
using System.Collections.Generic;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;

namespace SmartHospital.Search.Common;

public static class SearchGraphHelper
{
    public static double GetEdgeCost(Edge edge, CostMetric costMetric)
    {
        return costMetric switch
        {
            CostMetric.Distance => edge.LengthMetres,
            CostMetric.Duration => edge.FreeFlowDurationSeconds,
            _ => throw new ArgumentOutOfRangeException(nameof(costMetric), "Tanımsız maliyet ölçütü.")
        };
    }

    public static Dictionary<Guid, List<Edge>> BuildAdjacencyList(Graph graph, CostMetric costMetric)
    {
        var adjacency = new Dictionary<Guid, List<Edge>>(graph.Nodes.Count);

        foreach (Guid nodeId in graph.Nodes.Keys)
        {
            adjacency[nodeId] = new List<Edge>();
        }

        foreach (Edge edge in graph.Edges.Values)
        {
            adjacency[edge.FromNodeId].Add(edge);
        }

        foreach (List<Edge> outgoingEdges in adjacency.Values)
        {
            outgoingEdges.Sort((first, second) => CompareEdges(first, second, graph, costMetric));
        }

        return adjacency;
    }

    public static (List<RouteSegment> Segments, double TotalCost, double TotalDistanceMetres, double EstimatedTravelSeconds)
        ReconstructRoute(
            Graph graph,
            Guid goalNodeId,
            IReadOnlyDictionary<Guid, SearchEntry> reachedEntries,
            CostMetric costMetric)
    {
        var reversedEdges = new List<Edge>();
        Guid currentNodeId = goalNodeId;

        while (reachedEntries.TryGetValue(currentNodeId, out SearchEntry? entry) &&
               entry.IncomingEdgeId.HasValue &&
               entry.ParentNodeId.HasValue)
        {
            Edge edge = graph.Edges[entry.IncomingEdgeId.Value];
            reversedEdges.Add(edge);
            currentNodeId = entry.ParentNodeId.Value;
        }

        reversedEdges.Reverse();

        var segments = new List<RouteSegment>(reversedEdges.Count);
        double totalCost = 0;
        double totalDistance = 0;
        double totalDuration = 0;

        for (int i = 0; i < reversedEdges.Count; i++)
        {
            Edge edge = reversedEdges[i];
            double stepCost = GetEdgeCost(edge, costMetric);

            segments.Add(new RouteSegment(
                order: i + 1,
                edgeId: edge.EdgeId,
                fromNodeId: edge.FromNodeId,
                toNodeId: edge.ToNodeId,
                lengthMetres: edge.LengthMetres,
                durationSeconds: edge.FreeFlowDurationSeconds,
                stepCost: stepCost));

            totalCost += stepCost;
            totalDistance += edge.LengthMetres;
            totalDuration += edge.FreeFlowDurationSeconds;
        }

        return (segments, totalCost, totalDistance, totalDuration);
    }

    private static int CompareEdges(Edge first, Edge second, Graph graph, CostMetric costMetric)
    {
        string firstTargetName = graph.Nodes[first.ToNodeId].Name;
        string secondTargetName = graph.Nodes[second.ToNodeId].Name;

        int nameComparison = string.Compare(firstTargetName, secondTargetName, StringComparison.Ordinal);
        if (nameComparison != 0)
        {
            return nameComparison;
        }

        int nodeComparison = first.ToNodeId.CompareTo(second.ToNodeId);
        if (nodeComparison != 0)
        {
            return nodeComparison;
        }

        int costComparison = GetEdgeCost(first, costMetric).CompareTo(GetEdgeCost(second, costMetric));
        if (costComparison != 0)
        {
            return costComparison;
        }

        return first.EdgeId.CompareTo(second.EdgeId);
    }
}