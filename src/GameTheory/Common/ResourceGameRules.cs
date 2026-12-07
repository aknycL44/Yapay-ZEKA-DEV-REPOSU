using SmartHospital.Core.GameTheory;
using SmartHospital.Core.Hospitals;

namespace SmartHospital.GameTheory.Common;

// Oyunun kurallari. Minimax ve Alfa-Beta ayni kurallari kullanir.
//  - Sira kimdeyse, kendi tarafindaki henuz kabul edilmemis VE kalan kapasiteye sigan talepleri secebilir.
//  - Kendi tarafinda sigan talep yoksa ama rakibin varsa: tek hamlesi "Pas".
//  - Iki tarafin da sigan talebi yoksa oyun biter (terminal durum).
public static class ResourceGameRules
{
    public static IReadOnlyList<ResourceGameMove> GetLegalMoves(GameScenario scenario, ResourceGameState state)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(state);

        var player = state.CurrentPlayer;
        var moves = new List<ResourceGameMove>();

        // Senaryodaki sirayla denenir; boylece hamle sirasi her calistirmada ayni olur.
        foreach (var request in scenario.Requests)
        {
            if (request.Side == GameScenario.SideOf(player) && IsFeasible(request, state))
            {
                moves.Add(ResourceGameMove.Accept(player, request.RequestId, request.Label));
            }
        }

        if (moves.Count == 0 && HasFeasibleRequest(scenario, state, Opponent(player)))
        {
            moves.Add(ResourceGameMove.Pass(player));
        }

        return moves;
    }

    public static bool IsTerminal(GameScenario scenario, ResourceGameState state) =>
        GetLegalMoves(scenario, state).Count == 0;

    public static ResourceGameState Apply(GameScenario scenario, ResourceGameState state, ResourceGameMove move)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(move);

        if (move.Player != state.CurrentPlayer)
        {
            throw new InvalidOperationException("Sırası olmayan oyuncu hamle yapamaz.");
        }

        // Pas yalnızca yasal hamle listesinde bulunduğunda uygulanabilir.
        // Doğrudan Apply çağrısı da ağaç kurulumuyla aynı kurallara uyar.
        if (move.IsPass && !GetLegalMoves(scenario, state).Any(legal => legal.IsPass))
        {
            throw new InvalidOperationException("Geçerli kabul hamlesi varken veya oyun bitmişken pas geçilemez.");
        }

        var capacity = state.RemainingCapacity;
        var accepted = new List<Guid>(state.AcceptedRequestIds);

        if (!move.IsPass)
        {
            var request = scenario.GetRequest(move.RequestId!.Value);

            if (request.Side != GameScenario.SideOf(move.Player))
            {
                throw new InvalidOperationException("Oyuncu rakibin talebini seçemez.");
            }

            if (!IsFeasible(request, state))
            {
                throw new InvalidOperationException("Talep zaten kabul edilmiş ya da kapasiteye sığmıyor.");
            }

            capacity = capacity.Subtract(request.Need);   // Kapasite burada azalir; asilirsa hata firlatir
            accepted.Add(request.RequestId);
        }

        return new ResourceGameState(capacity, accepted, Opponent(state.CurrentPlayer), state.Depth + 1);
    }

    // Degerlendirme (fayda) fonksiyonu, MAX'in bakis acisindan:
    //   acil net puan    = kabul edilen acillerin Benefit toplami  - kabul edilmeyen acillerin DelayPenalty toplami
    //   planli net puan  = kabul edilen planlilarin Benefit toplami - kabul edilmeyen planlilarin DelayPenalty toplami
    //   fayda = acil net puan - planli net puan   (MIN'in faydasi bunun negatifi -> sifir toplamli)
    // Derinlik sinirinda kalan talepler o an icin "ertelenmis" sayilir; oyun sonunda da ayni formul kullanilir.
    public static double Evaluate(GameScenario scenario, ResourceGameState state)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(state);

        double emergencyNet = 0;
        double plannedNet = 0;

        foreach (var request in scenario.Requests)
        {
            double score = state.IsAccepted(request.RequestId) ? request.Benefit : -request.DelayPenalty;

            if (request.Side == RequestSide.Emergency)
            {
                emergencyNet += score;
            }
            else
            {
                plannedNet += score;
            }
        }

        return emergencyNet - plannedNet;
    }

    public static GamePlayer Opponent(GamePlayer player) =>
        player == GamePlayer.Max ? GamePlayer.Min : GamePlayer.Max;

    private static bool IsFeasible(ResourceRequest request, ResourceGameState state) =>
        !state.IsAccepted(request.RequestId) && state.RemainingCapacity.CanCover(request.Need);

    private static bool HasFeasibleRequest(GameScenario scenario, ResourceGameState state, GamePlayer player)
    {
        foreach (var request in scenario.Requests)
        {
            if (request.Side == GameScenario.SideOf(player) && IsFeasible(request, state))
            {
                return true;
            }
        }

        return false;
    }
}
