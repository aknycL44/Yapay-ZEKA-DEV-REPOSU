using SmartHospital.Core.Hospitals;

namespace SmartHospital.Core.Patients;

/// <summary>
/// Yaşa uygun hasta üretim profili. HiddenDiseaseId yalnızca Simulation'ın gizli senaryo kaydında
/// kullanılır; çıkarım girdisine aktarılmaz.
/// </summary>
public sealed class PatientProfile
{
    public string ProfileId { get; }
    public string Name { get; }
    public string HiddenDiseaseId { get; }
    public int MinimumAge { get; }
    public int MaximumAge { get; }
    public double Weight { get; }
    public string? HotspotRegionKey { get; }
    public string RequiredSpecialty { get; }
    public IReadOnlyList<string> RequiredEquipment { get; }
    public HospitalResource CareNeed { get; }
    public string InterventionCategory { get; }
    public double InterventionMinutes { get; }
    public IReadOnlyList<PresentationVariant> Variants { get; }

    public PatientProfile(
        string profileId,
        string name,
        string hiddenDiseaseId,
        int minimumAge,
        int maximumAge,
        double weight,
        string? hotspotRegionKey,
        string requiredSpecialty,
        IEnumerable<string>? requiredEquipment,
        HospitalResource careNeed,
        string interventionCategory,
        double interventionMinutes,
        IEnumerable<PresentationVariant> variants)
    {
        if (string.IsNullOrWhiteSpace(profileId) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(hiddenDiseaseId))
        {
            throw new ArgumentException("Profil kimliği, adı ve senaryo hastalığı boş olamaz.");
        }

        if (minimumAge < 0 || maximumAge > 120 || minimumAge > maximumAge)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumAge), $"{profileId}: yaş aralığı geçersiz.");
        }

        if (!double.IsFinite(weight) || weight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(weight), $"{profileId}: ağırlık pozitif olmalıdır.");
        }

        if (string.IsNullOrWhiteSpace(requiredSpecialty) || string.IsNullOrWhiteSpace(interventionCategory))
        {
            throw new ArgumentException($"{profileId}: uzmanlık ve müdahale kategorisi boş olamaz.");
        }

        if (!double.IsFinite(interventionMinutes) || interventionMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(interventionMinutes), $"{profileId}: müdahale süresi pozitif olmalıdır.");
        }

        PresentationVariant[] variantList = (variants ?? throw new ArgumentNullException(nameof(variants))).ToArray();
        if (variantList.Length == 0 || variantList.Any(v => v is null))
        {
            throw new ArgumentException($"{profileId}: en az bir geçerli varyant gerekir.", nameof(variants));
        }

        if (variantList.Select(v => v.VariantId).Distinct(StringComparer.Ordinal).Count() != variantList.Length)
        {
            throw new ArgumentException($"{profileId}: varyant kimlikleri tekrarlanamaz.", nameof(variants));
        }

        ProfileId = profileId.Trim();
        Name = name.Trim();
        HiddenDiseaseId = hiddenDiseaseId.Trim();
        MinimumAge = minimumAge;
        MaximumAge = maximumAge;
        Weight = weight;
        HotspotRegionKey = string.IsNullOrWhiteSpace(hotspotRegionKey) ? null : hotspotRegionKey.Trim();
        RequiredSpecialty = requiredSpecialty.Trim();
        RequiredEquipment = (requiredEquipment ?? []).Select(item => item.Trim()).Where(item => item.Length > 0).ToArray();
        CareNeed = careNeed ?? throw new ArgumentNullException(nameof(careNeed));
        InterventionCategory = interventionCategory.Trim();
        InterventionMinutes = interventionMinutes;
        Variants = Array.AsReadOnly(variantList);
    }
}
