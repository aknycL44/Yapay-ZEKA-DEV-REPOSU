using System;
using SmartHospital.Core.Navigation;

namespace SmartHospital.Core.Search;

public class SearchRequest
{
    public Graph Graph { get; }
    public Guid StartNodeId { get; }
    public Guid GoalNodeId { get; }
    public SearchAlgorithm Algorithm { get; }
    public CostMetric CostMetric { get; }
    public Guid? ComparisonSessionId { get; }
    public bool RecordSteps { get; }
    // BFS, DFS ve UCS için sezgisel ayar zorunlu değildir.
    public HeuristicOptions? HeuristicOptions { get; }

    public SearchRequest(
        Graph graph,
        Guid startNodeId,
        Guid goalNodeId,
        SearchAlgorithm algorithm,
        CostMetric costMetric,
        Guid? comparisonSessionId = null,
        bool recordSteps = true,
        HeuristicOptions? heuristicOptions = null)
    {
        Graph = graph
            ?? throw new ArgumentNullException(nameof(graph));

        if (startNodeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Başlangıç düğüm kimliği boş olamaz.",
                nameof(startNodeId));
        }

        if (goalNodeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Hedef düğüm kimliği boş olamaz.",
                nameof(goalNodeId));
        }

        if (!graph.Nodes.ContainsKey(startNodeId))
        {
            throw new ArgumentException(
                $"Başlangıç düğümü grafta bulunamadı: {startNodeId}",
                nameof(startNodeId));
        }

        if (!graph.Nodes.ContainsKey(goalNodeId))
        {
            throw new ArgumentException(
                $"Hedef düğümü grafta bulunamadı: {goalNodeId}",
                nameof(goalNodeId));
        }

        if (!Enum.IsDefined(typeof(SearchAlgorithm), algorithm))
        {
            throw new ArgumentOutOfRangeException(
                nameof(algorithm),
                "Tanımsız arama algoritması.");
        }

        if (!Enum.IsDefined(typeof(CostMetric), costMetric))
        {
            throw new ArgumentOutOfRangeException(
                nameof(costMetric),
                "Tanımsız maliyet ölçütü.");
        }

        if (comparisonSessionId.HasValue &&
            comparisonSessionId.Value == Guid.Empty)
        {
            throw new ArgumentException(
                "Karşılaştırma oturum kimliği Guid.Empty olamaz.",
                nameof(comparisonSessionId));
        }

        // Greedy ve A* hedefe kalan maliyeti tahmin etmek için sezgisel ayar ister.
        bool isInformedSearch =
            algorithm == SearchAlgorithm.GreedyBestFirst ||
            algorithm == SearchAlgorithm.AStar;

        if (isInformedSearch && heuristicOptions is null)
        {
            throw new ArgumentNullException(
                nameof(heuristicOptions),
                "Bilgili arama algoritmaları sezgisel ayar gerektirir.");
        }

        // Süre tabanlı sezgisel hesapta uzaklık, hız üst sınırına bölünür.
        // Yol hızlarıyla uyum kontrolü HeuristicEvaluator içinde yapılır.
        if (isInformedSearch &&
            costMetric == CostMetric.Duration &&
            heuristicOptions?.MaximumSpeedMetresPerSecond is null)
        {
            throw new ArgumentException(
                "Süre tabanlı arama için maksimum hız belirtilmelidir.",
                nameof(heuristicOptions));
        }

        StartNodeId = startNodeId;
        GoalNodeId = goalNodeId;
        Algorithm = algorithm;
        CostMetric = costMetric;
        ComparisonSessionId = comparisonSessionId;
        RecordSteps = recordSteps;
        HeuristicOptions = heuristicOptions;
    }
}
