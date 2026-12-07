namespace SmartHospital.Core.Learning;

/// <summary>
/// Öğrenmeye girebilecek tek kayıt türü: hastanede doğrulanmış tanısı olan kapanmış vaka.
/// Çıkarım tahmini veya üreticinin gizli etiketi bu kayda doğrudan dönüşmez.
/// </summary>
public sealed class VerifiedCaseSummary
{
    public Guid CaseId { get; }
    public string DiseaseId { get; }
    public Guid StreetId { get; }
    public Guid? RegionId { get; }
    public DateTimeOffset VerifiedAtUtc { get; }
    public string VerificationSource { get; }

    public VerifiedCaseSummary(Guid caseId, string diseaseId, Guid streetId, Guid? regionId, DateTimeOffset verifiedAtUtc, string verificationSource)
    {
        if (caseId == Guid.Empty || streetId == Guid.Empty || regionId == Guid.Empty)
        {
            throw new ArgumentException("Vaka, sokak ve bölge kimliği boş olamaz.");
        }

        if (string.IsNullOrWhiteSpace(diseaseId) || string.IsNullOrWhiteSpace(verificationSource))
        {
            throw new ArgumentException("Doğrulanmış hastalık ve doğrulama kaynağı boş olamaz.");
        }

        CaseId = caseId;
        DiseaseId = diseaseId.Trim();
        StreetId = streetId;
        RegionId = regionId;
        VerifiedAtUtc = verifiedAtUtc;
        VerificationSource = verificationSource.Trim();
    }
}
