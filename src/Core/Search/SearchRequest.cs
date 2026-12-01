using System;
using System.Collections.Generic;
using System.Text;
using SmartHospital.Core.Navigation;

namespace SmartHospital.Core.Search;
//Startnodeid ve goalnodeid graph.notes icinde mi kontrolu.
public class SearchRequest
{
    public Graph Graph { get; }
    public Guid StartNodeId { get; }
    public Guid GoalNodeId { get; }
    public SearchAlgorithm Algorithm { get; }
    public CostMetric CostMetric { get; }
    public Guid? ComparisonSessionId { get; }
    public bool RecordSteps { get; }

    // TODO (Rol 4): HeuristicOptions dev dalına eklendiğinde buraya nullable olarak eklenecek.

    public SearchRequest(
        Graph graph,
        Guid startNodeId,
        Guid goalNodeId,
        SearchAlgorithm algorithm,
        CostMetric costMetric,
        Guid? comparisonSessionId = null,
        bool recordSteps = true)
    {
        Graph = graph ?? throw new ArgumentNullException(nameof(graph));

        if (startNodeId == Guid.Empty)
        {
            throw new ArgumentException("Başlangıç düğüm kimliği boş olamaz.", nameof(startNodeId));
        }

        if (goalNodeId == Guid.Empty)
        {
            throw new ArgumentException("Hedef düğüm kimliği boş olamaz.", nameof(goalNodeId));
        }

        if (!graph.Nodes.ContainsKey(startNodeId))
        {
            throw new ArgumentException($"Başlangıç düğümü grafta bulunamadı: {startNodeId}", nameof(startNodeId));
        }

        if (!graph.Nodes.ContainsKey(goalNodeId))
        {
            throw new ArgumentException($"Hedef düğümü grafta bulunamadı: {goalNodeId}", nameof(goalNodeId));
        }

        if (!Enum.IsDefined(typeof(SearchAlgorithm), algorithm))
        {
            throw new ArgumentOutOfRangeException(nameof(algorithm), "Tanımsız arama algoritması.");
        }

        if (!Enum.IsDefined(typeof(CostMetric), costMetric))
        {
            throw new ArgumentOutOfRangeException(nameof(costMetric), "Tanımsız maliyet ölçütü.");
        }

        if (comparisonSessionId.HasValue && comparisonSessionId.Value == Guid.Empty)
        {
            throw new ArgumentException("Karşılaştırma oturum kimliği Guid.Empty olamaz.", nameof(comparisonSessionId));
        }

        StartNodeId = startNodeId;
        GoalNodeId = goalNodeId;
        Algorithm = algorithm;
        CostMetric = costMetric;
        ComparisonSessionId = comparisonSessionId;
        RecordSteps = recordSteps;
    }
}
