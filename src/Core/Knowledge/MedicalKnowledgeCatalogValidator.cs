
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace SmartHospital.Core.Knowledge
{
    public static class MedicalKnowledgeCatalogValidator
    {
        public static void Validate(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException(
                    "Bilgi tabanı JSON verisi boş olamaz.",
                    nameof(json));

            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException(
                    "Bilgi tabanının kök yapısı nesne olmalıdır.");

            if (!root.TryGetProperty("Diseases", out JsonElement diseases) ||
                diseases.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException(
                    "Hastalıklar listesi bulunamadı.");

            if (!root.TryGetProperty("Rules", out JsonElement rules) ||
                rules.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException(
                    "Kurallar listesi bulunamadı.");

            HashSet<string> diseaseIds = new HashSet<string>(
                StringComparer.Ordinal);

            foreach (JsonElement disease in diseases.EnumerateArray())
            {
                string diseaseId = GetRequiredString(
                    disease, "DiseaseId");

                if (!diseaseIds.Add(diseaseId))
                    throw new InvalidDataException(
                        $"Tekrarlanan hastalık kimliği: {diseaseId}");
            }

            HashSet<string> ruleIds = new HashSet<string>(
                StringComparer.Ordinal);

            foreach (JsonElement rule in rules.EnumerateArray())
            {
                string ruleId = GetRequiredString(rule, "RuleId");

                if (!ruleIds.Add(ruleId))
                    throw new InvalidDataException(
                        $"Tekrarlanan kural kimliği: {ruleId}");

                if (!rule.TryGetProperty(
                    "Conclusion", out JsonElement conclusion) ||
                    conclusion.ValueKind != JsonValueKind.Object)
                    throw new InvalidDataException(
                        $"Kural sonucu bulunamadı: {ruleId}");

                string subject = GetRequiredString(
                    conclusion, "Subject");

                string predicate = GetRequiredString(
                    conclusion, "Predicate");

                if (predicate == "Comparison")
                    throw new InvalidDataException(
                        $"Kural sonucunda Comparison kullanılamaz: {ruleId}");

                if (subject == "Disease")
                {
                    string referencedId = GetRequiredString(
                        conclusion, "Value");

                    if (!diseaseIds.Contains(referencedId))
                        throw new InvalidDataException(
                            $"Kural {ruleId} bilinmeyen hastalığa başvuruyor: {referencedId}");
                }
            }
        }

        private static string GetRequiredString(
            JsonElement element, string propertyName)
        {
            if (element.ValueKind != JsonValueKind.Object ||
                !element.TryGetProperty(
                    propertyName, out JsonElement value) ||
                value.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(value.GetString()))
            {
                throw new InvalidDataException(
                    $"Eksik veya geçersiz alan: {propertyName}");
            }

            return value.GetString()!.Trim();
        }
    }
}
