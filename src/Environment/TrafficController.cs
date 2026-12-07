using SmartHospital.Core.Navigation;

namespace SmartHospital.Environment;

/// <summary>
/// P2 dinamik trafik ve yol kapanması. Canlı durum değiştikçe yeni ve değişmez bir Graph üretilir:
/// kapalı kenarlar çıkarılır, yavaşlayan kenarların hızı çarpanla düşürülür.
/// Daha önce karşılaştırmada kullanılmış graf nesnesi bu işlemden etkilenmez (NAV-11).
/// </summary>
public sealed class TrafficController
{
    private Dictionary<Guid, EdgeCondition> conditions = new();
    private readonly object gate = new();
    private Graph currentGraph;
    private int version;

    public CityMap Map { get; }

    public TrafficController(CityMap map)
    {
        Map = map ?? throw new ArgumentNullException(nameof(map));
        currentGraph = map.BaseGraph;
    }

    public event EventHandler? Changed;

    /// <summary>Güncel canlı graf. Her değişiklikte yeni bir nesne olur.</summary>
    public Graph CurrentGraph
    {
        get
        {
            lock (gate)
            {
                return currentGraph;
            }
        }
    }

    public int Version
    {
        get
        {
            lock (gate)
            {
                return version;
            }
        }
    }

    public IReadOnlyCollection<EdgeCondition> Conditions
    {
        get
        {
            lock (gate)
            {
                return conditions.Values.ToArray();
            }
        }
    }

    /// <summary>Karşılaştırma için grafı ve ona ait trafik koşullarını birlikte yakalar.</summary>
    public (Graph Graph, IReadOnlyDictionary<Guid, EdgeCondition> Conditions) CaptureSnapshot()
    {
        lock (gate)
        {
            return (currentGraph, new System.Collections.ObjectModel.ReadOnlyDictionary<Guid, EdgeCondition>(
                new Dictionary<Guid, EdgeCondition>(conditions)));
        }
    }

    public EdgeCondition? ConditionOf(Guid edgeId)
    {
        lock (gate)
        {
            return conditions.GetValueOrDefault(edgeId);
        }
    }

    public bool IsClosed(Guid edgeId) => ConditionOf(edgeId)?.IsClosed == true;

    /// <summary>Bir sokağın bütün kenarlarına aynı durumu uygular.</summary>
    public void SetStreetCondition(Guid streetId, double speedFactor, bool closed)
    {
        Street street = Map.FindStreet(streetId) ?? throw new ArgumentException("Sokak bulunamadı.", nameof(streetId));
        lock (gate)
        {
            CommitConditions(next =>
            {
                foreach (Guid edgeId in street.EdgeIds)
                    Apply(next, new EdgeCondition(edgeId, speedFactor, closed));
            });
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Yalnız yoğunluğu değiştirir; her kenarın mevcut kapanmasını korur.</summary>
    public void SetStreetSpeedFactor(Guid streetId, double speedFactor)
    {
        Street street = Map.FindStreet(streetId) ?? throw new ArgumentException("Sokak bulunamadı.", nameof(streetId));
        lock (gate)
        {
            CommitConditions(next =>
            {
                foreach (Guid id in street.EdgeIds)
                    Apply(next, new EdgeCondition(id, speedFactor, next.GetValueOrDefault(id)?.IsClosed == true));
            });
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Tek bir yol parçasını (iki yönüyle birlikte) kapatır ya da açar.</summary>
    public void SetSegmentClosed(Guid edgeId, bool closed)
    {
        Edge edge = Map.BaseGraph.Edges.TryGetValue(edgeId, out Edge? found) ? found : throw new ArgumentException("Kenar bulunamadı.", nameof(edgeId));
        lock (gate)
        {
            CommitConditions(next =>
            {
                foreach (Edge item in Map.BaseGraph.Edges.Values.Where(e =>
                             (e.FromNodeId == edge.FromNodeId && e.ToNodeId == edge.ToNodeId) ||
                             (e.FromNodeId == edge.ToNodeId && e.ToNodeId == edge.FromNodeId)))
                {
                    double factor = next.GetValueOrDefault(item.EdgeId)?.SpeedFactor ?? 1;
                    Apply(next, new EdgeCondition(item.EdgeId, factor, closed));
                }
            });
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Rastgele birkaç sokakta yoğunluk oluşturur (kapanmalar korunur).</summary>
    public IReadOnlyList<Street> RandomizeCongestion(Random random, int streetCount)
    {
        ArgumentNullException.ThrowIfNull(random);
        Street[] chosen = Map.Streets.OrderBy(_ => random.Next()).Take(Math.Clamp(streetCount, 0, Map.Streets.Count)).ToArray();
        lock (gate)
        {
            CommitConditions(next =>
            {
                foreach (EdgeCondition condition in next.Values.Where(c => !c.IsClosed).ToArray())
                    next.Remove(condition.EdgeId);
                foreach (Street street in chosen)
                {
                    double factor = random.NextDouble() < 0.4 ? 0.25 : 0.5;
                    foreach (Guid edgeId in street.EdgeIds)
                        Apply(next, new EdgeCondition(edgeId, factor, next.GetValueOrDefault(edgeId)?.IsClosed == true));
                }
            });
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return chosen;
    }

    public void ClearAll()
    {
        lock (gate)
        {
            CommitConditions(next => next.Clear());
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static void Apply(Dictionary<Guid, EdgeCondition> next, EdgeCondition condition)
    {
        if (condition.IsNormal)
            next.Remove(condition.EdgeId);
        else
            next[condition.EdgeId] = condition;
    }

    // Önce aday koşulları ve grafı oluştur; hata olursa mevcut durum ve sürüm numarası değişmez.
    private void CommitConditions(Action<Dictionary<Guid, EdgeCondition>> mutate)
    {
        var next = new Dictionary<Guid, EdgeCondition>(conditions);
        mutate(next);
        Graph baseGraph = Map.BaseGraph;
        var edges = new List<Edge>();
        foreach (Edge edge in baseGraph.Edges.Values)
        {
            EdgeCondition? condition = next.GetValueOrDefault(edge.EdgeId);
            if (condition is null)
            {
                edges.Add(edge);
            }
            else if (!condition.IsClosed)
            {
                edges.Add(new Edge(edge.EdgeId, edge.FromNodeId, edge.ToNodeId, edge.LengthMetres,
                    edge.FreeFlowSpeedMetresPerSecond * condition.SpeedFactor));
            }
        }

        Graph candidate = next.Count == 0 ? baseGraph : new Graph(Guid.NewGuid(), baseGraph.Nodes.Values, edges);
        conditions = next;
        currentGraph = candidate;
        version++;
    }
}
