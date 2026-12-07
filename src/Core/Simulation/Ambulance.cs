using SmartHospital.Core.Navigation;

namespace SmartHospital.Core.Simulation;

public enum AmbulanceStatus
{
    Available = 0,
    ToPatient = 1,
    AtScene = 2,
    ToHospital = 3,
    Returning = 4
}

/// <summary>
/// Ambulansın güncel durumu. Konum ve görev bilgisi Simulation tarafından güncellenir.
/// </summary>
public sealed class Ambulance
{
    public Guid AmbulanceId { get; }
    public string Name { get; }
    public Guid StationNodeId { get; }
    public MapPosition Position { get; private set; }
    public AmbulanceStatus Status { get; private set; }
    public Guid? AssignedCaseId { get; private set; }

    public Ambulance(Guid ambulanceId, string name, Guid stationNodeId)
    {
        if (ambulanceId == Guid.Empty || stationNodeId == Guid.Empty)
        {
            throw new ArgumentException("Ambulans ve istasyon kimliği boş olamaz.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Ambulans adı boş olamaz.", nameof(name));
        }

        AmbulanceId = ambulanceId;
        Name = name.Trim();
        StationNodeId = stationNodeId;
        Position = MapPosition.AtNode(stationNodeId);
        Status = AmbulanceStatus.Available;
    }

    /// <summary>Boşta veya istasyona dönen araç yeni görev alabilir.</summary>
    public bool CanTakeMission => AssignedCaseId is null && Status is AmbulanceStatus.Available or AmbulanceStatus.Returning;

    public void AssignCase(Guid caseId)
    {
        if (caseId == Guid.Empty)
        {
            throw new ArgumentException("Vaka kimliği boş olamaz.", nameof(caseId));
        }

        if (!CanTakeMission)
        {
            throw new InvalidOperationException($"{Name} başka bir görevde.");
        }

        AssignedCaseId = caseId;
        Status = AmbulanceStatus.ToPatient;
    }

    public void SetStatus(AmbulanceStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        Status = status;
    }

    public void FinishMission()
    {
        AssignedCaseId = null;
        Status = AmbulanceStatus.Returning;
    }

    public void MoveTo(MapPosition position) => Position = position ?? throw new ArgumentNullException(nameof(position));

    public static string DisplayStatus(AmbulanceStatus status) => status switch
    {
        AmbulanceStatus.Available => "Boşta",
        AmbulanceStatus.ToPatient => "Hastaya gidiyor",
        AmbulanceStatus.AtScene => "Olay yerinde",
        AmbulanceStatus.ToHospital => "Hastaneye taşıyor",
        AmbulanceStatus.Returning => "İstasyona dönüyor",
        _ => status.ToString()
    };
}
