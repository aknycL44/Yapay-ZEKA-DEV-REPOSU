namespace SmartHospital.Core.GameTheory;

// Minimax ve Alfa-Beta'nin ortak sonuc kaydi.
// Sayac tanimlari:
//   VisitedNodeCount  : degeri hesaplanmak icin girilen her dugum (kok dahil)
//   ExpandedNodeCount : cocuklarina inilen (yaprak olmayan) dugumler
//   LeafNodeCount     : degerlendirme fonksiyonuyla puanlanan dugumler (oyun sonu veya derinlik siniri)
//   PrunedNodeCount   : Alfa-Beta'nin hic girmedigi alt agaclardaki dugum sayisi. Minimax'ta hep 0.
//                       Derinlik sinirinin otesi agacta zaten yok, budanmis sayilmaz.
public class GameSearchResult
{
    public GameAlgorithm Algorithm { get; }
    public GameSearchStatus Status { get; }
    public Guid GameTreeId { get; }
    public Guid? ComparisonSessionId { get; }
    public int DepthLimit { get; }
    public int ReachedDepth { get; }
    public ResourceGameMove? BestMove { get; }
    public double RootUtility { get; }
    public int VisitedNodeCount { get; }
    public int ExpandedNodeCount { get; }
    public int LeafNodeCount { get; }
    public int PrunedNodeCount { get; }
    public double ElapsedMilliseconds { get; }

    public GameSearchResult(
        GameAlgorithm algorithm,
        GameSearchStatus status,
        Guid gameTreeId,
        Guid? comparisonSessionId,
        int depthLimit,
        int reachedDepth,
        ResourceGameMove? bestMove,
        double rootUtility,
        int visitedNodeCount,
        int expandedNodeCount,
        int leafNodeCount,
        int prunedNodeCount,
        double elapsedMilliseconds)
    {
        if (!Enum.IsDefined(typeof(GameAlgorithm), algorithm))
        {
            throw new ArgumentOutOfRangeException(nameof(algorithm), "Tanımsız oyun algoritması.");
        }

        if (!Enum.IsDefined(typeof(GameSearchStatus), status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), "Tanımsız arama durumu.");
        }

        if (gameTreeId == Guid.Empty)
        {
            throw new ArgumentException("Oyun ağacı kimliği boş olamaz.", nameof(gameTreeId));
        }

        if (comparisonSessionId.HasValue && comparisonSessionId.Value == Guid.Empty)
        {
            throw new ArgumentException("Karşılaştırma oturum kimliği Guid.Empty olamaz.", nameof(comparisonSessionId));
        }

        if (depthLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(depthLimit), "Derinlik sınırı en az 1 olmalıdır.");
        }

        if (reachedDepth < 0 || reachedDepth > depthLimit)
        {
            throw new ArgumentOutOfRangeException(nameof(reachedDepth), "Ulaşılan derinlik 0 ile derinlik sınırı arasında olmalıdır.");
        }

        if (status == GameSearchStatus.Completed && bestMove is null)
        {
            throw new ArgumentException("Tamamlanan aramada en iyi hamle olmalıdır.", nameof(bestMove));
        }

        if (status == GameSearchStatus.RootIsTerminal && bestMove is not null)
        {
            throw new ArgumentException("Kök terminalse en iyi hamle olamaz.", nameof(bestMove));
        }

        if (!double.IsFinite(rootUtility))
        {
            throw new ArgumentOutOfRangeException(nameof(rootUtility), "Kök fayda sonlu olmalıdır.");
        }

        if (visitedNodeCount < 1 || expandedNodeCount < 0 || leafNodeCount < 0 || prunedNodeCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(visitedNodeCount), "Sayaçlar negatif olamaz; en az kök ziyaret edilir.");
        }

        if (expandedNodeCount + leafNodeCount != visitedNodeCount)
        {
            throw new ArgumentException("Her ziyaret edilen düğüm ya genişletilmiş ya da yaprak olmalıdır.", nameof(visitedNodeCount));
        }

        if (algorithm == GameAlgorithm.Minimax && prunedNodeCount != 0)
        {
            throw new ArgumentException("Minimax budama yapmaz; budanan düğüm sayısı 0 olmalıdır.", nameof(prunedNodeCount));
        }

        if (!double.IsFinite(elapsedMilliseconds) || elapsedMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsedMilliseconds), "İşlem süresi sonlu ve negatif olmayan bir değer olmalıdır.");
        }

        Algorithm = algorithm;
        Status = status;
        GameTreeId = gameTreeId;
        ComparisonSessionId = comparisonSessionId;
        DepthLimit = depthLimit;
        ReachedDepth = reachedDepth;
        BestMove = bestMove;
        RootUtility = rootUtility;
        VisitedNodeCount = visitedNodeCount;
        ExpandedNodeCount = expandedNodeCount;
        LeafNodeCount = leafNodeCount;
        PrunedNodeCount = prunedNodeCount;
        ElapsedMilliseconds = elapsedMilliseconds;
    }

    // Ziyaret tasarrufu % = (Minimax ziyaret - AlfaBeta ziyaret) / Minimax ziyaret * 100
    // Payda 0 ise null. Bu bir sure kazanci degildir.
    public static double? VisitSavingsPercent(GameSearchResult minimax, GameSearchResult alphaBeta)
    {
        ArgumentNullException.ThrowIfNull(minimax);
        ArgumentNullException.ThrowIfNull(alphaBeta);

        if (minimax.GameTreeId != alphaBeta.GameTreeId)
        {
            throw new ArgumentException("İki sonuç aynı oyun ağacından gelmelidir.");
        }

        if (minimax.VisitedNodeCount == 0)
        {
            return null;
        }

        return (minimax.VisitedNodeCount - alphaBeta.VisitedNodeCount) * 100.0 / minimax.VisitedNodeCount;
    }
}
