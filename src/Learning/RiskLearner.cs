using SmartHospital.Core;
using SmartHospital.Core.Learning;

namespace SmartHospital.Learning;

/// <summary>
/// Öğrenen ajanın şehir bilgisi: sokak adları, sokakların fiziksel komşulukları ve bölge adları.
/// Bu bilgi Environment'tan UI tarafından aktarılır; Learning yalnızca Core'a bağlıdır.
/// </summary>
public sealed record StreetNetworkInfo(
    IReadOnlyDictionary<Guid, string> StreetNames,
    IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> NeighbourStreets,
    IReadOnlyDictionary<Guid, string> RegionNames);

/// <summary>
/// Geçmiş doğrulanmış vakalardan bölgesel istatistik çıkaran öğrenen ajan (P2).
/// Yöntem: zaman penceresindeki tekil doğrulanmış vakalar sokak ve bölge bazında sayılır;
/// aynı hastalık için eşiği geçen sokaklar, eşiği geçmeyen ara sokak atlanmadan, ortak kavşak
/// üzerinden bağlı oldukları sürece aynı risk kümesinde toplanır.
/// Pekiştirmeli öğrenme, ödül veya politika kullanılmaz.
/// </summary>
public sealed class RiskLearner
{
    public LearningSummary Learn(
        IEnumerable<VerifiedCaseSummary> records,
        StreetNetworkInfo network,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        RiskClusterOptions options,
        DateTimeOffset calculatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(options);
        if (toUtc < fromUtc)
        {
            throw new ArgumentException("Pencere bitişi başlangıçtan önce olamaz.");
        }

        var notes = new List<string>();
        int ignored = 0;
        var unique = new Dictionary<Guid, VerifiedCaseSummary>();
        foreach (VerifiedCaseSummary record in records)
        {
            if (record is null || record.VerifiedAtUtc < fromUtc || record.VerifiedAtUtc > toUtc || !network.StreetNames.ContainsKey(record.StreetId))
            {
                ignored++;
                continue;
            }

            // Aynı vaka aynı hesapta yalnızca bir kez sayılır.
            if (!unique.TryAdd(record.CaseId, record))
            {
                ignored++;
            }
        }

        VerifiedCaseSummary[] cases = unique.Values.ToArray();

        AreaStatistics[] streetStats = cases
            .GroupBy(c => (c.StreetId, c.DiseaseId))
            .Select(group => new AreaStatistics(AreaKind.Street, group.Key.StreetId, network.StreetNames[group.Key.StreetId],
                group.Key.DiseaseId, group.Select(c => c.CaseId).Distinct().Count(), fromUtc, toUtc,
                group.Count() >= options.MinimumCasesPerStreet))
            .OrderByDescending(stat => stat.CaseCount).ThenBy(stat => stat.AreaName, StringComparer.CurrentCulture)
            .ToArray();

        // Bölge sayımı vakalardan doğrudan yapılır; sokak toplamları yeniden toplanmaz.
        AreaStatistics[] regionStats = cases
            .Where(c => c.RegionId.HasValue && network.RegionNames.ContainsKey(c.RegionId.Value))
            .GroupBy(c => (RegionId: c.RegionId!.Value, c.DiseaseId))
            .Select(group => new AreaStatistics(AreaKind.Region, group.Key.RegionId, network.RegionNames[group.Key.RegionId],
                group.Key.DiseaseId, group.Select(c => c.CaseId).Distinct().Count(), fromUtc, toUtc,
                group.Count() >= options.MinimumCasesPerStreet))
            .OrderByDescending(stat => stat.CaseCount).ThenBy(stat => stat.AreaName, StringComparer.CurrentCulture)
            .ToArray();

        var clusters = new List<RiskCluster>();
        foreach (IGrouping<string, AreaStatistics> disease in streetStats.Where(s => s.HasEnoughData).GroupBy(s => s.DiseaseId))
        {
            var qualifying = disease.Select(s => s.AreaId).ToHashSet();
            var visited = new HashSet<Guid>();
            foreach (Guid start in qualifying.OrderBy(id => network.StreetNames[id], StringComparer.Ordinal))
            {
                if (!visited.Add(start))
                {
                    continue;
                }

                // Yalnızca eşiği sağlayan sokaklar üzerinden genişlenir; eşik altı ara sokak atlanmaz.
                var component = new List<Guid> { start };
                var queue = new Queue<Guid>([start]);
                while (queue.Count > 0)
                {
                    Guid current = queue.Dequeue();
                    foreach (Guid next in network.NeighbourStreets.GetValueOrDefault(current) ?? [])
                    {
                        if (qualifying.Contains(next) && visited.Add(next))
                        {
                            component.Add(next);
                            queue.Enqueue(next);
                        }
                    }
                }

                if (component.Count < options.MinimumStreetCount)
                {
                    continue;
                }

                Guid[] evidence = cases.Where(c => c.DiseaseId == disease.Key && component.Contains(c.StreetId))
                    .Select(c => c.CaseId).Distinct().ToArray();
                string key = disease.Key + ":" + string.Join(',', component.OrderBy(id => id));
                clusters.Add(new RiskCluster(StableIds.From("cluster", key), disease.Key, component, evidence, fromUtc, toUtc, calculatedAtUtc));
            }
        }

        notes.Add($"Pencere: {fromUtc.LocalDateTime:g} – {toUtc.LocalDateTime:g}; {cases.Length} tekil doğrulanmış vaka kullanıldı.");
        if (ignored > 0)
        {
            notes.Add($"{ignored} kayıt pencere dışı, konumu belirsiz veya tekrarlı olduğu için sayılmadı.");
        }

        notes.Add($"Eşikler: sokak başına en az {options.MinimumCasesPerStreet} vaka, kümede en az {options.MinimumStreetCount} bağlı sokak.");
        notes.Add("Sayılar kayıt sıklığıdır; toplumdaki hastalık olasılığı değildir. Yetersiz veri düşük risk anlamına gelmez.");

        return new LearningSummary(fromUtc, toUtc, cases.Length, ignored, streetStats, regionStats,
            clusters.OrderByDescending(c => c.CaseCount), notes);
    }
}
