using System;
using System.Collections.Generic;
using System.Text;

namespace SmartHospital.Core.Search;
//Rol4 Greedy ve A* kodu ekleyecek.
//OPEN ve CLOSED listeleri dugum kaydi
public class SearchEntry
{
    public Guid NodeId { get; }
    public Guid? ParentNodeId { get; }
    public Guid? IncomingEdgeId { get; }
    public double G { get; }
    public double? H { get; }
    public double? F { get; }

    public SearchEntry(
        Guid nodeId,
        Guid? parentNodeId,
        Guid? incomingEdgeId,
        double g,
        double? h = null,
        double? f = null)
    {
        if (nodeId == Guid.Empty)
        {
            throw new ArgumentException("Dugum kimligi (NodeId) boş olamaz.", nameof(nodeId));
        }

        if (parentNodeId.HasValue && parentNodeId.Value == Guid.Empty)
        {
            throw new ArgumentException("Ebeveyn dugum kimligi Guid.Empty olamaz.", nameof(parentNodeId));
        }

        if (incomingEdgeId.HasValue && incomingEdgeId.Value == Guid.Empty)
        {
            throw new ArgumentException("Gelen kenar kimligi Guid.Empty olamaz.", nameof(incomingEdgeId));
        } //Grafta dugum arası paralel kenar olabilir. Geri cizmek icin var.

        if (!double.IsFinite(g) || g < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(g), "g maliyeti sonlu ve negatif olmayan bir deger olmalidir.");
        }

        if (h.HasValue && (!double.IsFinite(h.Value) || h.Value < 0))
        {
            throw new ArgumentOutOfRangeException(nameof(h), "h degeri sonlu ve negatif olmayan bir deger olmalidir.");
        }

        if (f.HasValue && (!double.IsFinite(f.Value) || f.Value < 0))
        {
            throw new ArgumentOutOfRangeException(nameof(f), "f degeri sonlu ve negatif olmayan bir deger olmalidir.");
        }

        NodeId = nodeId;
        ParentNodeId = parentNodeId;
        IncomingEdgeId = incomingEdgeId;
        G = g;
        H = h;
        F = f;
    }
}
