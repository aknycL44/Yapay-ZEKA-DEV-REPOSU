
using System;
using System.Collections.Generic;

namespace SmartHospital.Core.Patients
{
    public class VitalSigns
    {
        public int SystolicBloodPressure { get; }

        public int DiastolicBloodPressure { get; }

        public decimal BodyTemperature { get; }

        public int? PainScore { get; }

        public IReadOnlyList<SymptomObservation> Symptoms { get; }

        public VitalSigns(
            int systolicBloodPressure,
            int diastolicBloodPressure,
            decimal bodyTemperature,
            int? painScore,
            List<SymptomObservation> symptoms)
        {
            if (painScore.HasValue &&
                (painScore.Value < 0 || painScore.Value > 10))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(painScore),
                    "Pain score must be between 0 and 10.");
            }

            if (symptoms == null)
            {
                throw new ArgumentException(
                    "Symptoms cannot be null.",
                    nameof(symptoms));
            }

            for (int i = 0; i < symptoms.Count; i++)
            {
                if (symptoms[i] is null)
                {
                    throw new ArgumentException(
                        "Symptoms cannot contain null items.",
                        nameof(symptoms));
                }
            }

            for (int i = 0; i < symptoms.Count; i++)
            {
                for (int j = i + 1; j < symptoms.Count; j++)
                {
                    if (symptoms[i].SymptomCode ==
                        symptoms[j].SymptomCode)
                    {
                        throw new ArgumentException(
                            "Duplicate symptom codes are not allowed.",
                            nameof(symptoms));
                    }
                }
            }

            SystolicBloodPressure = systolicBloodPressure;
            DiastolicBloodPressure = diastolicBloodPressure;
            BodyTemperature = bodyTemperature;
            PainScore = painScore;

            Symptoms = new List<SymptomObservation>(symptoms).AsReadOnly();
        }
    }
}
