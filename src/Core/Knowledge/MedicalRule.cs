
using System;
using System.Collections.Generic;

namespace SmartHospital.Core.Knowledge
{
    public class MedicalRule
    {
        public string RuleName { get; }
        public List<MedicalFact> Conditions { get; }
        public MedicalFact Conclusion { get; }
        public int Priority { get; }

        public MedicalRule(
            string ruleName,
            List<MedicalFact> conditions,
            MedicalFact conclusion,
            int priority)
        {
            if (string.IsNullOrWhiteSpace(ruleName))
                throw new ArgumentException("Rule name cannot be empty.");

            if (conditions == null || conditions.Count == 0)
                throw new ArgumentException("Conditions cannot be empty.");

            if (conclusion == null)
                throw new ArgumentException("Conclusion cannot be empty.");

            RuleName = ruleName.Trim();
            Conditions = new List<MedicalFact>(conditions);
            Conclusion = conclusion;
            Priority = priority;
        }

        public static MedicalRule ResolveConflict(
            List<MedicalRule> activatedRules)
        {
            if (activatedRules == null || activatedRules.Count == 0)
                throw new ArgumentException("No activated rules.");

            MedicalRule selectedRule = activatedRules[0];

            foreach (MedicalRule rule in activatedRules)
            {
                if (rule.Priority > selectedRule.Priority)
                    selectedRule = rule;
            }

            return selectedRule;
        }
    }
}
