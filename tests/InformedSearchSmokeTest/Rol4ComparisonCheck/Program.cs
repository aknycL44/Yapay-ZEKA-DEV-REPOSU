using System;
using System.Linq;
using System.Collections.Generic;
using SmartHospital.Core.Comparison;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;
using SmartHospital.Search.Informed;
using SmartHospital.Search.Uninformed;

ISearchAlgorithm[] algorithms =
{
    new BreadthFirstSearch(),
    new DepthFirstSearch(),
    new UniformCostSearch(),
    new GreedyBestFirstSearch(),
    new AStarSearch()
};

int passed = 0;
int failed = 0;

void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

void Equal(double? actual, double expected)
{
    Check(
        actual.HasValue &&
        double.IsFinite(actual.Value) &&
        Math.Abs(actual.Value - expected) <= 1e-9,
        $"Beklenen: {expected}, Gerçek: {actual}");
}

void Test(string name, Action action)
{
    try
    {
        action();
        passed++;
        Console.WriteLine($"[BAŞARILI] {name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"[BAŞARISIZ] {name}: {ex.Message}");
    }
}

Node MakeNode(string name, double x, double y)
{
    return new Node(
        Guid.NewGuid(),
        name,
        NodeKind.Intersection,
        new MapPoint(x, y));
}

Edge MakeEdge(Node from, Node to,
    double length, double speed = 5)
{
    return new Edge(
        Guid.NewGuid(),
        from.NodeId,
        to.NodeId,
        length,
        speed);
}

// İki alternatif rota, aynı graf üzerinde farklı seçim davranışlarını gösterir.
var s = MakeNode("S", 0, 0);
var a = MakeNode("A", 4, 0);
var b = MakeNode("B", 0, 3);
var goal = MakeNode("H", 5, 0);

var sa = MakeEdge(s, a, 4);
var ah = MakeEdge(a, goal, 20);
var sb = MakeEdge(s, b, 3);
var bh = MakeEdge(b, goal, 8);

var graphId = Guid.NewGuid();

var graph = new Graph(
    graphId,
    new[] { s, a, b, goal },
    new[] { sa, ah, sb, bh });

// Tek karşılaştırma oturumunda beş algoritmaya aynı arama koşulları verilir.
SearchResult[] Compare(
    Node start,
    Node target,
    CostMetric metric,
    HeuristicKind kind,
    bool recordSteps)
{
    var session = new ComparisonSession(
        Guid.NewGuid(),
        graphId,
        start.NodeId,
        target.NodeId,
        metric);

    var options = new HeuristicOptions(kind, 10);

    var results = new List<SearchResult>();

    // Sezgisel ayarlar yalnızca Greedy ve A* isteklerine eklenir.
    foreach (var algorithm in algorithms)
    {
        bool informed =
            algorithm.Algorithm == SearchAlgorithm.AStar ||
            algorithm.Algorithm == SearchAlgorithm.GreedyBestFirst;

        var request = new SearchRequest(
            graph,
            session.StartNodeId,
            session.GoalNodeId,
            algorithm.Algorithm,
            session.CostMetric,
            comparisonSessionId: session.ComparisonSessionId,
            recordSteps: recordSteps,
            heuristicOptions: informed ? options : null);

        var result = algorithm.Search(request);

        Check(result.Algorithm == algorithm.Algorithm,
            "Algoritma kimliği hatalı.");

        Check(result.ComparisonSessionId ==
              session.ComparisonSessionId,
            "Oturum kimliği korunmadı.");

        Check(result.StartNodeId == session.StartNodeId &&
              result.GoalNodeId == session.GoalNodeId,
            "Başlangıç veya hedef uyumsuz.");

        Check(result.CostMetric == session.CostMetric,
            "Maliyet ölçütü uyumsuz.");

        Check(double.IsFinite(result.ElapsedMilliseconds) &&
              result.ElapsedMilliseconds >= 0,
            "Geçersiz işlem süresi.");

        if (!recordSteps)
        {
            Check(result.Steps.Count == 0,
                "İz kaydı kapalı olmasına rağmen adım var.");
        }

        results.Add(result);
    }

    Check(results.Count == 5,
        "Beş algoritmanın tamamı çalışmadı.");

    Check(results.Select(x => x.Algorithm)
        .Distinct().Count() == 5,
        "Tekrarlanan algoritma var.");

    return results.ToArray();
}

// Maliyet, algoritmanın bildirdiği değerden bağımsız olarak graf kenarlarından toplanır.
void VerifyFoundRoute(SearchResult result)
{
    Check(result.Status == SearchStatus.PathFound,
        "Rota bulunamadı.");

    Guid current = result.StartNodeId;

    double distance = 0;
    double duration = 0;

    var visited = new HashSet<Guid> { current };

    foreach (var segment in result.RouteSegments)
    {
        Check(graph.Edges.ContainsKey(segment.EdgeId),
            "Bilinmeyen kenar.");

        var edge = graph.Edges[segment.EdgeId];

        Check(edge.FromNodeId == current,
            "Rota yönü veya bağlantısı hatalı.");

        Check(segment.FromNodeId == edge.FromNodeId &&
              segment.ToNodeId == edge.ToNodeId,
            "Rota parçasının kimlikleri hatalı.");

        current = edge.ToNodeId;

        Check(visited.Add(current),
            "Rotada döngü var.");

        distance += edge.LengthMetres;
        duration += edge.FreeFlowDurationSeconds;
    }

    Check(current == result.GoalNodeId,
        "Rota hedefte bitmiyor.");

    Equal(result.TotalDistanceMetres, distance);
    Equal(result.EstimatedTravelSeconds, duration);

    Equal(result.TotalCost,
        result.CostMetric == CostMetric.Distance
            ? distance
            : duration);
}

void PrintResults(SearchResult[] results)
{
    Console.WriteLine();

    Console.WriteLine(
        $"{"Algoritma",-20} " +
        $"{"Maliyet",10} " +
        $"{"Mesafe(m)",12} " +
        $"{"Yol(s)",10} " +
        $"{"Geçen ms*",12} " +
        $"{"Düğüm",8}");

    foreach (var result in results)
    {
        Console.WriteLine(
            $"{result.Algorithm,-20} " +
            $"{result.TotalCost,10:F4} " +
            $"{result.TotalDistanceMetres,12:F4} " +
            $"{result.EstimatedTravelSeconds,10:F4} " +
            $"{result.ElapsedMilliseconds,12:F6} " +
            $"{result.ExpandedNodeCount,8}");
    }

    Console.WriteLine(
        "* Algoritmanın raporladığı geçen süre; CPU zamanı değildir.");

    Console.WriteLine();
}

// İki sezgisel ve iki maliyet ölçütü ayrı ayrı karşılaştırılır.
foreach (var kind in Enum.GetValues<HeuristicKind>())
{
    foreach (var metric in Enum.GetValues<CostMetric>())
    {
        Test($"{kind} / {metric}: beş algoritma", () =>
        {
            var results = Compare(
                s, goal, metric, kind, true);

            foreach (var result in results)
                VerifyFoundRoute(result);

            var ucs = results.Single(
                x => x.Algorithm == SearchAlgorithm.Ucs);

            var astar = results.Single(
                x => x.Algorithm == SearchAlgorithm.AStar);

            var greedy = results.Single(
                x => x.Algorithm == SearchAlgorithm.GreedyBestFirst);

            double optimum =
                metric == CostMetric.Distance ? 11 : 2.2;

            double greedyCost =
                metric == CostMetric.Distance ? 24 : 4.8;

            Equal(ucs.TotalCost, optimum);
            Equal(astar.TotalCost, optimum);
            Equal(greedy.TotalCost, greedyCost);

            foreach (var result in results)
            {
                Check(result.TotalCost.HasValue &&
                      result.TotalCost.Value >= optimum - 1e-9,
                    "Optimum referanstan düşük maliyet bulundu.");
            }

            PrintResults(results);

            // İz açık ve kapalı çalıştırmalarda rota, maliyet ve düğüm sayısı aynı kalmalıdır.
            var withoutTrace = Compare(
                s, goal, metric, kind, false);

            foreach (var first in results)
            {
                var second = withoutTrace.Single(
                    x => x.Algorithm == first.Algorithm);

                VerifyFoundRoute(second);

                Equal(second.TotalCost,
                    first.TotalCost ??
                    throw new InvalidOperationException(
                        "Maliyet eksik."));

                Check(first.ExpandedNodeCount ==
                      second.ExpandedNodeCount,
                    "İz ayarı düğüm sayısını değiştirdi.");

                Check(first.RouteSegments.Select(x => x.EdgeId)
                    .SequenceEqual(
                        second.RouteSegments.Select(x => x.EdgeId)),
                    "İz ayarı rotayı değiştirdi.");
            }
        });
    }
}

Test("Beş algoritma: başlangıç hedefe eşit", () =>
{
    var results = Compare(
        s, s,
        CostMetric.Distance,
        HeuristicKind.Euclidean,
        true);

    foreach (var result in results)
    {
        Check(result.Status == SearchStatus.AlreadyAtGoal,
            "Sonuç durumu hatalı.");

        Equal(result.TotalCost, 0);
        Equal(result.TotalDistanceMetres, 0);
        Equal(result.EstimatedTravelSeconds, 0);

        Check(result.RouteSegments.Count == 0,
            "Gereksiz rota oluşturuldu.");
    }
});

Test("Beş algoritma: erişilemeyen hedef", () =>
{
    var results = Compare(
        goal, s,
        CostMetric.Distance,
        HeuristicKind.Euclidean,
        true);

    foreach (var result in results)
    {
        Check(result.Status == SearchStatus.TargetUnreachable,
            "Erişilemeyen hedefe rota bulundu.");

        Check(result.TotalCost is null &&
              result.TotalDistanceMetres is null &&
              result.EstimatedTravelSeconds is null &&
              result.RouteSegments.Count == 0,
            "Erişilemeyen hedef sonucu hatalı.");
    }
});

Console.WriteLine("=== BEŞ ALGORİTMA TEST ÖZETİ ===");
Console.WriteLine($"Toplam: {passed + failed}");
Console.WriteLine($"Başarılı: {passed}");
Console.WriteLine($"Başarısız: {failed}");

return failed == 0 ? 0 : 1;
