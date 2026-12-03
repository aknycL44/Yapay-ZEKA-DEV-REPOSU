using System;
using System.Collections.Generic;
using System.Diagnostics;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;
using SmartHospital.Search.Common;

namespace SmartHospital.Search.Uninformed;

public class DepthFirstSearch : ISearchAlgorithm
{
    public SearchAlgorithm Algorithm => SearchAlgorithm.Dfs;

    public SearchResult Search(SearchRequest request)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (request.Algorithm != SearchAlgorithm.Dfs)
        {
            throw new ArgumentException("DepthFirstSearch yalnızca SearchAlgorithm.Dfs isteğiyle çalıştırılabilir.", nameof(request));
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
                algorithm: SearchAlgorithm.Dfs,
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

        var openStack = new Stack<SearchEntry>();
        var closedNodeIds = new HashSet<Guid>();
        var closedList = new List<SearchEntry>();
        var reachedEntries = new Dictionary<Guid, SearchEntry>();

        var startEntry = new SearchEntry(request.StartNodeId, null, null, 0);
        openStack.Push(startEntry);

        int stepNumber = 0;
        int expandedNodeCount = 0;

        if (request.RecordSteps)
        {
            string startName = graph.Nodes[request.StartNodeId].Name;
            steps.Add(new SearchStep(
                stepNumber: stepNumber++,
                action: $"Başlangıç düğümü OPEN yığınına eklendi: {startName}",
                currentNodeId: request.StartNodeId,
                openList: openStack,
                closedList: closedList));
        }

        while (openStack.Count > 0)
        {
            SearchEntry current = openStack.Pop();

            if (closedNodeIds.Contains(current.NodeId))
            {
                continue;
            }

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
                        action: $"Hedef düğüme ulaşıldı: {currentName}",
                        currentNodeId: current.NodeId,
                        openList: openStack,
                        closedList: closedList));
                }

                stopwatch.Stop();

                var (segments, totalCost, totalDistance, totalDuration) = SearchGraphHelper.ReconstructRoute(
                    graph,
                    request.GoalNodeId,
                    reachedEntries,
                    request.CostMetric);

                return new SearchResult(
                    algorithm: SearchAlgorithm.Dfs,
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

            var edgesToPush = new List<Edge>();
            var addedTargets = new HashSet<Guid>();

            foreach (Edge edge in adjacency[current.NodeId])
            {
                if (closedNodeIds.Contains(edge.ToNodeId))
                {
                    continue;
                }

                if (!addedTargets.Add(edge.ToNodeId))
                {
                    continue;
                }

                edgesToPush.Add(edge);
            }

            for (int i = edgesToPush.Count - 1; i >= 0; i--)
            {
                Edge edge = edgesToPush[i];
                double edgeCost = SearchGraphHelper.GetEdgeCost(edge, request.CostMetric);
                var neighborEntry = new SearchEntry(
                    nodeId: edge.ToNodeId,
                    parentNodeId: current.NodeId,
                    incomingEdgeId: edge.EdgeId,
                    g: current.G + edgeCost);

                openStack.Push(neighborEntry);
            }

            if (request.RecordSteps)
            {
                steps.Add(new SearchStep(
                    stepNumber: stepNumber++,
                    action: $"Düğüm genişletildi: {currentName}",
                    currentNodeId: current.NodeId,
                    openList: openStack,
                    closedList: closedList));
            }
        }

        stopwatch.Stop();

        if (request.RecordSteps)
        {
            steps.Add(new SearchStep(
                stepNumber: stepNumber++,
                action: "OPEN yığını boşaldı, hedef düğüme ulaşılamadı.",
                currentNodeId: null,
                openList: openStack,
                closedList: closedList));
        }

        return new SearchResult(
            algorithm: SearchAlgorithm.Dfs,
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