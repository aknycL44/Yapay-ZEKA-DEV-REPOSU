namespace SmartHospital.Core.Navigation;

/// <summary>
/// Risk alanının nereden geldiği. Kullanıcının çizdiği alan ile öğrenilmiş alan birbirine karışmaz.
/// </summary>
public enum RiskZoneSource
{
    UserDefined = 0,
    Learned = 1
}

/// <summary>
/// Haritada boyanan risk alanı. Kullanıcı alanı dikdörtgen geometri taşır;
/// öğrenilmiş alanlar ise bağlı sokak kümesini (StreetIds) vurgular.
/// </summary>
public sealed class RiskZone
{
    public Guid ZoneId { get; }
    public string Name { get; }
    public RiskZoneSource Source { get; }
    public MapPoint? Corner1 { get; }
    public MapPoint? Corner2 { get; }
    public IReadOnlyList<Guid> StreetIds { get; }
    public DateTimeOffset CreatedAtUtc { get; }

    public RiskZone(
        Guid zoneId,
        string name,
        RiskZoneSource source,
        MapPoint? corner1,
        MapPoint? corner2,
        IEnumerable<Guid>? streetIds,
        DateTimeOffset createdAtUtc)
    {
        if (zoneId == Guid.Empty)
        {
            throw new ArgumentException("Risk alanı kimliği boş olamaz.", nameof(zoneId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Risk alanı adı boş olamaz.", nameof(name));
        }

        if (!Enum.IsDefined(source))
        {
            throw new ArgumentOutOfRangeException(nameof(source), "Tanımsız risk alanı kaynağı.");
        }

        Guid[] streets = streetIds?.Distinct().ToArray() ?? [];
        bool hasRectangle = corner1 is not null && corner2 is not null;
        if (!hasRectangle && streets.Length == 0)
        {
            throw new ArgumentException("Risk alanı ya dikdörtgen ya da en az bir sokak içermelidir.");
        }

        if (hasRectangle && (corner1!.XMetres == corner2!.XMetres || corner1.YMetres == corner2.YMetres))
        {
            throw new ArgumentException("Risk alanı dikdörtgeninin alanı sıfır olamaz.");
        }

        ZoneId = zoneId;
        Name = name.Trim();
        Source = source;
        Corner1 = corner1;
        Corner2 = corner2;
        StreetIds = Array.AsReadOnly(streets);
        CreatedAtUtc = createdAtUtc;
    }

    public bool Contains(MapPoint point)
    {
        if (Corner1 is null || Corner2 is null)
        {
            return false;
        }

        double minX = Math.Min(Corner1.XMetres, Corner2.XMetres);
        double maxX = Math.Max(Corner1.XMetres, Corner2.XMetres);
        double minY = Math.Min(Corner1.YMetres, Corner2.YMetres);
        double maxY = Math.Max(Corner1.YMetres, Corner2.YMetres);
        return point.XMetres >= minX && point.XMetres <= maxX && point.YMetres >= minY && point.YMetres <= maxY;
    }
}
