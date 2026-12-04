namespace SmartHospital.Core.Hospitals;

// Bir kaynak talebi: kimin talebi, neye ihtiyaci var,
// kabul edilirse ne kazandirir (Benefit), ertelenirse ne kaybettirir (DelayPenalty).
public class ResourceRequest
{
    public Guid RequestId { get; }
    public RequestSide Side { get; }
    public Guid? CaseId { get; }          // Planli talepte hasta vakasi zorunlu degil
    public string Label { get; }          // Ekranda/testte okunabilir ad, ornek "Acil-1"
    public ResourceRequirement Need { get; }
    public double Benefit { get; }
    public double DelayPenalty { get; }

    public ResourceRequest(
        Guid requestId,
        RequestSide side,
        Guid? caseId,
        string label,
        ResourceRequirement need,
        double benefit,
        double delayPenalty)
    {
        if (requestId == Guid.Empty)
        {
            throw new ArgumentException("Talep kimliği boş olamaz.", nameof(requestId));
        }

        if (!Enum.IsDefined(typeof(RequestSide), side))
        {
            throw new ArgumentOutOfRangeException(nameof(side), "Tanımsız talep tarafı.");
        }

        if (caseId.HasValue && caseId.Value == Guid.Empty)
        {
            throw new ArgumentException("Vaka kimliği verilmişse Guid.Empty olamaz.", nameof(caseId));
        }

        if (string.IsNullOrWhiteSpace(label))
        {
            throw new ArgumentException("Talep adı boş olamaz.", nameof(label));
        }

        ArgumentNullException.ThrowIfNull(need);

        if (need.IsEmpty)
        {
            throw new ArgumentException("Talep en az bir kaynak istemelidir.", nameof(need));
        }

        if (!double.IsFinite(benefit) || benefit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(benefit), "Yarar sonlu ve negatif olmayan bir değer olmalıdır.");
        }

        if (!double.IsFinite(delayPenalty) || delayPenalty < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(delayPenalty), "Erteleme cezası sonlu ve negatif olmayan bir değer olmalıdır.");
        }

        RequestId = requestId;
        Side = side;
        CaseId = caseId;
        Label = label.Trim();
        Need = need;
        Benefit = benefit;
        DelayPenalty = delayPenalty;
    }

    public override string ToString() => Label;
}
