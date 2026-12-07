using SmartHospital.Core.Fuzzy;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Patients;

namespace SmartHospital.Simulation;

/// <summary>Hastane öncesi değerlendirmeden çıkan ihtiyaç: uzmanlık, donanım ve ayrılacak kaynak.</summary>
public sealed record CareNeedAssessment(string Specialty, IReadOnlyList<string> Equipment, HospitalResource Resources, string Rationale);

/// <summary>
/// Olay yerinde gözlenen bulgular, çıkarım sonucu ve bulanık triyajdan hastane ihtiyacını belirler.
/// Gizli senaryoya erişmez. Kurallar eğitim amaçlı basit bir sevk protokolüdür.
/// </summary>
public static class CareNeedAssessor
{
    public static CareNeedAssessment Assess(PatientCase patientCase, InferenceResult? inference, TriageResult? triage)
    {
        ArgumentNullException.ThrowIfNull(patientCase);
        bool Present(string code) => patientCase.Observations.Symptoms.Any(s => s.SymptomCode == code && s.Status == SymptomStatus.Present);
        bool Derived(string subject, string predicate, string value) =>
            inference?.FinalFacts.Any(f => f.Proposition.Subject == subject && f.Proposition.Predicate == predicate && f.Proposition.Value == value) == true;
        string[] hypotheses = inference?.Hypotheses.Select(h => h.DiseaseId).Distinct().ToArray() ?? [];
        bool critical = triage?.Priority is TriagePriority.Critical;

        if (Present("CHEST_PAIN") || Derived("Patient", "Referral", "UrgentEvaluation"))
        {
            return new CareNeedAssessment("Kardiyoloji", ["Anjiyografi"], new HospitalResource(0, 1, 0),
                "Göğüs ağrısı acil kardiyolojik değerlendirme gerektirir; yoğun bakım yatağı ayrılır.");
        }

        if (Present("ABDOMINAL_PAIN"))
        {
            return new CareNeedAssessment("Genel Cerrahi", ["BT"], new HospitalResource(1, 0, 0),
                "Karın ağrısı cerrahi değerlendirme ve görüntüleme gerektirir.");
        }

        if (Derived("BloodPressure", "ReviewStatus", "ElevatedReading") && (patientCase.Observations.SystolicBloodPressure ?? 0) >= 170)
        {
            return new CareNeedAssessment("Kardiyoloji", [], new HospitalResource(1, critical ? 1 : 0, 0),
                "Çok yüksek tansiyon ölçümü kardiyoloji değerlendirmesi gerektirir.");
        }

        if (hypotheses.Contains("D003"))
        {
            return new CareNeedAssessment("Nöroloji", [], new HospitalResource(1, 0, 0),
                "Çıkarım migren olasılığını gösterdi; nöroloji değerlendirmesi önerilir.");
        }

        if (patientCase.AgeAtCase < 16)
        {
            return new CareNeedAssessment("Pediatri", [], new HospitalResource(1, critical ? 1 : 0, 0),
                "16 yaş altı hasta pediatri servisine yönlendirilir.");
        }

        if (hypotheses.Length > 0 || Derived("Laboratory", "ReviewStatus", "GlucoseReviewRequired"))
        {
            return new CareNeedAssessment("Dahiliye", [], new HospitalResource(1, critical ? 1 : 0, 0),
                "Çıkarım sonuçları dahiliye değerlendirmesini öneriyor.");
        }

        return new CareNeedAssessment("Acil Tıp", [], new HospitalResource(1, critical ? 1 : 0, 0),
            "Belirgin bir uzmanlık ihtiyacı çıkmadı; acil servis değerlendirmesi yeterli.");
    }
}
