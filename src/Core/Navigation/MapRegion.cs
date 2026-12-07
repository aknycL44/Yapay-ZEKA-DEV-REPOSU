namespace SmartHospital.Core.Navigation;

/// <summary>
/// İstatistiklerde kullanılan sabit, dikdörtgen şehir bölgesi (metre cinsinden).
/// </summary>
public sealed class MapRegion
{
    public Guid RegionId { get; }
    public string Name { get; }
    public double MinXMetres { get; }
    public double MinYMetres { get; }
    public double MaxXMetres { get; }
    public double MaxYMetres { get; }

    public MapRegion(Guid regionId, string name, double minX, double minY, double maxX, double maxY)
    {
        if (regionId == Guid.Empty)
        {
            throw new ArgumentException("Bölge kimliği boş olamaz.", nameof(regionId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Bölge adı boş olamaz.", nameof(name));
        }

        if (!double.IsFinite(minX) || !double.IsFinite(minY) || !double.IsFinite(maxX) || !double.IsFinite(maxY)
            || minX >= maxX || minY >= maxY)
        {
            throw new ArgumentException("Bölge sınırları sonlu olmalı ve en küçük değer en büyükten küçük olmalıdır.");
        }

        RegionId = regionId;
        Name = name.Trim();
        MinXMetres = minX;
        MinYMetres = minY;
        MaxXMetres = maxX;
        MaxYMetres = maxY;
    }

    public bool Contains(MapPoint point) =>
        point.XMetres >= MinXMetres && point.XMetres < MaxXMetres &&
        point.YMetres >= MinYMetres && point.YMetres < MaxYMetres;

    public override string ToString() => Name;
}
