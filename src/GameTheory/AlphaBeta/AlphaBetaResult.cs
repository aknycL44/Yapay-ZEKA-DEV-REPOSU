namespace SmartHospital.GameTheory.AlphaBeta;

public sealed record AlphaBetaResult<TNode>(
    double Score,
    TNode? BestChild,
    int VisitedNodeCount,
    int EvaluatedNodeCount,
    int CutoffCount) where TNode : class;
