using System.Windows;
using System.Windows.Controls;
using SmartHospital.Core.Comparison;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Search;
using SmartHospital.Search.Informed;
using SmartHospital.Search.Uninformed;

namespace SmartHospital.UI.Views;

/// <summary>
/// P0 arama karşılaştırması: aynı değişmez graf kopyası, başlangıç/hedef, maliyet ölçütü ve
/// komşu sırasıyla beş yöntem çalıştırılır. UI hesap yapmaz; kayıtlı sonuçları gösterir.
/// </summary>
public partial class SearchView : UserControl
{
    private readonly ISearchAlgorithm[] algorithms =
        [new BreadthFirstSearch(), new DepthFirstSearch(), new UniformCostSearch(), new GreedyBestFirstSearch(), new AStarSearch()];
    private AppServices services = null!;
    private MapRenderer renderer = null!;
    private SearchResult? selected;
    private Graph? comparedGraph;
    private bool comparedLiveTraffic;
    private IReadOnlyDictionary<Guid, EdgeCondition>? comparedConditions;

    public SearchView()
    {
        InitializeComponent();
    }

    public void Initialize(AppServices appServices)
    {
        services = appServices;
        renderer = new MapRenderer(MapCanvas, services.Map);
        Node[] nodes = services.Map.BaseGraph.Nodes.Values
            .OrderBy(n => n.Kind == NodeKind.Intersection ? 1 : 0)
            .ThenBy(n => n.Name, StringComparer.Create(Display.Tr, false)).ToArray();
        StartPicker.ItemsSource = nodes;
        GoalPicker.ItemsSource = nodes;
        StartPicker.SelectedItem = nodes.First(n => n.Kind == NodeKind.AmbulanceStation);
        GoalPicker.SelectedItem = nodes.Where(n => n.Kind == NodeKind.HospitalEntrance).Last();
        MetricPicker.ItemsSource = new[] { "Süre (saniye)", "Mesafe (metre)" };
        MetricPicker.SelectedIndex = 0;
        HeuristicPicker.ItemsSource = new[] { "Manhattan", "Öklid (kuş uçuşu)" };
        HeuristicPicker.SelectedIndex = 0;
        services.Traffic.Changed += (_, _) => Dispatcher.Invoke(() =>
        {
            // Önceki sonuçlar kendi değişmez graf görüntüsüne aittir; yeni trafik için yeniden karşılaştırmak gerekir.
            if (comparedGraph is not null && comparedLiveTraffic && !ReferenceEquals(comparedGraph, services.Traffic.CurrentGraph))
            {
                ComparisonNote.Text = "⚠ Trafik/yol durumu değişti. Tablodaki sonuçlar önceki graf görüntüsüne aittir; güncel durum için yeniden karşılaştırın.";
            }
        });
        Compare();
    }

    private void Compare_Click(object sender, RoutedEventArgs e) => Compare();

    private void Swap_Click(object sender, RoutedEventArgs e)
    {
        (StartPicker.SelectedItem, GoalPicker.SelectedItem) = (GoalPicker.SelectedItem, StartPicker.SelectedItem);
        Compare();
    }

    private void Compare()
    {
        if (StartPicker.SelectedItem is not Node start || GoalPicker.SelectedItem is not Node goal)
        {
            return;
        }

        CostMetric metric = MetricPicker.SelectedIndex == 1 ? CostMetric.Distance : CostMetric.Duration;
        HeuristicKind kind = HeuristicPicker.SelectedIndex == 1 ? HeuristicKind.Euclidean : HeuristicKind.Manhattan;
        var options = new HeuristicOptions(kind, services.Map.MaximumSpeedMetresPerSecond);

        // Karşılaştırma girdisi: o anki değişmez graf görüntüsü. Sonradan trafik değişse de bu kopya değişmez.
        // Graf ve koşullar aynı kilit altında alınır; başarısız karşılaştırma eski sonucu bozmaz.
        bool liveRequested = UseLiveTraffic.IsChecked == true;
        var snapshot = liveRequested
            ? services.Traffic.CaptureSnapshot()
            : (Graph: services.Map.BaseGraph, Conditions: (IReadOnlyDictionary<Guid, EdgeCondition>)new Dictionary<Guid, EdgeCondition>());
        var session = new ComparisonSession(Guid.NewGuid(), snapshot.Graph.GraphId, start.NodeId, goal.NodeId, metric,
            DateTimeOffset.UtcNow, "Arayüz karşılaştırması");
        var rows = new List<ResultRow>();
        try
        {
            foreach (ISearchAlgorithm algorithm in algorithms)
            {
                bool informed = algorithm.Algorithm is SearchAlgorithm.AStar or SearchAlgorithm.GreedyBestFirst;
                var request = new SearchRequest(snapshot.Graph, start.NodeId, goal.NodeId, algorithm.Algorithm, metric,
                    session.ComparisonSessionId, recordSteps: true, informed ? options : null);
                rows.Add(new ResultRow(algorithm.Search(request), metric));
            }
        }
        catch (ArgumentException error)
        {
            ComparisonNote.Text = "Karşılaştırma yapılamadı: " + error.Message;
            return;
        }

        comparedGraph = snapshot.Graph;
        comparedLiveTraffic = liveRequested;
        comparedConditions = snapshot.Conditions;
        ResultGrid.ItemsSource = rows;
        CostColumn.Header = metric == CostMetric.Distance ? "Maliyet (m)" : "Maliyet (sn)";
        SessionText.Text = $"Oturum {session.ComparisonSessionId.ToString()[..8]} · graf {(comparedGraph == services.Map.BaseGraph ? "temel harita" : "canlı trafik görüntüsü")} · " +
                           $"{comparedGraph.Nodes.Count} düğüm, {comparedGraph.Edges.Count} yönlü kenar";
        SearchResult? ucs = rows.FirstOrDefault(r => r.Result.Algorithm == SearchAlgorithm.Ucs)?.Result;
        SearchResult? astar = rows.FirstOrDefault(r => r.Result.Algorithm == SearchAlgorithm.AStar)?.Result;
        ComparisonNote.Text = "BFS en az yol parçasını, UCS seçilen maliyette en ucuz rotayı garanti eder. DFS ve Greedy için en iyi rota garantisi yoktur. " +
                              (ucs?.TotalCost is { } u && astar?.TotalCost is { } a
                                  ? $"A* ({Display.Number(a)}) ile UCS ({Display.Number(u)}) aynı maliyeti buldu; A* {ucs.ExpandedNodeCount - astar.ExpandedNodeCount} düğüm daha az genişletti."
                                  : string.Empty) +
                              " Algoritma süresi (ms) ile ambulansın tahmini yolculuk süresi farklı şeylerdir.";
        ResultGrid.SelectedIndex = 4;
    }

    private void Result_Changed(object sender, SelectionChangedEventArgs e)
    {
        selected = (ResultGrid.SelectedItem as ResultRow)?.Result;
        if (selected is null)
        {
            return;
        }

        Graph graph = services.Map.BaseGraph;
        RouteTitle.Text = $"Ayrıntılı rota · {Display.Algorithm(selected.Algorithm)} · {Display.Status(selected.Status)}";
        RouteGrid.ItemsSource = selected.RouteSegments.Select(s => new RouteRow(s.Order, services.Map.StreetOfEdge(s.EdgeId).Name,
            graph.Nodes[s.FromNodeId].Name, graph.Nodes[s.ToNodeId].Name, Display.Number(s.LengthMetres, "0"), Display.Number(s.DurationSeconds, "0.#"))).ToArray();

        var streets = new List<string>();
        foreach (RouteSegment segment in selected.RouteSegments)
        {
            string name = services.Map.StreetOfEdge(segment.EdgeId).Name;
            if (streets.Count == 0 || streets[^1] != name)
            {
                streets.Add(name);
            }
        }

        StreetsUsed.Text = streets.Count == 0 ? "Rota yok." : "Kullanılan sokaklar: " + string.Join(" → ", streets);
        StepSlider.Maximum = Math.Max(0, selected.Steps.Count - 1);
        StepSlider.Value = 0;
        ShowStep(0);
        Draw();
    }

    private void Step_Changed(object sender, RoutedPropertyChangedEventArgs<double> e) => ShowStep((int)StepSlider.Value);

    private void ShowStep(int index)
    {
        if (selected is null || selected.Steps.Count == 0)
        {
            StepText.Text = "Bu sonuç için adım kaydı yok.";
            OpenList.ItemsSource = null;
            ClosedList.ItemsSource = null;
            return;
        }

        SearchStep step = selected.Steps[Math.Clamp(index, 0, selected.Steps.Count - 1)];
        Graph graph = services.Map.BaseGraph;
        StepText.Text = $"Adım {step.StepNumber}/{selected.Steps.Count} · {Display.AlgorithmOrder(selected.Algorithm)} · " +
                        (step.CurrentNodeId is { } id ? graph.Nodes[id].Name + " · " : string.Empty) + step.Action;
        OpenList.ItemsSource = step.OpenList.Select(Format).ToArray();
        ClosedList.ItemsSource = step.ClosedList.Select(Format).ToArray();
    }

    private string Format(SearchEntry entry)
    {
        string text = $"{services.Map.BaseGraph.Nodes[entry.NodeId].Name} · g={Display.Number(entry.G, "0.#")}";
        if (entry.H is { } h) text += $" h={Display.Number(h, "0.#")}";
        if (entry.F is { } f) text += $" f={Display.Number(f, "0.#")}";
        return text;
    }

    private void Map_SizeChanged(object sender, SizeChangedEventArgs e) => Draw();

    private void Draw()
    {
        if (renderer is null)
        {
            return;
        }

        renderer.Render(new MapScene
        {
            // Seçili sonuç, güncel kullanıcı seçimleriyle değil kendi karşılaştırma görüntüsüyle çizilir.
            TrafficSnapshot = comparedConditions,
            Route = selected?.RouteSegments,
            StartNodeId = selected?.StartNodeId ?? (StartPicker.SelectedItem as Node)?.NodeId,
            GoalNodeId = selected?.GoalNodeId ?? (GoalPicker.SelectedItem as Node)?.NodeId,
            ShowStreetNames = true,
            ShowRegions = false
        });
    }

    private sealed record RouteRow(int Order, string Street, string From, string To, string Length, string Duration);

    private sealed record ResultRow(SearchResult Result, CostMetric Metric)
    {
        public string Method => Display.Algorithm(Result.Algorithm);
        public string Status => Display.Status(Result.Status);
        public string Cost => Display.Number(Result.TotalCost, "0.#");
        public string Distance => Display.Number(Result.TotalDistanceMetres, "0");
        public string Travel => Display.Minutes(Result.EstimatedTravelSeconds);
        public string Elapsed => Display.Number(Result.ElapsedMilliseconds, "0.000");
        public int Expanded => Result.ExpandedNodeCount;
        public int Segments => Result.RouteSegments.Count;
    }
}
