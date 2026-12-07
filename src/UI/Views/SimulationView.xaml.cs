using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Patients;
using SmartHospital.Core.Simulation;
using SmartHospital.Simulation;

namespace SmartHospital.UI.Views;

public partial class SimulationView : UserControl
{
    private static readonly (string Label, double Factor)[] Speeds = [("1×", 1), ("5×", 5), ("15×", 15), ("30×", 30), ("60×", 60), ("120×", 120)];
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private AppServices services = null!;
    private MapRenderer renderer = null!;
    private Point? dragStart;
    private Rect? draftZone;
    private int refreshCounter;
    private double nextAutoPatientAt = 60;
    private double nextAutoTrafficAt = 600;

    public SimulationView()
    {
        InitializeComponent();
        timer.Tick += (_, _) => OnTimer();
    }

    public event Action<CaseRecord>? OpenCaseRequested;

    public Guid? SelectedCaseId { get; private set; }

    public void Initialize(AppServices appServices)
    {
        services = appServices;
        renderer = new MapRenderer(MapCanvas, services.Map);
        SpeedPicker.ItemsSource = Speeds.Select(s => s.Label).ToArray();
        SpeedPicker.SelectedIndex = 2;
        FleetPicker.ItemsSource = Enumerable.Range(1, services.Engine.Fleet.Count).ToArray();
        FleetPicker.SelectedIndex = services.Engine.Fleet.Count - 1;
        services.Traffic.Changed += (_, _) => Dispatcher.Invoke(() => Refresh(full: true));
        MapHint.Text = "İpucu: “Rastgele hasta” ile vaka ekleyin ve simülasyonu başlatın. Araçlar A* ile, canlı trafiğe göre rota bulur.";
        Refresh(full: true);
    }

    private double SpeedFactor => SpeedPicker.SelectedIndex >= 0 ? Speeds[SpeedPicker.SelectedIndex].Factor : 15;

    private void OnTimer()
    {
        SimulationEngine engine = services.Engine;
        double delta = 0.2 * SpeedFactor;
        while (delta > 0)
        {
            double step = Math.Min(delta, 5);
            engine.Tick(step);
            delta -= step;
        }

        if (AutoPatients.IsChecked == true && engine.SimulationSeconds >= nextAutoPatientAt)
        {
            nextAutoPatientAt = engine.SimulationSeconds + 240 + services.Random.NextDouble() * 240;
            engine.AddGenerated(services.Generator.Generate(services.Random, engine.NowUtc));
        }

        if (AutoTraffic.IsChecked == true && engine.SimulationSeconds >= nextAutoTrafficAt)
        {
            nextAutoTrafficAt = engine.SimulationSeconds + 600;
            services.Traffic.RandomizeCongestion(services.Random, 3);
        }

        Refresh(full: ++refreshCounter % 5 == 0);
    }

    public void Refresh(bool full)
    {
        if (services is null)
        {
            return;
        }

        SimulationEngine engine = services.Engine;
        renderer.Render(new MapScene
        {
            Traffic = services.Traffic,
            Trips = engine.Trips,
            Ambulances = engine.Fleet,
            Cases = engine.Records.Where(r => r.Case.IsActive),
            SelectedCaseId = SelectedCaseId,
            UserZones = services.UserZones,
            LearnedStreetIds = ShowCluster.IsChecked == true ? services.HighlightedCluster?.StreetIds.ToHashSet() ?? [] : [],
            DraftZone = draftZone,
            ShowStreetNames = ShowNames.IsChecked == true
        });
        int active = engine.Records.Count(r => r.Case.IsActive);
        ClockText.Text = $"Simülasyon saati {TimeSpan.FromSeconds(engine.SimulationSeconds):hh\\:mm\\:ss} · aktif vaka {active} · toplam {engine.Records.Count}" +
                         (services.PersistenceWarning is null ? string.Empty : " · ⚠ " + services.PersistenceWarning);

        if (!full)
        {
            return;
        }

        CaseGrid.ItemsSource = engine.Records.OrderBy(r => r.Case.IsActive ? 0 : 1).ThenByDescending(r => r.Case.CreatedAtUtc)
            .Select(r => new CaseRow(r.Case.CaseId, r.Patient.FullName, r.Case.AgeAtCase, CaseStatusRules.DisplayName(r.Case.Status),
                Display.Priority(r.Case.TriagePriority), services.HospitalName(r.Case.SelectedHospitalId)))
            .ToArray();
        if (SelectedCaseId is { } selected)
        {
            CaseGrid.SelectedItem = CaseGrid.Items.OfType<CaseRow>().FirstOrDefault(row => row.CaseId == selected);
        }

        HospitalGrid.ItemsSource = engine.Ledger.Hospitals.Select(h =>
        {
            HospitalResource free = engine.Ledger.Available(h.HospitalId);
            return new HospitalRow(h.Name, $"{free.GeneralBeds} / {h.TotalCapacity.GeneralBeds}", $"{free.IcuBeds} / {h.TotalCapacity.IcuBeds}",
                $"{free.OperatingRooms} / {h.TotalCapacity.OperatingRooms}");
        }).ToArray();

        AmbulanceGrid.ItemsSource = engine.Fleet.Select((a, i) => new AmbulanceRow(
            $"A{i + 1}" + (i >= engine.ActiveAmbulanceCount ? " (pasif)" : string.Empty),
            Ambulance.DisplayStatus(a.Status),
            a.AssignedCaseId is { } id ? engine.Records.FirstOrDefault(r => r.Case.CaseId == id)?.Patient.FullName ?? "—" : "—")).ToArray();

        EventList.ItemsSource = engine.Events.Reverse().Take(200).Select(e => e.ToString()).ToArray();
        UpdateCaseDetail();
    }

    private void UpdateCaseDetail()
    {
        CaseRecord? record = SelectedRecord();
        CaseDetail.Text = record is null
            ? "Bir vaka seçin. Çift tıklayınca çıkarım, bulanık triyaj ve hastane seçimi ayrıntıları açılır."
            : $"{record.Patient.FullName} · {record.Case.AgeAtCase} yaş · olay yeri: {services.NodeName(record.Case.IncidentNodeId)}\n" +
              Display.Vitals(record.Case) + (record.ProblemNote is null ? string.Empty : "\n⚠ " + record.ProblemNote);
    }

    private CaseRecord? SelectedRecord() =>
        SelectedCaseId is { } id ? services.Engine.Records.FirstOrDefault(r => r.Case.CaseId == id) : null;

    private void Run_Click(object sender, RoutedEventArgs e)
    {
        timer.IsEnabled = !timer.IsEnabled;
        RunButton.Content = timer.IsEnabled ? "⏸ Duraklat" : "▶ Simülasyonu başlat";
    }

    private void Speed_Changed(object sender, SelectionChangedEventArgs e) { }

    private void Fleet_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (services is not null && FleetPicker.SelectedItem is int count)
        {
            services.Engine.ActiveAmbulanceCount = count;
            Refresh(full: true);
        }
    }

    private void RandomPatient_Click(object sender, RoutedEventArgs e)
    {
        CaseRecord record = services.Engine.AddGenerated(services.Generator.Generate(services.Random, services.Engine.NowUtc));
        SelectedCaseId = record.Case.CaseId;
        Refresh(full: true);
        services.NotifyDataChanged();
    }

    private void ManualPatient_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ManualCaseWindow(services) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true && dialog.Result is { } result)
        {
            CaseRecord record = services.Engine.AddManual(result.Patient, result.Case);
            SelectedCaseId = record.Case.CaseId;
            Refresh(full: true);
            services.NotifyDataChanged();
        }
    }

    private void Recall_Click(object sender, RoutedEventArgs e)
    {
        if (services.SelectedPatient is not { } patient)
        {
            MessageBox.Show("Önce “Hastalar ve Geçmiş” sekmesinde kayıtlı bir hasta seçin.", "Hasta çağırma", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (services.Engine.Records.Any(r => r.Patient.PatientId == patient.PatientId && r.Case.IsActive))
        {
            MessageBox.Show($"{patient.FullName} için zaten açık bir vaka var.", "Hasta çağırma", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            CaseRecord record = services.Engine.AddGenerated(services.Generator.Recall(services.Random, patient, services.Engine.NowUtc));
            SelectedCaseId = record.Case.CaseId;
            Refresh(full: true);
            services.NotifyDataChanged();
        }
        catch (InvalidOperationException error)
        {
            MessageBox.Show(error.Message, "Hasta çağırma", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RandomTraffic_Click(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<Street> streets = services.Traffic.RandomizeCongestion(services.Random, 4);
        MapHint.Text = "Yoğun trafik: " + string.Join(", ", streets.Select(s => s.Name));
    }

    private void ClearTraffic_Click(object sender, RoutedEventArgs e)
    {
        services.Traffic.ClearAll();
        MapHint.Text = "Bütün trafik yoğunlukları ve yol kapanmaları kaldırıldı.";
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Simülasyon sıfırlansın mı? Kayıtlı hastalar ve geçmiş SQLite'ta korunur; yarım kalan vakalar son durumlarıyla kalır.",
                "Sıfırla", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        timer.IsEnabled = false;
        RunButton.Content = "▶ Simülasyonu başlat";
        services.ResetSimulation();
        SelectedCaseId = null;
        nextAutoPatientAt = 60;
        nextAutoTrafficAt = 600;
        Refresh(full: true);
    }

    private void Option_Click(object sender, RoutedEventArgs e) => Refresh(full: false);

    private void CaseGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CaseGrid.SelectedItem is CaseRow row)
        {
            SelectedCaseId = row.CaseId;
            UpdateCaseDetail();
        }
    }

    private void OpenCase_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedRecord() is { } record)
        {
            OpenCaseRequested?.Invoke(record);
        }
    }

    private void Map_SizeChanged(object sender, SizeChangedEventArgs e) => Refresh(full: false);

    private void Map_MouseDown(object sender, MouseButtonEventArgs e)
    {
        Point pixel = e.GetPosition(MapCanvas);
        MapPoint point = renderer.ToMap(pixel);
        if (ToolZone.IsChecked == true)
        {
            dragStart = pixel;
            MapCanvas.CaptureMouse();
            return;
        }

        (Edge edge, _, double distance) = services.Map.NearestEdge(point);
        double tolerance = renderer.PixelsToMetres(14);
        if (ToolClose.IsChecked == true && distance <= tolerance)
        {
            bool closed = services.Traffic.IsClosed(edge.EdgeId);
            services.Traffic.SetSegmentClosed(edge.EdgeId, !closed);
            MapHint.Text = $"{services.Map.StreetOfEdge(edge.EdgeId).Name}: yol parçası {(closed ? "açıldı" : "kapatıldı")}. Etkilenen ambulanslar rotasını yeniler.";
        }
        else if (ToolJam.IsChecked == true && distance <= tolerance)
        {
            Street street = services.Map.StreetOfEdge(edge.EdgeId);
            double current = services.Traffic.ConditionOf(edge.EdgeId)?.SpeedFactor ?? 1;
            double next = current >= 1 ? 0.5 : current >= 0.5 ? 0.25 : 1;
            services.Traffic.SetStreetCondition(street.StreetId, next, services.Traffic.IsClosed(edge.EdgeId));
            MapHint.Text = $"{street.Name}: hız çarpanı {Display.Number(next)} ({(next >= 1 ? "akıcı" : next >= 0.5 ? "yoğun" : "çok yoğun")}).";
        }
        else if (ToolSelect.IsChecked == true)
        {
            double best = renderer.PixelsToMetres(16);
            CaseRecord? hit = null;
            foreach (CaseRecord record in services.Engine.Records.Where(r => r.Case.IsActive))
            {
                MapPoint p = services.Map.BaseGraph.Nodes[record.Case.IncidentNodeId].Position;
                double d = Math.Sqrt(Math.Pow(p.XMetres - point.XMetres, 2) + Math.Pow(p.YMetres - point.YMetres, 2));
                if (d <= best)
                {
                    best = d;
                    hit = record;
                }
            }

            if (hit is not null)
            {
                SelectedCaseId = hit.Case.CaseId;
                Refresh(full: true);
                if (e.ClickCount == 2)
                {
                    OpenCaseRequested?.Invoke(hit);
                }
            }
            else
            {
                MapHint.Text = $"{services.Map.StreetOfEdge(edge.EdgeId).Name} · {services.NodeName(services.Map.NearestEdge(point).NearestNodeId)}";
            }
        }
    }

    private void Map_MouseMove(object sender, MouseEventArgs e)
    {
        if (dragStart is { } start && e.LeftButton == MouseButtonState.Pressed)
        {
            draftZone = new Rect(start, e.GetPosition(MapCanvas));
            Refresh(full: false);
        }
    }

    private void Map_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (dragStart is not { } start)
        {
            return;
        }

        MapCanvas.ReleaseMouseCapture();
        Point end = e.GetPosition(MapCanvas);
        dragStart = null;
        draftZone = null;
        if (Math.Abs(end.X - start.X) < 8 || Math.Abs(end.Y - start.Y) < 8)
        {
            Refresh(full: false);
            return;
        }

        string? name = TextPrompt.Show(Window.GetWindow(this), "Risk alanı", "Risk alanına bir ad verin (ör. “Okul çevresi”):",
            $"Risk alanı {services.UserZones.Count + 1}");
        if (!string.IsNullOrWhiteSpace(name))
        {
            var zone = new RiskZone(Guid.NewGuid(), name, RiskZoneSource.UserDefined, renderer.ToMap(start), renderer.ToMap(end), null, DateTimeOffset.UtcNow);
            services.Database.SaveRiskZone(zone);
            services.UserZones.Add(zone);
            services.NotifyDataChanged();
            MapHint.Text = $"“{zone.Name}” kullanıcı risk alanı olarak kaydedildi (öğrenilmiş alanlardan ayrı tutulur).";
        }

        Refresh(full: false);
    }

    private sealed record CaseRow(Guid CaseId, string Name, int Age, string Status, string Priority, string Hospital);
    private sealed record HospitalRow(string Name, string Beds, string Icu, string Or);
    private sealed record AmbulanceRow(string Name, string Status, string Task);
}
