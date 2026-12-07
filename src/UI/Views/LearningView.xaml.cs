using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartHospital.Core.Learning;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Simulation;
using SmartHospital.Learning;
using SmartHospital.Search.Informed;
using SmartHospital.Simulation;

namespace SmartHospital.UI.Views;

/// <summary>
/// P2 öğrenen ajan ve risk alanı ekranı. Kullanıcı alanları (UserDefined) ile öğrenilmiş kümeler
/// ayrı gösterilir; öğrenme kullanıcı alanlarını değiştirmez.
/// </summary>
public partial class LearningView : UserControl
{
    private static readonly (string Label, double? Days)[] Windows = [("Son 1 gün", 1), ("Son 7 gün", 7), ("Son 30 gün", 30), ("Tüm kayıtlar", null)];
    private AppServices services = null!;
    private MapRenderer renderer = null!;

    public LearningView()
    {
        InitializeComponent();
    }

    public void Initialize(AppServices appServices)
    {
        services = appServices;
        renderer = new MapRenderer(MapCanvas, services.Map);
        WindowPicker.ItemsSource = Windows.Select(w => w.Label).ToArray();
        WindowPicker.SelectedIndex = 3;
        MinCasesPicker.ItemsSource = new[] { 1, 2, 3, 4, 5 };
        MinCasesPicker.SelectedItem = 3;
        MinStreetsPicker.ItemsSource = new[] { 1, 2, 3, 4 };
        MinStreetsPicker.SelectedItem = 2;
        RefreshZones();
        Learn();
    }

    public void RefreshZones()
    {
        ZoneGrid.ItemsSource = services.UserZones.Select(z => new ZoneRow(z, z.Name, "Kullanıcı (UserDefined)", z.CreatedAtUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm"))).ToArray();
        Draw();
    }

    private void Learn_Click(object sender, RoutedEventArgs e) => Learn();

    private void Learn()
    {
        VerifiedCaseSummary[] records = services.VerifiedSummaries().ToArray();
        DateTimeOffset to = records.Length == 0 ? DateTimeOffset.UtcNow : new[] { DateTimeOffset.UtcNow, records.Max(r => r.VerifiedAtUtc) }.Max();
        double? days = Windows[Math.Max(0, WindowPicker.SelectedIndex)].Days;
        DateTimeOffset from = days is { } d ? to.AddDays(-d) : records.Length == 0 ? to : records.Min(r => r.VerifiedAtUtc);
        var options = new RiskClusterOptions((int)(MinCasesPicker.SelectedItem ?? 2), (int)(MinStreetsPicker.SelectedItem ?? 2));
        LearningSummary summary = new RiskLearner().Learn(records, services.NetworkInfo(), from, to, options, DateTimeOffset.UtcNow);
        services.LastLearning = summary;

        NotesText.Text = string.Join("\n", summary.Notes) + (records.Length == 0 ? "\nHenüz doğrulanmış vaka yok: simülasyonu çalıştırın veya toplu simülasyonla geçmiş veri üretin." : string.Empty);
        ClusterGrid.ItemsSource = summary.Clusters.Select(c => new ClusterRow(c, services.DiseaseName(c.DiseaseId), c.CaseCount,
            string.Join(", ", c.StreetIds.Select(id => services.Map.FindStreet(id)?.Name ?? "?")))).ToArray();
        StreetGrid.ItemsSource = summary.StreetStatistics.Select(s => new StatRow(s.AreaName, services.DiseaseName(s.DiseaseId), s.CaseCount, s.HasEnoughData ? "✓" : "—")).ToArray();
        RegionGrid.ItemsSource = summary.RegionStatistics.Select(s => new StatRow(s.AreaName, services.DiseaseName(s.DiseaseId), s.CaseCount, string.Empty)).ToArray();
        services.HighlightedCluster = summary.Clusters.FirstOrDefault();
        ClusterGrid.SelectedIndex = summary.Clusters.Count > 0 ? 0 : -1;
        Draw();
        services.NotifyDataChanged();
    }

    private void Batch_Click(object sender, RoutedEventArgs e)
    {
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            // Canlı simülasyonu bozmamak için ayrı bir motor; aynı veritabanına ve aynı modüllere bağlanır.
            var engine = new SimulationEngine(new ResourceLedger(services.Setup.Hospitals),
                services.Setup.Ambulances.Select(a => new Ambulance(a.AmbulanceId, a.Name, a.StationNodeId)),
                () => services.Map.BaseGraph, new AStarSearch(), services.RoutingHeuristic, services.Advisor, services.Triage,
                id => services.Database.GetHistory(id), DateTimeOffset.UtcNow)
            {
                ActiveAmbulanceCount = 3
            };
            engine.CaseChanged += r =>
            {
                services.Database.SavePatient(r.Patient);
                services.Database.SaveCase(r.Case);
            };
            engine.HistoryRecorded += h => services.Database.AddHistoryEntry(h);
            for (int i = 0; i < 40; i++)
            {
                engine.AddGenerated(services.Generator.Generate(services.Random, engine.NowUtc));
                engine.RunFor(300);
            }

            for (int i = 0; i < 40000 && engine.HasActiveWork; i++)
            {
                engine.Tick(5);
            }

            int done = engine.Records.Count(r => r.Case.VerifiedDiseaseId is not null);
            Learn();
            NotesText.Text = $"Toplu simülasyon tamamlandı: {engine.Records.Count} vaka, {done} doğrulanmış kayıt eklendi.\n" + NotesText.Text;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private void Cluster_Changed(object sender, SelectionChangedEventArgs e)
    {
        services.HighlightedCluster = (ClusterGrid.SelectedItem as ClusterRow)?.Cluster;
        Draw();
        services.NotifyDataChanged();
    }

    private void DeleteZone_Click(object sender, RoutedEventArgs e)
    {
        if (ZoneGrid.SelectedItem is ZoneRow row)
        {
            services.Database.DeleteRiskZone(row.Zone.ZoneId);
            services.UserZones.Remove(row.Zone);
            RefreshZones();
            services.NotifyDataChanged();
        }
    }

    private void Map_SizeChanged(object sender, SizeChangedEventArgs e) => Draw();

    private void Draw()
    {
        renderer?.Render(new MapScene
        {
            UserZones = services.UserZones,
            LearnedStreetIds = services.HighlightedCluster?.StreetIds.ToHashSet() ?? [],
            ShowStreetNames = true
        });
    }

    private sealed record ClusterRow(RiskCluster Cluster, string Disease, int Cases, string Streets);
    private sealed record StatRow(string Area, string Disease, int Cases, string Enough);
    private sealed record ZoneRow(RiskZone Zone, string Name, string Source, string Created);
}
