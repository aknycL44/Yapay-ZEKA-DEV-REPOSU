using System;
using System.Linq;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;
using SmartHospital.Search.Informed;
using SmartHospital.Search.Uninformed;

int passed = 0;
int failed = 0;

var greedy = new GreedyBestFirstSearch();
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
        Console.WriteLine(
            $"[BAŞARISIZ] {name}: {ex.GetType().Name}: {ex.Message}");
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

Edge MakeEdge(Node from, Node to, double length, double speed = 5)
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
    bool trace = true,
    HeuristicKind kind = HeuristicKind.Euclidean,
    double maximumSpeed = 10)
{
    return new SearchRequest(
        graph,
        start.NodeId,
        goal.NodeId,
        SearchAlgorithm.GreedyBestFirst,
        metric,
        comparisonSessionId: sessionId,
        recordSteps: trace,
        heuristicOptions: new HeuristicOptions(
            kind, maximumSpeed));
}

// Sadece toplam maliyet değil, rotanın kenar sırası ve bağlantısı da kontrol edilir.
void VerifyRoute(
    SearchResult result,
    Node start,
    Node goal,
    params Edge[] expectedEdges)
{
    Check(result.Status == SearchStatus.PathFound,
        "Rota bulunamadı.");

    Check(result.StartNodeId == start.NodeId,
        "Başlangıç kimliği hatalı.");

    Check(result.GoalNodeId == goal.NodeId,
        "Hedef kimliği hatalı.");

    Check(result.ComparisonSessionId == sessionId,
        "Karşılaştırma oturumu korunmadı.");

    Check(result.RouteSegments
        .Select(x => x.EdgeId)
        .SequenceEqual(expectedEdges.Select(x => x.EdgeId)),
        "Rota kenarları veya sırası hatalı.");

    Guid current = start.NodeId;

    foreach (var segment in result.RouteSegments)
    {
        Check(segment.FromNodeId == current,
            "Rota bağlantısı kopuk.");

        current = segment.ToNodeId;
    }

    Check(current == goal.NodeId,
        "Rota hedefte bitmiyor.");

    Equal(result.TotalDistanceMetres,
        expectedEdges.Sum(e => e.LengthMetres));

    Equal(result.EstimatedTravelSeconds,
        expectedEdges.Sum(e => e.FreeFlowDurationSeconds));

    Equal(result.TotalCost,
        result.CostMetric == CostMetric.Distance
            ? expectedEdges.Sum(e => e.LengthMetres)
            : expectedEdges.Sum(e => e.FreeFlowDurationSeconds));

    Check(
        double.IsFinite(result.ElapsedMilliseconds) &&
        result.ElapsedMilliseconds >= 0,
        "Geçersiz işlem süresi.");
}

// A hedefe daha yakın görünür; fakat A üzerinden gidilen rota daha pahalıdır.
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

Test("Greedy ve UCS: mesafe karşılaştırması", () =>
{
    var result = greedy.Search(Request(graph, s, goal));

    var optimal = ucs.Search(new SearchRequest(
        graph, s.NodeId, goal.NodeId,
        SearchAlgorithm.Ucs,
        CostMetric.Distance,
        comparisonSessionId: sessionId));

    VerifyRoute(result, s, goal, sa, ah);
    VerifyRoute(optimal, s, goal, sb, bh);

    Equal(result.TotalCost, 24);
    Equal(optimal.TotalCost, 11);
});

Test("Greedy ve UCS: süre karşılaştırması", () =>
{
    var result = greedy.Search(
        Request(graph, s, goal, CostMetric.Duration));

    var optimal = ucs.Search(new SearchRequest(
        graph, s.NodeId, goal.NodeId,
        SearchAlgorithm.Ucs,
        CostMetric.Duration,
        comparisonSessionId: sessionId));

    VerifyRoute(result, s, goal, sa, ah);
    VerifyRoute(optimal, s, goal, sb, bh);

    Equal(result.TotalCost, 4.8);
    Equal(optimal.TotalCost, 2.2);
});

// Adım kayıtları üzerinden Greedy seçiminin gerçekten h ile yapıldığı sınanır.
Test("OPEN/CLOSED kayıtları ve seçim sırası", () =>
{
    var result = greedy.Search(Request(graph, s, goal));

    Check(result.Steps.Count == 4,
        "Adım sayısı hatalı.");

    Check(result.ExpandedNodeCount == 3,
        "Genişletilen düğüm sayısı hatalı.");

    Check(result.Steps[0].OpenList
        .Select(e => e.NodeId)
        .SequenceEqual(new[] { s.NodeId }),
        "Başlangıç OPEN kaydı hatalı.");

    Check(result.Steps[1].OpenList
        .Select(e => e.NodeId)
        .SequenceEqual(new[] { a.NodeId, b.NodeId }),
        "OPEN öncelik sırası hatalı.");

    Check(result.Steps[^1].ClosedList
        .Select(e => e.NodeId)
        .SequenceEqual(new[] {
            s.NodeId, a.NodeId, goal.NodeId
        }),
        "CLOSED seçim sırası hatalı.");

    Equal(result.Steps[^1].ClosedList[^1].G, 24);
    Equal(result.Steps[^1].ClosedList[^1].H, 0);

    // Her adımda OPEN/CLOSED ayrımı, h sırası ve kullanılmayan f alanı kontrol edilir.
    for (int i = 0; i < result.Steps.Count; i++)
    {
        var step = result.Steps[i];

        Check(step.StepNumber == i,
            "Adım numaraları tutarsız.");

        var openIds = step.OpenList.Select(e => e.NodeId);
        var closedIds = step.ClosedList.Select(e => e.NodeId);

        Check(!openIds.Intersect(closedIds).Any(),
            "Aynı düğüm OPEN ve CLOSED içinde.");

        foreach (var entry in
            step.OpenList.Concat(step.ClosedList))
        {
            Check(
                entry.H.HasValue &&
                double.IsFinite(entry.H.Value) &&
                entry.H.Value >= 0 &&
                !entry.F.HasValue,
                "Greedy g/h/f sözleşmesi hatalı.");
        }

        for (int j = 1; j < step.OpenList.Count; j++)
        {
            Check(
                step.OpenList[j - 1].H!.Value <=
                step.OpenList[j].H!.Value,
                "OPEN listesi h değerine göre sıralı değil.");
        }
    }
});

// İz kaydını kapatmak bulunan rotayı değiştirmemelidir.
Test("RecordSteps kapalı iken sonuç korunur", () =>
{
    var result = greedy.Search(
        Request(graph, s, goal, trace: false));

    VerifyRoute(result, s, goal, sa, ah);

    Check(result.Steps.Count == 0,
        "Kapalı iz toplama ayarına rağmen kayıt var.");

    Check(result.ExpandedNodeCount == 3,
        "İz ayarı genişletme sayısını değiştirdi.");
});

Test("Başlangıç hedefe eşit", () =>
{
    var result = greedy.Search(Request(graph, s, s));

    Check(result.Status == SearchStatus.AlreadyAtGoal,
        "Sonuç durumu hatalı.");

    Equal(result.TotalCost, 0);
    Equal(result.TotalDistanceMetres, 0);
    Equal(result.EstimatedTravelSeconds, 0);

    Check(result.RouteSegments.Count == 0,
        "Gereksiz rota oluşturuldu.");

    Check(result.ExpandedNodeCount == 0,
        "Gereksiz düğüm genişletildi.");
});

Test("Tek yönlü yol tersine kullanılamaz", () =>
{
    var result = greedy.Search(Request(graph, goal, s));

    Check(result.Status == SearchStatus.TargetUnreachable,
        "Ters yönlü geçiş yapıldı.");

    Check(
        result.RouteSegments.Count == 0 &&
        result.TotalCost is null &&
        result.TotalDistanceMetres is null &&
        result.EstimatedTravelSeconds is null,
        "Erişilemeyen hedef sonucu hatalı.");
});

Test("Döngü ve kopuk grafta arama sonlanır", () =>
{
    var cycleGraph = MakeGraph(
        new[] { s, a, b, goal },
        sa,
        MakeEdge(a, s, 4),
        sb,
        MakeEdge(b, s, 3));

    var result = greedy.Search(
        Request(cycleGraph, s, goal));

    Check(result.Status == SearchStatus.TargetUnreachable,
        "Kopuk hedefe rota bulundu.");

    Check(result.ExpandedNodeCount == 3,
        "Döngüdeki düğümler tekrar genişletildi.");
});

// Aynı iki düğüm arasındaki yolların en kısa olanı en hızlı olanı olmayabilir.
Test("Paralel kenarlar maliyet ölçütüne uygun seçilir", () =>
{
    var shortEdge = MakeEdge(s, goal, 5, 1);
    var fastEdge = MakeEdge(s, goal, 10, 10);

    var parallelGraph = MakeGraph(
        new[] { s, goal },
        fastEdge, shortEdge);

    var distanceResult = greedy.Search(
        Request(parallelGraph, s, goal));

    var durationResult = greedy.Search(
        Request(parallelGraph, s, goal, CostMetric.Duration));

    VerifyRoute(distanceResult, s, goal, shortEdge);
    VerifyRoute(durationResult, s, goal, fastEdge);

    Equal(distanceResult.TotalCost, 5);
    Equal(durationResult.TotalCost, 1);
});

// Eşit h durumunda aynı seçim sırası tekrar üretilebilmelidir.
Test("Eşit h değerinde deterministik seçim", () =>
{
    var left = MakeNode("A", 4, 0);
    var right = MakeNode("B", 5, 1);

    var sl = MakeEdge(s, left, 4);
    var sr = MakeEdge(s, right, 6);
    var lh = MakeEdge(left, goal, 1);
    var rh = MakeEdge(right, goal, 1);

    var tieGraph = MakeGraph(
        new[] { goal, right, left, s },
        rh, sr, lh, sl);

    for (int i = 0; i < 5; i++)
    {
        var result = greedy.Search(
            Request(tieGraph, s, goal));

        VerifyRoute(result, s, goal, sl, lh);
    }
});

Test("Yanlış algoritma isteği reddedilir", () =>
{
    Reject(() => greedy.Search(
        new SearchRequest(
            graph, s.NodeId, goal.NodeId,
            SearchAlgorithm.Ucs,
            CostMetric.Distance)));
});

Test("Geçersiz Manhattan geometrisi reddedilir", () =>
{
    var diagonalGoal = MakeNode("D", 3, 4);

    var diagonalGraph = MakeGraph(
        new[] { s, diagonalGoal },
        MakeEdge(s, diagonalGoal, 5));

    Reject(() => greedy.Search(
        Request(diagonalGraph, s, diagonalGoal,
            kind: HeuristicKind.Manhattan)));
});

Test("Yetersiz maksimum hız reddedilir", () =>
{
    Reject(() => greedy.Search(
        Request(graph, s, goal,
            CostMetric.Duration,
            maximumSpeed: 4)));
});

Console.WriteLine();
Console.WriteLine("=== GREEDY TEST ÖZETİ ===");
Console.WriteLine($"Toplam: {passed + failed}");
Console.WriteLine($"Başarılı: {passed}");
Console.WriteLine($"Başarısız: {failed}");

return failed == 0 ? 0 : 1;
