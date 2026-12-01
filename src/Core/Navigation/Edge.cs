using System;

namespace SmartHospital.Core.Navigation;

public class Edge
{
    public Guid EdgeId { get; }
    public Guid FromNodeId { get; }
    public Guid ToNodeId { get; }
    public double LengthMetres { get; }
    public double FreeFlowSpeedMetresPerSecond { get; }

    public double FreeFlowDurationSeconds => LengthMetres / FreeFlowSpeedMetresPerSecond;

    public Edge(
        Guid edgeId,
        Guid fromNodeId,
        Guid toNodeId,
        double lengthMetres,
        double freeFlowSpeedMetresPerSecond)
    {
        if (edgeId == Guid.Empty)
        {
            throw new ArgumentException("Kenar kimliği (EdgeId) boş olamaz.", nameof(edgeId));
        }

        if (fromNodeId == Guid.Empty)
        {
            throw new ArgumentException("Başlangıç düğüm kimliği boş olamaz.", nameof(fromNodeId));
        }

        if (toNodeId == Guid.Empty)
        {
            throw new ArgumentException("Bitiş düğüm kimliği boş olamaz.", nameof(toNodeId));
        }

        if (fromNodeId == toNodeId)
        {
            throw new ArgumentException("Bir kenar aynı düğüme geri dönemez.", nameof(toNodeId));
        }

        if (!double.IsFinite(lengthMetres) || lengthMetres <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lengthMetres), "Yol uzunluğu sonlu ve pozitif olmalıdır.");
        }

        if (!double.IsFinite(freeFlowSpeedMetresPerSecond) || freeFlowSpeedMetresPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(freeFlowSpeedMetresPerSecond), "Hız sonlu ve pozitif olmalıdır.");
        }

        double duration = lengthMetres / freeFlowSpeedMetresPerSecond;
        if (!double.IsFinite(duration))
        {
            throw new ArgumentOutOfRangeException(nameof(freeFlowSpeedMetresPerSecond), "Türetilen serbest akış süresi sonlu olmalıdır.");
        }

        EdgeId = edgeId;
        FromNodeId = fromNodeId;
        ToNodeId = toNodeId;
        LengthMetres = lengthMetres;
        FreeFlowSpeedMetresPerSecond = freeFlowSpeedMetresPerSecond;
    }
}