
using System;
using System.Globalization;

namespace SmartHospital.Core.Knowledge
{
    public class MedicalFact
    {
        public string Subject { get; }
        public string Predicate { get; }
        public string Value { get; }
        public string? Operator { get; }

        public MedicalFact(
            string subject,
            string predicate,
            string value,
            string? @operator = null)
        {
            if (string.IsNullOrWhiteSpace(subject))
                throw new ArgumentException(
                    "Subject cannot be empty.", nameof(subject));

            if (string.IsNullOrWhiteSpace(predicate))
                throw new ArgumentException(
                    "Predicate cannot be empty.", nameof(predicate));

            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException(
                    "Value cannot be empty.", nameof(value));

            string normalizedPredicate = predicate.Trim();
            string? normalizedOperator =
                string.IsNullOrWhiteSpace(@operator)
                    ? null
                    : @operator.Trim();

            if (normalizedPredicate == "Comparison")
            {
                if (normalizedOperator is not
                    (">" or ">=" or "<" or "<=" or "==" or "!="))
                {
                    throw new ArgumentException(
                        "Invalid comparison operator.",
                        nameof(@operator));
                }

                if (!decimal.TryParse(
                    value.Trim(),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out _))
                {
                    throw new ArgumentException(
                        "Comparison value must be numeric.",
                        nameof(value));
                }
            }
            else if (normalizedOperator != null)
            {
                throw new ArgumentException(
                    "Operator is only allowed for comparisons.",
                    nameof(@operator));
            }

            Subject = subject.Trim();
            Predicate = normalizedPredicate;
            Value = value.Trim();
            Operator = normalizedOperator;
        }
    }
}
