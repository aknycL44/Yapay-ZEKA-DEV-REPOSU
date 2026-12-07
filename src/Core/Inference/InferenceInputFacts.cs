using System;
using System.Collections.Generic;
using System.Globalization;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Patients;

namespace SmartHospital.Core.Inference
{
    /// <summary>
    /// <see cref="InferenceInput"/> içindeki gözlemleri çalışma belleğine
    /// eklenecek başlangıç olgularına dönüştürür.
    /// Ölçümler <c>Measurement</c>, belirtiler <c>Status</c> olgusu olur.
    /// Ölçülmemiş (null) değerler ve Unknown belirtiler olgu olarak eklenmez.
    /// </summary>
    public class InferenceInputFacts
    {
        private const string MeasurementPredicate = "Measurement";
        private const string StatusPredicate = "Status";
        private const string LabSubjectPrefix = "Lab.";

        // Bilinen laboratuvar kodlarının bilgi tabanındaki eşiklerle aynı birimde gelmesi zorunludur.
        private static readonly Dictionary<string, string> ExpectedLabUnits =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "GlucoseMgDl", "mg/dL" }
            };

        public List<Fact> ToFacts(InferenceInput input)
        {
            if (input == null)
                throw new ArgumentNullException(
                    nameof(input),
                    "Çıkarım girdisi boş olamaz.");

            List<Fact> facts = new List<Fact>();

            AddMeasurement(facts, "Age", input.Age);
            AddMeasurement(facts, "SystolicBloodPressure", input.VitalSigns.SystolicBloodPressure);
            AddMeasurement(facts, "DiastolicBloodPressure", input.VitalSigns.DiastolicBloodPressure);
            AddMeasurement(facts, "BodyTemperature", input.VitalSigns.BodyTemperature);
            // Ağrı puanı da gözlenen bir ölçümdür; bilinmiyorsa diğer ölçümler gibi eklenmez.
            AddMeasurement(facts, "PainScore", input.VitalSigns.PainScore);

            foreach (SymptomObservation symptom in input.VitalSigns.Symptoms)
            {
                if (symptom.Status == SymptomStatus.Unknown)
                    continue;

                facts.Add(new Fact(
                    new MedicalFact(symptom.SymptomCode, StatusPredicate, symptom.Status.ToString()),
                    FactSource.Input));
            }

            foreach (LabResult lab in input.LabResults)
            {
                if (ExpectedLabUnits.TryGetValue(lab.LabCode, out string? expectedUnit) &&
                    !string.Equals(lab.Unit, expectedUnit, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException(
                        $"{lab.LabCode} için beklenen ölçüm birimi {expectedUnit}, gelen birim {lab.Unit}.",
                        nameof(input));
                }

                AddMeasurement(facts, LabSubjectPrefix + lab.LabCode, lab.Value);
            }

            foreach (MedicalFact historyFact in input.KnownHistoryFacts)
            {
                facts.Add(new Fact(historyFact, FactSource.History));
            }

            return facts;
        }

        private static void AddMeasurement(List<Fact> facts, string subject, decimal? value)
        {
            if (!value.HasValue)
                return;

            string text = value.Value.ToString(CultureInfo.InvariantCulture);

            facts.Add(new Fact(
                new MedicalFact(subject, MeasurementPredicate, text),
                FactSource.Input));
        }
    }
}
