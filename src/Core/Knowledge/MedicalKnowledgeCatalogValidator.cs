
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
                throw new ArgumentException("Catalog JSON cannot be empty.", nameof(json));

            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("Catalog root must be an object.");

            if (!root.TryGetProperty("Diseases", out JsonElement diseases) ||
                diseases.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("Diseases array is missing.");

            if (!root.TryGetProperty("Rules", out JsonElement rules) ||
                rules.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("Rules array is missing.");

            HashSet<string> diseaseIds = new HashSet<string>(
                StringComparer.Ordinal);

            foreach (JsonElement disease in diseases.EnumerateArray())
            {
                string diseaseId = GetRequiredString(disease, "DiseaseId");

                if (!diseaseIds.Add(diseaseId))
                    throw new InvalidDataException(
                        $"Duplicate DiseaseId: {diseaseId}");
            }

            HashSet<string> ruleIds = new HashSet<string>(
                StringComparer.Ordinal);

            foreach (JsonElement rule in rules.EnumerateArray())
            {
                string ruleId = GetRequiredString(rule, "RuleId");

                if (!ruleIds.Add(ruleId))
                    throw new InvalidDataException(
                        $"Duplicate RuleId: {ruleId}");

                if (!rule.TryGetProperty("Conclusion", out JsonElement conclusion) ||
                    conclusion.ValueKind != JsonValueKind.Object)
                    throw new InvalidDataException(
                        $"Missing conclusion in rule: {ruleId}");

                string subject = GetRequiredString(conclusion, "Subject");

                if (subject == "Disease")
                {
                    string referencedId = GetRequiredString(
                        conclusion, "Value");

                    if (!diseaseIds.Contains(referencedId))
                        throw new InvalidDataException(
                            $"Rule {ruleId} references unknown disease: {referencedId}");
                }
            }
        }

        private static string GetRequiredString(
            JsonElement element, string propertyName)
        {
            if (element.ValueKind != JsonValueKind.Object ||
                !element.TryGetProperty(propertyName, out JsonElement value) ||
                value.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(value.GetString()))
            {
                throw new InvalidDataException(
                    $"Missing or invalid property: {propertyName}");
            }

            return value.GetString()!.Trim();
        }
    }
}
