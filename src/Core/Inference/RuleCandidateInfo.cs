using System;

namespace SmartHospital.Core.Inference
{
    /// <summary>
    /// Bir turdaki çatışma kümesinde yer alan aday kuralın özeti.
    /// Adım kaydı ve açıklama için kuralın kimliğini, adını ve
    /// önceliğini taşır; koşulları taşımaz.
    /// </summary>
    public class RuleCandidateInfo
    {
        public string RuleId { get; }
        public string RuleName { get; }
        public int Priority { get; }

        public RuleCandidateInfo(string ruleId, string ruleName, int priority)
        {
            if (string.IsNullOrWhiteSpace(ruleId))
                throw new ArgumentException("Kural kimliği boş olamaz.", nameof(ruleId));

            if (string.IsNullOrWhiteSpace(ruleName))
                throw new ArgumentException("Kural adı boş olamaz.", nameof(ruleName));

            RuleId = ruleId.Trim();
            RuleName = ruleName.Trim();
            Priority = priority;
        }
    }
}
