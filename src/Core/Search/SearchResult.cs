using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SmartHospital.Core.Search;
//Arama bittiginde donen metrikleri tutar
public class SearchResult
{
    public SearchAlgorithm Algorithm { get; }
    public SearchStatus Status { get; }
    public Guid? ComparisonSessionId { get; }
    public Guid StartNodeId { get; }
    public Guid GoalNodeId { get; }
    public CostMetric CostMetric { get; }
    public double? TotalCost { get; }
    public double? TotalDistanceMetres { get; }
    public double? EstimatedTravelSeconds { get; } //Ambulansin gidecegi tahmini sure
    public double ElapsedMilliseconds { get; } //Algoritmanin calisma suresi
    public int ExpandedNodeCount { get; }
    public IReadOnlyList<RouteSegment> RouteSegments { get; }
    public IReadOnlyList<SearchStep> Steps { get; }

    public SearchResult(
        SearchAlgorithm algorithm,
        SearchStatus status,
        Guid? comparisonSessionId,
        Guid startNodeId,
        Guid goalNodeId,
        CostMetric costMetric,
        double? totalCost,
        double? totalDistanceMetres,
        double? estimatedTravelSeconds,
        double elapsedMilliseconds,
        int expandedNodeCount,
        IEnumerable<RouteSegment> routeSegments,
        IEnumerable<SearchStep> steps)
    {
        if (!Enum.IsDefined(typeof(SearchAlgorithm), algorithm))
        {
            throw new ArgumentOutOfRangeException(nameof(algorithm), "Tanımsız arama algoritması.");
        }

        if (!Enum.IsDefined(typeof(SearchStatus), status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), "Tanımsız arama durumu.");
        }

        if (comparisonSessionId.HasValue && comparisonSessionId.Value == Guid.Empty)
        {
            throw new ArgumentException("Karşılaştırma oturum kimliği Guid.Empty olamaz.", nameof(comparisonSessionId));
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

        if (!double.IsFinite(elapsedMilliseconds) || elapsedMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsedMilliseconds), "İşlem süresi sonlu ve negatif olmayan bir değer olmalıdır.");
        }

        if (expandedNodeCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(expandedNodeCount), "Genişletilen düğüm sayısı negatif olamaz.");
        }

        if (routeSegments is null)
        {
            throw new ArgumentNullException(nameof(routeSegments));
        }

        if (steps is null)
        {
            throw new ArgumentNullException(nameof(steps));
        }

        var segmentCopy = new List<RouteSegment>();
        foreach (var segment in routeSegments)
        {
            if (segment is null)
            {
                throw new ArgumentException("Rota listesi null eleman içeremez.", nameof(routeSegments));
            }
            segmentCopy.Add(segment);
        }

        var stepCopy = new List<SearchStep>();
        foreach (var step in steps)
        {
            if (step is null)
            {
                throw new ArgumentException("Adım listesi null eleman içeremez.", nameof(steps));
            }
            stepCopy.Add(step);
        }

        ValidateStatusConsistency(status, startNodeId, goalNodeId, totalCost, totalDistanceMetres, estimatedTravelSeconds, segmentCopy.Count);

        Algorithm = algorithm;
        Status = status;
        ComparisonSessionId = comparisonSessionId;
        StartNodeId = startNodeId;
        GoalNodeId = goalNodeId;
        CostMetric = costMetric;
        TotalCost = totalCost;
        TotalDistanceMetres = totalDistanceMetres;
        EstimatedTravelSeconds = estimatedTravelSeconds;
        ElapsedMilliseconds = elapsedMilliseconds;
        ExpandedNodeCount = expandedNodeCount;
        RouteSegments = new ReadOnlyCollection<RouteSegment>(segmentCopy);
        Steps = new ReadOnlyCollection<SearchStep>(stepCopy);
    }

    private static void ValidateStatusConsistency(
        SearchStatus status,
        Guid startNodeId,
        Guid goalNodeId,
        double? totalCost,
        double? totalDistanceMetres,
        double? estimatedTravelSeconds,
        int segmentCount)
    {
        if (status == SearchStatus.TargetUnreachable)
        {
            if (segmentCount != 0 || totalCost.HasValue || totalDistanceMetres.HasValue || estimatedTravelSeconds.HasValue)
            {
                throw new ArgumentException("Erişilemeyen hedef durumunda rota boş, maliyet ve süre değerleri null olmalıdır.");
            } //0 olursa basladigi gibi hedefte olmus olur o yuzden null.
            return;
        }

        if (status == SearchStatus.AlreadyAtGoal)
        {
            if (startNodeId != goalNodeId || segmentCount != 0 || totalCost != 0 || totalDistanceMetres != 0 || estimatedTravelSeconds != 0)
            {
                throw new ArgumentException("Başlangıç hedefe eşitse rota boş ve maliyet/mesafe/süre değerleri 0 olmalıdır.");
            }
            return;
        }

        if (segmentCount == 0)
        {
            throw new ArgumentException("Rota bulundu durumunda en az bir rota parçası olmalıdır.");
        }

        if (!totalCost.HasValue || !double.IsFinite(totalCost.Value) || totalCost.Value <= 0 ||
            !totalDistanceMetres.HasValue || !double.IsFinite(totalDistanceMetres.Value) || totalDistanceMetres.Value <= 0 ||
            !estimatedTravelSeconds.HasValue || !double.IsFinite(estimatedTravelSeconds.Value) || estimatedTravelSeconds.Value <= 0)
        {
            throw new ArgumentException("Rota bulundu durumunda maliyet, mesafe ve yolculuk süresi sonlu ve pozitif olmalıdır.");
        }
    }
}
