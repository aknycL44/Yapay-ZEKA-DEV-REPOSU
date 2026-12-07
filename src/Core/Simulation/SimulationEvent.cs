namespace SmartHospital.Core.Simulation;

/// <summary>
/// Basit olay günlüğü kaydı. Olaylardan sistemi yeniden kurma amacı taşımaz.
/// SimulationSeconds simülasyon saatini, RealTimeUtc gerçek kayıt zamanını gösterir.
/// </summary>
public sealed class SimulationEvent
{
    public double SimulationSeconds { get; }
    public DateTimeOffset RealTimeUtc { get; }
    public Guid? CaseId { get; }
    public Guid? AmbulanceId { get; }
    public string Message { get; }

    public SimulationEvent(double simulationSeconds, DateTimeOffset realTimeUtc, Guid? caseId, Guid? ambulanceId, string message)
    {
        if (!double.IsFinite(simulationSeconds) || simulationSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(simulationSeconds), "Simülasyon zamanı negatif olamaz.");
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Olay mesajı boş olamaz.", nameof(message));
        }

        SimulationSeconds = simulationSeconds;
        RealTimeUtc = realTimeUtc;
        CaseId = caseId;
        AmbulanceId = ambulanceId;
        Message = message.Trim();
    }

    public string ClockText => TimeSpan.FromSeconds(SimulationSeconds).ToString(@"hh\:mm\:ss");

    public override string ToString() => $"[{ClockText}] {Message}";
}
