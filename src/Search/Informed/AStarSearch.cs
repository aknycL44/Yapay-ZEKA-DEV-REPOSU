using System;
using System.Collections.Generic;
using System.Diagnostics;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;
using SmartHospital.Search.Common;

namespace SmartHospital.Search.Informed;

/// <summary>
/// Gerçekleşen rota maliyetini ve hedefe kalan
/// sezgisel maliyeti birlikte kullanan A* algoritması.
/// </summary>
public sealed class AStarSearch : ISearchAlgorithm
{
    public SearchAlgorithm Algorithm => SearchAlgorithm.AStar;

    public SearchResult Search(SearchRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Algorithm != Algorithm)
        {
            throw new ArgumentException(
                "Arama isteği A* algoritmasına ait olmalıdır.",
                nameof(request));
        }

        Graph graph = request.Graph;

        var evaluator = new HeuristicEvaluator(request);
        var steps = new List<SearchStep>();

        double startHeuristic =
            evaluator.Estimate(request.StartNodeId);

        // Başlangıçta gidilen yol yoktur: g = 0, dolayısıyla f = h.
        var startEntry = new SearchEntry(
            nodeId: request.StartNodeId,
            parentNodeId: null,
            incomingEdgeId: null,
            g: 0,
            h: startHeuristic,
            f: startHeuristic);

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

        var closedNodeIds = new HashSet<Guid>();

        // Her düğüm için bulunan en düşük g ve ona ait ebeveyn bilgisi saklanır.
        var bestEntries =
            new Dictionary<Guid, SearchEntry>();

        int stepNumber = 0;
        int expandedNodeCount = 0;

        openList.Add(startEntry);
        bestEntries.Add(startEntry.NodeId, startEntry);

        RecordStep(
            "Başlangıç düğümü OPEN listesine eklendi.",
            startEntry.NodeId);

        while (openList.Count > 0)
        {
            // OPEN, f = g + h değerine göre sıralanır. En küçük f önce seçilir.
            SearchEntry current = openList[0];

            openList.RemoveAt(0);
            closedList.Add(current);
            closedNodeIds.Add(current.NodeId);

            expandedNodeCount++;

            string currentName =
                graph.Nodes[current.NodeId].Name;

            // Hedefi ilk keşfetmek yeterli değildir; daha ucuz bir yol bulunabilir.
            // Arama, hedef OPEN listesinden seçildiğinde tamamlanır.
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
                        bestEntries,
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

                double edgeCost =
                    SearchGraphHelper.GetEdgeCost(
                        edge, request.CostMetric);

                double candidateG = current.G + edgeCost;

                if (!double.IsFinite(candidateG))
                {
                    throw new InvalidOperationException(
                        "Rota maliyeti sayısal sınırları aştı.");
                }

                // Yeni yol daha ucuz değilse mevcut maliyet ve ebeveyn korunur.
                if (bestEntries.TryGetValue(
                        neighborId, out var previousEntry) &&
                    candidateG >= previousEntry.G)
                {
                    continue;
                }

                double heuristic =
                    evaluator.Estimate(neighborId);

                // Gerçekleşen maliyet (g) ile kalan tahmini maliyet (h) toplanır.
                // Her iki değer de seçilen maliyet ölçütüyle aynı birimdedir.
                double candidateF = candidateG + heuristic;

                if (!double.IsFinite(candidateF))
                {
                    throw new InvalidOperationException(
                        "Tahmini toplam maliyet sayısal sınırları aştı.");
                }

                var neighborEntry = new SearchEntry(
                    nodeId: neighborId,
                    parentNodeId: current.NodeId,
                    incomingEdgeId: edge.EdgeId,
                    g: candidateG,
                    h: heuristic,
                    f: candidateF);

                // Daha düşük g bulunduğunda rota kaydı da yeni ebeveyne bağlanır.
                bestEntries[neighborId] = neighborEntry;

                // Daha düşük maliyet bulunduysa kapatılmış
                // düğüm yeniden OPEN listesine alınabilir.
                if (closedNodeIds.Remove(neighborId))
                {
                    closedList.RemoveAll(
                        entry => entry.NodeId == neighborId);
                }

                // OPEN içindeki eski kayıt değiştirilir; aynı düğüm iki kez tutulmaz.
                int existingIndex = openList.FindIndex(
                    entry => entry.NodeId == neighborId);

                if (existingIndex >= 0)
                {
                    openList[existingIndex] = neighborEntry;
                }
                else
                {
                    openList.Add(neighborEntry);
                }
            }

            openList.Sort((first, second) =>
                CompareOpenEntries(first, second, graph));

            RecordStep(
                $"Düğüm genişletildi: {currentName} " +
                $"(g={current.G:F2}, " +
                $"h={current.H:F2}, " +
                $"f={current.F:F2})",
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
        int priorityComparison =
            first.F.GetValueOrDefault().CompareTo(
                second.F.GetValueOrDefault());

        if (priorityComparison != 0)
        {
            return priorityComparison;
        }

        // f eşitse düğüm adı, o da eşitse kimlik kullanılır.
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
