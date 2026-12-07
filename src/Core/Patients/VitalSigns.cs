
using System;
using System.Collections.Generic;

namespace SmartHospital.Core.Patients
{
    public class VitalSigns
    {
        public int? SystolicBloodPressure { get; }

        public int? DiastolicBloodPressure { get; }

        public decimal? BodyTemperature { get; }

        public int? PainScore { get; }

        public IReadOnlyList<SymptomObservation> Symptoms { get; }

        public VitalSigns(
            int? systolicBloodPressure,
            int? diastolicBloodPressure,
            decimal? bodyTemperature,
            int? painScore,
            List<SymptomObservation> symptoms)
        {
            if (systolicBloodPressure.HasValue &&
                systolicBloodPressure.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(systolicBloodPressure),
                    "Sistolik kan basıncı pozitif olmalıdır.");
            }

            if (diastolicBloodPressure.HasValue &&
                diastolicBloodPressure.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(diastolicBloodPressure),
                    "Diyastolik kan basıncı pozitif olmalıdır.");
            }

            if (bodyTemperature.HasValue &&
                bodyTemperature.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(bodyTemperature),
                    "Vücut sıcaklığı pozitif olmalıdır.");
            }

            if (systolicBloodPressure.HasValue &&
                diastolicBloodPressure.HasValue &&
                diastolicBloodPressure.Value >=
                systolicBloodPressure.Value)
            {
                throw new ArgumentException(
                    "Diyastolik kan basıncı sistolik kan basıncından düşük olmalıdır.");
            }

            if (painScore.HasValue &&
                (painScore.Value < 0 || painScore.Value > 10))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(painScore),
                    "Ağrı puanı 0 ile 10 arasında olmalıdır.");
            }

            if (symptoms == null)
            {
                throw new ArgumentException(
                    "Belirti listesi null olamaz.",
                    nameof(symptoms));
            }

            for (int i = 0; i < symptoms.Count; i++)
            {
                if (symptoms[i] is null)
                {
                    throw new ArgumentException(
                        "Belirti listesi null öğe içeremez.",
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
                            "Tekrarlanan belirti kodlarına izin verilmez.",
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
