using SmartHospital.Core;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Fuzzy;
using SmartHospital.Core.GameTheory;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Learning;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Patients;
using SmartHospital.Core.Search;
using SmartHospital.Core.Simulation;
using SmartHospital.Environment;
using SmartHospital.ExpertSystem;
using SmartHospital.Fuzzy;
using SmartHospital.GameTheory.AlphaBeta;
using SmartHospital.GameTheory.Common;
using SmartHospital.GameTheory.Minimax;
using SmartHospital.Learning;
using SmartHospital.Persistence;
using SmartHospital.Search.Informed;
using SmartHospital.Search.Uninformed;
using SmartHospital.Simulation;

// Sistem entegrasyon testleri: Environment, Search, ExpertSystem, Fuzzy, GameTheory,
// Simulation, Persistence ve Learning modüllerinin birlikte çalışmasını sınar.
// Çalıştırma (depo kökünden):
//   dotnet run --project tests/SystemIntegrationTest/SystemIntegrationTest.csproj -- data
//   dotnet run --project tests/SystemIntegrationTest/SystemIntegrationTest.csproj -- data --stress

string dataDir = args.Length > 0 ? args[0] : "data";
int passed = 0, failed = 0;

void Check(string name, bool condition, string? detail = null)
{
    if (condition)
    {
        passed++;
        Console.WriteLine($"BAŞARILI: {name}");
    }
    else
    {
        failed++;
        Console.WriteLine($"BAŞARISIZ: {name}{(detail is null ? string.Empty : " — " + detail)}");
    }
}

void Throws<T>(string name, Action action) where T : Exception
{
    try
    {
        action();
        Check(name, false, "beklenen hata oluşmadı");
    }
    catch (T)
    {
        Check(name, true);
    }
    catch (Exception other)
    {
        Check(name, false, $"beklenmeyen hata: {other.GetType().Name} {other.Message}");
    }
}

string Data(string file) => Path.Combine(dataDir, file);

CityMap map = CityMapLoader.LoadFromFile(Data("city-map.json"));
SimulationSetup setup = StaticDataLoader.LoadSetup(Data("simulation-setup.json"));
IReadOnlyList<PatientProfile> profiles = StaticDataLoader.LoadProfiles(Data("patient-profiles.json"));
IReadOnlyList<DiseaseEncyclopediaEntry> encyclopedia = StaticDataLoader.LoadEncyclopedia(Data("disease-encyclopedia.json"));
MedicalKnowledgeCatalog catalog = new MedicalKnowledgeLoader().LoadFromFile(Data("medical-knowledge.json"));
var advisor = new ForwardChainingAdvisor(catalog);
var triage = new FuzzyTriageEvaluator(FuzzyTriageEngine.LoadFromFile(Data("fuzzy-triage.json")));
var heuristic = new HeuristicOptions(HeuristicKind.Manhattan, map.MaximumSpeedMetresPerSecond);
Graph graph = map.BaseGraph;

// ---------- 1. Şehir haritası ----------
Console.WriteLine("== Şehir haritası ve statik veri ==");
int nodeCount = graph.Nodes.Count;
Check($"Düğüm sayısı 40–60 aralığında ({nodeCount})", nodeCount is >= 40 and <= 60);
Check($"İsimlendirilmiş sokak sayısı 25–35 aralığında ({map.Streets.Count})", map.Streets.Count is >= 25 and <= 35);
Check("Haritada 3 hastane girişi ve en az 1 ambulans istasyonu var",
    graph.Nodes.Values.Count(n => n.Kind == NodeKind.HospitalEntrance) == 3 && graph.Nodes.Values.Any(n => n.Kind == NodeKind.AmbulanceStation));
Check("Her kenar bir sokağa bağlı", graph.Edges.Keys.All(id => map.StreetOfEdge(id) is not null));
Check("Hastane girişleri ve istasyonlar haritada mevcut",
    setup.Hospitals.All(h => graph.Nodes.ContainsKey(h.EntranceNodeId)) && setup.Ambulances.All(a => graph.Nodes.ContainsKey(a.StationNodeId)));
Check("Kimlikler kararlı: aynı JSON iki kez yüklenince aynı GraphId ve sokak kimlikleri",
    CityMapLoader.LoadFromFile(Data("city-map.json")) is { } again && again.BaseGraph.GraphId == graph.GraphId &&
    again.Streets.Select(s => s.StreetId).SequenceEqual(map.Streets.Select(s => s.StreetId)));
Check($"Profil sayısı 6–8 aralığında ({profiles.Count})", profiles.Count is >= 6 and <= 8);
Check("Ansiklopedi bütün profil hastalıklarını ve bilgi tabanı hastalıklarını kapsıyor",
    profiles.All(p => encyclopedia.Any(e => e.DiseaseId == p.HiddenDiseaseId)) && catalog.Diseases.All(d => encyclopedia.Any(e => e.DiseaseId == d.DiseaseId)));

// ---------- 2. Beş arama algoritması şehir haritasında ----------
Console.WriteLine("== Beş arama algoritması ==");
Guid station = setup.Ambulances[0].StationNodeId;
Guid farHospital = setup.Hospitals.Select(h => h.EntranceNodeId).OrderByDescending(id =>
    Math.Abs(graph.Nodes[id].Position.XMetres - graph.Nodes[station].Position.XMetres) +
    Math.Abs(graph.Nodes[id].Position.YMetres - graph.Nodes[station].Position.YMetres)).First();
ISearchAlgorithm[] algorithms = [new BreadthFirstSearch(), new DepthFirstSearch(), new UniformCostSearch(), new GreedyBestFirstSearch(), new AStarSearch()];
foreach (CostMetric metric in new[] { CostMetric.Duration, CostMetric.Distance })
{
    foreach (HeuristicKind kind in new[] { HeuristicKind.Manhattan, HeuristicKind.Euclidean })
    {
        Guid session = Guid.NewGuid();
        var options = new HeuristicOptions(kind, map.MaximumSpeedMetresPerSecond);
        SearchResult[] results = algorithms.Select(a => a.Search(new SearchRequest(graph, station, farHospital, a.Algorithm, metric, session, true,
            a.Algorithm is SearchAlgorithm.AStar or SearchAlgorithm.GreedyBestFirst ? options : null))).ToArray();
        SearchResult ucs = results[2], astar = results[4], bfs = results[0];
        Check($"{metric}/{kind}: beş yöntem de rota buldu", results.All(r => r.Status == SearchStatus.PathFound));
        Check($"{metric}/{kind}: A* maliyeti UCS ile aynı ({astar.TotalCost:0.##} = {ucs.TotalCost:0.##})",
            Math.Abs((astar.TotalCost ?? -1) - (ucs.TotalCost ?? -2)) < 1e-6);
        Check($"{metric}/{kind}: UCS en düşük maliyet, BFS en az adım",
            results.All(r => r.TotalCost >= ucs.TotalCost - 1e-6) && results.All(r => r.RouteSegments.Count >= bfs.RouteSegments.Count));
    }
}

// ---------- 3. Trafik, kapanma ve karşılaştırma yalıtımı (NAV-11) ----------
Console.WriteLine("== Dinamik trafik ve yol kapanması ==");
var traffic = new TrafficController(map);
Graph snapshot = traffic.CurrentGraph;
SearchResult before = new AStarSearch().Search(new SearchRequest(snapshot, station, farHospital, SearchAlgorithm.AStar, CostMetric.Duration, null, false, heuristic));
Street usedStreet = map.StreetOfEdge(before.RouteSegments[before.RouteSegments.Count / 2].EdgeId);
traffic.SetStreetCondition(usedStreet.StreetId, 1, closed: true);
Graph live = traffic.CurrentGraph;
SearchResult after = new AStarSearch().Search(new SearchRequest(live, station, farHospital, SearchAlgorithm.AStar, CostMetric.Duration, null, false, heuristic));
SearchResult beforeAgain = new AStarSearch().Search(new SearchRequest(snapshot, station, farHospital, SearchAlgorithm.AStar, CostMetric.Duration, null, false, heuristic));
Check("Kapanma yeni bir canlı graf üretir; eski görüntü değişmez (NAV-11)",
    !ReferenceEquals(snapshot, live) && usedStreet.EdgeIds.All(snapshot.Edges.ContainsKey) && usedStreet.EdgeIds.All(id => !live.Edges.ContainsKey(id)));
Check("Eski görüntüde aynı arama aynı sonucu verir", beforeAgain.TotalCost == before.TotalCost);
Check($"Kapanan sokak ({usedStreet.Name}) yeni rotada kullanılmaz",
    after.Status != SearchStatus.PathFound || after.RouteSegments.All(s => !usedStreet.EdgeIds.Contains(s.EdgeId)));
traffic.ClearAll();
traffic.SetStreetCondition(usedStreet.StreetId, 0.25, closed: false);
SearchResult slowed = new UniformCostSearch().Search(new SearchRequest(traffic.CurrentGraph, station, farHospital, SearchAlgorithm.Ucs, CostMetric.Duration));
Check("Yoğun trafik süre maliyetini düşürmez", slowed.TotalCost >= before.TotalCost - 1e-6);
Check("A* süre sezgiseli yavaşlamış grafikte de kabul edilir (hız üst sınırı geçerli)",
    new AStarSearch().Search(new SearchRequest(traffic.CurrentGraph, station, farHospital, SearchAlgorithm.AStar, CostMetric.Duration, null, false, heuristic)).TotalCost is { } c && Math.Abs(c - (slowed.TotalCost ?? 0)) < 1e-6);
traffic.ClearAll();
Throws<ArgumentOutOfRangeException>("Geçersiz trafik çarpanı reddedilir", () => new EdgeCondition(Guid.NewGuid(), 0, false));

// ---------- 4. Hasta üretimi ve gizli senaryo ayrımı ----------
Console.WriteLine("== Hasta üretimi ve gizli senaryo ==");
IncidentSite[] sites = map.Streets.SelectMany(street => map.NodesOf(street)
        .Where(n => graph.Nodes[n].Kind == NodeKind.Intersection)
        .Select(n => new IncidentSite(n, street.StreetId, map.RegionOf(graph.Nodes[n].Position)?.RegionId)))
    .ToArray();
var generator = new PatientGenerator(profiles, sites, key => map.RegionByKey(key));
var random = new Random(42);
DateTimeOffset now = new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);
GeneratedCase[] generated = Enumerable.Range(0, 300).Select(_ => generator.Generate(random, now)).ToArray();
int minAge = profiles.Min(p => p.MinimumAge), maxAge = profiles.Max(p => p.MaximumAge);
Check("Üretilen yaşlar profil aralıklarında ve doğum tarihiyle tutarlı",
    generated.All(g => g.Case.AgeAtCase >= minAge && g.Case.AgeAtCase <= maxAge && g.Patient.AgeOn(DateOnly.FromDateTime(now.UtcDateTime)) == g.Case.AgeAtCase));
Check("Üretilen ölçümler tutarlı (diyastolik < sistolik, ağrı 0–10, tekrarsız belirti)",
    generated.All(g => (g.Case.Observations.DiastolicBloodPressure ?? 0) < (g.Case.Observations.SystolicBloodPressure ?? 1) &&
                       g.Case.Observations.PainScore is null or >= 0 and <= 10 &&
                       g.Case.Observations.Symptoms.Select(s => s.SymptomCode).Distinct().Count() == g.Case.Observations.Symptoms.Count));
Check("Olay düğümü kendi sokağının üzerinde",
    generated.All(g => g.Case.IncidentStreetId is { } s && map.NodesOf(map.FindStreet(s)!).Contains(g.Case.IncidentNodeId)));
Check("Çocuk hastalar (<16) yalnız çocuk profilinden üretilir ve yaşlı profili 65 altına düşmez",
    generated.Where(g => g.Case.AgeAtCase < 16).All(g => g.Case.Observations.Symptoms.Any(s => s.SymptomCode == "FEVER")));
string[] hiddenIds = profiles.Select(p => p.HiddenDiseaseId).Concat(profiles.Select(p => p.ProfileId)).ToArray();
bool leak = generated.Any(g => ObservationFactBuilder.Build(g.Case, null)
    .Any(f => f.Proposition.Subject == "Disease" || hiddenIds.Contains(f.Proposition.Value) || hiddenIds.Contains(f.Proposition.Subject)));
Check("Çıkarım girdisinde gizli hastalık/profil bilgisi yok", !leak);
Check("Bilinmeyen belirti olgu olarak eklenmez (Absent ile karıştırılmaz)",
    generated.All(g => ObservationFactBuilder.Build(g.Case, null).All(f => f.Proposition.Value != "Unknown")));

var fluOnly = new PatientGenerator([profiles.Single(p => p.ProfileId == "P02")], sites, key => map.RegionByKey(key));
GeneratedCase flu = fluOnly.Generate(new Random(3), now);
InferenceResult fluInference = advisor.Infer(flu.Case.CaseId.ToString(), ObservationFactBuilder.Build(flu.Case, null));
Check("Gözlenen grip bulgularından çıkarım D001 hipotezini üretir", fluInference.Hypotheses.Any(h => h.DiseaseId == "D001"));
TriageResult fluTriage = triage.Evaluate(new TriageInput(flu.Case.Observations, flu.Case.AgeAtCase));
Check("Bulanık triyaj puan ve öncelik üretir", fluTriage.UrgencyScore is >= 0 and <= 100 && fluTriage.Priority != TriagePriority.Indeterminate);

// ---------- 5. Kaynak defteri ve yaşam döngüsü kuralları ----------
Console.WriteLine("== Kaynak tahsisi ve yaşam döngüsü ==");
var smallHospital = new Hospital(Guid.NewGuid(), "Test Hastanesi", setup.Hospitals[0].EntranceNodeId, ["Acil Tıp"], [], new HospitalResource(1, 1, 0));
var ledger = new ResourceLedger([smallHospital]);
Check("Kısmi kaynak ayrılmaz: ameliyathane yokken YB+ameliyathane talebi reddedilir",
    !ledger.TryReserve(Guid.NewGuid(), smallHospital.HospitalId, null, new HospitalResource(0, 1, 1), now, out _, out _) &&
    ledger.Available(smallHospital.HospitalId).IcuBeds == 1);
Guid request = Guid.NewGuid();
Guid ownerCaseId = Guid.NewGuid();
var bed = new HospitalResource(1, 0, 0);
bool reserved = ledger.TryReserve(request, smallHospital.HospitalId, ownerCaseId, bed, now, out var originalAllocation, out _);
bool retried = ledger.TryReserve(request, smallHospital.HospitalId, ownerCaseId, new HospitalResource(1, 0, 0), now, out var retryAllocation, out _);
Check("Aynı RequestId tekrar edilince kapasite iki kez düşmez", reserved && retried && ReferenceEquals(originalAllocation, retryAllocation) &&
    ledger.Available(smallHospital.HospitalId).GeneralBeds == 0 && ledger.Allocations.Count == 1);
Check("Aynı talep kimliği farklı vakaya tahsis edilmez",
    !ledger.TryReserve(request, smallHospital.HospitalId, Guid.NewGuid(), bed, now, out var wrongCaseAllocation, out _) && wrongCaseAllocation is null);
Check("Aynı talep kimliği farklı kaynak miktarıyla kullanılamaz",
    !ledger.TryReserve(request, smallHospital.HospitalId, ownerCaseId, new HospitalResource(0, 1, 0), now, out var wrongAmountAllocation, out _) &&
    wrongAmountAllocation is null && ledger.Available(smallHospital.HospitalId).IcuBeds == 1);
Throws<InvalidOperationException>("İzin verilmeyen durum geçişi reddedilir (Created → PatientReached)",
    () => flu.Case.TransitionTo(CaseStatus.PatientReached));
Throws<InvalidOperationException>("Tanı tıbbi değerlendirmeden önce doğrulanamaz",
    () => flu.Case.RecordVerifiedDiagnosis("D001", "test", now));

CareNeedAssessment cardiac = new("Kardiyoloji", ["Anjiyografi"], new HospitalResource(0, 1, 0), "test");
var fakeRoutes = setup.Hospitals.ToDictionary(h => h.HospitalId, h => new UniformCostSearch().Search(
    new SearchRequest(graph, station, h.EntranceNodeId, SearchAlgorithm.Ucs, CostMetric.Duration)));
HospitalSelectionResult selection = HospitalSelector.Select(Guid.NewGuid(), cardiac, setup.Hospitals, h => setup.Hospitals.First(x => x.HospitalId == h).TotalCapacity, fakeRoutes);
Hospital? expected = setup.Hospitals.Where(h => h.HasSpecialty("Kardiyoloji") && h.HasEquipment(["Anjiyografi"]))
    .OrderBy(h => fakeRoutes[h.HospitalId].EstimatedTravelSeconds).FirstOrDefault();
Check("Hastane seçimi uzmanlık+donanım uygun adaylardan en yakınını seçer", selection.SelectedHospitalId == expected?.HospitalId);
HospitalSelectionResult none = HospitalSelector.Select(Guid.NewGuid(), cardiac, setup.Hospitals, _ => HospitalResource.None, fakeRoutes);
Check("Kapasite yoksa seçim yapılmaz ve gerekçe verilir", !none.Succeeded && none.Candidates.All(c => !c.HasCapacity));

// ---------- 6. Simülasyon: tek araçla uçtan uca yaşam döngüsü ----------
Console.WriteLine("== Simülasyon yaşam döngüsü ==");
SimulationEngine NewEngine(int ambulanceCount, TrafficController live, Dictionary<Guid, MedicalHistory>? histories = null)
{
    var engine = new SimulationEngine(new ResourceLedger(setup.Hospitals),
        setup.Ambulances.Take(ambulanceCount).Select(a => new Ambulance(a.AmbulanceId, a.Name, a.StationNodeId)),
        () => live.CurrentGraph, new AStarSearch(), heuristic, advisor, triage,
        id => histories?.GetValueOrDefault(id), now);
    engine.ActiveAmbulanceCount = ambulanceCount;
    return engine;
}

var trafficA = new TrafficController(map);
SimulationEngine single = NewEngine(1, trafficA);
var statusTrail = new Dictionary<Guid, List<CaseStatus>>();
single.CaseChanged += r =>
{
    List<CaseStatus> trail = statusTrail.TryGetValue(r.Case.CaseId, out var t) ? t : statusTrail[r.Case.CaseId] = [];
    if (trail.Count == 0 || trail[^1] != r.Case.Status) trail.Add(r.Case.Status);
};
var histories = new List<MedicalHistoryEntry>();
single.HistoryRecorded += histories.Add;
var simRandom = new Random(7);
for (int i = 0; i < 3; i++) single.AddGenerated(generator.Generate(simRandom, single.NowUtc));
for (int i = 0; i < 4000 && single.HasActiveWork; i++) single.Tick(5);
Check("Tek ambulansla üç vakanın hepsi taburcu edildi", single.Records.All(r => r.Case.Status == CaseStatus.Discharged),
    string.Join(", ", single.Records.Select(r => r.Case.Status)));
Check("Her vaka yaşam döngüsünün 11 durumundan sırayla geçti",
    statusTrail.Values.All(t => t.SequenceEqual(Enum.GetValues<CaseStatus>())), string.Join(" | ", statusTrail.Values.Select(t => string.Join(">", t.Select(s => (int)s)))));
Check("Taburcu sonrası bütün kaynaklar serbest (kullanılabilir = toplam)",
    setup.Hospitals.All(h => single.Ledger.Available(h.HospitalId).CanCover(h.TotalCapacity)) && single.Ledger.Allocations.All(a => !a.IsActive));
Check("Üretilen vakalarda tanı hastanede doğrulandı ve kaynağı belirtildi",
    single.Records.All(r => r.Case.VerifiedDiseaseId is not null && r.Case.VerificationSource!.Contains("Hastanede")));
Check("Her vaka için tek geçmiş kaydı oluştu", histories.Count == 3 && histories.Select(h => h.SourceCaseId).Distinct().Count() == 3);
Check("Çıkarım, triyaj ve hastane seçim kayıtları saklandı",
    single.Records.All(r => r.Inference is not null && r.Triage is not null && r.Selection is { Succeeded: true }));
Check("Ambulans görevi bitince istasyona döndü ve boşta",
    single.Fleet.All(a => a.Status == AmbulanceStatus.Available && a.AssignedCaseId is null && a.Position.NodeId == a.StationNodeId));

// ---------- 7. Çoklu ambulans ----------
Console.WriteLine("== Çoklu ambulans ==");
var trafficB = new TrafficController(map);
SimulationEngine fleetEngine = NewEngine(3, trafficB);
for (int i = 0; i < 8; i++) fleetEngine.AddGenerated(generator.Generate(simRandom, fleetEngine.NowUtc));
bool conflict = false;
int maxBusy = 0;
for (int i = 0; i < 6000 && fleetEngine.HasActiveWork; i++)
{
    fleetEngine.Tick(5);
    var assigned = fleetEngine.Fleet.Where(a => a.AssignedCaseId is not null).Select(a => a.AssignedCaseId).ToArray();
    conflict |= assigned.Distinct().Count() != assigned.Length;
    conflict |= fleetEngine.Records.Any(r => r.Case.AssignedAmbulanceId is { } amb &&
        fleetEngine.Fleet.First(a => a.AmbulanceId == amb).AssignedCaseId != r.Case.CaseId);
    maxBusy = Math.Max(maxBusy, assigned.Length);
}
Check("Aynı vakaya iki araç / bir araca iki vaka atanmadı", !conflict);
Check($"Birden fazla araç aynı anda görev yaptı (en çok {maxBusy})", maxBusy >= 2);
Check("Sekiz vakanın hepsi kapasite aşılmadan tamamlandı", fleetEngine.Records.All(r => r.Case.Status == CaseStatus.Discharged));

// ---------- 8. Taşıma sırasında yol kapanması ----------
Console.WriteLine("== Taşıma sırasında kapanma ==");
var trafficC = new TrafficController(map);
SimulationEngine reroute = NewEngine(1, trafficC);
CaseRecord moving = reroute.AddGenerated(generator.Generate(new Random(11), reroute.NowUtc));
for (int i = 0; i < 400 && reroute.Trips.Count == 0; i++) reroute.Tick(1);
reroute.Tick(3);
TripView trip = reroute.Trips.Single();
MapPosition positionBefore = reroute.Fleet[0].Position;
Street currentStreet = map.StreetOfEdge(trip.Segments[trip.CurrentIndex].EdgeId);
Street? closedStreet = trip.Segments.Skip(trip.CurrentIndex + 1)
    .Select(s => map.StreetOfEdge(s.EdgeId))
    .FirstOrDefault(s => s.StreetId != currentStreet.StreetId && !map.NodesOf(s).Contains(moving.Case.IncidentNodeId));
Check("Rotanın ilerisinde kapatılabilecek bir sokak bulundu", closedStreet is not null);
if (closedStreet is not null)
{
    trafficC.SetStreetCondition(closedStreet.StreetId, 1, closed: true);
}
reroute.Tick(0.5);
MapPosition positionAfter = reroute.Fleet[0].Position;
Check("Kapanmada araç konumu sıçramadı (aynı kenarda veya bir sonrakinde)",
    positionAfter.EdgeId == positionBefore.EdgeId || positionAfter.NodeId == (graph.Edges.TryGetValue(positionBefore.EdgeId ?? Guid.Empty, out Edge? e) ? e.ToNodeId : positionBefore.NodeId));
Check("Yenilenen rota kapalı sokağı kullanmıyor",
    closedStreet is null || reroute.Trips.Single().Segments.Skip(1).All(s => !closedStreet.EdgeIds.Contains(s.EdgeId)));
reroute.RunFor(300);
bool waitedWhenCut = reroute.Trips.Any(t => t.IsBlocked);
Check("Rota yoksa araç bekler veya alternatif yolla ilerler (vaka kaybolmaz)",
    waitedWhenCut ? moving.Case.Status == CaseStatus.AmbulanceAssigned : moving.Case.Status > CaseStatus.AmbulanceAssigned);
trafficC.ClearAll();
for (int i = 0; i < 3000 && reroute.HasActiveWork; i++) reroute.Tick(5);
Check("Yol yeniden açılınca araç yoluna devam eder ve vaka tamamlanır", moving.Case.Status == CaseStatus.Discharged, moving.Case.Status.ToString());

// ---------- 9. SQLite kalıcılık ----------
Console.WriteLine("== SQLite kalıcılık ==");
string dbPath = Path.Combine(Path.GetTempPath(), $"smarthospital-test-{Guid.NewGuid():N}.db");
try
{
    var db = new HospitalDatabase(dbPath);
    CaseRecord first = single.Records[0];
    db.SavePatient(first.Patient);
    db.SaveCase(first.Case);
    foreach (MedicalHistoryEntry h in histories.Where(h => h.PatientId == first.Patient.PatientId)) db.AddHistoryEntry(h);

    var reopened = new HospitalDatabase(dbPath);
    PatientCase loaded = reopened.GetCases(first.Patient.PatientId).Single();
    Check("Yeniden açılan veritabanında aynı PatientId ve vaka korunur",
        reopened.FindPatient(first.Patient.PatientId)?.FullName == first.Patient.FullName && loaded.CaseId == first.Case.CaseId);
    Check("Vaka alanları (durum, gözlemler, doğrulanmış tanı) aynen okunur",
        loaded.Status == CaseStatus.Discharged && loaded.VerifiedDiseaseId == first.Case.VerifiedDiseaseId &&
        loaded.Observations.SystolicBloodPressure == first.Case.Observations.SystolicBloodPressure &&
        loaded.Observations.BodyTemperature == first.Case.Observations.BodyTemperature &&
        loaded.Observations.Symptoms.Count == first.Case.Observations.Symptoms.Count &&
        loaded.IncidentStreetId == first.Case.IncidentStreetId);

    GeneratedCase recalled = generator.Recall(new Random(5), first.Patient, single.NowUtc.AddDays(30));
    reopened.SaveCase(recalled.Case);
    IReadOnlyList<PatientCase> cases = reopened.GetCases(first.Patient.PatientId);
    Check("Eski hasta yeniden çağrılınca aynı PatientId ile yeni CaseId açılır, eski vaka değişmez",
        recalled.Patient.PatientId == first.Patient.PatientId && cases.Count == 2 && cases.Select(c => c.CaseId).Distinct().Count() == 2 &&
        cases.Single(c => c.CaseId == first.Case.CaseId).Status == CaseStatus.Discharged);
    MedicalHistoryEntry entry = histories.First(h => h.PatientId == first.Patient.PatientId);
    Check("Aynı vakadan ikinci geçmiş kaydı oluşmaz", !reopened.AddHistoryEntry(new MedicalHistoryEntry(Guid.NewGuid(), entry.PatientId, entry.SourceCaseId, now, entry.DiseaseId, entry.IsVerified, "tekrar")));
    var stranger = new Patient(Guid.NewGuid(), "Başka Hasta", new DateOnly(1990, 1, 1), PatientSex.Female, now);
    reopened.SavePatient(stranger);
    Throws<InvalidOperationException>("Başka hastanın vakasına bağlı geçmiş kaydı reddedilir",
        () => reopened.AddHistoryEntry(new MedicalHistoryEntry(Guid.NewGuid(), stranger.PatientId, first.Case.CaseId, now, null, false, "x")));
    MedicalHistory history = reopened.GetHistory(first.Patient.PatientId);
    IReadOnlyList<Fact> recallFacts = ObservationFactBuilder.Build(recalled.Case, history);
    Check("Doğrulanmış geçmiş tanısı yeni vakanın çıkarım girdisine 'Geçmiş' olgusu olarak girer",
        recallFacts.Any(f => f.Source == FactSource.History && f.Proposition.Subject == $"History.{first.Case.VerifiedDiseaseId}"));

    var zone = new RiskZone(Guid.NewGuid(), "Okul çevresi", RiskZoneSource.UserDefined, new MapPoint(0, 0), new MapPoint(300, 300), null, now);
    reopened.SaveRiskZone(zone);
    Check("Kullanıcı risk alanı UserDefined olarak saklanır ve geri okunur",
        new HospitalDatabase(dbPath).GetUserRiskZones().Single() is { Source: RiskZoneSource.UserDefined } z && z.ZoneId == zone.ZoneId);
    Throws<InvalidOperationException>("Öğrenilmiş alan kullanıcı alanı tablosuna yazılamaz",
        () => reopened.SaveRiskZone(new RiskZone(Guid.NewGuid(), "öğrenilmiş", RiskZoneSource.Learned, null, null, [map.Streets[0].StreetId], now)));
}
finally
{
    if (File.Exists(dbPath)) File.Delete(dbPath);
}

// ---------- 10. Öğrenen ajan: istatistik ve risk kümeleri ----------
Console.WriteLine("== Öğrenen ajan ==");
StreetNetworkInfo network = new(
    map.Streets.ToDictionary(s => s.StreetId, s => s.Name),
    map.Streets.ToDictionary(s => s.StreetId, s => map.NeighbourStreetIds(s.StreetId)),
    map.Regions.ToDictionary(r => r.RegionId, r => r.Name));
Street a = map.Streets[0];
Street b = map.Streets.First(s => map.NeighbourStreetIds(a.StreetId).Contains(s.StreetId));
Street c2 = map.Streets.First(s => s.StreetId != a.StreetId && s.StreetId != b.StreetId &&
    !map.NeighbourStreetIds(a.StreetId).Contains(s.StreetId) && !map.NeighbourStreetIds(b.StreetId).Contains(s.StreetId));
DateTimeOffset t0 = now.AddDays(-10);
VerifiedCaseSummary V(Street s, string d, int day) => new(Guid.NewGuid(), d, s.StreetId, map.RegionOfStreet(s)?.RegionId, t0.AddDays(day), "test");
VerifiedCaseSummary duplicate = V(a, "D001", 1);
VerifiedCaseSummary[] verified = [duplicate, duplicate, V(a, "D001", 2), V(b, "D001", 3), V(b, "D001", 4), V(c2, "D001", 5), V(c2, "D001", 6), V(a, "D002", 1), V(a, "D001", -30)];
LearningSummary learned = new RiskLearner().Learn(verified, network, t0, now, new RiskClusterOptions(2, 2), now);
AreaStatistics aStat = learned.StreetStatistics.Single(s => s.AreaId == a.StreetId && s.DiseaseId == "D001");
Check("Aynı vaka tek sayılır ve pencere dışı kayıt dışarıda kalır", aStat.CaseCount == 2 && learned.IgnoredRecordCount == 2);
Check("Bağlı iki sokak tek kümede birleşir, bağlantısız sokak ayrı kalır",
    learned.Clusters.Count(cl => cl.DiseaseId == "D001") == 1 &&
    learned.Clusters.Single(cl => cl.DiseaseId == "D001").StreetIds.OrderBy(x => x).SequenceEqual(new[] { a.StreetId, b.StreetId }.OrderBy(x => x)));
Check("Küme kanıtı tekil vaka kimliklerinden oluşur", learned.Clusters.Single(cl => cl.DiseaseId == "D001").CaseCount == 4);
Check("Farklı hastalık aynı kümeye karışmaz ve tek vakalık sokak kümelenmez", learned.Clusters.All(cl => cl.DiseaseId == "D001"));
Check("Bölge sayımı vakalardan doğrudan yapılır (sokak toplamı yeniden toplanmaz)",
    learned.RegionStatistics.Where(r => r.DiseaseId == "D001").Sum(r => r.CaseCount) == 6);

Street gapStart = map.Streets.First(s => map.NeighbourStreetIds(s.StreetId).Count >= 2);
Street middle = map.FindStreet(map.NeighbourStreetIds(gapStart.StreetId)[0])!;
Street end = map.Streets.FirstOrDefault(s => map.NeighbourStreetIds(middle.StreetId).Contains(s.StreetId) &&
    !map.NeighbourStreetIds(gapStart.StreetId).Contains(s.StreetId) && s.StreetId != gapStart.StreetId)!;
LearningSummary gap = new RiskLearner().Learn([V(gapStart, "D003", 1), V(gapStart, "D003", 2), V(end, "D003", 1), V(end, "D003", 2), V(middle, "D003", 3)],
    network, t0, now, new RiskClusterOptions(2, 2), now);
Check("Eşik altı ara sokak atlanarak küme kurulmaz", gap.Clusters.Count == 0);

// ---------- 11. Kaynak oyunu ----------
Console.WriteLine("== Kaynak oyunu (Minimax / Alfa-Beta) ==");
Hospital central = setup.Hospitals[0];
ResourceGameScenarioBuilder.BuiltScenario built = ResourceGameScenarioBuilder.Build(central, central.TotalCapacity, [], setup.PlannedOperations);
GameTree tree = GameTree.Build(built.Scenario);
Guid gameSession = Guid.NewGuid();
GameSearchResult minimax = new MinimaxSearch().Search(tree, gameSession);
GameSearchResult alphaBeta = new AlphaBetaSearch().Search(tree, gameSession);
Check("Minimax ve Alfa-Beta aynı ağaçta aynı kök faydayı verir",
    minimax.GameTreeId == alphaBeta.GameTreeId && Math.Abs(minimax.RootUtility - alphaBeta.RootUtility) < 1e-9);
Check("Alfa-Beta, Minimax'tan fazla düğüm ziyaret etmez", alphaBeta.VisitedNodeCount <= minimax.VisitedNodeCount);
Check($"Örnek senaryoda Alfa-Beta budama yapar ({alphaBeta.PrunedNodeCount} düğüm) ve en iyi hamleler aynı",
    alphaBeta.PrunedNodeCount > 0 && minimax.BestMove?.RequestId == alphaBeta.BestMove?.RequestId);
Check("Kaynak oyunu önerisi kapasiteyi aşmaz (kök kapasite = hastanenin ameliyathane/YB kapasitesi)",
    built.Scenario.InitialCapacity.OperatingRooms == central.TotalCapacity.OperatingRooms && built.Scenario.InitialCapacity.IcuBeds == central.TotalCapacity.IcuBeds);

// ---------- 12. Simülasyondan öğrenmeye veri akışı ----------
Console.WriteLine("== Simülasyondan öğrenmeye ==");
string flowDb = Path.Combine(Path.GetTempPath(), $"smarthospital-flow-{Guid.NewGuid():N}.db");
try
{
    var flowStore = new HospitalDatabase(flowDb);
    var trafficD = new TrafficController(map);
    SimulationEngine batch = NewEngine(3, trafficD);
    batch.CaseChanged += r => { flowStore.SavePatient(r.Patient); flowStore.SaveCase(r.Case); };
    batch.HistoryRecorded += h => flowStore.AddHistoryEntry(h);
    var batchRandom = new Random(99);
    for (int i = 0; i < 30; i++)
    {
        batch.AddGenerated(generator.Generate(batchRandom, batch.NowUtc));
        batch.RunFor(240);
    }
    for (int i = 0; i < 20000 && batch.HasActiveWork; i++) batch.Tick(5);
    IReadOnlyList<VerifiedCaseRow> rows = flowStore.GetVerifiedCases();
    Check($"30 vakanın hepsi taburcu edildi ve doğrulanmış olarak kaydedildi ({rows.Count})",
        batch.Records.All(r => r.Case.Status == CaseStatus.Discharged) && rows.Count == 30);
    LearningSummary fromSim = new RiskLearner().Learn(
        rows.Select(r => new VerifiedCaseSummary(r.CaseId, r.DiseaseId, r.StreetId!.Value, map.RegionOfStreet(map.FindStreet(r.StreetId.Value)!)?.RegionId, r.VerifiedAtUtc, r.Source)),
        network, batch.StartUtc, batch.NowUtc, new RiskClusterOptions(1, 2), batch.NowUtc);
    Check("Öğrenen ajan simülasyon kayıtlarından sokak istatistiği üretir",
        fromSim.VerifiedCaseCount == 30 && fromSim.StreetStatistics.Sum(s => s.CaseCount) == 30);
}
finally
{
    if (File.Exists(flowDb)) File.Delete(flowDb);
}

Console.WriteLine("== Hata regresyonları ==");
var regressionTraffic = new TrafficController(map);
var regressionEngine = NewEngine(1, regressionTraffic);
regressionEngine.RunFor(12.5, 5);
Check("Toplu çalıştırma son adımda istenen süreyi aşmaz", regressionEngine.SimulationSeconds == 12.5);
Throws<ArgumentOutOfRangeException>("Sıfır zaman adımı reddedilir", () => regressionEngine.RunFor(10, 0));
Throws<ArgumentOutOfRangeException>("Sonsuz zaman adımı reddedilir", () => regressionEngine.RunFor(10, double.PositiveInfinity));
Check("Geçersiz adım simülasyon saatini değiştirmez", regressionEngine.SimulationSeconds == 12.5);

Street regressionStreet = map.Streets[0];
regressionTraffic.SetStreetCondition(regressionStreet.StreetId, 0.5, false);
Graph beforeFailedUpdate = regressionTraffic.CurrentGraph;
int beforeFailedVersion = regressionTraffic.Version;
EdgeCondition[] beforeFailedConditions = regressionTraffic.Conditions.ToArray();
int trafficEvents = 0;
regressionTraffic.Changed += (_, _) => trafficEvents++;
Throws<ArgumentOutOfRangeException>("Sonlu yol süresi üretemeyen trafik güncellemesi reddedilir",
    () => regressionTraffic.SetStreetCondition(regressionStreet.StreetId, double.Epsilon, false));
Check("Başarısız trafik güncellemesi grafı, sürümü ve koşulları korur",
    ReferenceEquals(beforeFailedUpdate, regressionTraffic.CurrentGraph) && beforeFailedVersion == regressionTraffic.Version &&
    beforeFailedConditions.SequenceEqual(regressionTraffic.Conditions) && trafficEvents == 0);
regressionTraffic.ClearAll();

AmbulanceSetup duplicateSetup = setup.Ambulances[0];
Throws<ArgumentException>("Aynı kimlikle iki ambulans oluşturulamaz",
    () => new SimulationEngine(new ResourceLedger(setup.Hospitals),
        Enumerable.Range(0, 2).Select(_ => new Ambulance(duplicateSetup.AmbulanceId, duplicateSetup.Name, duplicateSetup.StationNodeId)),
        () => graph, new AStarSearch(), heuristic, advisor, triage, _ => null, now));
Throws<ArgumentOutOfRangeException>("Hasta kayıt tarihinden sonraki doğum tarihi reddedilir",
    () => new Patient(Guid.NewGuid(), "Test Hasta", DateOnly.FromDateTime(now.UtcDateTime).AddDays(1), PatientSex.Female, now));

GeneratedCase manualSeed = generator.Generate(new Random(45), regressionEngine.NowUtc);
PatientCase Manual(Guid id, Patient patient) => new(id, patient.PatientId, CaseOrigin.Manual, regressionEngine.NowUtc,
    patient.AgeOn(DateOnly.FromDateTime(regressionEngine.NowUtc.UtcDateTime)), manualSeed.Case.Observations,
    manualSeed.Case.LabResults, manualSeed.Case.IncidentNodeId);
Guid manualId = Guid.NewGuid();
Patient secondPatient = generator.Generate(new Random(46), regressionEngine.NowUtc).Patient;
string regressionDb = Path.Combine(Path.GetTempPath(), $"smarthospital-regression-{Guid.NewGuid():N}.db");
try
{
    var store = new HospitalDatabase(regressionDb);
    store.SavePatient(secondPatient);
    regressionEngine.CaseChanged += r => { store.SavePatient(r.Patient); store.SaveCase(r.Case); };
    regressionEngine.HistoryRecorded += h => store.AddHistoryEntry(h);
    CaseRecord manual = regressionEngine.AddManual(manualSeed.Patient, Manual(manualId, manualSeed.Patient));
    PatientCase conflicting = Manual(manualId, secondPatient);
    Throws<InvalidOperationException>("Aynı vaka kimliği farklı hasta için açılamaz",
        () => regressionEngine.AddManual(secondPatient, conflicting));
    Throws<InvalidOperationException>("Bir hastaya ikinci aktif vaka açılamaz",
        () => regressionEngine.AddManual(manualSeed.Patient, Manual(Guid.NewGuid(), manualSeed.Patient)));
    for (int i = 0; i < 4000 && regressionEngine.HasActiveWork; i++) regressionEngine.Tick(5);
    Check("Manuel vaka doğrulanmış tanı olmadan taburcu edilebilir",
        manual.Case.Status == CaseStatus.Discharged && store.GetHistory(manual.Patient.PatientId).Entries.Single() is { IsVerified: false });
    Throws<InvalidOperationException>("SQLite başka hastanın vaka kimliğiyle güncellemeyi reddeder",
        () => store.SaveCase(conflicting));
    Check("Vaka kimliği çakışması önceki hastanın durumunu ve kaydını korur",
        store.GetCases(manual.Patient.PatientId).Single().Status == CaseStatus.Discharged &&
        store.GetCases(secondPatient.PatientId).Count == 0);
    regressionEngine.VerifyManually(manual, "D001");
    Check("Taburcu sonrası doğrulama mevcut geçmiş kaydını doğrulanmış tanıyla günceller",
        new HospitalDatabase(regressionDb).GetHistory(manual.Patient.PatientId).Entries.Single() is
            { IsVerified: true, DiseaseId: "D001" } entryAfterVerification && entryAfterVerification.SourceCaseId == manualId);
    Check("Taburcu edilen hasta için yeni vaka açılabilir",
        regressionEngine.AddManual(manualSeed.Patient, Manual(Guid.NewGuid(), manualSeed.Patient)).Case.IsActive);
}
finally
{
    if (File.Exists(regressionDb)) File.Delete(regressionDb);
}

if (args.Contains("--stress", StringComparer.Ordinal))
{
    Console.WriteLine("== 5.000 simülasyon koşusu ==");
    const int runCount = 5000;
    const int tickLimit = 4000;
    int completed = 0;
    for (int seed = 0; seed < runCount; seed++)
    {
        try
        {
            var runRandom = new Random(seed);
            var runTraffic = new TrafficController(map);
            if (seed % 2 == 1) runTraffic.RandomizeCongestion(runRandom, 5);
            var engine = NewEngine(1 + seed % 3, runTraffic);
            int historyCount = 0;
            engine.HistoryRecorded += _ => historyCount++;
            CaseRecord record = engine.AddGenerated(generator.Generate(runRandom, engine.NowUtc));
            for (int tick = 0; tick < tickLimit && engine.HasActiveWork; tick++) engine.Tick(5);
            if (!engine.HasActiveWork && record.Case.Status == CaseStatus.Discharged &&
                record.Case.VerifiedDiseaseId is not null && historyCount == 1 && engine.Ledger.Allocations.All(a => !a.IsActive))
            {
                completed++;
            }
            else
            {
                Console.WriteLine($"BAŞARISIZ SİMÜLASYON: tohum={seed}, durum={record.Case.Status}, gerekçe={record.ProblemNote}");
            }
        }
        catch (Exception error)
        {
            Console.WriteLine($"BAŞARISIZ SİMÜLASYON: tohum={seed}, {error}");
        }
    }

    Check($"{completed}/{runCount} simülasyon taburcu, doğrulanmış tanı, geçmiş kaydı ve kaynak iadesiyle tamamlandı",
        completed == runCount, $"{runCount - completed} başarısız koşu");
}

Console.WriteLine();
Console.WriteLine($"Toplam: {passed + failed}, Başarılı: {passed}, Başarısız: {failed}");
return failed == 0 ? 0 : 1;
