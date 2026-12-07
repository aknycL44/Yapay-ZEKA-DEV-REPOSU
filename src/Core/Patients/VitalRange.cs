namespace SmartHospital.Core.Patients;

/// <summary>Profil üretiminde kullanılan kapalı sayısal aralık.</summary>
public sealed class VitalRange
{
    public double Min { get; }
    public double Max { get; }

    public VitalRange(double min, double max)
    {
        if (!double.IsFinite(min) || !double.IsFinite(max) || min > max)
        {
            throw new ArgumentException("Aralık sınırları sonlu olmalı ve en küçük değer en büyükten büyük olmamalıdır.");
        }

        Min = min;
        Max = max;
    }

    public bool Contains(double value) => value >= Min && value <= Max;

    public override string ToString() => $"{Min:0.#}–{Max:0.#}";
}
