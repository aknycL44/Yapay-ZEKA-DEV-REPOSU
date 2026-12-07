using System.Globalization;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Patients;

namespace SmartHospital.Simulation;

/// <summary>
/// Vakanın yalnızca gözlenen verilerini ve hastanın doğrulanmış geçmişini çıkarım olgularına dönüştürür.
/// Gizli senaryo, profil, varyant veya tohum bilgisi bu sınıfa hiç verilmez.
/// Bilinmeyen belirti olgu olarak eklenmez; "Absent" ile karıştırılmaz.
/// </summary>
public static class ObservationFactBuilder
{
    public static IReadOnlyList<Fact> Build(PatientCase patientCase, MedicalHistory? history)
    {
        ArgumentNullException.ThrowIfNull(patientCase);
        var facts = new List<Fact>();
        VitalSigns vitals = patientCase.Observations;

        foreach (SymptomObservation symptom in vitals.Symptoms.Where(s => s.Status != SymptomStatus.Unknown))
        {
            facts.Add(Input(symptom.SymptomCode, "Status", symptom.Status.ToString()));
        }

        facts.Add(Input("Age", "Measurement", patientCase.AgeAtCase.ToString(CultureInfo.InvariantCulture)));
        if (vitals.BodyTemperature is { } temperature)
        {
            facts.Add(Input("BodyTemperature", "Measurement", temperature.ToString(CultureInfo.InvariantCulture)));
        }

        if (vitals.SystolicBloodPressure is { } systolic)
        {
            facts.Add(Input("SystolicBloodPressure", "Measurement", systolic.ToString(CultureInfo.InvariantCulture)));
        }

        if (vitals.DiastolicBloodPressure is { } diastolic)
        {
            facts.Add(Input("DiastolicBloodPressure", "Measurement", diastolic.ToString(CultureInfo.InvariantCulture)));
        }

        if (vitals.PainScore is { } pain)
        {
            facts.Add(Input("PainScore", "Measurement", pain.ToString(CultureInfo.InvariantCulture)));
        }

        foreach (LabResult lab in patientCase.LabResults)
        {
            facts.Add(Input(lab.LabCode, "Measurement", lab.Value.ToString(CultureInfo.InvariantCulture)));
        }

        if (history is not null)
        {
            if (history.PatientId != patientCase.PatientId)
            {
                throw new ArgumentException("Geçmiş kaydı vakanın hastasına ait olmalıdır.", nameof(history));
            }

            foreach (string diseaseId in history.VerifiedDiseaseIds)
            {
                facts.Add(new Fact(new MedicalFact($"History.{diseaseId}", "Status", "Verified"), FactSource.History));
            }
        }

        return facts;
    }

    private static Fact Input(string subject, string predicate, string value) =>
        new(new MedicalFact(subject, predicate, value), FactSource.Input);
}
