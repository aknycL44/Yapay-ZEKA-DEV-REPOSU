using System;
using System.Collections.Generic;
using System.Diagnostics;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;
using SmartHospital.Search.Common;

namespace SmartHospital.Search.Uninformed;

public class UniformCostSearch : ISearchAlgorithm
{
    public SearchAlgorithm Algorithm => SearchAlgorithm.Ucs;

    public SearchResult Search(SearchRequest request)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (request.Algorithm != SearchAlgorithm.Ucs)
        {
            throw new ArgumentException("UniformCostSearch yalnızca SearchAlgorithm.Ucs isteğiyle çalıştırılabilir.", nameof(request));
        }

        Graph graph = request.Graph;
        var steps = new List<SearchStep>();

        if (request.StartNodeId == request.GoalNodeId)
        {
            var startOnlyEntry = new SearchEntry(request.StartNodeId, null, null, 0);
            if (request.RecordSteps)
            {
                string nodeName = graph.Nodes[request.StartNodeId].Name;
                steps.Add(new SearchStep(
                    stepNumber: 0,
                    action: $"Başlangıç ve hedef aynı düğüm: {nodeName}",
                    currentNodeId: request.StartNodeId,
                    openList: Array.Empty<SearchEntry>(),
                    closedList: new[] { startOnlyEntry }));
            }

            return new SearchResult(
                algorithm: SearchAlgorithm.Ucs,
                status: SearchStatus.AlreadyAtGoal,
                comparisonSessionId: request.ComparisonSessionId,
                startNodeId: request.StartNodeId,
                goalNodeId: request.GoalNodeId,
                costMetric: request.CostMetric,
                totalCost: 0,
                totalDistanceMetres: 0,
                estimatedTravelSeconds: 0,
                elapsedMilliseconds: 0,
                expandedNodeCount: 0,
                routeSegments: Array.Empty<RouteSegment>(),
                steps: steps);
        }

        Dictionary<Guid, List<Edge>> adjacency = SearchGraphHelper.BuildAdjacencyList(graph, request.CostMetric);

        var stopwatch = Stopwatch.StartNew();

        var openList = new List<SearchEntry>();
        var openByNodeId = new Dictionary<Guid, SearchEntry>();
        var closedNodeIds = new HashSet<Guid>();
        var closedList = new List<SearchEntry>();
        var reachedEntries = new Dictionary<Guid, SearchEntry>();

        var startEntry = new SearchEntry(request.StartNodeId, null, null, 0);
        openList.Add(startEntry);
        openByNodeId[startEntry.NodeId] = startEntry;

        int stepNumber = 0;
        int expandedNodeCount = 0;

        if (request.RecordSteps)
        {
            string startName = graph.Nodes[request.StartNodeId].Name;
            steps.Add(new SearchStep(
                stepNumber: stepNumber++,
                action: $"Başlangıç düğümü OPEN listesine eklendi: {startName} (g=0)",
                currentNodeId: request.StartNodeId,
                openList: openList,
                closedList: closedList));
        }

        while (openList.Count > 0)
        {
            SearchEntry current = openList[0];
            openList.RemoveAt(0);
            openByNodeId.Remove(current.NodeId);

            closedNodeIds.Add(current.NodeId);
            closedList.Add(current);
            reachedEntries[current.NodeId] = current;
            expandedNodeCount++;

            string currentName = graph.Nodes[current.NodeId].Name;

            if (current.NodeId == request.GoalNodeId)
            {
                if (request.RecordSteps)
                {
                    steps.Add(new SearchStep(
                        stepNumber: stepNumber++,
                        action: $"Hedef düğüm en düşük maliyetle genişletildi: {currentName} (g={current.G:F2})",
                        currentNodeId: current.NodeId,
                        openList: openList,
                        closedList: closedList));
                }

                stopwatch.Stop();

                var (segments, totalCost, totalDistance, totalDuration) = SearchGraphHelper.ReconstructRoute(
                    graph,
                    request.GoalNodeId,
                    reachedEntries,
                    request.CostMetric);

                return new SearchResult(
                    algorithm: SearchAlgorithm.Ucs,
                    status: SearchStatus.PathFound,
                    comparisonSessionId: request.ComparisonSessionId,
                    startNodeId: request.StartNodeId,
                    goalNodeId: request.GoalNodeId,
                    costMetric: request.CostMetric,
                    totalCost: totalCost,
                    totalDistanceMetres: totalDistance,
                    estimatedTravelSeconds: totalDuration,
                    elapsedMilliseconds: stopwatch.Elapsed.TotalMilliseconds,
                    expandedNodeCount: expandedNodeCount,
                    routeSegments: segments,
                    steps: steps);
            }

            foreach (Edge edge in adjacency[current.NodeId])
            {
                if (closedNodeIds.Contains(edge.ToNodeId))
                {
                    continue;
                }

                double candidateCost = current.G + SearchGraphHelper.GetEdgeCost(edge, request.CostMetric);

                if (openByNodeId.TryGetValue(edge.ToNodeId, out SearchEntry? existingEntry))
                {
                    if (candidateCost < existingEntry.G)
                    {
                        var updatedEntry = new SearchEntry(
                            nodeId: edge.ToNodeId,
                            parentNodeId: current.NodeId,
                            incomingEdgeId: edge.EdgeId,
                            g: candidateCost);

                        int existingIndex = openList.IndexOf(existingEntry);
                        openList[existingIndex] = updatedEntry;
                        openByNodeId[edge.ToNodeId] = updatedEntry;
                    }
                }
                else
                {
                    var neighborEntry = new SearchEntry(
                        nodeId: edge.ToNodeId,
                        parentNodeId: current.NodeId,
                        incomingEdgeId: edge.EdgeId,
                        g: candidateCost);

                    openList.Add(neighborEntry);
                    openByNodeId[edge.ToNodeId] = neighborEntry;
                }
            }

            openList.Sort((first, second) => CompareOpenEntries(first, second, graph));

            if (request.RecordSteps)
            {
                steps.Add(new SearchStep(
                    stepNumber: stepNumber++,
                    action: $"Düğüm genişletildi: {currentName} (g={current.G:F2})",
                    currentNodeId: current.NodeId,
                    openList: openList,
                    closedList: closedList));
            }
        }

        stopwatch.Stop();

        if (request.RecordSteps)
        {
            steps.Add(new SearchStep(
                stepNumber: stepNumber++,
                action: "OPEN listesi boşaldı, hedef düğüme ulaşılamadı.",
                currentNodeId: null,
                openList: openList,
                closedList: closedList));
        }

        return new SearchResult(
            algorithm: SearchAlgorithm.Ucs,
            status: SearchStatus.TargetUnreachable,
            comparisonSessionId: request.ComparisonSessionId,
            startNodeId: request.StartNodeId,
            goalNodeId: request.GoalNodeId,
            costMetric: request.CostMetric,
            totalCost: null,
            totalDistanceMetres: null,
            estimatedTravelSeconds: null,
            elapsedMilliseconds: stopwatch.Elapsed.TotalMilliseconds,
            expandedNodeCount: expandedNodeCount,
            routeSegments: Array.Empty<RouteSegment>(),
            steps: steps);
    }

    private static int CompareOpenEntries(SearchEntry first, SearchEntry second, Graph graph)
    {
        int costComparison = first.G.CompareTo(second.G);
        if (costComparison != 0)
        {
            return costComparison;
        }

        string firstName = graph.Nodes[first.NodeId].Name;
        string secondName = graph.Nodes[second.NodeId].Name;

        int nameComparison = string.Compare(firstName, secondName, StringComparison.Ordinal);
        if (nameComparison != 0)
        {
            return nameComparison;
        }

        return first.NodeId.CompareTo(second.NodeId);
    }
}