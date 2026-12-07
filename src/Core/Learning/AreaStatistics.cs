namespace SmartHospital.Core.Learning;

public enum AreaKind
{
    Street = 0,
    Region = 1
}

/// <summary>
/// Bir sokak veya bölgede, belirli zaman penceresinde doğrulanmış vaka sayısı.
/// Kayıt sıklığıdır; nüfustaki hastalık olasılığı değildir.
/// </summary>
public sealed class AreaStatistics
{
    public AreaKind Kind { get; }
    public Guid AreaId { get; }
    public string AreaName { get; }
    public string DiseaseId { get; }
    public int CaseCount { get; }
    public DateTimeOffset FromUtc { get; }
    public DateTimeOffset ToUtc { get; }
    public bool HasEnoughData { get; }

    public AreaStatistics(AreaKind kind, Guid areaId, string areaName, string diseaseId, int caseCount,
        DateTimeOffset fromUtc, DateTimeOffset toUtc, bool hasEnoughData)
    {
        if (areaId == Guid.Empty || string.IsNullOrWhiteSpace(diseaseId))
        {
            throw new ArgumentException("Alan kimliği ve hastalık boş olamaz.");
        }

        if (caseCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(caseCount), "Vaka sayısı negatif olamaz.");
        }

        if (toUtc < fromUtc)
        {
            throw new ArgumentException("Pencere bitişi başlangıçtan önce olamaz.");
        }

        Kind = kind;
        AreaId = areaId;
        AreaName = areaName;
        DiseaseId = diseaseId;
        CaseCount = caseCount;
        FromUtc = fromUtc;
        ToUtc = toUtc;
        HasEnoughData = hasEnoughData;
    }
}
