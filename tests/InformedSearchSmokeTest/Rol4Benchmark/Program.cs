using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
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

// Her algoritma için 5 ısınma ve 21 ölçüm turu yapılır.
const int warmupCount = 5;
const int repeatCount = 21;

// Tekil zaman sıçramalarının etkisini azaltmak için 21 ölçümün ortancası alınır.
double Median(IEnumerable<double> values)
{
    var sorted = values.OrderBy(x => x).ToArray();
    return sorted[sorted.Length / 2];
}

// Sabit rastgelelik tohumu, 10 m uzunluğunda çift yönlü yollar ve değişken hızlar kullanılır.
(Graph Graph, Guid Start, Guid Goal) CreateGrid(int size)
{
    var random = new Random(42);

    var nodes = new Node[size * size];
    var edges = new List<Edge>();

    for (int y = 0; y < size; y++)
    {
        for (int x = 0; x < size; x++)
        {
            int index = y * size + x;

            nodes[index] = new Node(
                Guid.NewGuid(),
                $"N{index:D5}",
                NodeKind.Intersection,
                new MapPoint(x * 10, y * 10));
        }
    }

    void Connect(int from, int to)
    {
        double[] speeds = { 1, 2, 4, 8 };
        double speed = speeds[random.Next(speeds.Length)];

        edges.Add(new Edge(
            Guid.NewGuid(),
            nodes[from].NodeId,
            nodes[to].NodeId,
            10,
            speed));

        edges.Add(new Edge(
            Guid.NewGuid(),
            nodes[to].NodeId,
            nodes[from].NodeId,
            10,
            speed));
    }

    for (int y = 0; y < size; y++)
    {
        for (int x = 0; x < size; x++)
        {
            int index = y * size + x;

            if (x + 1 < size)
                Connect(index, index + 1);

            if (y + 1 < size)
                Connect(index, index + size);
        }
    }

    return (
        new Graph(Guid.NewGuid(), nodes, edges),
        nodes[0].NodeId,
        nodes[^1].NodeId);
}

int measurementCount = 0;

// 2 graf boyutu x 2 maliyet ölçütü x 5 algoritma x 21 tekrar = 420 ölçüm.
foreach (int size in new[] { 15, 35 })
{
    var data = CreateGrid(size);

    Console.WriteLine();
    Console.WriteLine($"=== GRAF {size}x{size} ===");
    Console.WriteLine($"Düğüm: {data.Graph.Nodes.Count}");
    Console.WriteLine($"Kenar: {data.Graph.Edges.Count}");

    foreach (var metric in Enum.GetValues<CostMetric>())
    {
        var sessionId = Guid.NewGuid();

        var options = new HeuristicOptions(
            HeuristicKind.Euclidean, 8);

        // Tüm algoritmalar aynı graf ve oturumda, iz kaydı kapalı olarak çalıştırılır.
        var requests = algorithms.Select(algorithm =>
            new SearchRequest(
                data.Graph,
                data.Start,
                data.Goal,
                algorithm.Algorithm,
                metric,
                comparisonSessionId: sessionId,
                recordSteps: false,
                heuristicOptions:
                    algorithm.Algorithm == SearchAlgorithm.AStar ||
                    algorithm.Algorithm == SearchAlgorithm.GreedyBestFirst
                        ? options
                        : null))
            .ToArray();

        var outerTimes = algorithms.Select(
            _ => new List<double>()).ToArray();

        var innerTimes = algorithms.Select(
            _ => new List<double>()).ToArray();

        var allocations = algorithms.Select(
            _ => new List<double>()).ToArray();

        var results = new SearchResult?[algorithms.Length];

        // JIT ve çalışma zamanı ısınması.
        for (int warmup = 0; warmup < warmupCount; warmup++)
        {
            for (int i = 0; i < algorithms.Length; i++)
            {
                algorithms[i].Search(requests[i]);
            }
        }

        // Algoritmaları dönüşümlü sırayla ölç.
        for (int repeat = 0; repeat < repeatCount; repeat++)
        {
            for (int offset = 0; offset < algorithms.Length; offset++)
            {
                // Başlangıç sırası her turda kaydırılır; bir algoritma hep ilk sırada ölçülmez.
                int i = (repeat + offset) % algorithms.Length;

                // Tahsis ölçümü yalnızca bu iş parçacığındaki yeni bellek tahsislerini kapsar; RAM değildir.
                long beforeBytes =
                    GC.GetAllocatedBytesForCurrentThread();

                // Dış süre Search çağrısının tamamını, iç süre algoritmanın kendi sayacını gösterir.
                long start = Stopwatch.GetTimestamp();

                var result = algorithms[i].Search(requests[i]);

                double elapsed =
                    Stopwatch.GetElapsedTime(start).TotalMilliseconds;

                long allocated =
                    GC.GetAllocatedBytesForCurrentThread() - beforeBytes;

                if (result.Status != SearchStatus.PathFound)
                    throw new Exception("Performans testi rotası bulunamadı.");

                if (result.Steps.Count != 0)
                    throw new Exception("İz kaydı kapalı değil.");

                // Tekrarlar arasında toplam maliyetin ve genişletilen düğüm sayısının değişmemesi beklenir.
                if (results[i] is SearchResult previous)
                {
                    if (previous.TotalCost != result.TotalCost ||
                        previous.ExpandedNodeCount != result.ExpandedNodeCount)
                    {
                        throw new Exception(
                            "Tekrarlar arasında sonuç değişti.");
                    }
                }

                outerTimes[i].Add(elapsed);
                innerTimes[i].Add(result.ElapsedMilliseconds);
                allocations[i].Add(allocated);

                results[i] = result;
                measurementCount++;
            }
        }

        Console.WriteLine();
        Console.WriteLine($"Maliyet ölçütü: {metric}");

        Console.WriteLine(
            $"{"Algoritma",-20} " +
            $"{"Maliyet",10} " +
            $"{"İç ms",10} " +
            $"{"Toplam ms",12} " +
            $"{"Tahsis KiB",12} " +
            $"{"Düğüm",8}");

        for (int i = 0; i < algorithms.Length; i++)
        {
            var result = results[i]
                ?? throw new Exception("Ölçüm eksik.");

            Console.WriteLine(
                $"{result.Algorithm,-20} " +
                $"{result.TotalCost,10:F2} " +
                $"{Median(innerTimes[i]),10:F4} " +
                $"{Median(outerTimes[i]),12:F4} " +
                $"{Median(allocations[i]) / 1024.0,12:F2} " +
                $"{result.ExpandedNodeCount,8}");
        }

        // Dört senaryoda da A* ve UCS maliyetlerinin eşitliği kontrol edilir.
        double ucsCost = results.Single(
            r => r?.Algorithm == SearchAlgorithm.Ucs)
            ?.TotalCost
            ?? throw new Exception("UCS maliyeti eksik.");

        double astarCost = results.Single(
            r => r?.Algorithm == SearchAlgorithm.AStar)
            ?.TotalCost
            ?? throw new Exception("A* maliyeti eksik.");

        if (Math.Abs(ucsCost - astarCost) > 1e-9)
            throw new Exception("A* ve UCS maliyetleri uyuşmuyor.");

        Console.WriteLine("[BAŞARILI] A* ve UCS maliyet uyumu");
    }
}

Console.WriteLine();
Console.WriteLine("=== PERFORMANS TESTİ ÖZETİ ===");
Console.WriteLine($"Ölçüm sayısı: {measurementCount}/420");

return measurementCount == 420 ? 0 : 1;
