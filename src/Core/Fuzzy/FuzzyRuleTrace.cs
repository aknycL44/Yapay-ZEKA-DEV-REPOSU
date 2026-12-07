using System;
using System.Collections.Generic;

namespace SmartHospital.Core.Fuzzy
{
    public class FuzzyRuleTrace
    {
        public string RuleId { get; }
        public string RuleText { get; }
        public string Operator { get; }
        public IReadOnlyList<MembershipEvaluation> Conditions { get; }
        public string OutputTerm { get; }
        public double FiringStrength { get; }
        public bool IsTriggered { get; }
        public IReadOnlyList<FuzzyPoint> ClippedOutput { get; }

        public FuzzyRuleTrace(
            string ruleId,
            string ruleText,
            string ruleOperator,
            List<MembershipEvaluation> conditions,
            string outputTerm,
            double firingStrength,
            List<FuzzyPoint> clippedOutput)
        {
            if (string.IsNullOrWhiteSpace(ruleId))
            {
                throw new ArgumentException("Kural kimliği boş olamaz.", nameof(ruleId));
            }

            if (string.IsNullOrWhiteSpace(ruleText))
            {
                throw new ArgumentException("Kural metni boş olamaz.", nameof(ruleText));
            }

            if (ruleOperator != "AND" && ruleOperator != "OR")
            {
                throw new ArgumentException("Bağlaç yalnızca AND veya OR olmalıdır.", nameof(ruleOperator));
            }

            if (conditions == null || conditions.Count == 0)
            {
                throw new ArgumentException("Kural koşulları boş olamaz.", nameof(conditions));
            }

            for (int i = 0; i < conditions.Count; i++)
            {
                if (conditions[i] == null)
                {
                    throw new ArgumentException("Koşul listesinde boş eleman olamaz.", nameof(conditions));
                }
            }

            if (string.IsNullOrWhiteSpace(outputTerm))
            {
                throw new ArgumentException("Çıkış terimi boş olamaz.", nameof(outputTerm));
            }

            if (!double.IsFinite(firingStrength) || firingStrength < 0 || firingStrength > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(firingStrength), "Ateşlenme gücü 0 ile 1 arasında olmalıdır.");
            }

            if (clippedOutput == null)
            {
                throw new ArgumentNullException(nameof(clippedOutput), "Kırpılmış çıktı listesi boş olamaz.");
            }

            for (int i = 0; i < clippedOutput.Count; i++)
            {
                if (clippedOutput[i] == null)
                {
                    throw new ArgumentException("Kırpılmış çıktıda boş nokta olamaz.", nameof(clippedOutput));
                }
            }

            RuleId = ruleId;
            RuleText = ruleText;
            Operator = ruleOperator;
            Conditions = new List<MembershipEvaluation>(conditions).AsReadOnly();
            OutputTerm = outputTerm;
            FiringStrength = firingStrength;
            IsTriggered = firingStrength > 0;
            ClippedOutput = new List<FuzzyPoint>(clippedOutput).AsReadOnly();
        }
    }
}