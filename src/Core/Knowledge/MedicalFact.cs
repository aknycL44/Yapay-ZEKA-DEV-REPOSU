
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
                    "Özne boş olamaz.", nameof(subject));

            if (string.IsNullOrWhiteSpace(predicate))
                throw new ArgumentException(
                    "Yüklem boş olamaz.", nameof(predicate));

            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException(
                    "Değer boş olamaz.", nameof(value));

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
                        "Geçersiz karşılaştırma işleci.",
                        nameof(@operator));
                }

                if (!decimal.TryParse(
                    value.Trim(),
                    NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out _))
                {
                    throw new ArgumentException(
                        "Karşılaştırma değeri pozitif veya sıfır olmalı ve ondalık ayırıcı olarak yalnızca nokta kullanılmalıdır.",
                        nameof(value));
                }
            }
            else if (normalizedOperator != null)
            {
                throw new ArgumentException(
                    "İşleç yalnızca karşılaştırmalarda kullanılabilir.",
                    nameof(@operator));
            }

            Subject = subject.Trim();
            Predicate = normalizedPredicate;
            Value = value.Trim();
            Operator = normalizedOperator;
        }
    }
}
