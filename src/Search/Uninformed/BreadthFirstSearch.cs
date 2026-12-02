using System;
using System.Collections.Generic;
using System.Diagnostics;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;
using SmartHospital.Search.Common;

namespace SmartHospital.Search.Uninformed;

public class BreadthFirstSearch : ISearchAlgorithm
{
    public SearchAlgorithm Algorithm => SearchAlgorithm.Bfs;

    public SearchResult Search(SearchRequest request)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (request.Algorithm != SearchAlgorithm.Bfs)
        {
            throw new ArgumentException("BreadthFirstSearch yalnızca SearchAlgorithm.Bfs isteğiyle çalıştırılabilir.", nameof(request));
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
                algorithm: SearchAlgorithm.Bfs,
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

        var openQueue = new Queue<SearchEntry>();
        var discoveredNodeIds = new HashSet<Guid>();
        var closedList = new List<SearchEntry>();
        var reachedEntries = new Dictionary<Guid, SearchEntry>();

        var startEntry = new SearchEntry(request.StartNodeId, null, null, 0);
        openQueue.Enqueue(startEntry);
        discoveredNodeIds.Add(request.StartNodeId);
        reachedEntries[request.StartNodeId] = startEntry;

        int stepNumber = 0;
        int expandedNodeCount = 0;

        if (request.RecordSteps)
        {
            string startName = graph.Nodes[request.StartNodeId].Name;
            steps.Add(new SearchStep(
                stepNumber: stepNumber++,
                action: $"Başlangıç düğümü OPEN kuyruğuna eklendi: {startName}",
                currentNodeId: request.StartNodeId,
                openList: openQueue,
                closedList: closedList));
        }

        while (openQueue.Count > 0)
        {
            SearchEntry current = openQueue.Dequeue();
            closedList.Add(current);
            expandedNodeCount++;

            string currentName = graph.Nodes[current.NodeId].Name;

            if (current.NodeId == request.GoalNodeId)
            {
                if (request.RecordSteps)
                {
                    steps.Add(new SearchStep(
                        stepNumber: stepNumber++,
                        action: $"Hedef düğüme ulaşıldı: {currentName}",
                        currentNodeId: current.NodeId,
                        openList: openQueue,
                        closedList: closedList));
                }

                stopwatch.Stop();

                var (segments, totalCost, totalDistance, totalDuration) = SearchGraphHelper.ReconstructRoute(
                    graph,
                    request.GoalNodeId,
                    reachedEntries,
                    request.CostMetric);

                return new SearchResult(
                    algorithm: SearchAlgorithm.Bfs,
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
                if (discoveredNodeIds.Contains(edge.ToNodeId))
                {
                    continue;
                }

                double edgeCost = SearchGraphHelper.GetEdgeCost(edge, request.CostMetric);
                var neighborEntry = new SearchEntry(
                    nodeId: edge.ToNodeId,
                    parentNodeId: current.NodeId,
                    incomingEdgeId: edge.EdgeId,
                    g: current.G + edgeCost);

                discoveredNodeIds.Add(edge.ToNodeId);
                reachedEntries[edge.ToNodeId] = neighborEntry;
                openQueue.Enqueue(neighborEntry);
            }

            if (request.RecordSteps)
            {
                steps.Add(new SearchStep(
                    stepNumber: stepNumber++,
                    action: $"Düğüm genişletildi: {currentName}",
                    currentNodeId: current.NodeId,
                    openList: openQueue,
                    closedList: closedList));
            }
        }

        stopwatch.Stop();

        if (request.RecordSteps)
        {
            steps.Add(new SearchStep(
                stepNumber: stepNumber++,
                action: "OPEN kuyruğu boşaldı, hedef düğüme ulaşılamadı.",
                currentNodeId: null,
                openList: openQueue,
                closedList: closedList));
        }

        return new SearchResult(
            algorithm: SearchAlgorithm.Bfs,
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
}