namespace SmartHospital.Core.Learning;

/// <summary>
/// Risk kümesi eşikleri: bir sokağın kümeye girmesi için gereken asgari doğrulanmış vaka sayısı
/// ve bir kümenin kabul edilmesi için gereken asgari sokak sayısı.
/// </summary>
public sealed class RiskClusterOptions
{
    public int MinimumCasesPerStreet { get; }
    public int MinimumStreetCount { get; }

    public RiskClusterOptions(int minimumCasesPerStreet = 2, int minimumStreetCount = 2)
    {
        if (minimumCasesPerStreet < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumCasesPerStreet), "Sokak başına asgari vaka en az 1 olmalıdır.");
        }

        if (minimumStreetCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumStreetCount), "Asgari sokak sayısı en az 1 olmalıdır.");
        }

        MinimumCasesPerStreet = minimumCasesPerStreet;
        MinimumStreetCount = minimumStreetCount;
    }
}
