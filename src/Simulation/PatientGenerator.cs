using SmartHospital.Core.Patients;

namespace SmartHospital.Simulation;

/// <summary>Olay yeri adayı: bir sokak üzerindeki düğüm ve bulunduğu bölge.</summary>
public sealed record IncidentSite(Guid NodeId, Guid StreetId, Guid? RegionId);

/// <summary>
/// Üreticinin bildiği gizli senaryo. Simulation dışına açılmaz; çıkarım girdisine eklenmez.
/// </summary>
internal sealed record CaseGroundTruth(string ProfileId, string VariantId, string DiseaseId, PatientProfile Profile);

/// <summary>Üretilen hasta ve vaka. Gizli senaryo yalnızca Simulation içinden okunabilir.</summary>
public sealed class GeneratedCase
{
    public Patient Patient { get; }
    public PatientCase Case { get; }
    internal CaseGroundTruth Truth { get; }

    internal GeneratedCase(Patient patient, PatientCase patientCase, CaseGroundTruth truth)
    {
        Patient = patient;
        Case = patientCase;
        Truth = truth;
    }
}

/// <summary>
/// Yaşa uygun, tutarlı rastgele hasta üretimi. Önce ağırlığa göre profil, sonra o profilin
/// bir varyantı seçilir; bütün ölçümler varyantın aralıklarından üretilir. Belirtiler bağımsız rastgele seçilmez.
/// </summary>
public sealed class PatientGenerator
{
    private static readonly string[] FemaleNames = ["Ayşe", "Elif", "Zeynep", "Fatma", "Merve", "Selin", "Esra", "Derya", "Hatice", "Ebru", "Deniz", "Nur"];
    private static readonly string[] MaleNames = ["Mehmet", "Ahmet", "Mustafa", "Emre", "Burak", "Can", "Murat", "Hasan", "Ali", "Kemal", "Yusuf", "Eren"];
    private static readonly string[] Surnames = ["Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Yıldız", "Aydın", "Öztürk", "Arslan", "Doğan", "Koç", "Kurt", "Polat", "Aksoy"];

    private readonly IReadOnlyList<PatientProfile> profiles;
    private readonly IReadOnlyList<IncidentSite> sites;
    private readonly Func<string, Guid?> regionByKey;

    public PatientGenerator(IReadOnlyList<PatientProfile> profiles, IReadOnlyList<IncidentSite> sites, Func<string, Guid?> regionByKey)
    {
        this.profiles = profiles is { Count: > 0 } ? profiles : throw new ArgumentException("En az bir profil gereklidir.", nameof(profiles));
        this.sites = sites is { Count: > 0 } ? sites : throw new ArgumentException("En az bir olay yeri gereklidir.", nameof(sites));
        this.regionByKey = regionByKey ?? throw new ArgumentNullException(nameof(regionByKey));
    }

    public IReadOnlyList<PatientProfile> Profiles => profiles;

    /// <summary>Yeni hasta ve yeni vaka üretir.</summary>
    public GeneratedCase Generate(Random random, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(random);
        PatientProfile profile = PickProfile(random, profiles);
        int age = random.Next(profile.MinimumAge, profile.MaximumAge + 1);
        PatientSex sex = random.Next(2) == 0 ? PatientSex.Female : PatientSex.Male;
        string first = sex == PatientSex.Female ? FemaleNames[random.Next(FemaleNames.Length)] : MaleNames[random.Next(MaleNames.Length)];
        string name = $"{first} {Surnames[random.Next(Surnames.Length)]}";
        DateOnly today = DateOnly.FromDateTime(nowUtc.UtcDateTime);
        DateOnly birth = today.AddYears(-age).AddDays(-random.Next(0, 360));
        var patient = new Patient(Guid.NewGuid(), name, birth, sex, nowUtc);
        return CreateCase(random, patient, profile, CaseOrigin.Generated, nowUtc);
    }

    /// <summary>
    /// Kayıtlı bir hastayı yeniden çağırır: aynı PatientId ile yaşına uygun yeni bir vaka üretir.
    /// Önceki vakalar değişmez.
    /// </summary>
    public GeneratedCase Recall(Random random, Patient patient, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(patient);
        int age = patient.AgeOn(DateOnly.FromDateTime(nowUtc.UtcDateTime));
        PatientProfile[] suitable = profiles.Where(p => age >= p.MinimumAge && age <= p.MaximumAge).ToArray();
        if (suitable.Length == 0)
        {
            throw new InvalidOperationException($"{age} yaşındaki hasta için uygun profil bulunamadı.");
        }

        return CreateCase(random, patient, PickProfile(random, suitable), CaseOrigin.Recalled, nowUtc);
    }

    private GeneratedCase CreateCase(Random random, Patient patient, PatientProfile profile, CaseOrigin origin, DateTimeOffset nowUtc)
    {
        PresentationVariant variant = profile.Variants[random.Next(profile.Variants.Count)];
        int age = patient.AgeOn(DateOnly.FromDateTime(nowUtc.UtcDateTime));

        int? systolic = variant.Systolic is null ? null : (int)Math.Round(Sample(random, variant.Systolic));
        int? diastolic = variant.Diastolic is null ? null : (int)Math.Round(Sample(random, variant.Diastolic));
        if (systolic.HasValue && diastolic.HasValue && diastolic >= systolic)
        {
            diastolic = systolic - 20;
        }

        decimal? temperature = variant.Temperature is null ? null : Math.Round((decimal)Sample(random, variant.Temperature), 1);
        int? pain = variant.Pain is null ? null : (int)Math.Round(Sample(random, variant.Pain));
        var symptoms = variant.Symptoms.Select(pair => new SymptomObservation(pair.Key, pair.Value)).ToList();
        var vitals = new VitalSigns(systolic, diastolic, temperature, pain, symptoms);
        LabResult[] labs = variant.Labs.Select(pair => new LabResult(pair.Key, Math.Round((decimal)Sample(random, pair.Value), 0), "mg/dL")).ToArray();

        IncidentSite site = PickSite(random, profile.HotspotRegionKey);
        var patientCase = new PatientCase(Guid.NewGuid(), patient.PatientId, origin, nowUtc, age, vitals, labs, site.NodeId);
        patientCase.SetIncidentStreet(site.StreetId);
        return new GeneratedCase(patient, patientCase, new CaseGroundTruth(profile.ProfileId, variant.VariantId, profile.HiddenDiseaseId, profile));
    }

    private IncidentSite PickSite(Random random, string? hotspotKey)
    {
        // Simülasyon varsayımı: profil, yarı olasılıkla kendi yoğunluk bölgesinde görülür.
        Guid? hotspot = hotspotKey is null ? null : regionByKey(hotspotKey);
        if (hotspot is { } regionId && random.NextDouble() < 0.5)
        {
            IncidentSite[] inRegion = sites.Where(site => site.RegionId == regionId).ToArray();
            if (inRegion.Length > 0)
            {
                return inRegion[random.Next(inRegion.Length)];
            }
        }

        return sites[random.Next(sites.Count)];
    }

    private static PatientProfile PickProfile(Random random, IReadOnlyList<PatientProfile> list)
    {
        double total = list.Sum(p => p.Weight);
        double roll = random.NextDouble() * total;
        foreach (PatientProfile profile in list)
        {
            roll -= profile.Weight;
            if (roll <= 0)
            {
                return profile;
            }
        }

        return list[^1];
    }

    private static double Sample(Random random, VitalRange range) => range.Min + random.NextDouble() * (range.Max - range.Min);
}
