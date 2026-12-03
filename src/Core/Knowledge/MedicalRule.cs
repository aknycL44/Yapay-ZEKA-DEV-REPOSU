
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
                throw new ArgumentException("Rule ID cannot be empty.", nameof(ruleId));

            if (string.IsNullOrWhiteSpace(ruleName))
                throw new ArgumentException("Rule name cannot be empty.", nameof(ruleName));

            if (conditions == null || conditions.Count == 0)
                throw new ArgumentException("Conditions cannot be empty.", nameof(conditions));

            if (conditions.Exists(fact => fact is null))
                throw new ArgumentException("Conditions cannot contain null items.", nameof(conditions));

            if (conclusion == null)
                throw new ArgumentException("Conclusion cannot be empty.", nameof(conclusion));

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
                throw new ArgumentException("No activated rules.");

            if (activatedRules.Exists(rule => rule is null))
                throw new ArgumentException("Activated rules cannot contain null items.");

            MedicalRule selectedRule = activatedRules[0];

            foreach (MedicalRule rule in activatedRules)
            {
                if (rule.Priority > selectedRule.Priority)
                {
                    selectedRule = rule;
                }
                else if (rule.Priority == selectedRule.Priority &&
                         string.CompareOrdinal(rule.RuleId, selectedRule.RuleId) < 0)
                {
                    selectedRule = rule;
                }
            }

            return selectedRule;
        }
    }
}
