using System.Diagnostics;
using SmartHospital.Core.GameTheory;
using SmartHospital.GameTheory.Common;

namespace SmartHospital.GameTheory.Minimax;

// Minimax: agacin tamamini gezer.
//  - Yaprakta: degerlendirme fonksiyonunun sonucu doner.
//  - MAX sirasindaki dugumde: cocuklarin EN BUYUK degeri.
//  - MIN sirasindaki dugumde: cocuklarin EN KUCUK degeri.
// Esitlik kurali: ayni degerde birden fazla cocuk varsa ilk siradaki (senaryodaki talep sirasi) secilir.
// Alfa-Beta ayni kurali kullanmalidir ki iki algoritma ayni en iyi hamleyi versin.
public class MinimaxSearch
{
    private int _visited;
    private int _expanded;
    private int _leaves;
    private int _reachedDepth;

    public GameSearchResult Search(GameTree tree, Guid? comparisonSessionId = null)
    {
        ArgumentNullException.ThrowIfNull(tree);

        _visited = 0;
        _expanded = 0;
        _leaves = 0;
        _reachedDepth = 0;

        var stopwatch = Stopwatch.StartNew();   // Agac zaten kurulu; sadece arama suresi olculur

        var root = tree.Root;
        ResourceGameMove? bestMove = null;
        double rootUtility;

        if (root.IsLeaf)
        {
            rootUtility = Value(root);
        }
        else
        {
            // Kokte hangi cocugun secildigini de bilmek istiyoruz, o yuzden kok burada ayrica ele alinir.
            _visited++;
            _expanded++;

            bool isMax = root.State.CurrentPlayer == GamePlayer.Max;
            rootUtility = isMax ? double.NegativeInfinity : double.PositiveInfinity;

            foreach (var child in root.Children)
            {
                double value = Value(child);

                if ((isMax && value > rootUtility) || (!isMax && value < rootUtility))
                {
                    rootUtility = value;
                    bestMove = child.MoveFromParent;
                }
            }
        }

        stopwatch.Stop();

        return new GameSearchResult(
            GameAlgorithm.Minimax,
            bestMove is null ? GameSearchStatus.RootIsTerminal : GameSearchStatus.Completed,
            tree.GameTreeId,
            comparisonSessionId,
            tree.Scenario.DepthLimit,
            _reachedDepth,
            bestMove,
            rootUtility,
            _visited,
            _expanded,
            _leaves,
            prunedNodeCount: 0,
            stopwatch.Elapsed.TotalMilliseconds);
    }

    // Ozyinelemeli (recursive) Minimax degeri.
    private double Value(GameTreeNode node)
    {
        _visited++;
        _reachedDepth = Math.Max(_reachedDepth, node.State.Depth);

        if (node.IsLeaf)
        {
            _leaves++;
            return node.LeafUtility!.Value;
        }

        _expanded++;

        if (node.State.CurrentPlayer == GamePlayer.Max)
        {
            double best = double.NegativeInfinity;
            foreach (var child in node.Children)
            {
                best = Math.Max(best, Value(child));
            }

            return best;
        }
        else
        {
            double best = double.PositiveInfinity;
            foreach (var child in node.Children)
            {
                best = Math.Min(best, Value(child));
            }

            return best;
        }
    }
}
