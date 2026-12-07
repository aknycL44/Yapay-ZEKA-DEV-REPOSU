using System.Globalization;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.Search;

namespace SmartHospital.Simulation;

/// <summary>
/// Donanım, uzmanlık, yatak kapasitesi ve ulaşım süresine göre hastane seçimi (P1).
/// Rota hesaplamaz: her hastane için hazır arama sonucunu alır. Kaynak ayırmaz: yalnızca öneri üretir.
/// Seçim ölçütü: uygun adaylar içinde en kısa tahmini ulaşım süresi; eşitlikte daha çok boş kaynak.
/// </summary>
public static class HospitalSelector
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static HospitalSelectionResult Select(
        Guid caseId,
        CareNeedAssessment need,
        IEnumerable<Hospital> hospitals,
        Func<Guid, HospitalResource> available,
        IReadOnlyDictionary<Guid, SearchResult> routes)
    {
        ArgumentNullException.ThrowIfNull(need);
        ArgumentNullException.ThrowIfNull(hospitals);
        ArgumentNullException.ThrowIfNull(available);
        ArgumentNullException.ThrowIfNull(routes);

        var evaluations = new List<HospitalCandidateEvaluation>();
        foreach (Hospital hospital in hospitals)
        {
            HospitalResource free = available(hospital.HospitalId);
            bool specialty = hospital.HasSpecialty(need.Specialty);
            bool equipment = hospital.HasEquipment(need.Equipment);
            bool capacity = free.CanCover(need.Resources);
            SearchResult? route = routes.GetValueOrDefault(hospital.HospitalId);
            bool reachable = route is { Status: SearchStatus.PathFound or SearchStatus.AlreadyAtGoal };

            var reasons = new List<string>();
            if (!specialty) reasons.Add($"{need.Specialty} uzmanlığı yok");
            if (!equipment) reasons.Add($"gerekli donanım yok ({string.Join(", ", need.Equipment)})");
            if (!capacity) reasons.Add($"kapasite yetersiz (boş: {free})");
            if (!reachable) reasons.Add("erişilebilir rota yok");
            string reason = reasons.Count == 0
                ? $"Uygun · {Minutes(route!.EstimatedTravelSeconds)} dk"
                : "Uygun değil: " + string.Join("; ", reasons);

            evaluations.Add(new HospitalCandidateEvaluation(hospital.HospitalId, hospital.Name, specialty, equipment, capacity,
                reachable ? route!.EstimatedTravelSeconds ?? 0 : null, reachable ? route!.TotalDistanceMetres : null, free, reason));
        }

        HospitalCandidateEvaluation? best = evaluations.Where(e => e.IsEligible)
            .OrderBy(e => e.TravelSeconds)
            .ThenByDescending(e => e.Available.GeneralBeds + e.Available.IcuBeds + e.Available.OperatingRooms)
            .ThenBy(e => e.HospitalName, StringComparer.Ordinal)
            .FirstOrDefault();

        string explanation = best is null
            ? $"İhtiyaç ({need.Specialty}, {need.Resources}) için uygun hastane yok. Vaka mevcut durumunda bekletiliyor."
            : $"{best.HospitalName} seçildi: {need.Specialty} uzmanlığı ve gerekli kaynaklar var, uygun adaylar içinde en kısa ulaşım ({Minutes(best.TravelSeconds)} dk). {need.Rationale}";

        return new HospitalSelectionResult(caseId, evaluations, best?.HospitalId, explanation);
    }

    private static string Minutes(double? seconds) => ((seconds ?? 0) / 60).ToString("0.0", Tr);
}
