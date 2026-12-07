namespace SmartHospital.Core.Learning;

/// <summary>
/// Aynı doğrulanmış hastalığın eşikleri sağladığı, ortak kavşaklarla birbirine bağlı sokaklar.
/// Vaka sayısı tekil kanıt kimliklerinden türetilir.
/// </summary>
public sealed class RiskCluster
{
    public Guid ClusterId { get; }
    public string DiseaseId { get; }
    public IReadOnlyList<Guid> StreetIds { get; }
    public IReadOnlyList<Guid> EvidenceCaseIds { get; }
    public DateTimeOffset FromUtc { get; }
    public DateTimeOffset ToUtc { get; }
    public DateTimeOffset CalculatedAtUtc { get; }

    public RiskCluster(Guid clusterId, string diseaseId, IEnumerable<Guid> streetIds, IEnumerable<Guid> evidenceCaseIds,
        DateTimeOffset fromUtc, DateTimeOffset toUtc, DateTimeOffset calculatedAtUtc)
    {
        if (clusterId == Guid.Empty || string.IsNullOrWhiteSpace(diseaseId))
        {
            throw new ArgumentException("Küme kimliği ve hastalık boş olamaz.");
        }

        Guid[] streets = (streetIds ?? throw new ArgumentNullException(nameof(streetIds))).Distinct().ToArray();
        Guid[] evidence = (evidenceCaseIds ?? throw new ArgumentNullException(nameof(evidenceCaseIds))).Distinct().ToArray();
        if (streets.Length == 0 || evidence.Length == 0)
        {
            throw new ArgumentException("Küme en az bir sokak ve bir kanıt vakası içermelidir.");
        }

        if (toUtc < fromUtc)
        {
            throw new ArgumentException("Pencere bitişi başlangıçtan önce olamaz.");
        }

        ClusterId = clusterId;
        DiseaseId = diseaseId.Trim();
        StreetIds = Array.AsReadOnly(streets);
        EvidenceCaseIds = Array.AsReadOnly(evidence);
        FromUtc = fromUtc;
        ToUtc = toUtc;
        CalculatedAtUtc = calculatedAtUtc;
    }

    public int CaseCount => EvidenceCaseIds.Count;
}
