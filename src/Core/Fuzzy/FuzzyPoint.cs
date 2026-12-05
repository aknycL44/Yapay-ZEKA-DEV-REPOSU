using System;

namespace SmartHospital.Core.Fuzzy
{
    public class FuzzyPoint
    {
        public double X { get; }
        public double Membership { get; }

        public FuzzyPoint(double x, double membership)
        {
            if (!double.IsFinite(x))
            {
                throw new ArgumentOutOfRangeException(nameof(x), "X sonlu bir sayı olmalıdır.");
            }

            if (!double.IsFinite(membership) || membership < 0 || membership > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(membership), "Üyelik 0 ile 1 arasında olmalıdır.");
            }

            X = x;
            Membership = membership;
        }
    }
}