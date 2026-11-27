using System;

namespace SmartHospital.Core.Navigation;

public class MapPoint
{
    public double XMetres { get; }
    public double YMetres { get; }

    public MapPoint(double xMetres, double yMetres)
    {
        if (!double.IsFinite(xMetres))
        {
            throw new ArgumentOutOfRangeException(nameof(xMetres));
        }

        if (!double.IsFinite(yMetres))
        {
            throw new ArgumentOutOfRangeException(nameof(yMetres));
        }

        XMetres = xMetres;
        YMetres = yMetres;
    }
}