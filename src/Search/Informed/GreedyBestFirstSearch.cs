using System;
using System.Collections.Generic;
using System.Diagnostics;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;
using SmartHospital.Search.Common;

namespace SmartHospital.Search.Informed;

/// <summary>
/// Düğümleri hedefe kalan sezgisel maliyete göre
/// genişleten Greedy Best-First Search algoritması.
/// </summary>
public sealed class GreedyBestFirstSearch : ISearchAlgorithm
{
    public SearchAlgorithm Algorithm =>
        SearchAlgorithm.GreedyBestFirst;

    public SearchResult Search(SearchRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Algorithm != Algorithm)
        {
            throw new ArgumentException(
                "Arama isteği Greedy Best-First algoritmasına ait olmalıdır.",
                nameof(request));
        }

        Graph graph = request.Graph;

        var evaluator = new HeuristicEvaluator(request);
        var steps = new List<SearchStep>();

        var startEntry = new SearchEntry(
            nodeId: request.StartNodeId,
            parentNodeId: null,
            incomingEdgeId: null,
            g: 0,
            h: evaluator.Estimate(request.StartNodeId));

        if (request.StartNodeId == request.GoalNodeId)
        {
            if (request.RecordSteps)
            {
                steps.Add(new SearchStep(
                    stepNumber: 0,
                    action: "Başlangıç ve hedef aynı düğüm.",
                    currentNodeId: request.StartNodeId,
                    openList: Array.Empty<SearchEntry>(),
                    closedList: new[] { startEntry }));
            }

            return new SearchResult(
                algorithm: Algorithm,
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

        var adjacency = SearchGraphHelper.BuildAdjacencyList(
            graph, request.CostMetric);

        // Hazırlık ve rota oluşturma süreleri arama süresinden ayrı tutulur.
        var stopwatch = Stopwatch.StartNew();

        // OPEN seçilmeyi bekleyen, CLOSED ise işlenmiş düğümleri tutar.
        var openList = new List<SearchEntry>();
        var closedList = new List<SearchEntry>();
        // Keşfedilen düğümlerin kimlikleri tekrar eklemeyi önler.
        // reachedEntries, rotayı çıkarmak için ebeveyn ve kenar bilgilerini saklar.
        var discoveredNodeIds = new HashSet<Guid>();
        var reachedEntries = new Dictionary<Guid, SearchEntry>();

        int stepNumber = 0;
        int expandedNodeCount = 0;

        openList.Add(startEntry);
        discoveredNodeIds.Add(startEntry.NodeId);
        reachedEntries.Add(startEntry.NodeId, startEntry);

        RecordStep(
            "Başlangıç düğümü OPEN listesine eklendi.",
            startEntry.NodeId);

        while (openList.Count > 0)
        {
            // OPEN, h değerine göre sıralıdır; ilk düğüm hedefe en yakın tahmindir.
            SearchEntry current = openList[0];

            openList.RemoveAt(0);
            closedList.Add(current);

            expandedNodeCount++;

            string currentName =
                graph.Nodes[current.NodeId].Name;

            if (current.NodeId == request.GoalNodeId)
            {
                RecordStep(
                    $"Hedef düğüme ulaşıldı: {currentName}",
                    current.NodeId);

                stopwatch.Stop();

                var (segments, totalCost,
                    totalDistance, totalDuration) =
                    SearchGraphHelper.ReconstructRoute(
                        graph,
                        request.GoalNodeId,
                        reachedEntries,
                        request.CostMetric);

                return new SearchResult(
                    algorithm: Algorithm,
                    status: SearchStatus.PathFound,
                    comparisonSessionId: request.ComparisonSessionId,
                    startNodeId: request.StartNodeId,
                    goalNodeId: request.GoalNodeId,
                    costMetric: request.CostMetric,
                    totalCost: totalCost,
                    totalDistanceMetres: totalDistance,
                    estimatedTravelSeconds: totalDuration,
                    elapsedMilliseconds:
                        stopwatch.Elapsed.TotalMilliseconds,
                    expandedNodeCount: expandedNodeCount,
                    routeSegments: segments,
                    steps: steps);
            }

            foreach (Edge edge in adjacency[current.NodeId])
            {
                Guid neighborId = edge.ToNodeId;

                // Bu uygulama ilk keşfedilen yolu korur; daha ucuz bir alternatif
                // için güncelleme yapmaz. Greedy optimum rota garantisi vermez.
                if (discoveredNodeIds.Contains(neighborId))
                {
                    continue;
                }

                double edgeCost =
                    SearchGraphHelper.GetEdgeCost(
                        edge, request.CostMetric);

                // g, gerçek rota maliyetini raporlamak için tutulur.
                // Seçim önceliğini yalnızca h belirler; f kullanılmaz.
                double candidateCost = current.G + edgeCost;

                if (!double.IsFinite(candidateCost))
                {
                    throw new InvalidOperationException(
                        "Rota maliyeti sayısal sınırları aştı.");
                }

                double heuristic =
                    evaluator.Estimate(neighborId);

                var neighborEntry = new SearchEntry(
                    nodeId: neighborId,
                    parentNodeId: current.NodeId,
                    incomingEdgeId: edge.EdgeId,
                    g: candidateCost,
                    h: heuristic);

                openList.Add(neighborEntry);
                discoveredNodeIds.Add(neighborId);
                reachedEntries.Add(neighborId, neighborEntry);
            }

            openList.Sort((first, second) =>
                CompareOpenEntries(first, second, graph));

            RecordStep(
                $"Düğüm genişletildi: {currentName} " +
                $"(g={current.G:F2}, h={current.H:F2})",
                current.NodeId);
        }

        RecordStep(
            "OPEN listesi boşaldı. Hedefe ulaşılamadı.",
            null);

        stopwatch.Stop();

        return new SearchResult(
            algorithm: Algorithm,
            status: SearchStatus.TargetUnreachable,
            comparisonSessionId: request.ComparisonSessionId,
            startNodeId: request.StartNodeId,
            goalNodeId: request.GoalNodeId,
            costMetric: request.CostMetric,
            totalCost: null,
            totalDistanceMetres: null,
            estimatedTravelSeconds: null,
            elapsedMilliseconds:
                stopwatch.Elapsed.TotalMilliseconds,
            expandedNodeCount: expandedNodeCount,
            routeSegments: Array.Empty<RouteSegment>(),
            steps: steps);

        // Arayüzde gösterilecek OPEN/CLOSED durumları isteğe bağlı kaydedilir.
        void RecordStep(string action, Guid? currentNodeId)
        {
            if (!request.RecordSteps)
            {
                return;
            }

            steps.Add(new SearchStep(
                stepNumber: stepNumber++,
                action: action,
                currentNodeId: currentNodeId,
                openList: openList,
                closedList: closedList));
        }
    }

    private static int CompareOpenEntries(
        SearchEntry first,
        SearchEntry second,
        Graph graph)
    {
        int heuristicComparison =
            first.H.GetValueOrDefault().CompareTo(
                second.H.GetValueOrDefault());

        if (heuristicComparison != 0)
        {
            return heuristicComparison;
        }

        // h eşitse düğüm adı, o da eşitse kimlik kullanılır.
        // Böylece aynı graf üzerinde seçim sırası değişmez.
        string firstName =
            graph.Nodes[first.NodeId].Name;

        string secondName =
            graph.Nodes[second.NodeId].Name;

        int nameComparison = string.Compare(
            firstName,
            secondName,
            StringComparison.Ordinal);

        if (nameComparison != 0)
        {
            return nameComparison;
        }

        return first.NodeId.CompareTo(second.NodeId);
    }
}
