namespace SmartHospital.Core.Patients;

/// <summary>
/// ARCHITECTURE.md bölüm 5'teki vaka yaşam döngüsü.
/// </summary>
public enum CaseStatus
{
    Created = 0,
    AmbulanceAssigned = 1,
    PatientReached = 2,
    HospitalSelected = 3,
    ResourcesReserved = 4,
    InTransport = 5,
    HospitalReached = 6,
    MedicallyEvaluated = 7,
    InterventionInProgress = 8,
    InterventionCompleted = 9,
    Discharged = 10
}

/// <summary>
/// İzin verilen durum geçişleri. Atlanan veya geriye giden geçişler reddedilir.
/// </summary>
public static class CaseStatusRules
{
    public static bool CanTransition(CaseStatus from, CaseStatus to) =>
        Enum.IsDefined(from) && Enum.IsDefined(to) && from != CaseStatus.Discharged && (int)to == (int)from + 1;

    public static string DisplayName(CaseStatus status) => status switch
    {
        CaseStatus.Created => "Oluşturuldu",
        CaseStatus.AmbulanceAssigned => "Ambulans atandı",
        CaseStatus.PatientReached => "Hastaya ulaşıldı",
        CaseStatus.HospitalSelected => "Hastane seçildi",
        CaseStatus.ResourcesReserved => "Kaynak ayrıldı",
        CaseStatus.InTransport => "Hastaneye taşınıyor",
        CaseStatus.HospitalReached => "Hastaneye ulaşıldı",
        CaseStatus.MedicallyEvaluated => "Tıbbi değerlendirme yapıldı",
        CaseStatus.InterventionInProgress => "Müdahale sürüyor",
        CaseStatus.InterventionCompleted => "Müdahale tamamlandı",
        CaseStatus.Discharged => "Taburcu edildi",
        _ => status.ToString()
    };
}
