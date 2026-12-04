using System.Collections.ObjectModel;
using SmartHospital.Core.Hospitals;

namespace SmartHospital.Core.GameTheory;

// Oyunun bir anki durumu: kalan kapasite, kabul edilen talepler, sira kimde, kokten kac hamle uzakta.
// Degismez (immutable): hamle uygulamak yeni bir durum nesnesi uretir, eskisini bozmaz.
public class ResourceGameState
{
    public ResourceRequirement RemainingCapacity { get; }
    public IReadOnlyList<Guid> AcceptedRequestIds { get; }
    public GamePlayer CurrentPlayer { get; }
    public int Depth { get; }

    public ResourceGameState(
        ResourceRequirement remainingCapacity,
        IEnumerable<Guid> acceptedRequestIds,
        GamePlayer currentPlayer,
        int depth)
    {
        ArgumentNullException.ThrowIfNull(remainingCapacity);
        ArgumentNullException.ThrowIfNull(acceptedRequestIds);

        if (!Enum.IsDefined(typeof(GamePlayer), currentPlayer))
        {
            throw new ArgumentOutOfRangeException(nameof(currentPlayer), "Tanımsız oyuncu.");
        }

        if (depth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(depth), "Derinlik negatif olamaz.");
        }

        var accepted = new List<Guid>();
        var seen = new HashSet<Guid>();

        foreach (var id in acceptedRequestIds)
        {
            if (id == Guid.Empty || !seen.Add(id))
            {
                throw new ArgumentException("Kabul edilen talepler boş veya tekrarlı olamaz.", nameof(acceptedRequestIds));
            }

            accepted.Add(id);
        }

        RemainingCapacity = remainingCapacity;
        AcceptedRequestIds = new ReadOnlyCollection<Guid>(accepted);
        CurrentPlayer = currentPlayer;
        Depth = depth;
    }

    // Senaryonun baslangic durumu (kok dugum).
    public static ResourceGameState Initial(GameScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        return new ResourceGameState(scenario.InitialCapacity, Array.Empty<Guid>(), scenario.FirstPlayer, 0);
    }

    public bool IsAccepted(Guid requestId) => AcceptedRequestIds.Contains(requestId);
}
