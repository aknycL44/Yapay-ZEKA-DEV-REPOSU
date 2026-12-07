using SmartHospital.Core;
using SmartHospital.Core.Fuzzy;
using SmartHospital.Core.GameTheory;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.Patients;

namespace SmartHospital.Simulation;

/// <summary>
/// Bir hastanenin ameliyathane / yoğun bakım çatışmasını iki oyunculu sıfır toplamlı oyuna çevirir.
/// MAX acil talepleri, MIN planlı operasyonları temsil eder. Sonuç yalnızca öneridir; gerçek tahsis yapmaz.
/// </summary>
public static class ResourceGameScenarioBuilder
{
    public sealed record BuiltScenario(GameScenario Scenario, IReadOnlyList<string> Notes);

    public static BuiltScenario Build(Hospital hospital, HospitalResource available, IEnumerable<CaseRecord> records,
        IEnumerable<ResourceRequest> plannedOperations, int depthLimit = 4)
    {
        ArgumentNullException.ThrowIfNull(hospital);
        ArgumentNullException.ThrowIfNull(available);
        var notes = new List<string>();
        var requests = new List<ResourceRequest>();

        foreach (CaseRecord record in records ?? [])
        {
            PatientCase c = record.Case;
            HospitalResource? need = record.Need?.Resources;
            // Boş kapasiteden zaten düşülmüş rezervasyonlar yeni kaynak talebi değildir.
            if (need is null || !c.IsActive || c.ReservationRequestId.HasValue || c.Status >= CaseStatus.ResourcesReserved ||
                (c.SelectedHospitalId is { } selected && selected != hospital.HospitalId))
            {
                continue;
            }

            var requirement = need.ToGameRequirement();
            if (requirement.IsEmpty)
            {
                continue;
            }

            bool urgent = c.TriagePriority is TriagePriority.Critical or TriagePriority.High;
            requests.Add(new ResourceRequest(StableIds.From("game-emergency", c.CaseId.ToString()), RequestSide.Emergency, c.CaseId,
                $"Acil · {record.Patient.FullName}", requirement, Math.Round((c.UrgencyScore ?? 70) / 10, 1), urgent ? 3 : 1));
        }

        if (!requests.Any(r => r.Side == RequestSide.Emergency))
        {
            notes.Add("Bu hastane için ameliyathane/yoğun bakım isteyen aktif acil vaka yok; örnek acil talepler kullanıldı.");
            requests.Add(new ResourceRequest(StableIds.From("game-sample", "chest"), RequestSide.Emergency, null,
                "Örnek acil · göğüs ağrısı", new ResourceRequirement(0, 1), 8, 3));
            requests.Add(new ResourceRequest(StableIds.From("game-sample", "abdomen"), RequestSide.Emergency, null,
                "Örnek acil · acil cerrahi", new ResourceRequirement(1, 0), 7, 2));
            requests.Add(new ResourceRequest(StableIds.From("game-sample", "trauma"), RequestSide.Emergency, null,
                "Örnek acil · çoklu travma", new ResourceRequirement(1, 1), 9, 4));
        }

        requests.AddRange(plannedOperations ?? []);

        ResourceRequirement capacity = available.ToGameRequirement();
        if (capacity.IsEmpty)
        {
            capacity = hospital.TotalCapacity.Subtract(hospital.OutOfService).ToGameRequirement();
            notes.Add("Şu an boş ameliyathane/yoğun bakım yok; senaryo hastanenin toplam kapasitesiyle kuruldu (ne olurdu analizi).");
        }

        notes.Add($"Kapasite: {capacity}; derinlik sınırı {depthLimit}; MAX = acil, MIN = planlı.");
        var scenario = new GameScenario(StableIds.From("game", $"{hospital.HospitalId}:{string.Join(',', requests.Select(r => r.RequestId))}:{capacity}"),
            capacity, requests, depthLimit);
        return new BuiltScenario(scenario, notes);
    }
}
