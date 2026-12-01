using System;
using SmartHospital.Core.Search;

namespace SmartHospital.Core.Comparison;
//Sonucları tek cati alti toplamaca
public class ComparisonSession
{
    public Guid ComparisonSessionId { get; }
    public Guid GraphId { get; }
    public Guid StartNodeId { get; }
    public Guid GoalNodeId { get; }
    public CostMetric CostMetric { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public string? Description { get; }

    public ComparisonSession(
        Guid comparisonSessionId,
        Guid graphId,
        Guid startNodeId,
        Guid goalNodeId,
        CostMetric costMetric,
        DateTimeOffset? createdAtUtc = null,
        string? description = null)
    {
        if (comparisonSessionId == Guid.Empty)
        {
            throw new ArgumentException("Oturum kimliği boş olamaz.", nameof(comparisonSessionId));
        }

        if (graphId == Guid.Empty)
        {
            throw new ArgumentException("Graf kimliği boş olamaz.", nameof(graphId));
        }

        if (startNodeId == Guid.Empty)
        {
            throw new ArgumentException("Başlangıç düğüm kimliği boş olamaz.", nameof(startNodeId));
        }

        if (goalNodeId == Guid.Empty)
        {
            throw new ArgumentException("Hedef düğüm kimliği boş olamaz.", nameof(goalNodeId));
        }

        if (!Enum.IsDefined(typeof(CostMetric), costMetric))
        {
            throw new ArgumentOutOfRangeException(nameof(costMetric), "Tanımsız maliyet ölçütü.");
        }

        ComparisonSessionId = comparisonSessionId;
        GraphId = graphId;
        StartNodeId = startNodeId;
        GoalNodeId = goalNodeId;
        CostMetric = costMetric;
        CreatedAtUtc = createdAtUtc ?? DateTimeOffset.UtcNow;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
