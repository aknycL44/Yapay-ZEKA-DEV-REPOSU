using System;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;

namespace SmartHospital.Search.Informed;

/// <summary>
/// Bilgili arama algoritmaları için ortak sezgisel
/// maliyet hesaplamalarını ve graf uygunluk kontrollerini sağlar.
/// </summary>
internal sealed class HeuristicEvaluator
{
    // Graph modelindeki geometrik tolerans ile uyumlu olmalıdır.
    private const double GeometricToleranceMetres = 1e-6;

    private readonly Graph _graph;
    private readonly MapPoint _goalPosition;
    private readonly CostMetric _costMetric;
    private readonly HeuristicOptions _options;
    private readonly double _distanceScale;

    public HeuristicEvaluator(SearchRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        _graph = request.Graph;
        _costMetric = request.CostMetric;

        _options = request.HeuristicOptions
            ?? throw new ArgumentException(
                "Sezgisel ayarlar belirtilmelidir.",
                nameof(request));

        _goalPosition =
            _graph.Nodes[request.GoalNodeId].Position;

        // Greedy ve A* aynı graf uygunluk kontrolünü ve ölçek katsayısını kullanır.
        _distanceScale = ValidateGraph();
    }

    /// <summary>
    /// Düğümden hedefe kalan sezgisel maliyeti hesaplar.
    /// Mesafe için metre, süre için saniye döndürür.
    /// </summary>
    public double Estimate(Guid nodeId)
    {
        if (!_graph.Nodes.TryGetValue(nodeId, out var node))
        {
            throw new ArgumentException(
                $"Düğüm grafta bulunamadı: {nodeId}",
                nameof(nodeId));
        }

        double distance = CalculateDistance(
            node.Position,
            _goalPosition,
            _options.Kind);

        distance *= _distanceScale;

        // Süre tahmininde hız üst sınırı kullanılarak iyimser bir süre elde edilir.
        // Böylece A* içindeki g ve h aynı maliyet biriminde kalır.
        double estimate = _costMetric switch
        {
            CostMetric.Distance => distance,

            CostMetric.Duration =>
                distance /
                (_options.MaximumSpeedMetresPerSecond
                    ?? throw new InvalidOperationException(
                        "Maksimum hız belirtilmemiş.")),

            _ => throw new InvalidOperationException(
                "Desteklenmeyen maliyet ölçütü.")
        };

        if (!double.IsFinite(estimate) || estimate < 0)
        {
            throw new InvalidOperationException(
                "Sezgisel maliyet sonlu ve negatif olmayan bir değer olmalıdır.");
        }

        return estimate;
    }

    /// <summary>
    /// Grafın sezgisel aramaya uygunluğunu doğrular.
    /// Gerekirse güvenli geometrik ölçek katsayısını hesaplar.
    /// </summary>
    private double ValidateGraph()
    {
        double? maximumSpeed =
            _options.MaximumSpeedMetresPerSecond;

        if (_costMetric == CostMetric.Duration &&
            (!maximumSpeed.HasValue ||
             !double.IsFinite(maximumSpeed.Value) ||
             maximumSpeed.Value <= 0))
        {
            throw new ArgumentException(
                "Süre tabanlı arama için sonlu ve pozitif bir hız üst sınırı gereklidir.");
        }

        // Tüm kenarlarda seçilen uzaklık formülü güvenli bir alt sınır olmalıdır.
        // Normalde katsayı 1 kalır; yalnızca izin verilen toleransta küçülür.
        double distanceScale = 1.0;

        foreach (var edge in _graph.Edges.Values)
        {
            if (!double.IsFinite(edge.FreeFlowDurationSeconds) ||
                edge.FreeFlowDurationSeconds <= 0)
            {
                throw new ArgumentException(
                    $"Geçersiz yolculuk süresi. Kenar: {edge.EdgeId}.");
            }

            var fromNode = _graph.Nodes[edge.FromNodeId];
            var toNode = _graph.Nodes[edge.ToNodeId];

            double geometricDistance = CalculateDistance(
                fromNode.Position,
                toNode.Position,
                _options.Kind);

            if (edge.LengthMetres < geometricDistance)
            {
                // Kısa çapraz yollar Manhattan tahminini geçersiz kılabilir.
                // Sadece Öklid uzaklığı için grafın sayısal toleransına izin verilir.
                bool toleranceAllowed =
                    _options.Kind == HeuristicKind.Euclidean &&
                    edge.LengthMetres + GeometricToleranceMetres
                        >= geometricDistance;

                if (!toleranceAllowed)
                {
                    throw new ArgumentException(
                        $"Seçilen {_options.Kind} sezgiseli " +
                        $"graf ile uyumlu değil. Kenar: {edge.EdgeId}. " +
                        $"Yol uzunluğu: {edge.LengthMetres} m, " +
                        $"geometrik uzaklık: {geometricDistance} m.");
                }

                // Tolerans nedeniyle sezgisel tahminin
                // gerçek maliyeti aşmasını önlemek için
                // bütün grafa uygulanacak katsayı küçültülür.
                double edgeScale =
                    edge.LengthMetres / geometricDistance;

                // Bölme işlemindeki yukarı yönlü
                // kayan nokta yuvarlamasına karşı önlem.
                edgeScale = Math.BitDecrement(edgeScale);

                if (!double.IsFinite(edgeScale) || edgeScale <= 0)
                {
                    throw new ArgumentException(
                        $"Güvenli geometrik ölçek hesaplanamadı. " +
                        $"Kenar: {edge.EdgeId}.");
                }

                // En küçük oran bütün kenarlar için ortak bir ölçek sağlar;
                // A* tahmininin gerçek maliyeti aşma riskini azaltır.
                distanceScale =
                    Math.Min(distanceScale, edgeScale);
            }

            // Üst sınır herhangi bir yol hızından düşükse süre tahmini fazla olabilir.
            if (_costMetric == CostMetric.Duration &&
                maximumSpeed.HasValue &&
                edge.FreeFlowSpeedMetresPerSecond >
                maximumSpeed.Value)
            {
                throw new ArgumentException(
                    $"Maksimum hız sınırı yetersiz. " +
                    $"Kenar: {edge.EdgeId}. " +
                    $"Yol hızı: {edge.FreeFlowSpeedMetresPerSecond} m/s, " +
                    $"hız üst sınırı: {maximumSpeed.Value} m/s.");
            }
        }

        return distanceScale;
    }

    /// <summary>
    /// İki koordinat arasındaki seçilmiş geometrik
    /// uzaklığı metre cinsinden hesaplar.
    /// </summary>
    private static double CalculateDistance(
        MapPoint from,
        MapPoint to,
        HeuristicKind kind)
    {
        double dx = to.XMetres - from.XMetres;
        double dy = to.YMetres - from.YMetres;

        // Manhattan: |dx| + |dy|. Euclidean: sqrt(dx² + dy²).
        // Hypot, kare alma sırasında oluşabilecek sayısal taşmalara karşı daha dayanıklıdır.
        double distance = kind switch
        {
            HeuristicKind.Manhattan =>
                Math.Abs(dx) + Math.Abs(dy),

            HeuristicKind.Euclidean =>
                double.Hypot(dx, dy),

            _ => throw new ArgumentOutOfRangeException(
                nameof(kind),
                "Desteklenmeyen sezgisel fonksiyon türü.")
        };

        if (!double.IsFinite(distance) || distance < 0)
        {
            throw new InvalidOperationException(
                "Geometrik uzaklık sonlu ve negatif olmayan bir değer olmalıdır.");
        }

        return distance;
    }
}
