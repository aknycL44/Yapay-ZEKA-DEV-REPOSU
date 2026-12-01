using System;

namespace SmartHospital.Core.Navigation;

public class Node
{
    public Guid NodeId { get; }
    public string Name { get; }
    public NodeKind Kind { get; }
    public MapPoint Position { get; }

    public Node(Guid nodeId, string name, NodeKind kind, MapPoint position)
    {
        if (nodeId == Guid.Empty)
        {
            throw new ArgumentException("Düğüm kimliği (NodeId) boş olamaz.", nameof(nodeId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Düğüm adı boş veya yalnızca boşluk olamaz.", nameof(name));
        }

        if (!Enum.IsDefined(typeof(NodeKind), kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), "Tanımsız NodeKind değeri.");
        }

        Position = position ?? throw new ArgumentNullException(nameof(position));
        NodeId = nodeId;
        Name = name.Trim();
        Kind = kind;
    }
}