using System;

namespace SmartHospital.Core.Fuzzy
{
    public class MembershipEvaluation
    {
        public string VariableName { get; }
        public string TermName { get; }
        public double InputValue { get; }
        public double Degree { get; }

        public MembershipEvaluation(
            string variableName,
            string termName,
            double inputValue,
            double degree)
        {
            if (string.IsNullOrWhiteSpace(variableName))
            {
                throw new ArgumentException("Değişken adı boş olamaz.", nameof(variableName));
            }

            if (string.IsNullOrWhiteSpace(termName))
            {
                throw new ArgumentException("Terim adı boş olamaz.", nameof(termName));
            }

            if (!double.IsFinite(inputValue))
            {
                throw new ArgumentOutOfRangeException(nameof(inputValue), "Girdi değeri sonlu bir sayı olmalıdır.");
            }

            if (!double.IsFinite(degree) || degree < 0 || degree > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(degree), "Üyelik derecesi 0 ile 1 arasında olmalıdır.");
            }

            VariableName = variableName;
            TermName = termName;
            InputValue = inputValue;
            Degree = degree;
        }
    }
}