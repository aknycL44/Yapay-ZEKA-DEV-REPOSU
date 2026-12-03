using System;
using System.Collections.Generic;
using System.Text;

namespace SmartHospital.Core.Search;
//Rotadaki yol parcalarini tasir
//TODO: sokak bilgileri eklencek
public class RouteSegment
{
    public int Order { get; }
    public Guid EdgeId { get; }
    public Guid FromNodeId { get; }
    public Guid ToNodeId { get; }
    public double LengthMetres { get; }
    public double DurationSeconds { get; }
    public double StepCost { get; }

    public RouteSegment(
        int order,
        Guid edgeId,
        Guid fromNodeId,
        Guid toNodeId,
        double lengthMetres,
        double durationSeconds,
        double stepCost)
    {
        if (order < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(order), "Rota sırası 1 veya daha büyük olmalıdır.");
        }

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
            throw new ArgumentException("Bir rota parçası aynı düğüme dönemez.", nameof(toNodeId));
        }

        if (!double.IsFinite(lengthMetres) || lengthMetres <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lengthMetres), "Mesafe sonlu ve pozitif olmalıdır.");
        }

        if (!double.IsFinite(durationSeconds) || durationSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "Süre sonlu ve pozitif olmalıdır.");
        }

        if (!double.IsFinite(stepCost) || stepCost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stepCost), "Adım maliyeti sonlu ve pozitif olmalıdır.");
        }

        Order = order;
        EdgeId = edgeId;
        FromNodeId = fromNodeId;
        ToNodeId = toNodeId;
        LengthMetres = lengthMetres;
        DurationSeconds = durationSeconds;
        StepCost = stepCost;
    }
}
