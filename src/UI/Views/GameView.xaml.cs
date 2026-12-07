using System.Windows;
using System.Windows.Controls;
using SmartHospital.Core.GameTheory;
using SmartHospital.Core.Hospitals;
using SmartHospital.GameTheory.AlphaBeta;
using SmartHospital.GameTheory.Common;
using SmartHospital.GameTheory.Minimax;
using SmartHospital.Simulation;

namespace SmartHospital.UI.Views;

/// <summary>
/// P0 Minimax / Alfa-Beta karşılaştırması. Senaryo, seçilen hastanenin o anki boş kapasitesi,
/// simülasyondaki acil ihtiyaçlar ve planlı operasyonlardan kurulur; iki yöntem aynı ağacı kullanır.
/// </summary>
public partial class GameView : UserControl
{
    private AppServices services = null!;

    public GameView()
    {
        InitializeComponent();
    }

    public void Initialize(AppServices appServices)
    {
        services = appServices;
        HospitalPicker.ItemsSource = services.Setup.Hospitals;
        HospitalPicker.SelectedIndex = 0;
        DepthPicker.ItemsSource = new[] { 2, 3, 4, 5, 6 };
        DepthPicker.SelectedItem = 4;
        Run();
    }

    private void Run_Click(object sender, RoutedEventArgs e) => Run();

    private void Run()
    {
        if (HospitalPicker.SelectedItem is not Hospital hospital || DepthPicker.SelectedItem is not int depth)
        {
            return;
        }

        ResourceGameScenarioBuilder.BuiltScenario built = ResourceGameScenarioBuilder.Build(hospital,
            services.Engine.Ledger.Available(hospital.HospitalId), services.Engine.Records, services.Setup.PlannedOperations, depth);
        GameTree tree = GameTree.Build(built.Scenario);
        Guid session = Guid.NewGuid();
        GameSearchResult minimax = new MinimaxSearch().Search(tree, session);
        GameSearchResult alphaBeta = new AlphaBetaSearch().Search(tree, session);

        NotesText.Text = string.Join(" ", built.Notes) + $" Ağaçta {tree.TotalNodeCount} düğüm var.";
        RequestGrid.ItemsSource = built.Scenario.Requests.Select(r => new RequestRow(
            r.Side == RequestSide.Emergency ? "Acil (MAX)" : "Planlı (MIN)", r.Label, r.Need.OperatingRooms, r.Need.IcuBeds,
            Display.Number(r.Benefit), Display.Number(r.DelayPenalty))).ToArray();
        ResultGrid.ItemsSource = new[] { Row("Minimax", minimax), Row("Alfa-Beta", alphaBeta) };

        double? saving = GameSearchResult.VisitSavingsPercent(minimax, alphaBeta);
        bool same = Math.Abs(minimax.RootUtility - alphaBeta.RootUtility) < 1e-9;
        SummaryText.Text = (same ? "✓ İki yöntem aynı kök faydayı buldu. " : "⚠ Kök faydalar farklı! ") +
                           $"Alfa-Beta {alphaBeta.PrunedNodeCount} düğümü budayarak ziyaret edilen düğüm sayısını " +
                           (saving is { } s ? $"%{Display.Number(s, "0.#")} azalttı" : "karşılaştırılamadı (payda sıfır)") +
                           ". Bu oran ziyaret sayısı tasarrufudur; işlem süresi kazancı olarak yorumlanmaz.\n" +
                           $"Öneri: {Display.GameMove(minimax.BestMove)} — kapasite aşılmaz; gerçek rezervasyon simülasyonda ayrıca doğrulanır.";

        TreeView.Items.Clear();
        TreeView.Items.Add(BuildNode(tree.Root, 0, minimax.BestMove?.Label, true));
    }

    private static ResultRow Row(string name, GameSearchResult r) => new(name, Display.Number(r.RootUtility), Display.GameMove(r.BestMove),
        r.VisitedNodeCount, r.ExpandedNodeCount, r.LeafNodeCount, r.PrunedNodeCount, Display.Number(r.ElapsedMilliseconds, "0.000"));

    private static TreeViewItem BuildNode(GameTreeNode node, int level, string? bestLabel, bool onBestPath)
    {
        string move = node.MoveFromParent is null ? "Kök durum" : Display.GameMove(node.MoveFromParent);
        string value = node.IsLeaf && node.LeafUtility is { } u ? $"  →  fayda {Display.Number(u)}" : string.Empty;
        var item = new TreeViewItem
        {
            Header = $"{move} · kalan {node.State.RemainingCapacity}{value}",
            IsExpanded = level < 1,
            FontWeight = onBestPath && level == 1 ? FontWeights.Bold : FontWeights.Normal
        };
        if (level < 3)
        {
            foreach (GameTreeNode child in node.Children)
            {
                bool best = level == 0 && child.MoveFromParent?.Label == bestLabel;
                item.Items.Add(BuildNode(child, level + 1, bestLabel, best));
            }
        }
        else if (node.Children.Count > 0)
        {
            item.Items.Add(new TreeViewItem { Header = $"… {node.CountSubtreeNodes() - 1} alt düğüm" });
        }

        return item;
    }

    private sealed record RequestRow(string Side, string Label, int Or, int Icu, string Benefit, string Penalty);
    private sealed record ResultRow(string Method, string Utility, string Move, int Visited, int Expanded, int Leaves, int Pruned, string Elapsed);
}
