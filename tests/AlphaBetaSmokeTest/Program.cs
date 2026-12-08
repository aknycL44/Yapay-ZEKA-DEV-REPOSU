using SmartHospital.Core.GameTheory;
using SmartHospital.Core.Hospitals;
using SmartHospital.GameTheory.Common;
using SmartHospital.GameTheory.Minimax;

// Minimax ve Alfa-Beta entegrasyon testleri.
// Calistirma (repo kok klasorunden):
//   dotnet run --project tests/AlphaBetaSmokeTest/AlphaBetaSmokeTest.csproj

int passed = 0;
int failed = 0;

void Check(string name, bool condition, string detail = "")
{
    if (condition)
    {
        passed++;
        Console.WriteLine($"PASS  {name}");
    }
    else
    {
        failed++;
        Console.WriteLine($"FAIL  {name} {detail}");
    }
}

void Throws<T>(string name, Action action) where T : Exception
{
    try
    {
        action();
        Check(name, false, "(hata bekleniyordu, gelmedi)");
    }
    catch (T)
    {
        Check(name, true);
    }
    catch (Exception ex)
    {
        Check(name, false, $"(beklenmeyen hata: {ex.GetType().Name})");
    }
}

// Ornek talepler. Elle hesap README.md'de adim adim var.
//   Acil-1   : 1 ameliyathane, yarar 10, ceza 8
//   Acil-2   : 1 yogun bakim,  yarar 6,  ceza 4
//   Planli-1 : 1 ameliyathane, yarar 7,  ceza 2
//   Planli-2 : 1 yogun bakim,  yarar 5,  ceza 3
var e1 = new ResourceRequest(Guid.NewGuid(), RequestSide.Emergency, Guid.NewGuid(), "Acil-1", new ResourceRequirement(1, 0), 10, 8);
var e2 = new ResourceRequest(Guid.NewGuid(), RequestSide.Emergency, Guid.NewGuid(), "Acil-2", new ResourceRequirement(0, 1), 6, 4);
var p1 = new ResourceRequest(Guid.NewGuid(), RequestSide.Planned, null, "Planlı-1", new ResourceRequirement(1, 0), 7, 2);
var p2 = new ResourceRequest(Guid.NewGuid(), RequestSide.Planned, null, "Planlı-2", new ResourceRequirement(0, 1), 5, 3);
var allRequests = new[] { e1, e2, p1, p2 };

GameScenario Scenario(int operatingRooms, int icuBeds, int depthLimit) =>
    new(Guid.NewGuid(), new ResourceRequirement(operatingRooms, icuBeds), allRequests, depthLimit);

var minimax = new MinimaxSearch();

// 1) Tam derinlik: kapasite 1 ameliyathane + 1 yogun bakim
var fullTree = GameTree.Build(Scenario(1, 1, depthLimit: 4));
var full = minimax.Search(fullTree);
Check("1a Tam ağaç kök fayda = 3", full.RootUtility == 3, $"(gelen {full.RootUtility})");
Check("1b En iyi hamle = Acil-1", full.BestMove?.RequestId == e1.RequestId, $"(gelen {full.BestMove})");
Check("1c Ziyaret = 5, genişletilen = 3, yaprak = 2",
    full.VisitedNodeCount == 5 && full.ExpandedNodeCount == 3 && full.LeafNodeCount == 2,
    $"(gelen {full.VisitedNodeCount}/{full.ExpandedNodeCount}/{full.LeafNodeCount})");
Check("1d Minimax ağacın tüm düğümlerini ziyaret eder", full.VisitedNodeCount == fullTree.TotalNodeCount);
Check("1e Ulaşılan derinlik = 2, budanan = 0", full.ReachedDepth == 2 && full.PrunedNodeCount == 0);
Check("1f Durum = Completed", full.Status == GameSearchStatus.Completed);

// 2) Derinlik siniri 1: ikinci hamle agaca girmez, kalan talepler ertelenmis sayilir
var shallow = minimax.Search(GameTree.Build(Scenario(1, 1, depthLimit: 1)));
Check("2a Derinlik 1 kök fayda = 11", shallow.RootUtility == 11, $"(gelen {shallow.RootUtility})");
Check("2b Derinlik 1 en iyi hamle = Acil-1", shallow.BestMove?.RequestId == e1.RequestId);
Check("2c Derinlik 1 ziyaret = 3", shallow.VisitedNodeCount == 3, $"(gelen {shallow.VisitedNodeCount})");

// 3) Pas: ameliyathane yok, sadece 1 yogun bakim. Acil-2 sigar, MAX onu alir.
var icuOnly = minimax.Search(GameTree.Build(Scenario(0, 1, depthLimit: 4)));
Check("3a Sadece yoğun bakım: en iyi hamle Acil-2", icuOnly.BestMove?.RequestId == e2.RequestId);
Check("3b Sadece yoğun bakım: kök fayda = 3", icuOnly.RootUtility == 3, $"(gelen {icuOnly.RootUtility})");

// 4) Pas hamlesi: MAX'in sigan talebi yok, MIN'in var -> MAX pas gecer
var onlyPlannedFits = new GameScenario(
    Guid.NewGuid(),
    new ResourceRequirement(1, 0),
    new[] { e2, p1 },          // Acil-2 yogun bakim ister ama yogun bakim yok
    depthLimit: 4);
var passResult = minimax.Search(GameTree.Build(onlyPlannedFits));
Check("4a MAX pas geçer", passResult.BestMove?.IsPass == true, $"(gelen {passResult.BestMove})");
Check("4b Pas sonrası kök fayda = -11", passResult.RootUtility == -11, $"(gelen {passResult.RootUtility})");

// 5) Kokte hic hamle yok
var noCapacity = minimax.Search(GameTree.Build(Scenario(0, 0, depthLimit: 3)));
Check("5a Kapasite yok: RootIsTerminal", noCapacity.Status == GameSearchStatus.RootIsTerminal && noCapacity.BestMove is null);
Check("5b Kapasite yok: fayda = -(8+4) - (-(2+3)) = -7", noCapacity.RootUtility == -7, $"(gelen {noCapacity.RootUtility})");

// 6) Kapasite hicbir dalda asilmaz
bool CapacityRespected(GameTreeNode node, GameScenario scenario)
{
    int usedOr = 0, usedIcu = 0;
    foreach (var id in node.State.AcceptedRequestIds)
    {
        var request = scenario.GetRequest(id);
        usedOr += request.Need.OperatingRooms;
        usedIcu += request.Need.IcuBeds;
    }

    bool ok = usedOr <= scenario.InitialCapacity.OperatingRooms && usedIcu <= scenario.InitialCapacity.IcuBeds;
    return ok && node.Children.All(child => CapacityRespected(child, scenario));
}

var bigTree = GameTree.Build(Scenario(2, 2, depthLimit: 6));
Check("6 Kapasite hiçbir dalda aşılmaz", CapacityRespected(bigTree.Root, bigTree.Scenario));

// 7) Ayni agac iki kez -> ayni sonuc (deterministik)
var again = minimax.Search(fullTree);
Check("7 Aynı ağaçta tekrar çalıştırma aynı sonucu verir",
    again.RootUtility == full.RootUtility && again.BestMove?.RequestId == full.BestMove?.RequestId
    && again.VisitedNodeCount == full.VisitedNodeCount && again.GameTreeId == full.GameTreeId);

// 8) Esitlikte ilk siradaki hamle secilir
var twinA = new ResourceRequest(Guid.NewGuid(), RequestSide.Emergency, null, "İkiz-A", new ResourceRequirement(1, 0), 5, 5);
var twinB = new ResourceRequest(Guid.NewGuid(), RequestSide.Emergency, null, "İkiz-B", new ResourceRequirement(1, 0), 5, 5);
var tie = minimax.Search(GameTree.Build(new GameScenario(Guid.NewGuid(), new ResourceRequirement(1, 0), new[] { twinA, twinB }, 2)));
Check("8 Eşitlikte ilk sıradaki hamle seçilir", tie.BestMove?.RequestId == twinA.RequestId);

// 9) Gecersiz girdiler reddedilir
Throws<ArgumentOutOfRangeException>("9a Negatif kapasite reddedilir", () => new ResourceRequirement(-1, 0));
Throws<ArgumentException>("9b Boş ihtiyaçlı talep reddedilir",
    () => new ResourceRequest(Guid.NewGuid(), RequestSide.Emergency, null, "X", new ResourceRequirement(0, 0), 1, 1));
Throws<ArgumentOutOfRangeException>("9c Negatif yarar reddedilir",
    () => new ResourceRequest(Guid.NewGuid(), RequestSide.Emergency, null, "X", new ResourceRequirement(1, 0), -1, 1));
Throws<ArgumentException>("9d Tekrarlı talep kimliği reddedilir",
    () => new GameScenario(Guid.NewGuid(), new ResourceRequirement(1, 1), new[] { e1, e1 }, 2));
Throws<ArgumentOutOfRangeException>("9e Derinlik sınırı 0 reddedilir",
    () => new GameScenario(Guid.NewGuid(), new ResourceRequirement(1, 1), allRequests, 0));
Throws<InvalidOperationException>("9f Kapasiteyi aşan çıkarma reddedilir",
    () => new ResourceRequirement(1, 0).Subtract(new ResourceRequirement(2, 0)));

var rootState = ResourceGameState.Initial(fullTree.Scenario);
Throws<InvalidOperationException>("9g Sırası olmayan oyuncu hamle yapamaz",
    () => ResourceGameRules.Apply(fullTree.Scenario, rootState, ResourceGameMove.Accept(GamePlayer.Min, p1.RequestId, p1.Label)));
Throws<InvalidOperationException>("9h MAX planlı talebi seçemez",
    () => ResourceGameRules.Apply(fullTree.Scenario, rootState, ResourceGameMove.Accept(GamePlayer.Max, p1.RequestId, p1.Label)));

// 10) Tasarruf orani: ayni sayac -> %0, farkli agac -> hata
Check("10a Aynı sonuçla tasarruf = %0", GameSearchResult.VisitSavingsPercent(full, again) == 0);
Throws<ArgumentException>("10b Farklı ağaçların sonuçları karşılaştırılamaz",
    () => GameSearchResult.VisitSavingsPercent(full, shallow));

var alphaBeta = new SmartHospital.GameTheory.AlphaBeta.AlphaBetaSearch();
var sessionId = Guid.NewGuid();
bool observedPruning = false;

foreach (var tree in new[] {
    fullTree, bigTree, GameTree.Build(Scenario(1, 1, 1)),
    GameTree.Build(Scenario(0, 0, 3)), GameTree.Build(onlyPlannedFits),
    GameTree.Build(new GameScenario(Guid.NewGuid(), new ResourceRequirement(1, 0), new[] { twinA, twinB }, 2))
})
{
    var expected = minimax.Search(tree, sessionId);
    var actual = alphaBeta.Search(tree, sessionId);
    Check("Alpha-beta matches minimax", actual.RootUtility == expected.RootUtility
        && Equals(actual.BestMove, expected.BestMove) && actual.Status == expected.Status);
    Check("Alpha-beta accounting", actual.Algorithm == GameAlgorithm.AlphaBeta
        && actual.GameTreeId == tree.GameTreeId && actual.ComparisonSessionId == sessionId
        && actual.VisitedNodeCount + actual.PrunedNodeCount == tree.TotalNodeCount
        && actual.ReachedDepth <= expected.ReachedDepth);
    observedPruning |= actual.PrunedNodeCount > 0;
}

Check("Alpha-beta prunes at least one node", observedPruning);

var audited = alphaBeta.Search(bigTree);
Check("Known tree: 15 total, 12 visited, 3 pruned",
    bigTree.TotalNodeCount == 15 && audited.VisitedNodeCount == 12 && audited.PrunedNodeCount == 3);
Check("Known tree: depth 4, 9 expanded, 3 evaluated",
    audited.ReachedDepth == 4 && audited.ExpandedNodeCount == 9 && audited.LeafNodeCount == 3);
Check("Elapsed search time is finite and nonnegative",
    double.IsFinite(audited.ElapsedMilliseconds) && audited.ElapsedMilliseconds >= 0);
Throws<ArgumentNullException>("Null tree is rejected", () => alphaBeta.Search(null!));

Console.WriteLine();
Console.WriteLine($"Sonuç: {passed}/{passed + failed} test geçti.");
var demoMinimax = minimax.Search(bigTree);
var demoAlphaBeta = alphaBeta.Search(bigTree);
var tasarruf = GameSearchResult.VisitSavingsPercent(demoMinimax, demoAlphaBeta);

Console.WriteLine("\n--- Aynı oyun ağacında algoritma kıyası ---");
Console.WriteLine($"Minimax   | Puan: {demoMinimax.RootUtility} | Hamle: {demoMinimax.BestMove}");
Console.WriteLine($"Alfa-Beta | Puan: {demoAlphaBeta.RootUtility} | Hamle: {demoAlphaBeta.BestMove}");
Console.WriteLine($"Ziyaret edilen düğüm: {demoMinimax.VisitedNodeCount} → {demoAlphaBeta.VisitedNodeCount}");
Console.WriteLine($"Budanan düğüm: {demoAlphaBeta.PrunedNodeCount}");
Console.WriteLine($"Düğüm ziyareti tasarrufu: %{tasarruf:0.##}");
return failed == 0 ? 0 : 1;
