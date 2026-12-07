using System.Globalization;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Fuzzy;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Patients;
using SmartHospital.Core.Search;
using SmartHospital.Core.Simulation;

namespace SmartHospital.Simulation;

/// <summary>Bir vakanın simülasyondaki bütün kayıtları. Gizli senaryo dışarıya açılmaz.</summary>
public sealed class CaseRecord
{
    internal CaseRecord(Patient patient, PatientCase patientCase, CaseGroundTruth? truth)
    {
        Patient = patient;
        Case = patientCase;
        Truth = truth;
    }

    public Patient Patient { get; }
    public PatientCase Case { get; }
    public IReadOnlyList<Fact> InitialFacts { get; internal set; } = [];
    public InferenceResult? Inference { get; internal set; }
    public TriageResult? Triage { get; internal set; }
    public CareNeedAssessment? Need { get; internal set; }
    public HospitalSelectionResult? Selection { get; internal set; }
    public string? ProblemNote { get; internal set; }

    internal CaseGroundTruth? Truth { get; }
    internal double StageEndsAt { get; set; }
    internal double NextRetryAt { get; set; }
    internal string? LastLoggedProblem { get; set; }
}

/// <summary>Ambulansın yürüttüğü güzergâh (UI çizimi için salt okunur görünüm).</summary>
public sealed record TripView(Guid AmbulanceId, Guid? CaseId, string Purpose, IReadOnlyList<RouteSegment> Segments, int CurrentIndex, bool IsBlocked);

/// <summary>
/// Vaka akışı, araç atamaları ve kabul edilmiş kararların uygulanması (Simulation modülü).
/// Arama, çıkarım ve triyaj yalnızca Core sözleşmeleri üzerinden çağrılır; UI uygulamaları bağlar.
/// Hastane seçimi (HospitalSelector), navigasyon (ISearchAlgorithm) ve tahsis (ResourceLedger) ayrı adımlardır.
/// </summary>
public sealed class SimulationEngine
{
    public const double OnSceneSeconds = 120;
    public const double HospitalEvaluationSeconds = 300;
    public const double DischargeSeconds = 120;
    private const double RetrySeconds = 30;

    private readonly List<Ambulance> fleet;
    private readonly Dictionary<Guid, Trip> trips = new();
    private readonly List<CaseRecord> records = new();
    private readonly List<SimulationEvent> events = new();
    private readonly Func<Graph> liveGraph;
    private readonly ISearchAlgorithm router;
    private readonly HeuristicOptions? heuristic;
    private readonly IDiagnosisAdvisor advisor;
    private readonly ITriageEvaluator triage;
    private readonly Func<Guid, MedicalHistory?> historyProvider;
    private Graph lastGraph;
    private int activeAmbulanceCount;

    public SimulationEngine(
        ResourceLedger ledger,
        IEnumerable<Ambulance> ambulances,
        Func<Graph> liveGraph,
        ISearchAlgorithm router,
        HeuristicOptions? heuristic,
        IDiagnosisAdvisor advisor,
        ITriageEvaluator triage,
        Func<Guid, MedicalHistory?> historyProvider,
        DateTimeOffset startUtc)
    {
        Ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        fleet = (ambulances ?? throw new ArgumentNullException(nameof(ambulances))).ToList();
        if (fleet.Count is < 1 or > 3)
        {
            throw new ArgumentException("Simülasyon 1–3 ambulansla çalışır.", nameof(ambulances));
        }

        // Her ambulansın tek kimliği olmalı; rota sözlüğü bu kimlikle indekslenir.
        if (fleet.Any(a => a is null) || fleet.Select(a => a.AmbulanceId).Distinct().Count() != fleet.Count)
            throw new ArgumentException("Ambulans kimlikleri benzersiz olmalıdır.", nameof(ambulances));

        this.liveGraph = liveGraph ?? throw new ArgumentNullException(nameof(liveGraph));
        this.router = router ?? throw new ArgumentNullException(nameof(router));
        this.heuristic = heuristic;
        this.advisor = advisor ?? throw new ArgumentNullException(nameof(advisor));
        this.triage = triage ?? throw new ArgumentNullException(nameof(triage));
        this.historyProvider = historyProvider ?? throw new ArgumentNullException(nameof(historyProvider));
        StartUtc = startUtc;
        lastGraph = liveGraph();
        activeAmbulanceCount = 1;
    }

    public ResourceLedger Ledger { get; }
    public DateTimeOffset StartUtc { get; }
    public double SimulationSeconds { get; private set; }
    public DateTimeOffset NowUtc => StartUtc.AddSeconds(SimulationSeconds);
    public IReadOnlyList<Ambulance> Fleet => fleet;
    public IReadOnlyList<CaseRecord> Records => records;
    public IReadOnlyList<SimulationEvent> Events => events;

    /// <summary>Görev alabilecek araç sayısı (1–3). Görevdeki araç görevini tamamlar.</summary>
    public int ActiveAmbulanceCount
    {
        get => activeAmbulanceCount;
        set
        {
            int clamped = Math.Clamp(value, 1, fleet.Count);
            if (clamped != activeAmbulanceCount)
            {
                activeAmbulanceCount = clamped;
                Log($"Görevdeki ambulans sayısı {clamped} olarak ayarlandı.", null, null);
            }
        }
    }

    /// <summary>Vaka durumu veya kayıtları değiştiğinde (kalıcı kayıt için).</summary>
    public event Action<CaseRecord>? CaseChanged;

    /// <summary>Taburcu sonrası sağlık geçmişi kaydı oluştuğunda.</summary>
    public event Action<MedicalHistoryEntry>? HistoryRecorded;

    public CaseRecord AddGenerated(GeneratedCase generated)
    {
        ArgumentNullException.ThrowIfNull(generated);
        var record = new CaseRecord(generated.Patient, generated.Case, generated.Truth);
        return Register(record, $"{generated.Patient.FullName} ({generated.Case.AgeAtCase}) için {(generated.Case.Origin == CaseOrigin.Recalled ? "yeniden çağrı" : "yeni vaka")} oluşturuldu.");
    }

    /// <summary>Elle girilen vaka. Manuel vakada gizli senaryo yoktur.</summary>
    public CaseRecord AddManual(Patient patient, PatientCase patientCase)
    {
        ArgumentNullException.ThrowIfNull(patient);
        ArgumentNullException.ThrowIfNull(patientCase);
        if (patientCase.PatientId != patient.PatientId)
        {
            throw new ArgumentException("Vaka, verilen hastaya ait olmalıdır.");
        }

        return Register(new CaseRecord(patient, patientCase, null), $"{patient.FullName} için manuel vaka oluşturuldu.");
    }

    private CaseRecord Register(CaseRecord record, string message)
    {
        if (records.Any(r => r.Case.CaseId == record.Case.CaseId))
        {
            throw new InvalidOperationException("Aynı vaka iki kez eklenemez.");
        }

        // Arayüzden bağımsız olarak aynı hastanın ikinci açık vakasını engelle.
        if (record.Case.IsActive && records.Any(r => r.Case.PatientId == record.Case.PatientId && r.Case.IsActive))
            throw new InvalidOperationException("Bu hastanın zaten açık bir vakası var.");

        if (!liveGraph().Nodes.ContainsKey(record.Case.IncidentNodeId))
        {
            throw new ArgumentException("Olay konumu haritada bulunamadı.");
        }

        records.Add(record);
        Log(message, record.Case.CaseId, null);
        CaseChanged?.Invoke(record);
        return record;
    }

    public IReadOnlyList<TripView> Trips => trips.Values
        .Select(t => new TripView(t.Ambulance.AmbulanceId, t.CaseId, t.Purpose.ToString(), t.Segments.ToArray(), t.Index, t.Blocked))
        .ToArray();

    /// <summary>Simülasyonu verilen süre kadar ilerletir.</summary>
    public void Tick(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0)
        {
            return;
        }

        // Zamanı değiştirmeden önce toplamın DateTimeOffset sınırlarına sığdığını doğrula.
        double nextSeconds = SimulationSeconds + deltaSeconds;
        if (!double.IsFinite(nextSeconds) || nextSeconds <= SimulationSeconds)
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Simülasyon saati bu adımı temsil edemiyor.");
        _ = StartUtc.AddSeconds(nextSeconds);
        SimulationSeconds = nextSeconds;

        Graph graph = liveGraph();
        if (!ReferenceEquals(graph, lastGraph))
        {
            lastGraph = graph;
            foreach (Trip trip in trips.Values.ToArray())
            {
                Replan(trip, announce: true);
            }
        }

        foreach (Trip trip in trips.Values.ToArray())
        {
            Advance(trip, deltaSeconds);
        }

        foreach (CaseRecord record in records.Where(r => r.Case.IsActive).ToArray())
        {
            ProcessStage(record);
        }

        Dispatch();
    }

    /// <summary>Toplu/arka plan çalışması için simülasyonu küçük adımlarla ilerletir.</summary>
    public void RunFor(double seconds, double step = 5)
    {
        // Sonlu ve pozitif olmayan adımlar döngüyü durduramayabilir.
        if (!double.IsFinite(seconds) || seconds < 0)
            throw new ArgumentOutOfRangeException(nameof(seconds), "Süre sonlu ve negatif olmayan bir değer olmalıdır.");
        if (!double.IsFinite(step) || step <= 0)
            throw new ArgumentOutOfRangeException(nameof(step), "Adım süresi sonlu ve pozitif olmalıdır.");

        double end = SimulationSeconds + seconds;
        if (!double.IsFinite(end) || (seconds > 0 && end <= SimulationSeconds))
            throw new ArgumentOutOfRangeException(nameof(seconds), "Süre simülasyon saatinde temsil edilemiyor.");
        // Saat taşmasını başlamadan kontrol et.
        _ = StartUtc.AddSeconds(end);
        while (SimulationSeconds < end)
        {
            // Son adımı kısalt: RunFor(6,5) tam altı saniye ilerler.
            double delta = Math.Min(step, end - SimulationSeconds);
            if (SimulationSeconds + delta <= SimulationSeconds)
                throw new ArgumentOutOfRangeException(nameof(step), "Adım simülasyon saatinde temsil edilemiyor.");
            Tick(delta);
        }
    }

    public bool HasActiveWork => records.Any(r => r.Case.IsActive) || trips.Count > 0;

    /// <summary>Elle girilen vaka için kullanıcının (hekimin) tanıyı doğrulaması.</summary>
    public void VerifyManually(CaseRecord record, string diseaseId)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (!records.Contains(record))
            throw new ArgumentException("Vaka bu simülasyona ait değil.", nameof(record));
        record.Case.RecordVerifiedDiagnosis(diseaseId, "Kullanıcı (hekim) doğrulaması", NowUtc);
        Log($"{record.Patient.FullName}: tanı {diseaseId} olarak kullanıcı tarafından doğrulandı.", record.Case.CaseId, null);
        CaseChanged?.Invoke(record);
        // Taburcu sonrası doğrulama, önceden doğrulanmamış geçmiş kaydını da günceller.
        if (record.Case.ClosedAtUtc.HasValue)
            HistoryRecorded?.Invoke(BuildHistoryEntry(record));
    }

    private void ProcessStage(CaseRecord record)
    {
        PatientCase c = record.Case;
        if (SimulationSeconds < record.StageEndsAt || SimulationSeconds < record.NextRetryAt)
        {
            return;
        }

        switch (c.Status)
        {
            case CaseStatus.PatientReached:
            case CaseStatus.HospitalSelected:
                if (record.Inference is null && record.Triage is null)
                {
                    AssessAtScene(record);
                }

                TrySelectAndReserve(record);
                break;

            case CaseStatus.HospitalReached:
                Transition(record, CaseStatus.MedicallyEvaluated, "Hastanede tıbbi değerlendirme yapıldı.");
                if (record.Truth is not null)
                {
                    c.RecordVerifiedDiagnosis(record.Truth.DiseaseId, "Hastanede tıbbi değerlendirme (simülasyon senaryosu)", NowUtc);
                    Log($"{record.Patient.FullName}: hastanede tanı doğrulandı ({record.Truth.DiseaseId}).", c.CaseId, null);
                    CaseChanged?.Invoke(record);
                }

                record.StageEndsAt = SimulationSeconds + 60;
                break;

            case CaseStatus.MedicallyEvaluated:
                StartIntervention(record);
                break;

            case CaseStatus.InterventionInProgress:
                Transition(record, CaseStatus.InterventionCompleted, "Eğitim senaryosundaki müdahale tamamlandı.");
                record.StageEndsAt = SimulationSeconds + DischargeSeconds;
                break;

            case CaseStatus.InterventionCompleted:
                Discharge(record);
                break;
        }
    }

    private void AssessAtScene(CaseRecord record)
    {
        PatientCase c = record.Case;
        MedicalHistory? history = historyProvider(c.PatientId);
        try
        {
            // Geçersiz gözlem veya birim dönüşümü de çıkarım hata yönetiminin parçasıdır.
            record.InitialFacts = ObservationFactBuilder.Build(c, history);
            record.Inference = advisor.Infer(c.CaseId.ToString(), record.InitialFacts);
            c.RecordSuspectedDiseases(record.Inference.Hypotheses.Select(h => h.DiseaseId));
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            Log($"{record.Patient.FullName}: çıkarım yapılamadı ({error.Message}).", c.CaseId, null);
        }

        try
        {
            record.Triage = triage.Evaluate(new TriageInput(c.Observations, c.AgeAtCase));
            c.RecordTriage(record.Triage.Priority, record.Triage.UrgencyScore);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            Log($"{record.Patient.FullName}: bulanık triyaj yapılamadı ({error.Message}).", c.CaseId, null);
        }

        record.Need = CareNeedAssessor.Assess(c, record.Inference, record.Triage);
        string score = record.Triage?.UrgencyScore is { } u ? u.ToString("0.#", CultureInfo.GetCultureInfo("tr-TR")) : "—";
        Log($"{record.Patient.FullName}: olay yeri triyajı {PriorityText(record.Triage?.Priority)} (puan {score}); ihtiyaç: {record.Need.Specialty}.", c.CaseId, null);
        CaseChanged?.Invoke(record);
    }

    // Olay günlüğünde triyaj önceliğini Türkçe yazmak için.
    private static string PriorityText(TriagePriority? priority) => priority switch
    {
        TriagePriority.Critical => "Kritik",
        TriagePriority.High => "Yüksek",
        TriagePriority.Medium => "Orta",
        TriagePriority.Low => "Düşük",
        _ => "Belirsiz"
    };

    private void TrySelectAndReserve(CaseRecord record)
    {
        PatientCase c = record.Case;
        CareNeedAssessment need = record.Need ?? CareNeedAssessor.Assess(c, record.Inference, record.Triage);
        record.Need = need;

        var routes = new Dictionary<Guid, SearchResult>();
        foreach (Hospital hospital in Ledger.Hospitals)
        {
            routes[hospital.HospitalId] = Plan(c.IncidentNodeId, hospital.EntranceNodeId);
        }

        HospitalSelectionResult selection = HospitalSelector.Select(c.CaseId, need, Ledger.Hospitals, Ledger.Available, routes);
        record.Selection = selection;
        if (!selection.Succeeded)
        {
            Problem(record, selection.Explanation);
            return;
        }

        Guid hospitalId = selection.SelectedHospitalId!.Value;
        c.SelectHospital(hospitalId);
        if (c.Status == CaseStatus.PatientReached)
        {
            Transition(record, CaseStatus.HospitalSelected, selection.Explanation);
        }

        // Seçim rezervasyon değildir: kapasite burada yeniden ve atomik olarak kontrol edilir.
        Guid requestId = c.ReservationRequestId ?? Guid.NewGuid();
        if (!Ledger.TryReserve(requestId, hospitalId, c.CaseId, need.Resources, NowUtc, out _, out string reason))
        {
            Problem(record, "Rezervasyon başarısız: " + reason);
            return;
        }

        c.SetReservation(requestId);
        Transition(record, CaseStatus.ResourcesReserved, reason);

        Ambulance? ambulance = fleet.FirstOrDefault(a => a.AmbulanceId == c.AssignedAmbulanceId);
        SearchResult route = routes[hospitalId];
        if (ambulance is null || route.Status is not (SearchStatus.PathFound or SearchStatus.AlreadyAtGoal))
        {
            Problem(record, "Taşıma için araç veya rota tutarsız.");
            return;
        }

        Transition(record, CaseStatus.InTransport, $"{Ledger.Get(hospitalId).Name} hastanesine taşınıyor.");
        ambulance.SetStatus(AmbulanceStatus.ToHospital);
        StartTrip(ambulance, c.CaseId, TripPurpose.ToHospital, Ledger.Get(hospitalId).EntranceNodeId, route.RouteSegments.ToList());
        record.ProblemNote = null;
    }

    private void StartIntervention(CaseRecord record)
    {
        PatientCase c = record.Case;
        Guid hospitalId = c.SelectedHospitalId!.Value;
        PatientProfile? profile = record.Truth?.Profile;
        HospitalResource reserved = record.Need?.Resources ?? HospitalResource.None;
        HospitalResource required = profile?.CareNeed ?? reserved;
        var extra = new HospitalResource(
            Math.Max(0, required.GeneralBeds - reserved.GeneralBeds),
            Math.Max(0, required.IcuBeds - reserved.IcuBeds),
            Math.Max(0, required.OperatingRooms - reserved.OperatingRooms));

        if (!extra.IsEmpty)
        {
            Guid extraRequest = StableExtraRequest(c.CaseId);
            if (!Ledger.TryReserve(extraRequest, hospitalId, c.CaseId, extra, NowUtc, out _, out string reason))
            {
                Problem(record, "Müdahale kaynağı bekleniyor: " + reason);
                return;
            }

            Ledger.MarkInUse(extraRequest);
            Log($"{record.Patient.FullName}: müdahale için ek kaynak ayrıldı ({extra}).", c.CaseId, null);
        }

        string category = profile?.InterventionCategory ?? "Acil servis değerlendirmesi";
        double minutes = profile?.InterventionMinutes ?? 30;
        Transition(record, CaseStatus.InterventionInProgress, $"Eğitim müdahale kategorisi: {category}.");
        record.StageEndsAt = SimulationSeconds + minutes * 60;
        record.ProblemNote = null;
    }

    private static Guid StableExtraRequest(Guid caseId)
    {
        byte[] bytes = caseId.ToByteArray();
        bytes[0] ^= 0x5A;
        return new Guid(bytes);
    }

    private void Discharge(CaseRecord record)
    {
        PatientCase c = record.Case;
        // Kapanış zamanı ve kaynak bırakma tamamlanmadan kalıcılık olayı yayınlanmaz.
        // Böylece UI tek işlemde taburcu durumu, kapanış zamanı ve geçmişi birlikte kaydeder.
        c.TransitionTo(CaseStatus.Discharged, "Kapanış kaydı tamamlandı, kaynaklar serbest bırakıldı.");
        int released = Ledger.ReleaseCase(c.CaseId);
        c.Close(NowUtc);

        Log($"{record.Patient.FullName} taburcu edildi; {released} rezervasyon bırakıldı.", c.CaseId, null);
        CaseChanged?.Invoke(record);
        HistoryRecorded?.Invoke(BuildHistoryEntry(record));
    }

    // İlk kapanış ve sonradan gelen doğrulama aynı geçmiş biçimini kullanır.
    private MedicalHistoryEntry BuildHistoryEntry(CaseRecord record)
    {
        PatientCase c = record.Case;
        string? disease = c.VerifiedDiseaseId;
        string summary = disease is null
            ? $"{CaseStatusRules.DisplayName(c.Status)} — doğrulanmış tanı yok; çıkarım önerileri: {(c.SuspectedDiseaseIds.Count == 0 ? "yok" : string.Join(", ", c.SuspectedDiseaseIds))}"
            : $"Doğrulanmış tanı {disease} ({c.VerificationSource}); {Ledger.Get(c.SelectedHospitalId!.Value).Name}";
        return new MedicalHistoryEntry(Guid.NewGuid(), c.PatientId, c.CaseId, NowUtc, disease, disease is not null, summary);
    }

    private void Dispatch()
    {
        foreach (CaseRecord record in records.Where(r => r.Case.Status == CaseStatus.Created && r.Case.AssignedAmbulanceId is null)
                     .OrderByDescending(r => r.Case.TriagePriority ?? TriagePriority.Indeterminate).ThenBy(r => r.Case.CreatedAtUtc).ToArray())
        {
            if (SimulationSeconds < record.NextRetryAt)
            {
                continue;
            }

            Ambulance[] candidates = fleet.Take(activeAmbulanceCount).Where(a => a.CanTakeMission).ToArray();
            if (candidates.Length == 0)
            {
                Problem(record, "Boşta ambulans yok; vaka sırada bekliyor.");
                continue;
            }

            (Ambulance Ambulance, List<RouteSegment> Segments, double Seconds)? best = null;
            foreach (Ambulance ambulance in candidates)
            {
                (Guid start, List<RouteSegment> prefix, double prefixSeconds) = StartPoint(ambulance);
                SearchResult route = Plan(start, record.Case.IncidentNodeId);
                if (route.Status is not (SearchStatus.PathFound or SearchStatus.AlreadyAtGoal))
                {
                    continue;
                }

                double total = prefixSeconds + (route.EstimatedTravelSeconds ?? 0);
                if (best is null || total < best.Value.Seconds)
                {
                    best = (ambulance, prefix.Concat(route.RouteSegments).ToList(), total);
                }
            }

            if (best is null)
            {
                Problem(record, "Olay yerine erişilebilir rota bulunamadı (yol kapanması?).");
                continue;
            }

            Ambulance chosen = best.Value.Ambulance;
            Trip? previous = trips.GetValueOrDefault(chosen.AmbulanceId);
            double elapsedOnCurrent = previous is not null && previous.Index < previous.Segments.Count ? previous.Elapsed : 0;
            chosen.AssignCase(record.Case.CaseId);
            record.Case.AssignAmbulance(chosen.AmbulanceId);
            Transition(record, CaseStatus.AmbulanceAssigned,
                $"{chosen.Name} atandı; tahmini varış {(best.Value.Seconds / 60).ToString("0.0", CultureInfo.GetCultureInfo("tr-TR"))} dk.");
            StartTrip(chosen, record.Case.CaseId, TripPurpose.ToPatient, record.Case.IncidentNodeId, best.Value.Segments, elapsedOnCurrent);
            record.ProblemNote = null;
        }
    }

    /// <summary>Aracın yeni rotaya başlayabileceği düğüm. Kenar üzerindeyse önce o kenarı bitirir (konum sıçramaz).</summary>
    private (Guid Start, List<RouteSegment> Prefix, double PrefixSeconds) StartPoint(Ambulance ambulance)
    {
        if (trips.TryGetValue(ambulance.AmbulanceId, out Trip? trip) && trip.Index < trip.Segments.Count && trip.Elapsed > 0)
        {
            RouteSegment current = trip.Segments[trip.Index];
            return (current.ToNodeId, [current], current.DurationSeconds - trip.Elapsed);
        }

        Guid node = trip is not null && trip.Index < trip.Segments.Count ? trip.Segments[trip.Index].FromNodeId : ambulance.Position.NodeId;
        return (node, [], 0);
    }

    private void StartTrip(Ambulance ambulance, Guid? caseId, TripPurpose purpose, Guid destination, List<RouteSegment> segments, double elapsedOnFirst = 0)
    {
        var trip = new Trip(ambulance, caseId, purpose, destination, segments) { Elapsed = elapsedOnFirst };
        trips[ambulance.AmbulanceId] = trip;
        if (segments.Count == 0)
        {
            Arrive(trip);
        }
        else
        {
            UpdatePosition(trip);
        }
    }

    private void Advance(Trip trip, double deltaSeconds)
    {
        double remaining = deltaSeconds;
        while (remaining > 0 && trip.Index < trip.Segments.Count)
        {
            RouteSegment segment = trip.Segments[trip.Index];
            double take = Math.Min(remaining, segment.DurationSeconds - trip.Elapsed);
            trip.Elapsed += take;
            remaining -= take;
            if (trip.Elapsed >= segment.DurationSeconds - 1e-9)
            {
                trip.Index++;
                trip.Elapsed = 0;
            }
        }

        if (trip.Index >= trip.Segments.Count)
        {
            if (trip.Blocked)
            {
                trip.Ambulance.MoveTo(MapPosition.AtNode(trip.Segments.Count > 0 ? trip.Segments[^1].ToNodeId : trip.Ambulance.Position.NodeId));
                if (SimulationSeconds >= trip.NextRetryAt)
                {
                    Replan(trip, announce: false);
                }

                return;
            }

            Arrive(trip);
            return;
        }

        UpdatePosition(trip);
    }

    private void UpdatePosition(Trip trip)
    {
        if (trip.Index >= trip.Segments.Count)
        {
            return;
        }

        RouteSegment segment = trip.Segments[trip.Index];
        double progress = segment.DurationSeconds <= 0 ? 1 : Math.Clamp(trip.Elapsed / segment.DurationSeconds, 0, 1);
        trip.Ambulance.MoveTo(progress <= 0 ? MapPosition.AtNode(segment.FromNodeId) : MapPosition.OnEdge(segment.FromNodeId, segment.EdgeId, progress));
    }

    /// <summary>Trafik/kapanma değiştiğinde kalan güzergâhı yeniler. Üzerinde bulunulan kenar tamamlanır.</summary>
    private void Replan(Trip trip, bool announce)
    {
        bool midEdge = trip.Index < trip.Segments.Count && trip.Elapsed > 0;
        Guid start = midEdge ? trip.Segments[trip.Index].ToNodeId
            : trip.Index < trip.Segments.Count ? trip.Segments[trip.Index].FromNodeId
            : trip.Segments.Count > 0 ? trip.Segments[^1].ToNodeId : trip.Ambulance.Position.NodeId;
        List<RouteSegment> keep = midEdge ? [trip.Segments[trip.Index]] : [];

        SearchResult route = Plan(start, trip.Destination);
        bool wasBlocked = trip.Blocked;
        if (route.Status is SearchStatus.PathFound or SearchStatus.AlreadyAtGoal)
        {
            List<RouteSegment> fresh = keep.Concat(route.RouteSegments).ToList();
            bool changed = fresh.Count != trip.Segments.Count - trip.Index ||
                           fresh.Select(s => s.EdgeId).Where((id, i) => trip.Segments[trip.Index + i].EdgeId != id).Any();
            double elapsed = midEdge ? trip.Elapsed : 0;
            trip.Segments.Clear();
            trip.Segments.AddRange(fresh);
            trip.Index = 0;
            trip.Elapsed = elapsed;
            trip.Blocked = false;
            if ((announce && changed) || wasBlocked)
            {
                Log($"{trip.Ambulance.Name}: trafik/yol durumu değişti, rota yenilendi.", trip.CaseId, trip.Ambulance.AmbulanceId);
            }
        }
        else
        {
            double elapsed = midEdge ? trip.Elapsed : 0;
            trip.Segments.Clear();
            trip.Segments.AddRange(keep);
            trip.Index = 0;
            trip.Elapsed = elapsed;
            trip.Blocked = true;
            trip.NextRetryAt = SimulationSeconds + 10;
            if (!wasBlocked)
            {
                Log($"{trip.Ambulance.Name}: hedefe açık yol yok, araç konumunu koruyarak bekliyor.", trip.CaseId, trip.Ambulance.AmbulanceId);
            }
        }
    }

    private void Arrive(Trip trip)
    {
        trips.Remove(trip.Ambulance.AmbulanceId);
        Ambulance ambulance = trip.Ambulance;
        ambulance.MoveTo(MapPosition.AtNode(trip.Destination));
        CaseRecord? record = trip.CaseId is { } id ? records.FirstOrDefault(r => r.Case.CaseId == id) : null;

        switch (trip.Purpose)
        {
            case TripPurpose.ToPatient when record is not null:
                ambulance.SetStatus(AmbulanceStatus.AtScene);
                Transition(record, CaseStatus.PatientReached, $"{ambulance.Name} olay yerine ulaştı.");
                record.StageEndsAt = SimulationSeconds + OnSceneSeconds;
                break;

            case TripPurpose.ToHospital when record is not null:
                Transition(record, CaseStatus.HospitalReached, $"{Ledger.Get(record.Case.SelectedHospitalId!.Value).Name} hastanesine ulaşıldı.");
                Ledger.MarkInUse(record.Case.ReservationRequestId!.Value);
                record.Case.ReleaseAmbulance();
                ambulance.FinishMission();
                record.StageEndsAt = SimulationSeconds + HospitalEvaluationSeconds;
                SearchResult back = Plan(trip.Destination, ambulance.StationNodeId);
                if (back.Status is SearchStatus.PathFound)
                {
                    StartTrip(ambulance, null, TripPurpose.ToStation, ambulance.StationNodeId, back.RouteSegments.ToList());
                }
                else
                {
                    ambulance.SetStatus(AmbulanceStatus.Available);
                }

                break;

            case TripPurpose.ToStation:
                ambulance.SetStatus(AmbulanceStatus.Available);
                break;
        }
    }

    private SearchResult Plan(Guid from, Guid to)
    {
        Graph graph = liveGraph();
        var request = new SearchRequest(graph, from, to, router.Algorithm, CostMetric.Duration, null, recordSteps: false,
            heuristicOptions: router.Algorithm is SearchAlgorithm.AStar or SearchAlgorithm.GreedyBestFirst ? heuristic : null);
        return router.Search(request);
    }

    private void Transition(CaseRecord record, CaseStatus next, string note)
    {
        record.Case.TransitionTo(next, note);
        Log($"{record.Patient.FullName}: {CaseStatusRules.DisplayName(next)}. {note}", record.Case.CaseId, record.Case.AssignedAmbulanceId);
        CaseChanged?.Invoke(record);
    }

    private void Problem(CaseRecord record, string message)
    {
        record.ProblemNote = message;
        record.NextRetryAt = SimulationSeconds + RetrySeconds;
        record.Case.Note(message);
        if (record.LastLoggedProblem != message)
        {
            record.LastLoggedProblem = message;
            Log($"{record.Patient.FullName}: {message}", record.Case.CaseId, null);
        }
    }

    private void Log(string message, Guid? caseId, Guid? ambulanceId)
    {
        events.Add(new SimulationEvent(SimulationSeconds, NowUtc, caseId, ambulanceId, message));
        if (events.Count > 800)
        {
            events.RemoveRange(0, events.Count - 800);
        }
    }

    private enum TripPurpose
    {
        ToPatient,
        ToHospital,
        ToStation
    }

    private sealed class Trip(Ambulance ambulance, Guid? caseId, TripPurpose purpose, Guid destination, List<RouteSegment> segments)
    {
        public Ambulance Ambulance { get; } = ambulance;
        public Guid? CaseId { get; } = caseId;
        public TripPurpose Purpose { get; } = purpose;
        public Guid Destination { get; } = destination;
        public List<RouteSegment> Segments { get; } = segments;
        public int Index { get; set; }
        public double Elapsed { get; set; }
        public bool Blocked { get; set; }
        public double NextRetryAt { get; set; }
    }
}
