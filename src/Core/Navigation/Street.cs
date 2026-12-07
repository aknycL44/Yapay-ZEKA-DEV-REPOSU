namespace SmartHospital.Core.Navigation;

/// <summary>
/// İsimlendirilmiş sokak. Bir sokak, haritadaki bir veya daha fazla yönlü kenardan oluşur.
/// Edge modeline dokunmadan kenar → sokak eşlemesi bu sınıf üzerinden kurulur.
/// </summary>
public sealed class Street
{
    public Guid StreetId { get; }
    public string Name { get; }
    public double SpeedLimitMetresPerSecond { get; }
    public bool IsOneWay { get; }
    public IReadOnlyList<Guid> EdgeIds { get; }

    public Street(Guid streetId, string name, double speedLimitMetresPerSecond, bool isOneWay, IEnumerable<Guid> edgeIds)
    {
        if (streetId == Guid.Empty)
        {
            throw new ArgumentException("Sokak kimliği boş olamaz.", nameof(streetId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Sokak adı boş olamaz.", nameof(name));
        }

        if (!double.IsFinite(speedLimitMetresPerSecond) || speedLimitMetresPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(speedLimitMetresPerSecond), "Hız sınırı sonlu ve pozitif olmalıdır.");
        }

        ArgumentNullException.ThrowIfNull(edgeIds);
        Guid[] ids = edgeIds.ToArray();
        if (ids.Length == 0)
        {
            throw new ArgumentException("Sokak en az bir kenar içermelidir.", nameof(edgeIds));
        }

        if (ids.Any(id => id == Guid.Empty) || ids.Distinct().Count() != ids.Length)
        {
            throw new ArgumentException("Sokak kenar kimlikleri boş veya tekrarlı olamaz.", nameof(edgeIds));
        }

        StreetId = streetId;
        Name = name.Trim();
        SpeedLimitMetresPerSecond = speedLimitMetresPerSecond;
        IsOneWay = isOneWay;
        EdgeIds = Array.AsReadOnly(ids);
    }

    public override string ToString() => Name;
}
