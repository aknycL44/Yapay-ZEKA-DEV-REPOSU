using SmartHospital.Core.Navigation;

namespace SmartHospital.Environment;

/// <summary>
/// Statik şehir: temel graf, isimlendirilmiş sokaklar ve bölgeler.
/// Temel graf hiçbir zaman değiştirilmez; trafik ve kapanmalar TrafficController ile yeni bir canlı graf olarak üretilir.
/// </summary>
public sealed class CityMap
{
    private readonly Dictionary<Guid, Street> streetByEdge;
    private readonly Dictionary<string, Guid> nodeKeys;
    private readonly Dictionary<string, Guid> regionKeys;
    private readonly Dictionary<Guid, IReadOnlyList<Street>> streetsAtNode;
    private readonly Dictionary<Guid, IReadOnlyList<Guid>> neighbourStreets;

    public string Name { get; }
    public Graph BaseGraph { get; }
    public IReadOnlyList<Street> Streets { get; }
    public IReadOnlyList<MapRegion> Regions { get; }

    /// <summary>Haritadaki en yüksek serbest akış hızı; süre tabanlı A*/Greedy için güvenli üst sınır.</summary>
    public double MaximumSpeedMetresPerSecond { get; }

    public CityMap(string name, Graph baseGraph, IEnumerable<Street> streets, IEnumerable<MapRegion> regions,
        IReadOnlyDictionary<string, Guid> nodeKeys, IReadOnlyDictionary<string, Guid> regionKeys)
    {
        Name = string.IsNullOrWhiteSpace(name) ? "Şehir haritası" : name.Trim();
        BaseGraph = baseGraph ?? throw new ArgumentNullException(nameof(baseGraph));
        Streets = streets.ToArray();
        Regions = regions.ToArray();
        this.nodeKeys = new Dictionary<string, Guid>(nodeKeys, StringComparer.OrdinalIgnoreCase);
        this.regionKeys = new Dictionary<string, Guid>(regionKeys, StringComparer.OrdinalIgnoreCase);

        streetByEdge = new Dictionary<Guid, Street>();
        foreach (Street street in Streets)
        {
            foreach (Guid edgeId in street.EdgeIds)
            {
                if (!baseGraph.Edges.ContainsKey(edgeId))
                {
                    throw new ArgumentException($"{street.Name} sokağı grafta olmayan bir kenara başvuruyor.");
                }

                if (!streetByEdge.TryAdd(edgeId, street))
                {
                    throw new ArgumentException($"Bir kenar birden fazla sokağa atanamaz ({street.Name}).");
                }
            }
        }

        Guid[] unnamed = baseGraph.Edges.Keys.Where(id => !streetByEdge.ContainsKey(id)).ToArray();
        if (unnamed.Length > 0)
        {
            throw new ArgumentException($"Haritada sokağa bağlı olmayan {unnamed.Length} kenar var.");
        }

        streetsAtNode = Streets
            .SelectMany(street => street.EdgeIds.SelectMany(id => new[] { baseGraph.Edges[id].FromNodeId, baseGraph.Edges[id].ToNodeId })
                .Distinct().Select(nodeId => (nodeId, street)))
            .GroupBy(pair => pair.nodeId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Street>)group.Select(pair => pair.street).Distinct().ToArray());

        // Fiziksel komşuluk: ortak bir kavşağı paylaşan sokaklar. Geçici kapanmalar bunu değiştirmez.
        neighbourStreets = Streets.ToDictionary(
            street => street.StreetId,
            street => (IReadOnlyList<Guid>)NodesOf(street)
                .SelectMany(nodeId => streetsAtNode[nodeId])
                .Select(other => other.StreetId)
                .Where(id => id != street.StreetId)
                .Distinct()
                .ToArray());

        MaximumSpeedMetresPerSecond = baseGraph.Edges.Values.Max(edge => edge.FreeFlowSpeedMetresPerSecond);
    }

    public Street StreetOfEdge(Guid edgeId) =>
        streetByEdge.TryGetValue(edgeId, out Street? street) ? street : throw new KeyNotFoundException("Kenarın sokağı bulunamadı.");

    public Street? FindStreet(Guid streetId) => Streets.FirstOrDefault(street => street.StreetId == streetId);

    public IReadOnlyList<Street> StreetsAt(Guid nodeId) =>
        streetsAtNode.TryGetValue(nodeId, out IReadOnlyList<Street>? list) ? list : [];

    public IReadOnlyList<Guid> NeighbourStreetIds(Guid streetId) =>
        neighbourStreets.TryGetValue(streetId, out IReadOnlyList<Guid>? list) ? list : [];

    public IEnumerable<Guid> NodesOf(Street street) =>
        street.EdgeIds.SelectMany(id => new[] { BaseGraph.Edges[id].FromNodeId, BaseGraph.Edges[id].ToNodeId }).Distinct();

    public Guid NodeByKey(string key) =>
        nodeKeys.TryGetValue(key, out Guid id) ? id : throw new KeyNotFoundException($"Harita düğümü bulunamadı: {key}");

    public Guid? RegionByKey(string? key) =>
        key is not null && regionKeys.TryGetValue(key, out Guid id) ? id : null;

    public MapRegion? RegionOf(MapPoint point) => Regions.FirstOrDefault(region => region.Contains(point));

    /// <summary>Sokağın orta noktasının bulunduğu bölge.</summary>
    public MapRegion? RegionOfStreet(Street street)
    {
        MapPoint[] points = NodesOf(street).Select(id => BaseGraph.Nodes[id].Position).ToArray();
        var centre = new MapPoint(points.Average(p => p.XMetres), points.Average(p => p.YMetres));
        return RegionOf(centre);
    }

    /// <summary>Verilen noktaya en yakın kenarı ve o kenarın en yakın ucunu döndürür (kullanıcı tıklaması için).</summary>
    public (Edge Edge, Guid NearestNodeId, double DistanceMetres) NearestEdge(MapPoint point)
    {
        Edge? best = null;
        double bestDistance = double.MaxValue;
        foreach (Edge edge in BaseGraph.Edges.Values)
        {
            double distance = DistanceToSegment(point, BaseGraph.Nodes[edge.FromNodeId].Position, BaseGraph.Nodes[edge.ToNodeId].Position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = edge;
            }
        }

        if (best is null)
        {
            throw new InvalidOperationException("Haritada kenar yok.");
        }

        MapPoint from = BaseGraph.Nodes[best.FromNodeId].Position;
        MapPoint to = BaseGraph.Nodes[best.ToNodeId].Position;
        Guid nearestNode = Distance(point, from) <= Distance(point, to) ? best.FromNodeId : best.ToNodeId;
        return (best, nearestNode, bestDistance);
    }

    private static double Distance(MapPoint a, MapPoint b) =>
        Math.Sqrt(Math.Pow(a.XMetres - b.XMetres, 2) + Math.Pow(a.YMetres - b.YMetres, 2));

    private static double DistanceToSegment(MapPoint p, MapPoint a, MapPoint b)
    {
        double dx = b.XMetres - a.XMetres;
        double dy = b.YMetres - a.YMetres;
        double lengthSquared = dx * dx + dy * dy;
        double t = lengthSquared == 0 ? 0 : ((p.XMetres - a.XMetres) * dx + (p.YMetres - a.YMetres) * dy) / lengthSquared;
        t = Math.Clamp(t, 0, 1);
        return Distance(p, new MapPoint(a.XMetres + t * dx, a.YMetres + t * dy));
    }
}
