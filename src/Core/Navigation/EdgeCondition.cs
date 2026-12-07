namespace SmartHospital.Core.Navigation;

/// <summary>
/// P2 canlı trafik durumu: bir kenarın serbest akış hızına uygulanan çarpan ve kapanma bilgisi.
/// Edge'in kendisi değişmez; canlı graf bu durumlarla yeniden üretilir, eski karşılaştırma kopyası etkilenmez.
/// </summary>
public sealed class EdgeCondition
{
    public Guid EdgeId { get; }

    /// <summary>1 = serbest akış, 0.5 = yarı hız. (0, 1] aralığında olmalıdır.</summary>
    public double SpeedFactor { get; }

    public bool IsClosed { get; }

    public EdgeCondition(Guid edgeId, double speedFactor, bool isClosed)
    {
        if (edgeId == Guid.Empty)
        {
            throw new ArgumentException("Kenar kimliği boş olamaz.", nameof(edgeId));
        }

        if (!double.IsFinite(speedFactor) || speedFactor <= 0 || speedFactor > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(speedFactor), "Trafik hız çarpanı (0, 1] aralığında olmalıdır.");
        }

        EdgeId = edgeId;
        SpeedFactor = speedFactor;
        IsClosed = isClosed;
    }

    public bool IsNormal => !IsClosed && SpeedFactor >= 1;
}
