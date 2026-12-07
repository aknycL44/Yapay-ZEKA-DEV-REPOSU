using SmartHospital.Core.Fuzzy;

namespace SmartHospital.Core.Patients;

public enum CaseOrigin
{
    Manual = 0,
    Generated = 1,
    Recalled = 2
}

/// <summary>
/// Bir hastanın tek başvurusu. Gözlemler vakaya aittir. Üreticinin bildiği gerçek hastalık
/// bu sınıfta tutulmaz; o bilgi Simulation içinde özel kalır.
/// </summary>
public sealed class PatientCase
{
    public Guid CaseId { get; }
    public Guid PatientId { get; }
    public CaseOrigin Origin { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public int AgeAtCase { get; }
    public VitalSigns Observations { get; }
    public IReadOnlyList<LabResult> LabResults { get; }
    public Guid IncidentNodeId { get; }

    /// <summary>Olayın gerçekleştiği sokak. Kavşakta iki sokak olabileceği için ayrıca kaydedilir.</summary>
    public Guid? IncidentStreetId { get; private set; }

    public CaseStatus Status { get; private set; }
    public Guid? AssignedAmbulanceId { get; private set; }
    public Guid? SelectedHospitalId { get; private set; }
    public Guid? ReservationRequestId { get; private set; }
    public TriagePriority? TriagePriority { get; private set; }
    public double? UrgencyScore { get; private set; }
    public IReadOnlyList<string> SuspectedDiseaseIds { get; private set; } = [];
    public string? VerifiedDiseaseId { get; private set; }
    public string? VerificationSource { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public string? LastNote { get; private set; }

    public PatientCase(
        Guid caseId,
        Guid patientId,
        CaseOrigin origin,
        DateTimeOffset createdAtUtc,
        int ageAtCase,
        VitalSigns observations,
        IEnumerable<LabResult>? labResults,
        Guid incidentNodeId)
    {
        if (caseId == Guid.Empty)
        {
            throw new ArgumentException("Vaka kimliği boş olamaz.", nameof(caseId));
        }

        if (patientId == Guid.Empty)
        {
            throw new ArgumentException("Hasta kimliği boş olamaz.", nameof(patientId));
        }

        if (!Enum.IsDefined(origin))
        {
            throw new ArgumentOutOfRangeException(nameof(origin), "Tanımsız vaka kaynağı.");
        }

        if (ageAtCase < 0 || ageAtCase > 120)
        {
            throw new ArgumentOutOfRangeException(nameof(ageAtCase), "Yaş 0 ile 120 arasında olmalıdır.");
        }

        if (incidentNodeId == Guid.Empty)
        {
            throw new ArgumentException("Olay konumu boş olamaz.", nameof(incidentNodeId));
        }

        LabResult[] labs = labResults?.ToArray() ?? [];
        if (labs.Any(lab => lab is null))
        {
            throw new ArgumentException("Laboratuvar sonuçları null öğe içeremez.", nameof(labResults));
        }

        if (labs.Select(lab => lab.LabCode).Distinct(StringComparer.Ordinal).Count() != labs.Length)
        {
            throw new ArgumentException("Aynı laboratuvar kodu bir vakada tekrarlanamaz.", nameof(labResults));
        }

        CaseId = caseId;
        PatientId = patientId;
        Origin = origin;
        CreatedAtUtc = createdAtUtc;
        AgeAtCase = ageAtCase;
        Observations = observations ?? throw new ArgumentNullException(nameof(observations));
        LabResults = Array.AsReadOnly(labs);
        IncidentNodeId = incidentNodeId;
        Status = CaseStatus.Created;
    }

    public bool IsActive => Status != CaseStatus.Discharged;

    public void SetIncidentStreet(Guid streetId) =>
        IncidentStreetId = streetId == Guid.Empty ? throw new ArgumentException("Sokak kimliği boş olamaz.") : streetId;

    /// <summary>Yaşam döngüsünde yalnızca bir sonraki duruma geçişe izin verir.</summary>
    public void TransitionTo(CaseStatus next, string? note = null)
    {
        if (!CaseStatusRules.CanTransition(Status, next))
        {
            throw new InvalidOperationException(
                $"{CaseStatusRules.DisplayName(Status)} durumundan {CaseStatusRules.DisplayName(next)} durumuna geçilemez.");
        }

        Status = next;
        LastNote = note;
    }

    public void Note(string note) => LastNote = note;

    public void AssignAmbulance(Guid ambulanceId)
    {
        if (ambulanceId == Guid.Empty)
        {
            throw new ArgumentException("Ambulans kimliği boş olamaz.", nameof(ambulanceId));
        }

        if (AssignedAmbulanceId.HasValue && AssignedAmbulanceId != ambulanceId && Status <= CaseStatus.InTransport)
        {
            throw new InvalidOperationException("Vakaya zaten başka bir ambulans atanmış.");
        }

        AssignedAmbulanceId = ambulanceId;
    }

    public void ReleaseAmbulance() => AssignedAmbulanceId = null;

    public void SelectHospital(Guid hospitalId) =>
        SelectedHospitalId = hospitalId == Guid.Empty ? throw new ArgumentException("Hastane kimliği boş olamaz.") : hospitalId;

    public void SetReservation(Guid requestId) =>
        ReservationRequestId = requestId == Guid.Empty ? throw new ArgumentException("Talep kimliği boş olamaz.") : requestId;

    public void RecordTriage(TriagePriority priority, double? urgencyScore)
    {
        TriagePriority = priority;
        UrgencyScore = urgencyScore;
    }

    public void RecordSuspectedDiseases(IEnumerable<string> diseaseIds) =>
        SuspectedDiseaseIds = diseaseIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToArray();

    /// <summary>
    /// Doğrulanmış tanı yalnızca hastanedeki tıbbi değerlendirme sonrasında kaydedilir.
    /// Çıkarım tahmini doğrulanmış tanı değildir.
    /// </summary>
    public void RecordVerifiedDiagnosis(string diseaseId, string source, DateTimeOffset verifiedAtUtc)
    {
        if (Status < CaseStatus.MedicallyEvaluated)
        {
            throw new InvalidOperationException("Tanı ancak hastanedeki tıbbi değerlendirmeden sonra doğrulanabilir.");
        }

        if (string.IsNullOrWhiteSpace(diseaseId) || string.IsNullOrWhiteSpace(source))
        {
            throw new ArgumentException("Doğrulanmış tanı ve doğrulama kaynağı boş olamaz.");
        }

        VerifiedDiseaseId = diseaseId.Trim();
        VerificationSource = source.Trim();
        VerifiedAtUtc = verifiedAtUtc;
    }

    public void Close(DateTimeOffset closedAtUtc)
    {
        if (Status != CaseStatus.Discharged)
        {
            throw new InvalidOperationException("Vaka ancak taburcu edildikten sonra kapatılabilir.");
        }

        if (closedAtUtc < CreatedAtUtc)
        {
            throw new ArgumentException("Kapanış zamanı başlangıçtan önce olamaz.", nameof(closedAtUtc));
        }

        ClosedAtUtc = closedAtUtc;
    }

    /// <summary>Kalıcı kayıttan okunan bir vakanın son durumunu geri yükler.</summary>
    public static PatientCase Restore(
        Guid caseId, Guid patientId, CaseOrigin origin, DateTimeOffset createdAtUtc, int ageAtCase,
        VitalSigns observations, IEnumerable<LabResult>? labs, Guid incidentNodeId, Guid? incidentStreetId, CaseStatus status,
        Guid? hospitalId, TriagePriority? priority, double? urgency, IEnumerable<string>? suspected,
        string? verifiedDiseaseId, string? verificationSource, DateTimeOffset? verifiedAtUtc, DateTimeOffset? closedAtUtc,
        string? lastNote)
    {
        var patientCase = new PatientCase(caseId, patientId, origin, createdAtUtc, ageAtCase, observations, labs, incidentNodeId)
        {
            IncidentStreetId = incidentStreetId,
            Status = Enum.IsDefined(status) ? status : throw new ArgumentOutOfRangeException(nameof(status)),
            SelectedHospitalId = hospitalId,
            TriagePriority = priority,
            UrgencyScore = urgency,
            SuspectedDiseaseIds = suspected?.ToArray() ?? [],
            VerifiedDiseaseId = verifiedDiseaseId,
            VerificationSource = verificationSource,
            VerifiedAtUtc = verifiedAtUtc,
            ClosedAtUtc = closedAtUtc,
            LastNote = lastNote
        };
        return patientCase;
    }
}
