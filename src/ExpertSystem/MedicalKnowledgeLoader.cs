using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using SmartHospital.Core.Knowledge;

namespace SmartHospital.ExpertSystem
{
    /// <summary>
    /// Bilgi tabanı JSON dosyasını doğrular ve <see cref="MedicalKnowledgeCatalog"/> nesnesine dönüştürür.
    /// Çıkarım algoritmasından ayrıdır; ileride Persistence katmanına taşınabilir.
    /// </summary>
    public class MedicalKnowledgeLoader
    {
        /// <summary>
        /// Belirtilen JSON dosyasından bilgi tabanını okur ve doğrular.
        /// </summary>
        public MedicalKnowledgeCatalog LoadFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException(
                    "Bilgi tabanı dosya yolu boş olamaz.",
                    nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException(
                    "Bilgi tabanı dosyası bulunamadı: " + filePath,
                    filePath);

            string json = File.ReadAllText(filePath);
            return LoadFromJson(json);
        }

        /// <summary>
        /// JSON metnini doğrular ve hastalıklar ile kuralları oluşturur.
        /// </summary>
        public MedicalKnowledgeCatalog LoadFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException(
                    "Bilgi tabanı JSON verisi boş olamaz.",
                    nameof(json));

            MedicalKnowledgeCatalogValidator.Validate(json);

            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            List<Disease> diseases = ParseDiseases(root.GetProperty("Diseases"));
            List<MedicalRule> rules = ParseRules(root.GetProperty("Rules"));

            return new MedicalKnowledgeCatalog(diseases, rules);
        }

        private static List<Disease> ParseDiseases(JsonElement diseasesElement)
        {
            List<Disease> diseases = new List<Disease>();

            foreach (JsonElement item in diseasesElement.EnumerateArray())
            {
                string diseaseId = GetRequiredString(item, "DiseaseId");
                string name = GetRequiredString(item, "Name");
                diseases.Add(new Disease(diseaseId, name));
            }

            return diseases;
        }

        private static List<MedicalRule> ParseRules(JsonElement rulesElement)
        {
            List<MedicalRule> rules = new List<MedicalRule>();

            foreach (JsonElement item in rulesElement.EnumerateArray())
            {
                string ruleId = GetRequiredString(item, "RuleId");
                string ruleName = GetRequiredString(item, "RuleName");

                if (!item.TryGetProperty("Conditions", out JsonElement conditionsElement) ||
                    conditionsElement.ValueKind != JsonValueKind.Array)
                {
                    throw new InvalidDataException(
                        "Kural koşulları dizisi eksik veya geçersiz: " + ruleId);
                }

                List<MedicalFact> conditions = new List<MedicalFact>();
                foreach (JsonElement conditionElement in conditionsElement.EnumerateArray())
                {
                    conditions.Add(ParseFact(conditionElement, allowComparison: true, ruleId));
                }

                if (conditions.Count == 0)
                    throw new InvalidDataException(
                        "Kural en az bir koşul içermelidir: " + ruleId);

                if (!item.TryGetProperty("Conclusion", out JsonElement conclusionElement) ||
                    conclusionElement.ValueKind != JsonValueKind.Object)
                {
                    throw new InvalidDataException(
                        "Kural sonucu eksik veya geçersiz: " + ruleId);
                }

                MedicalFact conclusion = ParseFact(conclusionElement, allowComparison: false, ruleId);

                if (!item.TryGetProperty("Priority", out JsonElement priorityElement) ||
                    priorityElement.ValueKind != JsonValueKind.Number ||
                    !priorityElement.TryGetInt32(out int priority))
                {
                    throw new InvalidDataException(
                        "Kural önceliği geçerli bir tam sayı olmalıdır: " + ruleId);
                }

                rules.Add(new MedicalRule(ruleId, ruleName, conditions, conclusion, priority));
            }

            return rules;
        }

        private static MedicalFact ParseFact(
            JsonElement element,
            bool allowComparison,
            string ruleId)
        {
            string subject = GetRequiredString(element, "Subject");
            string predicate = GetRequiredString(element, "Predicate");
            string value = GetRequiredString(element, "Value");
            string? @operator = GetOptionalString(element, "Operator");

            if (!allowComparison && string.Equals(predicate, "Comparison", StringComparison.Ordinal))
                throw new InvalidDataException(
                    "Kural sonucunda Comparison kullanılamaz: " + ruleId);

            try
            {
                return new MedicalFact(subject, predicate, value, @operator);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException(
                    $"Kural önermesi geçersiz ({ruleId}): {ex.Message}",
                    ex);
            }
        }

        private static string GetRequiredString(JsonElement element, string propertyName)
        {
            if (element.ValueKind != JsonValueKind.Object ||
                !element.TryGetProperty(propertyName, out JsonElement value) ||
                value.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(value.GetString()))
            {
                throw new InvalidDataException(
                    "Eksik veya geçersiz metin alanı: " + propertyName);
            }

            return value.GetString()!.Trim();
        }

        private static string? GetOptionalString(JsonElement element, string propertyName)
        {
            if (!element.TryGetProperty(propertyName, out JsonElement value) ||
                value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            if (value.ValueKind != JsonValueKind.String)
                throw new InvalidDataException(
                    "Alan metin türünde olmalıdır: " + propertyName);

            string? text = value.GetString();
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }
    }
}
