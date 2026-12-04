namespace SmartHospital.GameTheory.AlphaBeta;

public sealed class AlphaBetaSearch
{
    public AlphaBetaResult<TNode> Search<TNode>(
        TNode root,
        int depthLimit,
        Func<TNode, bool> isMax,
        Func<TNode, IReadOnlyList<TNode>> children,
        Func<TNode, double> evaluate) where TNode : class
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentOutOfRangeException.ThrowIfNegative(depthLimit);
        ArgumentNullException.ThrowIfNull(isMax);
        ArgumentNullException.ThrowIfNull(children);
        ArgumentNullException.ThrowIfNull(evaluate);

        int visited = 0;
        int evaluated = 0;
        int cutoffs = 0;
        // Arama başlangıçta tüm puan aralığını kapsar.
        double score = Value(root, depthLimit, double.NegativeInfinity, double.PositiveInfinity, out var bestChild);
        return new AlphaBetaResult<TNode>(score, bestChild, visited, evaluated, cutoffs);

        double Value(TNode node, int remainingDepth, double alpha, double beta, out TNode? selected)
        {
            visited++;
            selected = null;
            var next = remainingDepth == 0 ? Array.Empty<TNode>() : children(node);

            // Yaprakta veya derinlik sınırında düğümü puanla.
            if (next.Count == 0)
            {
                evaluated++;
                double utility = evaluate(node);
                if (!double.IsFinite(utility))
                {
                    throw new ArgumentException("Evaluation must return a finite score.", nameof(evaluate));
                }

                return utility;
            }

            bool maximize = isMax(node);
            double best = maximize ? double.NegativeInfinity : double.PositiveInfinity;

            for (int index = 0; index < next.Count; index++)
            {
                var child = next[index];
                double value = Value(child, remainingDepth - 1, alpha, beta, out _);

                // Eşit puanda ilk hamleyi koru.
                if (maximize ? value > best : value < best)
                {
                    best = value;
                    selected = child;
                }

                // MAX alt sınırı, MIN üst sınırı günceller.
                if (maximize)
                {
                    alpha = Math.Max(alpha, best);
                }
                else
                {
                    beta = Math.Min(beta, best);
                }

                // Kalan hamleler sonucu iyileştiremiyorsa dalı buda.
                if (alpha >= beta && index + 1 < next.Count)
                {
                    cutoffs++;
                    break;
                }
            }

            return best;
        }
    }
}
