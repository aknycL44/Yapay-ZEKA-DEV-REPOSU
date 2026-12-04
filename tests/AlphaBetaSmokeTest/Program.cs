using SmartHospital.GameTheory.AlphaBeta;

var search = new AlphaBetaSearch();
int passed = 0;
int failed = 0;

void Check(string label, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {label}");
    if (condition)
    {
        passed++;
    }
    else
    {
        failed++;
    }
}

Node Leaf(double score) => new(false, score, []);
Node Branch(bool maximize, double score, params Node[] children) => new(maximize, score, children);
AlphaBetaResult<Node> Run(Node root, int depth = 2) =>
    search.Search(root, depth, node => node.IsMax, node => node.Children, node => node.Score);

var first = Branch(false, 4, Leaf(5), Leaf(6));
var second = Branch(false, 9, Leaf(3), Leaf(100));
var maxRoot = Branch(true, 7, first, second);
var max = Run(maxRoot);
Check("MAX selects the first branch with score 5", max.Score == 5 && ReferenceEquals(max.BestChild, first));
Check("MIN cutoff skips one leaf", max.CutoffCount == 1 && max.VisitedNodeCount == 6 && max.EvaluatedNodeCount == 3);

var low = Branch(true, 0, Leaf(1), Leaf(2));
var high = Branch(true, 0, Leaf(4), Leaf(-10));
var min = Run(Branch(false, 0, low, high));
Check("MIN selects the first branch with score 2", min.Score == 2 && ReferenceEquals(min.BestChild, low));
Check("MAX cutoff skips one leaf", min.CutoffCount == 1 && min.VisitedNodeCount == 6 && min.EvaluatedNodeCount == 3);

var shallow = Run(maxRoot, 1);
Check("Depth limit evaluates child scores", shallow.Score == 9 && ReferenceEquals(shallow.BestChild, second)
    && shallow.VisitedNodeCount == 3 && shallow.EvaluatedNodeCount == 2 && shallow.CutoffCount == 0);
var zero = Run(maxRoot, 0);
Check("Depth zero evaluates the root only", zero.Score == 7 && zero.BestChild is null && zero.VisitedNodeCount == 1);
var terminal = Run(Leaf(-2));
Check("Terminal root has no selected child", terminal.Score == -2 && terminal.BestChild is null
    && terminal.EvaluatedNodeCount == 1 && terminal.CutoffCount == 0);

var firstTie = Leaf(8);
var tie = Run(Branch(true, 0, firstTie, Leaf(8)));
Check("Ties keep the first child", ReferenceEquals(tie.BestChild, firstTie));

var repeated = Run(maxRoot);
Check("Counters reset between calls", repeated == max);

try
{
    Run(Leaf(double.NaN));
    Check("Non-finite evaluation is rejected", false);
}
catch (ArgumentException)
{
    Check("Non-finite evaluation is rejected", true);
}

Console.WriteLine($"Result: {passed}/{passed + failed} checks passed.");
return failed == 0 ? 0 : 1;

sealed record Node(bool IsMax, double Score, IReadOnlyList<Node> Children);
