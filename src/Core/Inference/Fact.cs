using System;
using SmartHospital.Core.Knowledge;

namespace SmartHospital.Core.Inference
{
    /// <summary>
    /// Çalışma belleğindeki bir olgu: bir önerme ve nereden geldiği.
    /// Türetilmiş olgu, hangi kuralla ve kaçıncı adımda üretildiğini taşır;
    /// açıklama bu bilgiyle sonucu geriye doğru izler.
    /// </summary>
    public class Fact
    {
        public MedicalFact Proposition { get; }
        public FactSource Source { get; }
        public string? RuleId { get; }
        public int? StepNumber { get; }

        public Fact(
            MedicalFact proposition,
            FactSource source,
            string? ruleId = null,
            int? stepNumber = null)
        {
            if (proposition == null)
                throw new ArgumentNullException(
                    nameof(proposition),
                    "Olgu önermesi boş olamaz.");

            // Karşılaştırma bir kural koşuludur, bilinen bir olgu değildir.
            if (proposition.Predicate == "Comparison")
                throw new ArgumentException(
                    "Karşılaştırma koşulu olgu olarak eklenemez.",
                    nameof(proposition));

            if (!Enum.IsDefined(source))
                throw new ArgumentOutOfRangeException(
                    nameof(source),
                    "Tanımsız olgu kaynağı.");

            if (source == FactSource.Derived)
            {
                if (string.IsNullOrWhiteSpace(ruleId))
                    throw new ArgumentException(
                        "Türetilmiş olgunun kural kimliği boş olamaz.",
                        nameof(ruleId));

                if (stepNumber == null || stepNumber.Value < 1)
                    throw new ArgumentOutOfRangeException(
                        nameof(stepNumber),
                        "Türetilmiş olgunun adım numarası en az 1 olmalıdır.");
            }
            else if (ruleId != null || stepNumber != null)
            {
                throw new ArgumentException(
                    "Kural kimliği ve adım numarası yalnızca türetilmiş olgularda bulunabilir.",
                    nameof(source));
            }

            Proposition = proposition;
            Source = source;
            RuleId = ruleId?.Trim();
            StepNumber = stepNumber;
        }
    }
}
