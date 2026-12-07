namespace SmartHospital.Core.Patients;

/// <summary>
/// Hastaya bağlı geçmiş kaydı. Kaynak vaka aynı hastaya ait olmalıdır.
/// </summary>
public sealed class MedicalHistoryEntry
{
    public Guid EntryId { get; }
    public Guid PatientId { get; }
    public Guid? SourceCaseId { get; }
    public DateTimeOffset RecordedAtUtc { get; }
    public string? DiseaseId { get; }
    public bool IsVerified { get; }
    public string Summary { get; }

    public MedicalHistoryEntry(
        Guid entryId,
        Guid patientId,
        Guid? sourceCaseId,
        DateTimeOffset recordedAtUtc,
        string? diseaseId,
        bool isVerified,
        string summary)
    {
        if (entryId == Guid.Empty || patientId == Guid.Empty || sourceCaseId == Guid.Empty)
        {
            throw new ArgumentException("Geçmiş kaydının kimlikleri boş olamaz.");
        }

        if (string.IsNullOrWhiteSpace(summary))
        {
            throw new ArgumentException("Geçmiş özeti boş olamaz.", nameof(summary));
        }

        if (isVerified && string.IsNullOrWhiteSpace(diseaseId))
        {
            throw new ArgumentException("Doğrulanmış kayıt bir hastalık kimliği içermelidir.", nameof(diseaseId));
        }

        EntryId = entryId;
        PatientId = patientId;
        SourceCaseId = sourceCaseId;
        RecordedAtUtc = recordedAtUtc;
        DiseaseId = string.IsNullOrWhiteSpace(diseaseId) ? null : diseaseId.Trim();
        IsVerified = isVerified;
        Summary = summary.Trim();
    }
}

/// <summary>
/// Bir hastanın bütün geçmiş kayıtları. Çıkarım girdisine yalnızca doğrulanmış tanılar
/// "bilinen geçmiş olgusu" olarak aktarılır.
/// </summary>
public sealed class MedicalHistory
{
    public Guid PatientId { get; }
    public IReadOnlyList<MedicalHistoryEntry> Entries { get; }

    public MedicalHistory(Guid patientId, IEnumerable<MedicalHistoryEntry> entries)
    {
        if (patientId == Guid.Empty)
        {
            throw new ArgumentException("Hasta kimliği boş olamaz.", nameof(patientId));
        }

        MedicalHistoryEntry[] list = (entries ?? throw new ArgumentNullException(nameof(entries))).ToArray();
        if (list.Any(entry => entry is null || entry.PatientId != patientId))
        {
            throw new ArgumentException("Geçmiş kayıtlarının tamamı aynı hastaya ait olmalıdır.", nameof(entries));
        }

        PatientId = patientId;
        Entries = Array.AsReadOnly(list.OrderBy(entry => entry.RecordedAtUtc).ToArray());
    }

    public IEnumerable<string> VerifiedDiseaseIds =>
        Entries.Where(entry => entry.IsVerified && entry.DiseaseId is not null)
            .Select(entry => entry.DiseaseId!)
            .Distinct(StringComparer.Ordinal);
}
