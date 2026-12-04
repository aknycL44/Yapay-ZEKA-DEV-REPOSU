using System;

namespace Smarthospital.Core.Fuzzy
{
    public class FuzzyPoint
    {
        public double X { get; }
        public double Membership { get; }

        public FuzzyPoint(double x, double membership)
        {
            if (!double.IsFinite(x))
            {
                throw new ArgumentOutOfRangeException(nameof(x), "X sonlu bir sayi olmalidir.");
            }

            if (!double.IsFinite(membership) || membership < 0 || membership > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(membership), "Uyelik 0 ile 1 arasinda olmalidir.");
            }

            X = x;
            Membership = membership;
        }
    }
}