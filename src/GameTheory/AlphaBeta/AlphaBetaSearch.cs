using System.Diagnostics;
using SmartHospital.Core.GameTheory;
using SmartHospital.GameTheory.Common;

namespace SmartHospital.GameTheory.AlphaBeta;

public class AlphaBetaSearch
{
    public GameSearchResult Search(GameTree tree, Guid? comparisonSessionId = null)
    {
        if (tree is null)
        {
            throw new ArgumentNullException(nameof(tree), "Oyun ağacı boş olamaz.");
        }

        int visited = 0;
        int expanded = 0;
        int leaves = 0;
        int reachedDepth = 0;

        var stopwatch = Stopwatch.StartNew();
        double utility = Value(tree.Root, double.NegativeInfinity, double.PositiveInfinity, out var bestMove);
        stopwatch.Stop();

        return new GameSearchResult(
            GameAlgorithm.AlphaBeta,
            tree.Root.IsLeaf ? GameSearchStatus.RootIsTerminal : GameSearchStatus.Completed,
            tree.GameTreeId,
            comparisonSessionId,
            tree.Scenario.DepthLimit,
            reachedDepth,
            bestMove,
            utility,
            visited,
            expanded,
            leaves,
            // Derinlik sınırı içindeki ziyaret edilmeyen tüm düğümler.
            prunedNodeCount: tree.TotalNodeCount - visited,
            elapsedMilliseconds: stopwatch.Elapsed.TotalMilliseconds);

        double Value(GameTreeNode node, double alpha, double beta, out ResourceGameMove? move)
        {
            visited++;
            reachedDepth = Math.Max(reachedDepth, node.State.Depth);
            move = null;

            if (node.IsLeaf)
            {
                leaves++;
                return node.LeafUtility!.Value;
            }

            expanded++;
            bool isMax = node.State.CurrentPlayer == GamePlayer.Max;
            double best = isMax ? double.NegativeInfinity : double.PositiveInfinity;

            foreach (var child in node.Children)
            {
                double value = Value(child, alpha, beta, out _);

                // Eşit puanda ilk hamleyi koru.
                if (isMax ? value > best : value < best)
                {
                    best = value;
                    move = child.MoveFromParent;
                }

                if (isMax)
                {
                    alpha = Math.Max(alpha, best);
                }
                else
                {
                    beta = Math.Min(beta, best);
                }

                // Sınırlar kesiştiğinde kalan kardeşleri atla.
                if (alpha >= beta)
                {
                    break;
                }
            }

            return best;
        }
    }
}
