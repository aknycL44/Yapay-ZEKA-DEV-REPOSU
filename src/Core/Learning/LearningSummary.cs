namespace SmartHospital.Core.Learning;

/// <summary>
/// Öğrenen ajanın çıktısı: sokak/bölge istatistikleri ve bağlı sokak risk kümeleri.
/// Pekiştirmeli öğrenme, ödül veya politika kaydı içermez.
/// </summary>
public sealed class LearningSummary
{
    public DateTimeOffset FromUtc { get; }
    public DateTimeOffset ToUtc { get; }
    public int VerifiedCaseCount { get; }
    public int IgnoredRecordCount { get; }
    public IReadOnlyList<AreaStatistics> StreetStatistics { get; }
    public IReadOnlyList<AreaStatistics> RegionStatistics { get; }
    public IReadOnlyList<RiskCluster> Clusters { get; }
    public IReadOnlyList<string> Notes { get; }

    public LearningSummary(DateTimeOffset fromUtc, DateTimeOffset toUtc, int verifiedCaseCount, int ignoredRecordCount,
        IEnumerable<AreaStatistics> streetStatistics, IEnumerable<AreaStatistics> regionStatistics,
        IEnumerable<RiskCluster> clusters, IEnumerable<string> notes)
    {
        if (toUtc < fromUtc)
        {
            throw new ArgumentException("Pencere bitişi başlangıçtan önce olamaz.");
        }

        FromUtc = fromUtc;
        ToUtc = toUtc;
        VerifiedCaseCount = verifiedCaseCount;
        IgnoredRecordCount = ignoredRecordCount;
        StreetStatistics = streetStatistics.ToArray();
        RegionStatistics = regionStatistics.ToArray();
        Clusters = clusters.ToArray();
        Notes = notes.ToArray();
    }
}
