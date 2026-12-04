using SmartHospital.Core.GameTheory;

namespace SmartHospital.GameTheory.Common;

// Oyun agacindaki bir dugum.
// MoveFromParent: bu dugume hangi hamleyle gelindi (kokte null).
// IsLeaf: oyun bittiyse veya derinlik sinirina ulasildiysa true; o zaman cocuk yok
//         ve degeri LeafUtility'de (degerlendirme fonksiyonu sonucu) hazir tutulur.
public class GameTreeNode
{
    private readonly List<GameTreeNode> _children = new();

    public ResourceGameState State { get; }
    public ResourceGameMove? MoveFromParent { get; }
    public IReadOnlyList<GameTreeNode> Children => _children;
    public bool IsLeaf => _children.Count == 0;
    public double? LeafUtility { get; private set; }

    public GameTreeNode(ResourceGameState state, ResourceGameMove? moveFromParent)
    {
        ArgumentNullException.ThrowIfNull(state);
        State = state;
        MoveFromParent = moveFromParent;
    }

    internal void AddChild(GameTreeNode child) => _children.Add(child);

    internal void SetLeafUtility(double utility) => LeafUtility = utility;

    // Bu dugum ve altindaki tum dugumlerin sayisi (Alfa-Beta'da budanan dugum sayisini hesaplamak icin).
    public int CountSubtreeNodes()
    {
        int count = 1;
        foreach (var child in _children)
        {
            count += child.CountSubtreeNodes();
        }

        return count;
    }
}
