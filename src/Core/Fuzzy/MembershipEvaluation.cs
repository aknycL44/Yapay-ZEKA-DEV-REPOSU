using System;

namespace SmartHospital.Core.Fuzzy
{
    public class MembershipEvaluation
    {
        public string VariableName { get; }
        public string Termname { get; }
        public double InputValue { get; }
        public double Degree { get; }

        public MembershipEvaluation(
            string variableName,
            string termname,
            double inputValue,
            double degree)
        {
            if (string.IsNullOrWhiteSpace(variableName))
            {
                throw new ArgumentException("Degisken adi bos olamaz.", nameof(variableName));
            }

            if (string.IsNullOrWhiteSpace(termname))
            {
                throw new ArgumentException("Terim adi bos olamaz.", nameof(termname));
            }

            if (!double.IsFinite(inputValue))
            {
                throw new ArgumentOutOfRangeException(nameof(inputValue), "Girdi degeri sonlu bir sayi olmalidir.");
            }

            if (!double.IsFinite(degree) || degree < 0 || degree > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(degree), "Uyelik derecesi 0 ile 1 arasinda olmalidir.");
            }

            VariableName = variableName;
            Termname = termname;
            InputValue = inputValue;
            Degree = degree;
        }
    }
}