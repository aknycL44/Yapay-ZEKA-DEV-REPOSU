using System;

namespace SmartHospital.Fuzzy
{
    public static class MembershipFunctions
    {
        public static double Triangle(double x, double a,double b, double c)
        {
            if(!double.IsFinite(x) || !double.IsFinite(a) || !double.IsFinite(b) || !double.IsFinite(c))
            {
                throw new ArgumentException("Üçgen parametreleri sonlu bir sayı olmalıdır.", nameof(x));
            }

            if (a > b || b > c || a == c)
            {
                throw new ArgumentException("Üçgen noktaları a <= b <= c ve a < c koşulunu sağlamalıdır.");
            }

            if (x == b)
            {
                return 1.0;
            }

            if (x <= a || x >= c)
            {
                return 0.0;
            }

            if (x < b)
            {
                return (x -a) / (b - a);
            }

            return (c - x) / (c - b);
        }

        public static double Trapezoid(double x, double a, double b, double c, double d)
        {
            if (!double.IsFinite(x) || !double.IsFinite(a) || !double.IsFinite(b) || !double.IsFinite(c) || !double.IsFinite(d))
            {
                throw new ArgumentException("Yamuk parametreleri sonlu bir sayı olmalıdır.", nameof(x));
            }

            if (a > b || b > c || c > d || a == d)
            {
                throw new ArgumentException("Yamuk noktaları a <= b <= c <= d ve a < d koşulunu sağlamalıdır.");
            }

            if (x >= b && x <= c)
            {
                return 1.0;
            }

            if (x <= a || x >= d)
            {
                return 0.0;
            }

            if (x < b)
            {
                return (x - a) / (b - a);
            }

            return (d - x) / (d - c);
        }
    }
}