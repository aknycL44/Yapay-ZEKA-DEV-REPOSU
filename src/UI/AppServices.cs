using System.IO;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Learning;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Patients;
using SmartHospital.Core.Search;
using SmartHospital.Core.Simulation;
using SmartHospital.Environment;
using SmartHospital.ExpertSystem;
using SmartHospital.Fuzzy;
using SmartHospital.Learning;
using SmartHospital.Persistence;
using SmartHospital.Search.Informed;
using SmartHospital.Simulation;

namespace SmartHospital.UI;

/// <summary>
/// Uygulamanın bileşim noktası: modülleri kurucu üzerinden elle bağlar.
/// Algoritmalar kendi modüllerinde çalışır; UI yalnızca sonuçları gösterir.
/// </summary>
public sealed class AppServices
{
    private AppServices(string dataDirectory, string databasePath)
    {
        DataDirectory = dataDirectory;
        Map = CityMapLoader.LoadFromFile(Path.Combine(dataDirectory, "city-map.json"));
        Traffic = new TrafficController(Map);
        Setup = StaticDataLoader.LoadSetup(Path.Combine(dataDirectory, "simulation-setup.json"));
        Profiles = StaticDataLoader.LoadProfiles(Path.Combine(dataDirectory, "patient-profiles.json"));
        Encyclopedia = StaticDataLoader.LoadEncyclopedia(Path.Combine(dataDirectory, "disease-encyclopedia.json"));
        Catalog = new MedicalKnowledgeLoader().LoadFromFile(Path.Combine(dataDirectory, "medical-knowledge.json"));
        FuzzyEngine = FuzzyTriageEngine.LoadFromFile(Path.Combine(dataDirectory, "fuzzy-triage.json"));
        Advisor = new ForwardChainingAdvisor(Catalog);
        Triage = new FuzzyTriageEvaluator(FuzzyEngine);
        Database = new HospitalDatabase(databasePath);

        foreach (Hospital hospital in Setup.Hospitals.Where(h => !Map.BaseGraph.Nodes.ContainsKey(h.EntranceNodeId)))
        {
            throw new InvalidDataException($"{hospital.Name} girişi haritada yok.");
        }

        Sites = Map.Streets.SelectMany(street => Map.NodesOf(street)
                .Where(id => Map.BaseGraph.Nodes[id].Kind == NodeKind.Intersection)
                .Select(id => new IncidentSite(id, street.StreetId, Map.RegionOf(Map.BaseGraph.Nodes[id].Position)?.RegionId)))
            .ToArray();
        Generator = new PatientGenerator(Profiles, Sites, key => Map.RegionByKey(key));
        RoutingHeuristic = new HeuristicOptions(HeuristicKind.Manhattan, Map.MaximumSpeedMetresPerSecond);
        UserZones = Database.GetUserRiskZones().ToList();
        Engine = CreateEngine();
    }

    public string DataDirectory { get; }
    public CityMap Map { get; }
    public TrafficController Traffic { get; }
    public SimulationSetup Setup { get; }
    public IReadOnlyList<PatientProfile> Profiles { get; }
    public IReadOnlyList<DiseaseEncyclopediaEntry> Encyclopedia { get; }
    public MedicalKnowledgeCatalog Catalog { get; }
    public FuzzyTriageEngine FuzzyEngine { get; }
    public ForwardChainingAdvisor Advisor { get; }
    public FuzzyTriageEvaluator Triage { get; }
    public HospitalDatabase Database { get; }
    public IReadOnlyList<IncidentSite> Sites { get; }
    public PatientGenerator Generator { get; }
    public HeuristicOptions RoutingHeuristic { get; }
    public SimulationEngine Engine { get; private set; }
    public Random Random { get; } = new();
    public List<RiskZone> UserZones { get; }
    public LearningSummary? LastLearning { get; set; }
    public RiskCluster? HighlightedCluster { get; set; }
    public Patient? SelectedPatient { get; set; }
    public string? PersistenceWarning { get; private set; }

    /// <summary>Kayıtlar, harita veya simülasyon değiştiğinde görünümleri yenilemek için.</summary>
    public event Action? DataChanged;

    public static AppServices Create()
    {
        string data = Path.Combine(AppContext.BaseDirectory, "Data");
        string db = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "SmartHospitalAI", "smart-hospital.db");
        return new AppServices(data, db);
    }

    public void NotifyDataChanged() => DataChanged?.Invoke();

    /// <summary>Simülasyonu sıfırlar (kayıtlı hastalar ve geçmiş SQLite'ta kalır).</summary>
    public void ResetSimulation()
    {
        int count = Engine.ActiveAmbulanceCount;
        Engine = CreateEngine();
        Engine.ActiveAmbulanceCount = count;
        NotifyDataChanged();
    }

    private SimulationEngine CreateEngine()
    {
        var engine = new SimulationEngine(
            new ResourceLedger(Setup.Hospitals),
            Setup.Ambulances.Select(a => new Ambulance(a.AmbulanceId, a.Name, a.StationNodeId)),
            () => Traffic.CurrentGraph,
            new AStarSearch(),
            RoutingHeuristic,
            Advisor,
            Triage,
            patientId => SafeHistory(patientId),
            DateTimeOffset.UtcNow);
        engine.CaseChanged += Persist;
        // Kapanış geçmişi Persist içinde aynı SQLite işlemiyle yazılır; ayrı yazma gerekmez.
        return engine;
    }

    private MedicalHistory? SafeHistory(Guid patientId)
    {
        try
        {
            return Database.GetHistory(patientId);
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException or Microsoft.Data.Sqlite.SqliteException)
        {
            PersistenceWarning = error.Message;
            return null;
        }
    }

    private void Persist(CaseRecord record) => Guard(() =>
    {
        // Bir hata hasta, vaka ve kapanış geçmişinden yalnız bir bölümünü yazmamalı.
        Database.SavePatientAndCase(record.Patient, record.Case);
    });

    private void Guard(Action action)
    {
        try
        {
            action();
            PersistenceWarning = null;
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException or IOException or Microsoft.Data.Sqlite.SqliteException)
        {
            PersistenceWarning = "Kayıt yazılamadı: " + error.Message;
        }
    }

    public string DiseaseName(string? diseaseId)
    {
        if (string.IsNullOrWhiteSpace(diseaseId))
        {
            return "—";
        }

        return Encyclopedia.FirstOrDefault(e => e.DiseaseId == diseaseId)?.TurkishName
               ?? Catalog.FindDiseaseName(diseaseId)
               ?? diseaseId;
    }

    public string HospitalName(Guid? hospitalId) =>
        hospitalId is { } id ? Setup.Hospitals.FirstOrDefault(h => h.HospitalId == id)?.Name ?? "?" : "—";

    public string NodeName(Guid nodeId) => Map.BaseGraph.Nodes.TryGetValue(nodeId, out Node? node) ? node.Name : "?";

    public StreetNetworkInfo NetworkInfo() => new(
        Map.Streets.ToDictionary(s => s.StreetId, s => s.Name),
        Map.Streets.ToDictionary(s => s.StreetId, s => Map.NeighbourStreetIds(s.StreetId)),
        Map.Regions.ToDictionary(r => r.RegionId, r => r.Name));

    public IEnumerable<VerifiedCaseSummary> VerifiedSummaries()
    {
        foreach (VerifiedCaseRow row in Database.GetVerifiedCases())
        {
            if (row.StreetId is not { } streetId || Map.FindStreet(streetId) is not { } street)
            {
                continue;
            }

            yield return new VerifiedCaseSummary(row.CaseId, row.DiseaseId, streetId, Map.RegionOfStreet(street)?.RegionId, row.VerifiedAtUtc, row.Source);
        }
    }
}
