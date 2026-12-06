
using System;
using System.Collections.Generic;

namespace SmartHospital.Core.Knowledge
{
    public class MedicalRule
    {
        public string RuleId { get; }
        public string RuleName { get; }
        public IReadOnlyList<MedicalFact> Conditions { get; }
        public MedicalFact Conclusion { get; }
        public int Priority { get; }

        public MedicalRule(
            string ruleId,
            string ruleName,
            List<MedicalFact> conditions,
            MedicalFact conclusion,
            int priority)
        {
            if (string.IsNullOrWhiteSpace(ruleId))
                throw new ArgumentException(
                    "Kural kimliği boş olamaz.",
                    nameof(ruleId));

            if (string.IsNullOrWhiteSpace(ruleName))
                throw new ArgumentException(
                    "Kural adı boş olamaz.",
                    nameof(ruleName));

            if (conditions == null || conditions.Count == 0)
                throw new ArgumentException(
                    "Kural koşulları boş olamaz.",
                    nameof(conditions));

            if (conditions.Exists(fact => fact is null))
                throw new ArgumentException(
                    "Kural koşulları null öğe içeremez.",
                    nameof(conditions));

            if (conclusion == null)
                throw new ArgumentException(
                    "Kural sonucu boş olamaz.",
                    nameof(conclusion));

            // Comparison türü kural sonucu olarak kullanılamaz.
            if (string.Equals(
                conclusion.Predicate,
                "Comparison",
                StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Kural sonucunda Comparison kullanılamaz.",
                    nameof(conclusion));
            }

            RuleId = ruleId.Trim();
            RuleName = ruleName.Trim();
            Conditions = new List<MedicalFact>(conditions).AsReadOnly();
            Conclusion = conclusion;
            Priority = priority;
        }

        public static MedicalRule ResolveConflict(
            List<MedicalRule> activatedRules)
        {
            if (activatedRules == null || activatedRules.Count == 0)
                throw new ArgumentException(
                    "Etkinleştirilmiş kural bulunamadı.");

            if (activatedRules.Exists(rule => rule is null))
                throw new ArgumentException(
                    "Etkinleştirilmiş kurallar null öğe içeremez.");

            MedicalRule selectedRule = activatedRules[0];

            foreach (MedicalRule rule in activatedRules)
            {
                if (rule.Priority > selectedRule.Priority)
                {
                    selectedRule = rule;
                }
                else if (rule.Priority == selectedRule.Priority &&
                         string.CompareOrdinal(
                             rule.RuleId,
                             selectedRule.RuleId) < 0)
                {
                    selectedRule = rule;
                }
            }

            return selectedRule;
        }
    }
}
