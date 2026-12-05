using System;
using System.Linq;
using System.Collections.Generic;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;
using SmartHospital.Search.Informed;
using SmartHospital.Search.Uninformed;

int passed = 0;
int failed = 0;
int randomComparisons = 0;

var astar = new AStarSearch();
var ucs = new UniformCostSearch();
var sessionId = Guid.NewGuid();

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

void Check(bool condition, string message)
{
    if (!condition)
        throw new Exception(message);
}

void Equal(double? actual, double expected)
{
    Check(
        actual.HasValue &&
        double.IsFinite(actual.Value) &&
        Math.Abs(actual.Value - expected) <= 1e-9,
        $"Beklenen: {expected}, gerçek: {actual}");
}

void Reject(Action action)
{
    try
    {
        action();
    }
    catch (ArgumentException)
    {
        return;
    }

    throw new Exception("Geçersiz istek kabul edildi.");
}

Node MakeNode(string name, double x, double y)
{
    return new Node(
        Guid.NewGuid(),
        name,
        NodeKind.Intersection,
        new MapPoint(x, y));
}

Edge MakeEdge(
    Node from,
    Node to,
    double length,
    double speed = 5)
{
    return new Edge(
        Guid.NewGuid(),
        from.NodeId,
        to.NodeId,
        length,
        speed);
}

Graph MakeGraph(Node[] nodes, params Edge[] edges)
{
    return new Graph(Guid.NewGuid(), nodes, edges);
}

SearchRequest Request(
    Graph graph,
    Node start,
    Node goal,
    CostMetric metric = CostMetric.Distance,
    HeuristicKind kind = HeuristicKind.Euclidean,
    bool trace = true,
    double maximumSpeed = 10)
{
    return new SearchRequest(
        graph,
        start.NodeId,
        goal.NodeId,
        SearchAlgorithm.AStar,
        metric,
        comparisonSessionId: sessionId,
        recordSteps: trace,
        heuristicOptions: new HeuristicOptions(
            kind, maximumSpeed));
}

double EdgeCost(Edge edge, CostMetric metric)
{
    return metric == CostMetric.Distance
        ? edge.LengthMetres
        : edge.FreeFlowDurationSeconds;
}

// Dönen rotanın gerçek kenarları, yönü, döngüsüz oluşu ve maliyeti ayrı ayrı doğrulanır.
void VerifyRoute(
    SearchResult result,
    Graph graph,
    Node start,
    Node goal,
    CostMetric metric)
{
    Check(result.Algorithm == SearchAlgorithm.AStar,
        "Algoritma kimliği hatalı.");

    Check(result.Status == SearchStatus.PathFound,
        "Rota bulunamadı.");

    Check(result.ComparisonSessionId == sessionId,
        "Oturum kimliği hatalı.");

    Check(result.StartNodeId == start.NodeId &&
          result.GoalNodeId == goal.NodeId,
        "Başlangıç veya hedef kimliği hatalı.");

    Check(result.CostMetric == metric,
        "Maliyet ölçütü hatalı.");

    Guid current = start.NodeId;

    double distance = 0;
    double duration = 0;

    var visited = new HashSet<Guid> { current };

    foreach (var segment in result.RouteSegments)
    {
        Check(graph.Edges.ContainsKey(segment.EdgeId),
            "Grafta olmayan kenar kullanıldı.");

        var edge = graph.Edges[segment.EdgeId];

        Check(edge.FromNodeId == current,
            "Rota bağlantısı veya yönü hatalı.");

        Check(segment.FromNodeId == edge.FromNodeId &&
              segment.ToNodeId == edge.ToNodeId,
            "Rota parçasının kimlikleri hatalı.");

        current = edge.ToNodeId;

        Check(visited.Add(current),
            "Rotada gereksiz döngü var.");

        distance += edge.LengthMetres;
        duration += edge.FreeFlowDurationSeconds;
    }

    Check(current == goal.NodeId,
        "Rota hedefe ulaşmıyor.");

    Equal(result.TotalDistanceMetres, distance);
    Equal(result.EstimatedTravelSeconds, duration);

    Equal(result.TotalCost,
        metric == CostMetric.Distance
            ? distance
            : duration);

    Check(double.IsFinite(result.ElapsedMilliseconds) &&
          result.ElapsedMilliseconds >= 0,
        "Geçersiz işlem süresi.");
}

// Algoritmalardan bağımsız referans maliyet hesabı.
double ReferenceCost(
    Graph graph,
    Guid start,
    Guid goal,
    CostMetric metric)
{
    // Bellman-Ford: başlangıç dışındaki düğümlerin maliyeti ilk anda sonsuzdur.
    var costs = graph.Nodes.Keys.ToDictionary(
        id => id,
        id => double.PositiveInfinity);

    costs[start] = 0;

    // En fazla düğüm sayısı eksi bir turda kenarlar gevşetilir; değişim yoksa durulur.
    for (int i = 0; i < graph.Nodes.Count - 1; i++)
    {
        bool changed = false;

        foreach (var edge in graph.Edges.Values)
        {
            double candidate =
                costs[edge.FromNodeId] +
                EdgeCost(edge, metric);

            if (candidate < costs[edge.ToNodeId])
            {
                costs[edge.ToNodeId] = candidate;
                changed = true;
            }
        }

        if (!changed)
            break;
    }

    return costs[goal];
}

// A* maliyeti hem UCS hem de bağımsız Bellman-Ford hesabıyla karşılaştırılır.
void CompareWithReferences(
    Graph graph,
    Node start,
    Node goal,
    CostMetric metric,
    HeuristicKind kind)
{
    var result = astar.Search(
        Request(graph, start, goal,
            metric, kind, trace: false));

    var ucsResult = ucs.Search(
        new SearchRequest(
            graph,
            start.NodeId,
            goal.NodeId,
            SearchAlgorithm.Ucs,
            metric,
            comparisonSessionId: sessionId,
            recordSteps: false));

    double expected = ReferenceCost(
        graph, start.NodeId, goal.NodeId, metric);

    Check(result.Status == ucsResult.Status,
        "A* ve UCS durumları uyuşmuyor.");

    // Sonsuz referans maliyeti, hedefe ulaşan bir yol olmadığını gösterir.
    if (double.IsPositiveInfinity(expected))
    {
        Check(
            result.Status == SearchStatus.TargetUnreachable &&
            result.RouteSegments.Count == 0 &&
            result.TotalCost is null &&
            result.TotalDistanceMetres is null &&
            result.EstimatedTravelSeconds is null &&
            ucsResult.TotalCost is null,
            "Erişilemeyen hedef sonucu hatalı.");

        return;
    }

    if (start.NodeId == goal.NodeId)
    {
        Check(result.Status == SearchStatus.AlreadyAtGoal,
            "Başlangıç-hedef durumu hatalı.");

        Equal(result.TotalCost, 0);
        Equal(ucsResult.TotalCost, 0);
        return;
    }

    VerifyRoute(result, graph, start, goal, metric);

    Equal(result.TotalCost, expected);
    Equal(ucsResult.TotalCost, expected);

    Check(result.Steps.Count == 0,
        "Kapalı iz ayarına rağmen adım kaydı var.");
}

// İlk bulunan hedef yolu 24 m, daha sonra bulunan alternatif yol 11 m maliyetlidir.
var s = MakeNode("S", 0, 0);
var a = MakeNode("A", 4, 0);
var b = MakeNode("B", 0, 3);
var goal = MakeNode("H", 5, 0);

var sa = MakeEdge(s, a, 4);
var ah = MakeEdge(a, goal, 20);
var sb = MakeEdge(s, b, 3);
var bh = MakeEdge(b, goal, 8);

var graph = MakeGraph(
    new[] { s, a, b, goal },
    sa, ah, sb, bh);

Test("Mesafe optimalitesi: A* = UCS = 11 m", () =>
{
    foreach (var kind in Enum.GetValues<HeuristicKind>())
    {
        var result = astar.Search(
            Request(graph, s, goal, kind: kind));

        VerifyRoute(
            result, graph, s, goal, CostMetric.Distance);

        Equal(result.TotalCost, 11);

        Check(result.RouteSegments
            .Select(x => x.EdgeId)
            .SequenceEqual(new[] { sb.EdgeId, bh.EdgeId }),
            "Optimum rota seçilmedi.");

        CompareWithReferences(
            graph, s, goal, CostMetric.Distance, kind);
    }
});

Test("Süre optimalitesi: A* = UCS = 2.2 s", () =>
{
    foreach (var kind in Enum.GetValues<HeuristicKind>())
    {
        var result = astar.Search(
            Request(graph, s, goal,
                CostMetric.Duration, kind));

        VerifyRoute(
            result, graph, s, goal, CostMetric.Duration);

        Equal(result.TotalCost, 2.2);

        CompareWithReferences(
            graph, s, goal, CostMetric.Duration, kind);
    }
});

// Hedefin OPEN kaydında hem ilk g değeri hem de iyileştirilmiş g değeri aranır.
Test("Daha düşük g bulununca OPEN kaydı güncellenir", () =>
{
    var result = astar.Search(Request(graph, s, goal));

    var goalEntries = result.Steps
        .SelectMany(step => step.OpenList)
        .Where(entry => entry.NodeId == goal.NodeId)
        .ToArray();

    Check(goalEntries.Any(entry =>
        entry.G == 24 && entry.ParentNodeId == a.NodeId),
        "İlk hedef kaydı bulunamadı.");

    Check(goalEntries.Any(entry =>
        entry.G == 11 && entry.ParentNodeId == b.NodeId),
        "Daha iyi hedef kaydı bulunamadı.");

    Equal(result.TotalCost, 11);
});

// Her adımda tekil düğümler, OPEN/CLOSED ayrımı ve f = g + h ilişkisi sınanır.
Test("OPEN/CLOSED ve g-h-f tutarlılığı", () =>
{
    var result = astar.Search(Request(graph, s, goal));

    Check(result.ExpandedNodeCount == 4,
        "Genişletme sayacı hatalı.");

    Check(result.Steps.Count == 5,
        "Adım sayısı hatalı.");

    for (int i = 0; i < result.Steps.Count; i++)
    {
        var step = result.Steps[i];

        Check(step.StepNumber == i,
            "Adım numaraları tutarsız.");

        var openIds = step.OpenList.Select(x => x.NodeId);
        var closedIds = step.ClosedList.Select(x => x.NodeId);

        Check(openIds.Distinct().Count() ==
              step.OpenList.Count,
            "OPEN listesinde tekrar var.");

        Check(closedIds.Distinct().Count() ==
              step.ClosedList.Count,
            "CLOSED listesinde tekrar var.");

        Check(!openIds.Intersect(closedIds).Any(),
            "Düğüm hem OPEN hem CLOSED içinde.");

        foreach (var entry in
            step.OpenList.Concat(step.ClosedList))
        {
            Check(entry.H.HasValue && entry.F.HasValue,
                "h veya f eksik.");

            Check(entry.G >= 0 && entry.H!.Value >= 0,
                "Negatif maliyet bulundu.");

            Equal(entry.F, entry.G + (entry.H ?? throw new InvalidOperationException("h değeri eksik.")));
        }

        for (int j = 1; j < step.OpenList.Count; j++)
        {
            Check(
                step.OpenList[j - 1].F!.Value <=
                step.OpenList[j].F!.Value,
                "OPEN listesi f değerine göre sıralı değil.");
        }
    }

    var finalEntry = result.Steps[^1].ClosedList[^1];

    Check(finalEntry.NodeId == goal.NodeId,
        "Son seçilen düğüm hedef değil.");

    Equal(finalEntry.G, 11);
    Equal(finalEntry.H, 0);
    Equal(finalEntry.F, 11);
});

Test("İz kaydı kapalıyken rota korunur", () =>
{
    var withTrace = astar.Search(
        Request(graph, s, goal));

    var withoutTrace = astar.Search(
        Request(graph, s, goal, trace: false));

    Equal(withoutTrace.TotalCost, 11);

    Check(withoutTrace.Steps.Count == 0,
        "Gereksiz iz kaydı var.");

    Check(withTrace.ExpandedNodeCount ==
          withoutTrace.ExpandedNodeCount,
        "İz ayarı genişletme sayısını değiştirdi.");

    Check(withTrace.RouteSegments
        .Select(x => x.EdgeId)
        .SequenceEqual(withoutTrace.RouteSegments
            .Select(x => x.EdgeId)),
        "İz ayarı rotayı değiştirdi.");
});

Test("Başlangıç hedefe eşit", () =>
{
    var result = astar.Search(Request(graph, s, s));

    Check(result.Status == SearchStatus.AlreadyAtGoal,
        "Sonuç durumu hatalı.");

    Equal(result.TotalCost, 0);
    Equal(result.TotalDistanceMetres, 0);
    Equal(result.EstimatedTravelSeconds, 0);

    Check(result.ExpandedNodeCount == 0 &&
          result.RouteSegments.Count == 0,
        "Gereksiz arama veya rota oluşturuldu.");
});

Test("Tek yön, döngü ve erişilemeyen hedef", () =>
{
    var cycleGraph = MakeGraph(
        new[] { s, a, b, goal },
        sa,
        MakeEdge(a, s, 4),
        sb,
        MakeEdge(b, s, 3));

    var result = astar.Search(
        Request(cycleGraph, s, goal));

    Check(result.Status == SearchStatus.TargetUnreachable,
        "Kopuk hedefe rota bulundu.");

    Check(result.ExpandedNodeCount == 3,
        "Döngü kontrolü hatalı.");

    Check(result.TotalCost is null &&
          result.RouteSegments.Count == 0,
        "Erişilemeyen hedef maliyeti hatalı.");

    CompareWithReferences(
        graph, goal, s,
        CostMetric.Distance,
        HeuristicKind.Euclidean);
});

Test("Paralel kenarlarda doğru maliyet seçimi", () =>
{
    var shortEdge = MakeEdge(s, goal, 5, 1);
    var fastEdge = MakeEdge(s, goal, 10, 10);

    var parallel = MakeGraph(
        new[] { s, goal },
        shortEdge, fastEdge);

    var distanceResult = astar.Search(
        Request(parallel, s, goal));

    var durationResult = astar.Search(
        Request(parallel, s, goal, CostMetric.Duration));

    Equal(distanceResult.TotalCost, 5);
    Equal(durationResult.TotalCost, 1);

    Check(distanceResult.RouteSegments.Single().EdgeId ==
          shortEdge.EdgeId,
        "Mesafe kenarı hatalı.");

    Check(durationResult.RouteSegments.Single().EdgeId ==
          fastEdge.EdgeId,
        "Süre kenarı hatalı.");
});

Test("Eşit f değerinde deterministik seçim", () =>
{
    var start = MakeNode("S", 0, 0);
    var left = MakeNode("A", 1, 0);
    var right = MakeNode("B", 1, 0);
    var target = MakeNode("H", 2, 0);

    var sl = MakeEdge(start, left, 1);
    var sr = MakeEdge(start, right, 1);
    var lh = MakeEdge(left, target, 1);
    var rh = MakeEdge(right, target, 1);

    var tieGraph = MakeGraph(
        new[] { target, right, left, start },
        rh, sr, lh, sl);

    for (int i = 0; i < 5; i++)
    {
        var result = astar.Search(
            Request(tieGraph, start, target));

        Equal(result.TotalCost, 2);

        Check(result.RouteSegments
            .Select(x => x.EdgeId)
            .SequenceEqual(new[] { sl.EdgeId, lh.EdgeId }),
            "Eşit öncelikte rota değişti.");
    }
});

Test("Geçersiz istekler reddedilir", () =>
{
    Reject(() => astar.Search(
        new SearchRequest(
            graph, s.NodeId, goal.NodeId,
            SearchAlgorithm.Ucs, CostMetric.Distance)));

    Reject(() => astar.Search(
        Request(graph, s, goal,
            CostMetric.Duration, maximumSpeed: 4)));

    var diagonal = MakeNode("D", 3, 4);

    var diagonalGraph = MakeGraph(
        new[] { s, diagonal },
        MakeEdge(s, diagonal, 5));

    Reject(() => astar.Search(
        Request(diagonalGraph, s, diagonal,
            kind: HeuristicKind.Manhattan)));
});

Test("96 otomatik A*/UCS/Bellman-Ford karşılaştırması", () =>
{
    int[] speeds = { 1, 2, 4, 8 };

    // 24 sabit tohum ile tekrarlanabilir graf örnekleri oluşturulur.
    for (int seed = 0; seed < 24; seed++)
    {
        var random = new Random(seed);

        var nodes = Enumerable.Range(0, 9)
            .Select(i => MakeNode(
                $"N{i:D2}",
                (i % 3) * 10,
                (i / 3) * 10))
            .ToArray();

        var edges = new List<Edge>();

        for (int from = 0; from < nodes.Length; from++)
        {
            for (int to = 0; to < nodes.Length; to++)
            {
                if (from == to || random.NextDouble() >= 0.3)
                    continue;

                // Kenar uzunluğu Manhattan uzaklığından az tutulmaz; iki sezgisel de geçerli kalır.
                double geometricLength =
                    Math.Abs(
                        nodes[from].Position.XMetres -
                        nodes[to].Position.XMetres) +
                    Math.Abs(
                        nodes[from].Position.YMetres -
                        nodes[to].Position.YMetres);

                double length =
                    geometricLength + random.Next(0, 21);

                double speed =
                    speeds[random.Next(speeds.Length)];

                edges.Add(MakeEdge(
                    nodes[from], nodes[to], length, speed));
            }
        }

        if (edges.Count == 0)
        {
            edges.Add(MakeEdge(nodes[0], nodes[1], 10));
        }

        var testGraph = MakeGraph(nodes, edges.ToArray());

        // Her graf için iki sezgisel ve iki maliyet ölçütü: 24 x 2 x 2 = 96 karşılaştırma.
        foreach (var kind in Enum.GetValues<HeuristicKind>())
        {
            foreach (var metric in Enum.GetValues<CostMetric>())
            {
                try
                {
                    CompareWithReferences(
                        testGraph, nodes[0], nodes[8],
                        metric, kind);

                    randomComparisons++;
                }
                catch (Exception ex)
                {
                    throw new Exception(
                        $"Tohum={seed}, {kind}, {metric}: " +
                        ex.Message);
                }
            }
        }
    }

    Check(randomComparisons == 96,
        "Otomatik karşılaştırmalar eksik.");
});

Console.WriteLine();
Console.WriteLine("=== A* TEST ÖZETİ ===");
Console.WriteLine($"Toplam test grubu: {passed + failed}");
Console.WriteLine($"Başarılı: {passed}");
Console.WriteLine($"Başarısız: {failed}");
Console.WriteLine($"Otomatik karşılaştırma: {randomComparisons}/96");

return failed == 0 ? 0 : 1;
