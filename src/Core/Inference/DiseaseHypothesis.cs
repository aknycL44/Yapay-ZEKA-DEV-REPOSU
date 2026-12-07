using System;

namespace SmartHospital.Core.Inference
{
    /// <summary>
    /// Çıkarımın ulaştığı olası tanı ve onu türeten kural ile adım.
    /// Olasılık ya da puan alanı bilinçli olarak yoktur: kural tabanlı
    /// çıkarım bir olasılık hesaplamaz.
    /// </summary>
    public class DiseaseHypothesis
    {
        public string DiseaseId { get; }
        public string DiseaseName { get; }
        public string RuleId { get; }
        public int StepNumber { get; }

        public DiseaseHypothesis(
            string diseaseId,
            string diseaseName,
            string ruleId,
            int stepNumber)
        {
            if (string.IsNullOrWhiteSpace(diseaseId))
                throw new ArgumentException(
                    "Hastalık kimliği boş olamaz.",
                    nameof(diseaseId));

            if (string.IsNullOrWhiteSpace(diseaseName))
                throw new ArgumentException(
                    "Hastalık adı boş olamaz.",
                    nameof(diseaseName));

            if (string.IsNullOrWhiteSpace(ruleId))
                throw new ArgumentException(
                    "Kural kimliği boş olamaz.",
                    nameof(ruleId));

            if (stepNumber < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(stepNumber),
                    "Adım numarası en az 1 olmalıdır.");

            DiseaseId = diseaseId.Trim();
            DiseaseName = diseaseName.Trim();
            RuleId = ruleId.Trim();
            StepNumber = stepNumber;
        }
    }
}
