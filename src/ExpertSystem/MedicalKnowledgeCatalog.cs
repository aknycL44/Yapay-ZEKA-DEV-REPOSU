using System;
using System.Collections.Generic;
using SmartHospital.Core.Knowledge;

namespace SmartHospital.ExpertSystem
{
    /// <summary>
    /// JSON bilgi tabanından yüklenen hastalık ve kural kataloğunu taşır.
    /// </summary>
    public class MedicalKnowledgeCatalog
    {
        public IReadOnlyList<Disease> Diseases { get; }
        public IReadOnlyList<MedicalRule> Rules { get; }

        public MedicalKnowledgeCatalog(
            List<Disease> diseases,
            List<MedicalRule> rules)
        {
            if (diseases == null)
                throw new ArgumentNullException(
                    nameof(diseases),
                    "Hastalık listesi boş olamaz.");

            if (diseases.Exists(disease => disease is null))
                throw new ArgumentException(
                    "Hastalık listesi null öğe içeremez.",
                    nameof(diseases));

            if (rules == null)
                throw new ArgumentNullException(
                    nameof(rules),
                    "Kural listesi boş olamaz.");

            if (rules.Exists(rule => rule is null))
                throw new ArgumentException(
                    "Kural listesi null öğe içeremez.",
                    nameof(rules));

            HashSet<string> diseaseIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (Disease disease in diseases)
            {
                if (!diseaseIds.Add(disease.DiseaseId))
                    throw new ArgumentException(
                        "Tekrarlanan hastalık kimliği: " + disease.DiseaseId,
                        nameof(diseases));
            }

            HashSet<string> ruleIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (MedicalRule rule in rules)
            {
                if (!ruleIds.Add(rule.RuleId))
                    throw new ArgumentException(
                        "Tekrarlanan kural kimliği: " + rule.RuleId,
                        nameof(rules));
            }

            Diseases = new List<Disease>(diseases).AsReadOnly();
            Rules = new List<MedicalRule>(rules).AsReadOnly();
        }

        /// <summary>
        /// Verilen hastalık kimliğinin adını döndürür; bulunamazsa null döndürür.
        /// </summary>
        public string? FindDiseaseName(string diseaseId)
        {
            if (string.IsNullOrWhiteSpace(diseaseId))
                return null;

            string normalizedId = diseaseId.Trim();

            foreach (Disease disease in Diseases)
            {
                if (string.Equals(disease.DiseaseId, normalizedId, StringComparison.Ordinal))
                    return disease.Name;
            }

            return null;
        }
    }
}
