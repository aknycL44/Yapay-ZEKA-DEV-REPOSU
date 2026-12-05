using System;
using System.Reflection;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;
using SmartHospital.Core.Contracts;
using SmartHospital.Search.Uninformed;

int passed = 0;
int failed = 0;

// HeuristicEvaluator internal olduğu için doğrudan erişim yerine reflection kullanılır.
var evaluatorType = typeof(UniformCostSearch).Assembly.GetType(
    "SmartHospital.Search.Informed.HeuristicEvaluator",
    throwOnError: true)!;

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
        Console.WriteLine(
            $"[BAŞARISIZ] {name}: {ex.GetType().Name}: {ex.Message}");
    }
}

// Ondalıklı hesaplarda küçük yuvarlama farklarına izin verilir.
void Equal(double actual, double expected)
{
    if (!double.IsFinite(actual) ||
        Math.Abs(actual - expected) > 1e-9)
    {
        throw new Exception(
            $"Beklenen: {expected}, Gerçek: {actual}");
    }
}

void Reject<T>(Action action) where T : Exception
{
    try
    {
        action();
    }
    catch (T)
    {
        return;
    }

    throw new Exception("Beklenen istisna oluşmadı.");
}

// (0,0) ve (3,4) noktaları arasında Manhattan 7 m, Euclidean 5 m olur.
(Graph Graph, Guid Start, Guid Goal) MakeGraph(
    double length, double speed)
{
    var start = new Node(
        Guid.NewGuid(),
        "A",
        NodeKind.Intersection,
        new MapPoint(0, 0));

    var goal = new Node(
        Guid.NewGuid(),
        "B",
        NodeKind.HospitalEntrance,
        new MapPoint(3, 4));

    var edge = new Edge(
        Guid.NewGuid(),
        start.NodeId,
        goal.NodeId,
        length,
        speed);

    var graph = new Graph(
        Guid.NewGuid(),
        new[] { start, goal },
        new[] { edge });

    return (graph, start.NodeId, goal.NodeId);
}

SearchRequest Request(
    (Graph Graph, Guid Start, Guid Goal) data,
    SearchAlgorithm algorithm,
    CostMetric metric,
    HeuristicOptions? options = null)
{
    return new SearchRequest(
        data.Graph,
        data.Start,
        data.Goal,
        algorithm,
        metric,
        heuristicOptions: options);
}

// Reflection istisnaları sarmalayabilir; asıl hatayı test etmek için iç istisna alınır.
object CreateEvaluator(SearchRequest request)
{
    try
    {
        return Activator.CreateInstance(
            evaluatorType,
            new object[] { request })!;
    }
    catch (TargetInvocationException ex)
        when (ex.InnerException is not null)
    {
        throw ex.InnerException!;
    }
}

double Estimate(SearchRequest request, Guid nodeId)
{
    var evaluator = CreateEvaluator(request);

    try
    {
        return (double)evaluatorType
            .GetMethod("Estimate")!
            .Invoke(evaluator, new object[] { nodeId })!;
    }
    catch (TargetInvocationException ex)
        when (ex.InnerException is not null)
    {
        throw ex.InnerException!;
    }
}

// Kenar uzunluğu ve hız değiştirilerek geçerli ve geçersiz graflar oluşturulur.
var normal = MakeGraph(7, 5);
var diagonal = MakeGraph(5, 5);
var fast = MakeGraph(7, 8);

var manhattan = new HeuristicOptions(
    HeuristicKind.Manhattan);

var euclidean = new HeuristicOptions(
    HeuristicKind.Euclidean);

var manhattanTime = new HeuristicOptions(
    HeuristicKind.Manhattan, 5);

var euclideanTime = new HeuristicOptions(
    HeuristicKind.Euclidean, 5);

Test("Manhattan mesafe = 7 m", () =>
    Equal(Estimate(
        Request(normal, SearchAlgorithm.AStar,
            CostMetric.Distance, manhattan),
        normal.Start), 7));

Test("Euclidean mesafe = 5 m", () =>
    Equal(Estimate(
        Request(normal, SearchAlgorithm.AStar,
            CostMetric.Distance, euclidean),
        normal.Start), 5));

Test("Manhattan süre = 1.4 s", () =>
    Equal(Estimate(
        Request(normal, SearchAlgorithm.AStar,
            CostMetric.Duration, manhattanTime),
        normal.Start), 1.4));

Test("Euclidean süre = 1 s", () =>
    Equal(Estimate(
        Request(normal, SearchAlgorithm.AStar,
            CostMetric.Duration, euclideanTime),
        normal.Start), 1));

Test("Hedef düğümde h = 0", () =>
{
    foreach (var algorithm in new[]
    {
        SearchAlgorithm.AStar,
        SearchAlgorithm.GreedyBestFirst
    })
    {
        foreach (var options in new[]
        {
            manhattanTime, euclideanTime
        })
        {
            foreach (var metric in new[]
            {
                CostMetric.Distance,
                CostMetric.Duration
            })
            {
                Equal(Estimate(
                    Request(normal, algorithm, metric, options),
                    normal.Goal), 0);
            }
        }
    }
});

Test("Eksik sezgisel ayar reddedilir", () =>
{
    foreach (var algorithm in new[]
    {
        SearchAlgorithm.AStar,
        SearchAlgorithm.GreedyBestFirst
    })
    {
        Reject<ArgumentNullException>(() =>
            Request(normal, algorithm, CostMetric.Distance));
    }
});

Test("NAV-14: Eksik maksimum hız reddedilir", () =>
{
    foreach (var algorithm in new[]
    {
        SearchAlgorithm.AStar,
        SearchAlgorithm.GreedyBestFirst
    })
    {
        Reject<ArgumentException>(() =>
            Request(normal, algorithm,
                CostMetric.Duration, euclidean));
    }
});

Test("NAV-15: 8 m/s yol için 5 m/s reddedilir", () =>
    Reject<ArgumentException>(() =>
        CreateEvaluator(
            Request(fast, SearchAlgorithm.AStar,
                CostMetric.Duration, euclideanTime))));

Test("Geçerli maksimum hız kabul edilir", () =>
    Equal(Estimate(
        Request(fast, SearchAlgorithm.AStar,
            CostMetric.Duration,
            new HeuristicOptions(
                HeuristicKind.Euclidean, 8)),
        fast.Start), 0.625));

Test("Geçersiz Manhattan geometrisi reddedilir", () =>
    Reject<ArgumentException>(() =>
        CreateEvaluator(
            Request(diagonal, SearchAlgorithm.AStar,
                CostMetric.Distance, manhattan))));

Test("Euclidean çapraz yol kabul edilir", () =>
    Equal(Estimate(
        Request(diagonal, SearchAlgorithm.AStar,
            CostMetric.Distance, euclidean),
        diagonal.Start), 5));

Test("Bilinmeyen düğüm reddedilir", () =>
    Reject<ArgumentException>(() =>
        Estimate(
            Request(normal, SearchAlgorithm.AStar,
                CostMetric.Distance, euclidean),
            Guid.Empty)));

Test("Greedy ve A* aynı sezgisel hesabı kullanır", () =>
{
    foreach (var metric in new[]
    {
        CostMetric.Distance, CostMetric.Duration
    })
    {
        foreach (var options in new[]
        {
            manhattanTime, euclideanTime
        })
        {
            var a = Request(normal, SearchAlgorithm.AStar,
                metric, options);

            var b = Request(normal,
                SearchAlgorithm.GreedyBestFirst,
                metric, options);

            Equal(
                Estimate(a, normal.Start),
                Estimate(b, normal.Start));
        }
    }
});

// Yeni sezgisel parametre, bilgisiz aramaların eski kullanımını bozmamalıdır.
ISearchAlgorithm[] algorithms =
{
    new BreadthFirstSearch(),
    new DepthFirstSearch(),
    new UniformCostSearch()
};

foreach (var algorithm in algorithms)
{
    Test($"{algorithm.Algorithm} geriye dönük uyumluluk", () =>
    {
        foreach (var metric in new[]
        {
            CostMetric.Distance, CostMetric.Duration
        })
        {
            var request = new SearchRequest(
                normal.Graph,
                normal.Start,
                normal.Goal,
                algorithm.Algorithm,
                metric);

            var result = algorithm.Search(request);

            if (result.Status != SearchStatus.PathFound)
                throw new Exception("Rota bulunamadı.");

            if (result.RouteSegments.Count != 1)
                throw new Exception("Rota parça sayısı hatalı.");

            Equal(result.TotalDistanceMetres!.Value, 7);
            Equal(result.EstimatedTravelSeconds!.Value, 1.4);
            Equal(result.TotalCost!.Value,
                metric == CostMetric.Distance ? 7 : 1.4);
        }
    });
}

Console.WriteLine();
// Geometrik toleransla kabul edilen kısa kenarda h gerçek maliyeti aşmamalıdır.
Test("Euclidean tolerans: mesafe alt sınırı", () =>
{
    var data = MakeGraph(4.9999995, 5);

    foreach (var algorithm in new[]
    {
        SearchAlgorithm.AStar,
        SearchAlgorithm.GreedyBestFirst
    })
    {
        double h = Estimate(
            Request(data, algorithm,
                CostMetric.Distance, euclidean),
            data.Start);

        Equal(h, 4.9999995);

        if (h > 4.9999995)
            throw new Exception("Sezgisel maliyet gerçek maliyeti aştı.");
    }
});

Test("Euclidean tolerans: süre alt sınırı", () =>
{
    var data = MakeGraph(4.9999995, 5);

    double h = Estimate(
        Request(data, SearchAlgorithm.AStar,
            CostMetric.Duration, euclideanTime),
        data.Start);

    double realCost = 4.9999995 / 5;

    Equal(h, realCost);

    if (h > realCost)
        throw new Exception("Süre tahmini gerçek süreyi aştı.");
});

// Tutarlılık kontrolü: h(A), A-B kenar maliyeti ile h(B) toplamını aşmamalıdır.
Test("Çok kenarlı grafta sezgisel tutarlılık", () =>
{
    var a = new Node(Guid.NewGuid(), "A",
        NodeKind.Intersection, new MapPoint(0, 0));

    var b = new Node(Guid.NewGuid(), "B",
        NodeKind.Intersection, new MapPoint(3, 4));

    var c = new Node(Guid.NewGuid(), "C",
        NodeKind.HospitalEntrance, new MapPoint(6, 8));

    var ab = new Edge(Guid.NewGuid(),
        a.NodeId, b.NodeId, 4.9999995, 5);

    var bc = new Edge(Guid.NewGuid(),
        b.NodeId, c.NodeId, 5, 5);

    var graph = new Graph(
        Guid.NewGuid(),
        new[] { a, b, c },
        new[] { ab, bc });

    foreach (var metric in new[]
    {
        CostMetric.Distance,
        CostMetric.Duration
    })
    {
        var request = new SearchRequest(
            graph, a.NodeId, c.NodeId,
            SearchAlgorithm.AStar,
            metric,
            heuristicOptions: euclideanTime);

        double ha = Estimate(request, a.NodeId);
        double hb = Estimate(request, b.NodeId);
        double hc = Estimate(request, c.NodeId);

        double costAB = metric == CostMetric.Distance
            ? ab.LengthMetres : ab.FreeFlowDurationSeconds;

        double costBC = metric == CostMetric.Distance
            ? bc.LengthMetres : bc.FreeFlowDurationSeconds;

        Equal(hc, 0);

        if (ha > costAB + costBC)
            throw new Exception("Toplam maliyet alt sınırı bozuldu.");

        if (ha > costAB + hb + 1e-12)
            throw new Exception("A-B sezgisel tutarsızlığı.");

        if (hb > costBC + hc + 1e-12)
            throw new Exception("B-C sezgisel tutarsızlığı.");
    }
});

Test("Manhattan geçersiz geometri reddedilir", () =>
{
    var data = MakeGraph(6.9999995, 5);

    Reject<ArgumentException>(() =>
        CreateEvaluator(
            Request(data, SearchAlgorithm.AStar,
                CostMetric.Distance, manhattan)));
});

// Aşırı küçük uzunluk ve büyük hız, süreyi sayısal olarak sıfıra indirebilir.
Test("Sıfıra yuvarlanan yolculuk süresi reddedilir", () =>
{
    var a = new Node(Guid.NewGuid(), "A",
        NodeKind.Intersection, new MapPoint(0, 0));

    var b = new Node(Guid.NewGuid(), "B",
        NodeKind.HospitalEntrance, new MapPoint(0, 0));

    var edge = new Edge(Guid.NewGuid(),
        a.NodeId, b.NodeId, double.Epsilon, 2);

    var graph = new Graph(
        Guid.NewGuid(),
        new[] { a, b },
        new[] { edge });

    if (edge.FreeFlowDurationSeconds != 0)
        throw new Exception("Sınır durumu oluşturulamadı.");

    foreach (var metric in new[]
    {
        CostMetric.Distance,
        CostMetric.Duration
    })
    {
        Reject<ArgumentException>(() =>
            CreateEvaluator(
                new SearchRequest(
                    graph, a.NodeId, b.NodeId,
                    SearchAlgorithm.AStar,
                    metric,
                    heuristicOptions: euclideanTime)));
    }
});

Console.WriteLine();

Console.WriteLine("=== TEST ÖZETİ ===");
Console.WriteLine($"Toplam: {passed + failed}");
Console.WriteLine($"Başarılı: {passed}");
Console.WriteLine($"Başarısız: {failed}");

return failed == 0 ? 0 : 1;
