using System.Collections.ObjectModel;
using SmartHospital.Core.Hospitals;

namespace SmartHospital.Core.GameTheory;

// Oyunun sabit girdisi: baslangic kapasitesi, talepler, derinlik siniri ve ilk oyuncu.
// Minimax ve Alfa-Beta ayni senaryoyu (ayni ScenarioId) kullanir.
public class GameScenario
{
    public Guid ScenarioId { get; }
    public ResourceRequirement InitialCapacity { get; }
    public IReadOnlyList<ResourceRequest> Requests { get; }  // Sira onemli: hamleler bu sirayla denenir
    public int DepthLimit { get; }
    public GamePlayer FirstPlayer { get; }

    public GameScenario(
        Guid scenarioId,
        ResourceRequirement initialCapacity,
        IEnumerable<ResourceRequest> requests,
        int depthLimit,
        GamePlayer firstPlayer = GamePlayer.Max)
    {
        if (scenarioId == Guid.Empty)
        {
            throw new ArgumentException("Senaryo kimliği boş olamaz.", nameof(scenarioId));
        }

        ArgumentNullException.ThrowIfNull(initialCapacity);
        ArgumentNullException.ThrowIfNull(requests);

        if (depthLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(depthLimit), "Derinlik sınırı en az 1 olmalıdır.");
        }

        if (!Enum.IsDefined(typeof(GamePlayer), firstPlayer))
        {
            throw new ArgumentOutOfRangeException(nameof(firstPlayer), "Tanımsız oyuncu.");
        }

        var list = new List<ResourceRequest>();
        var seenIds = new HashSet<Guid>();

        foreach (var request in requests)
        {
            if (request is null)
            {
                throw new ArgumentException("Talep listesinde boş eleman olamaz.", nameof(requests));
            }

            if (!seenIds.Add(request.RequestId))
            {
                throw new ArgumentException($"Aynı talep kimliği iki kez verilmiş: {request.RequestId}", nameof(requests));
            }

            list.Add(request);
        }

        if (list.Count == 0)
        {
            throw new ArgumentException("Senaryoda en az bir talep olmalıdır.", nameof(requests));
        }

        ScenarioId = scenarioId;
        InitialCapacity = initialCapacity;
        Requests = new ReadOnlyCollection<ResourceRequest>(list);
        DepthLimit = depthLimit;
        FirstPlayer = firstPlayer;
    }

    public ResourceRequest GetRequest(Guid requestId)
    {
        foreach (var request in Requests)
        {
            if (request.RequestId == requestId)
            {
                return request;
            }
        }

        throw new KeyNotFoundException($"Senaryoda olmayan talep: {requestId}");
    }

    // Hangi oyuncu hangi taraftaki talepleri secer?
    public static RequestSide SideOf(GamePlayer player) =>
        player == GamePlayer.Max ? RequestSide.Emergency : RequestSide.Planned;
}
