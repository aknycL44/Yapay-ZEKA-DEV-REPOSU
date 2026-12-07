using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Patients;

namespace SmartHospital.Simulation;

/// <summary>
/// Gözlenen vaka verilerini ortak InferenceInput sözleşmesine bağlar.
/// Gizli hastalık ve üretim bilgisi çıkarım girdisine taşınmaz.
/// </summary>
public static class ObservationFactBuilder
{
    public static IReadOnlyList<Fact> Build(PatientCase patientCase, MedicalHistory? history)
    {
        ArgumentNullException.ThrowIfNull(patientCase);

        // Geçmişin başka bir hastaya ait olması yanlış çıkarıma yol açabilir.
        if (history is not null && history.PatientId != patientCase.PatientId)
        {
            throw new ArgumentException("Geçmiş kaydı vakanın hastasına ait olmalıdır.", nameof(history));
        }

        // Geçmiş tanıları güncel belirti olarak değil, ayrı History olgusu olarak aktarılır.
        var historyFacts = history?.VerifiedDiseaseIds
            .Select(id => new MedicalFact($"History.{id}", "Status", "Verified")).ToList()
            ?? new List<MedicalFact>();

        // Core'daki tek dönüştürücü eksik ölçüm, laboratuvar kodu ve birim sözleşmesini uygular.
        var input = new InferenceInput(patientCase.CaseId.ToString(), patientCase.AgeAtCase,
            patientCase.Observations, patientCase.LabResults.ToList(), historyFacts);
        return new InferenceInputFacts().ToFacts(input);
    }
}
