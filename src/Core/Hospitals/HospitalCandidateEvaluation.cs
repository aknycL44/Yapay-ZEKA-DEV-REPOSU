namespace SmartHospital.Core.Hospitals;

/// <summary>
/// Bir hastanenin bir vaka için uygunluk değerlendirmesi. Rota hesaplamaz, kaynak ayırmaz;
/// hazır ulaşım sonucunu ve güncel kapasite görünümünü kullanır.
/// </summary>
public sealed class HospitalCandidateEvaluation
{
    public Guid HospitalId { get; }
    public string HospitalName { get; }
    public bool HasSpecialty { get; }
    public bool HasEquipment { get; }
    public bool HasCapacity { get; }
    public double? TravelSeconds { get; }
    public double? DistanceMetres { get; }
    public HospitalResource Available { get; }
    public string Reason { get; }

    public HospitalCandidateEvaluation(
        Guid hospitalId,
        string hospitalName,
        bool hasSpecialty,
        bool hasEquipment,
        bool hasCapacity,
        double? travelSeconds,
        double? distanceMetres,
        HospitalResource available,
        string reason)
    {
        if (hospitalId == Guid.Empty)
        {
            throw new ArgumentException("Hastane kimliği boş olamaz.", nameof(hospitalId));
        }

        if (travelSeconds is { } seconds && (!double.IsFinite(seconds) || seconds < 0))
        {
            throw new ArgumentOutOfRangeException(nameof(travelSeconds), "Ulaşım süresi sonlu ve negatif olmayan olmalıdır.");
        }

        HospitalId = hospitalId;
        HospitalName = hospitalName;
        HasSpecialty = hasSpecialty;
        HasEquipment = hasEquipment;
        HasCapacity = hasCapacity;
        TravelSeconds = travelSeconds;
        DistanceMetres = distanceMetres;
        Available = available ?? throw new ArgumentNullException(nameof(available));
        Reason = reason ?? string.Empty;
    }

    public bool IsReachable => TravelSeconds.HasValue;

    public bool IsEligible => HasSpecialty && HasEquipment && HasCapacity && IsReachable;
}
