using System;
using System.Collections.Generic;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Patients;

namespace SmartHospital.Core.Inference
{
    /// <summary>
    /// Çıkarım motorunun ortak girdisi: vaka kimliği, yaş, gözlemler
    /// (vital bulgular ve belirtiler), laboratuvar sonuçları ve hastanın
    /// bilinen geçmişi. Gerçek hastalık, profil/varyant kimliği veya
    /// üretim tohumu bu modelde bulunmaz; çıkarım yalnızca gözlenen bilgiyle yapılır.
    /// </summary>
    public class InferenceInput
    {
        public string CaseId { get; }

        /// <summary>
        /// Hastanın yaşı. Bilinmiyorsa null verilir; bilinmeyen yaş yerine 0 kullanılmaz.
        /// </summary>
        public int? Age { get; }

        public VitalSigns VitalSigns { get; }
        public IReadOnlyList<LabResult> LabResults { get; }
        public IReadOnlyList<MedicalFact> KnownHistoryFacts { get; }

        public InferenceInput(
            string caseId,
            int? age,
            VitalSigns vitalSigns,
            List<LabResult> labResults,
            List<MedicalFact> knownHistoryFacts)
        {
            if (string.IsNullOrWhiteSpace(caseId))
                throw new ArgumentException(
                    "Vaka kimliği boş olamaz.",
                    nameof(caseId));

            if (age.HasValue && (age.Value < 0 || age.Value > 150))
                throw new ArgumentOutOfRangeException(
                    nameof(age),
                    "Yaş 0 ile 150 arasında olmalıdır.");

            if (vitalSigns == null)
                throw new ArgumentNullException(
                    nameof(vitalSigns),
                    "Vital bulgular boş olamaz. Ölçülmemiş değerler null olarak verilir.");

            if (labResults == null || labResults.Exists(lab => lab is null))
                throw new ArgumentException(
                    "Laboratuvar sonuçları null olamaz ve null öğe içeremez.",
                    nameof(labResults));

            for (int i = 0; i < labResults.Count; i++)
            {
                if (labResults[i].Value < 0m)
                    throw new ArgumentOutOfRangeException(
                        nameof(labResults),
                        "Laboratuvar ölçüm değeri negatif olamaz: " + labResults[i].LabCode);

                for (int j = i + 1; j < labResults.Count; j++)
                {
                    if (string.Equals(labResults[i].LabCode, labResults[j].LabCode, StringComparison.Ordinal))
                        throw new ArgumentException(
                            "Tekrarlanan laboratuvar kodu: " + labResults[i].LabCode,
                            nameof(labResults));
                }
            }

            if (knownHistoryFacts == null || knownHistoryFacts.Exists(fact => fact is null))
                throw new ArgumentException(
                    "Bilinen geçmiş olguları null olamaz ve null öğe içeremez.",
                    nameof(knownHistoryFacts));

            foreach (MedicalFact historyFact in knownHistoryFacts)
            {
                if (string.Equals(historyFact.Predicate, "Comparison", StringComparison.Ordinal))
                    throw new ArgumentException(
                        "Bilinen geçmiş olguları karşılaştırma koşulu içeremez.",
                        nameof(knownHistoryFacts));
            }

            CaseId = caseId.Trim();
            Age = age;
            VitalSigns = vitalSigns;
            LabResults = new List<LabResult>(labResults).AsReadOnly();
            KnownHistoryFacts = new List<MedicalFact>(knownHistoryFacts).AsReadOnly();
        }
    }
}
