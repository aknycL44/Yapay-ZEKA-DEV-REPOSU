using System;
using System.Collections.Generic;
using System.Globalization;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;

namespace SmartHospital.ExpertSystem
{
    /// <summary>
    /// Çalışma belleğindeki olgulara karşı kural koşullarını değerlendirir.
    /// Sayısal karşılaştırmalar kültürden bağımsız olarak yalnızca
    /// <see cref="CultureInfo.InvariantCulture"/> ile çözümlenir.
    /// </summary>
    public class ConditionMatcher
    {
        /// <summary>
        /// Tek bir kural koşulunun çalışma belleğinde karşılanıp karşılanmadığını kontrol eder.
        /// </summary>
        public bool TryMatchCondition(
            MedicalFact condition,
            IReadOnlyList<Fact> facts,
            out Fact? matchedFact)
        {
            if (condition == null)
                throw new ArgumentNullException(
                    nameof(condition),
                    "Değerlendirilecek koşul boş olamaz.");

            ValidateFacts(facts);

            return TryMatchConditionCore(condition, facts, out matchedFact);
        }

        /// <summary>
        /// Bir kuralın tüm koşullarının çalışma belleğinde karşılanıp karşılanmadığını kontrol eder.
        /// Kural eşleşirse koşulları karşılayan olguları <paramref name="usedFacts"/> içinde döndürür.
        /// </summary>
        public bool TryMatchRule(
            MedicalRule rule,
            IReadOnlyList<Fact> facts,
            out List<Fact> usedFacts)
        {
            if (rule == null)
                throw new ArgumentNullException(
                    nameof(rule),
                    "Değerlendirilecek kural boş olamaz.");

            ValidateFacts(facts);

            List<Fact> matchedFacts = new List<Fact>();

            foreach (MedicalFact condition in rule.Conditions)
            {
                if (!TryMatchConditionCore(condition, facts, out Fact? matchedFact) ||
                    matchedFact == null)
                {
                    usedFacts = new List<Fact>();
                    return false;
                }

                if (!matchedFacts.Contains(matchedFact))
                    matchedFacts.Add(matchedFact);
            }

            usedFacts = matchedFacts;
            return true;
        }

        private static bool TryMatchConditionCore(
            MedicalFact condition,
            IReadOnlyList<Fact> facts,
            out Fact? matchedFact)
        {
            if (string.Equals(condition.Predicate, "Comparison", StringComparison.Ordinal))
                return TryMatchComparison(condition, facts, out matchedFact);

            foreach (Fact fact in facts)
            {
                if (string.Equals(fact.Proposition.Subject, condition.Subject, StringComparison.Ordinal) &&
                    string.Equals(fact.Proposition.Predicate, condition.Predicate, StringComparison.Ordinal) &&
                    string.Equals(fact.Proposition.Value, condition.Value, StringComparison.Ordinal))
                {
                    matchedFact = fact;
                    return true;
                }
            }

            matchedFact = null;
            return false;
        }

        private static bool TryMatchComparison(
            MedicalFact condition,
            IReadOnlyList<Fact> facts,
            out Fact? matchedFact)
        {
            if (!decimal.TryParse(
                    condition.Value,
                    NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out decimal expectedValue))
            {
                matchedFact = null;
                return false;
            }

            foreach (Fact fact in facts)
            {
                if (!string.Equals(fact.Proposition.Subject, condition.Subject, StringComparison.Ordinal) ||
                    !string.Equals(fact.Proposition.Predicate, "Measurement", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!decimal.TryParse(
                        fact.Proposition.Value,
                        NumberStyles.AllowDecimalPoint,
                        CultureInfo.InvariantCulture,
                        out decimal actualValue))
                {
                    matchedFact = null;
                    return false;
                }

                if (EvaluateComparison(actualValue, condition.Operator, expectedValue))
                {
                    matchedFact = fact;
                    return true;
                }

                matchedFact = null;
                return false;
            }

            matchedFact = null;
            return false;
        }

        private static bool EvaluateComparison(
            decimal actualValue,
            string? @operator,
            decimal expectedValue)
        {
            switch (@operator)
            {
                case ">":
                    return actualValue > expectedValue;
                case ">=":
                    return actualValue >= expectedValue;
                case "<":
                    return actualValue < expectedValue;
                case "<=":
                    return actualValue <= expectedValue;
                case "==":
                    return actualValue == expectedValue;
                case "!=":
                    return actualValue != expectedValue;
                default:
                    return false;
            }
        }

        private static void ValidateFacts(IReadOnlyList<Fact> facts)
        {
            if (facts == null)
                throw new ArgumentNullException(
                    nameof(facts),
                    "Olgu listesi boş olamaz.");

            foreach (Fact fact in facts)
            {
                if (fact == null)
                    throw new ArgumentException(
                        "Olgu listesi null öğe içeremez.",
                        nameof(facts));
            }
        }
    }
}
