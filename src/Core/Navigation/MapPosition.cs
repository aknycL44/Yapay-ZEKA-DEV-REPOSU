namespace SmartHospital.Core.Navigation;

/// <summary>
/// Aracın harita üzerindeki konumu: ya bir düğümde ya da bir kenarın belli bir oranında.
/// </summary>
public sealed class MapPosition
{
    public Guid NodeId { get; }
    public Guid? EdgeId { get; }
    public double Progress { get; }

    private MapPosition(Guid nodeId, Guid? edgeId, double progress)
    {
        NodeId = nodeId;
        EdgeId = edgeId;
        Progress = progress;
    }

    public static MapPosition AtNode(Guid nodeId)
    {
        if (nodeId == Guid.Empty)
        {
            throw new ArgumentException("Düğüm kimliği boş olamaz.", nameof(nodeId));
        }

        return new MapPosition(nodeId, null, 0);
    }

    /// <param name="fromNodeId">Kenarın başlangıç düğümü.</param>
    /// <param name="edgeId">Üzerinde bulunulan kenar.</param>
    /// <param name="progress">0 ile 1 arasında ilerleme oranı.</param>
    public static MapPosition OnEdge(Guid fromNodeId, Guid edgeId, double progress)
    {
        if (fromNodeId == Guid.Empty || edgeId == Guid.Empty)
        {
            throw new ArgumentException("Düğüm ve kenar kimliği boş olamaz.");
        }

        if (!double.IsFinite(progress) || progress < 0 || progress > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), "İlerleme 0 ile 1 arasında olmalıdır.");
        }

        return new MapPosition(fromNodeId, edgeId, progress);
    }

    public bool IsOnEdge => EdgeId.HasValue;
}
