namespace SmartHospital.Core.Hospitals;

/// <summary>
/// Hastanenin sabit tanımı: giriş düğümü, uzmanlıklar, donanım ve toplam kapasite.
/// Kullanılabilir kapasite ayrı bir sayaç olarak tutulmaz; toplamdan hizmet dışı ve etkin
/// rezervasyonlar çıkarılarak hesaplanır (Simulation.ResourceLedger).
/// </summary>
public sealed class Hospital
{
    public Guid HospitalId { get; }
    public string Name { get; }
    public Guid EntranceNodeId { get; }
    public IReadOnlyList<string> Specialties { get; }
    public IReadOnlyList<string> Equipment { get; }
    public HospitalResource TotalCapacity { get; }
    public HospitalResource OutOfService { get; }

    public Hospital(
        Guid hospitalId,
        string name,
        Guid entranceNodeId,
        IEnumerable<string> specialties,
        IEnumerable<string> equipment,
        HospitalResource totalCapacity,
        HospitalResource? outOfService = null)
    {
        if (hospitalId == Guid.Empty || entranceNodeId == Guid.Empty)
        {
            throw new ArgumentException("Hastane ve giriş düğümü kimliği boş olamaz.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Hastane adı boş olamaz.", nameof(name));
        }

        ArgumentNullException.ThrowIfNull(totalCapacity);
        outOfService ??= HospitalResource.None;
        if (!totalCapacity.CanCover(outOfService))
        {
            throw new ArgumentException("Hizmet dışı kaynak toplam kapasiteyi aşamaz.", nameof(outOfService));
        }

        HospitalId = hospitalId;
        Name = name.Trim();
        EntranceNodeId = entranceNodeId;
        Specialties = Clean(specialties);
        Equipment = Clean(equipment);
        TotalCapacity = totalCapacity;
        OutOfService = outOfService;
    }

    public bool HasSpecialty(string specialty) => Specialties.Contains(specialty, StringComparer.OrdinalIgnoreCase);

    public bool HasEquipment(IEnumerable<string> equipment) =>
        equipment.All(item => Equipment.Contains(item, StringComparer.OrdinalIgnoreCase));

    private static IReadOnlyList<string> Clean(IEnumerable<string>? values) =>
        (values ?? []).Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public override string ToString() => Name;
}
