namespace SmartHospital.Core.GameTheory;

// Bir hamle: oyuncu kendi taraftaki bir talebi kabul ettirir
// ya da kabul edebilecegi talep yoksa "pas" gecer (RequestId = null).
public class ResourceGameMove
{
    public GamePlayer Player { get; }
    public Guid? RequestId { get; }
    public string Label { get; }

    public bool IsPass => RequestId is null;

    private ResourceGameMove(GamePlayer player, Guid? requestId, string label)
    {
        if (!Enum.IsDefined(typeof(GamePlayer), player))
        {
            throw new ArgumentOutOfRangeException(nameof(player), "Tanımsız oyuncu.");
        }

        if (requestId.HasValue && requestId.Value == Guid.Empty)
        {
            throw new ArgumentException("Talep kimliği Guid.Empty olamaz.", nameof(requestId));
        }

        Player = player;
        RequestId = requestId;
        Label = label;
    }

    public static ResourceGameMove Accept(GamePlayer player, Guid requestId, string label) =>
        new(player, requestId, label);

    public static ResourceGameMove Pass(GamePlayer player) =>
        new(player, null, "Pas");

    public override string ToString() => $"{Player}: {Label}";
}
