using SmartHospital.Core.GameTheory;

namespace SmartHospital.GameTheory.Common;

// Bir kez hazirlanan, derinligi sinirli oyun agaci.
// Minimax ve Alfa-Beta ayni GameTree nesnesi (ayni GameTreeId) uzerinde calisir;
// agaci kurma suresi algoritmalarin calisma suresine katilmaz.
public class GameTree
{
    public Guid GameTreeId { get; }
    public GameScenario Scenario { get; }
    public GameTreeNode Root { get; }
    public int TotalNodeCount { get; }

    private GameTree(Guid gameTreeId, GameScenario scenario, GameTreeNode root)
    {
        GameTreeId = gameTreeId;
        Scenario = scenario;
        Root = root;
        TotalNodeCount = root.CountSubtreeNodes();
    }

    public static GameTree Build(GameScenario scenario, Guid? gameTreeId = null)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        if (gameTreeId.HasValue && gameTreeId.Value == Guid.Empty)
        {
            throw new ArgumentException("Oyun ağacı kimliği Guid.Empty olamaz.", nameof(gameTreeId));
        }

        var root = new GameTreeNode(ResourceGameState.Initial(scenario), null);
        Expand(scenario, root);
        return new GameTree(gameTreeId ?? Guid.NewGuid(), scenario, root);
    }

    // Derinlik oncelikli olarak agaci kurar.
    private static void Expand(GameScenario scenario, GameTreeNode node)
    {
        bool depthLimitReached = node.State.Depth >= scenario.DepthLimit;
        var moves = depthLimitReached
            ? Array.Empty<ResourceGameMove>()
            : ResourceGameRules.GetLegalMoves(scenario, node.State);

        if (moves.Count == 0)
        {
            // Yaprak: oyun bitti ya da derinlik siniri. Degerini simdiden hesapla.
            node.SetLeafUtility(ResourceGameRules.Evaluate(scenario, node.State));
            return;
        }

        foreach (var move in moves)
        {
            var childState = ResourceGameRules.Apply(scenario, node.State, move);
            var child = new GameTreeNode(childState, move);
            node.AddChild(child);
            Expand(scenario, child);
        }
    }
}
