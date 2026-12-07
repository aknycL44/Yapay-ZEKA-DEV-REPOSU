namespace SmartHospital.Core.Patients;

/// <summary>
/// Bir profilin birlikte tutarlı belirti demeti ve ölçüm aralıkları. Üretici her belirtiyi
/// bağımsız rastgele seçmez; önce bir varyant seçer, değerleri onun aralıklarından üretir.
/// </summary>
public sealed class PresentationVariant
{
    public string VariantId { get; }
    public string Name { get; }
    public IReadOnlyDictionary<string, SymptomStatus> Symptoms { get; }
    public VitalRange? Systolic { get; }
    public VitalRange? Diastolic { get; }
    public VitalRange? Temperature { get; }
    public VitalRange? Pain { get; }
    public IReadOnlyDictionary<string, VitalRange> Labs { get; }

    public PresentationVariant(
        string variantId,
        string name,
        IReadOnlyDictionary<string, SymptomStatus> symptoms,
        VitalRange? systolic,
        VitalRange? diastolic,
        VitalRange? temperature,
        VitalRange? pain,
        IReadOnlyDictionary<string, VitalRange>? labs)
    {
        if (string.IsNullOrWhiteSpace(variantId) || string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Varyant kimliği ve adı boş olamaz.");
        }

        ArgumentNullException.ThrowIfNull(symptoms);
        if (systolic is not null && diastolic is not null && diastolic.Max >= systolic.Min)
        {
            throw new ArgumentException($"{variantId}: diyastolik aralık sistolik aralığın altında kalmalıdır.");
        }

        if (pain is not null && (pain.Min < 0 || pain.Max > 10))
        {
            throw new ArgumentException($"{variantId}: ağrı aralığı 0–10 içinde olmalıdır.");
        }

        VariantId = variantId.Trim();
        Name = name.Trim();
        Symptoms = new Dictionary<string, SymptomStatus>(
            symptoms.ToDictionary(pair => pair.Key.Trim().ToUpperInvariant(), pair => pair.Value), StringComparer.Ordinal);
        Systolic = systolic;
        Diastolic = diastolic;
        Temperature = temperature;
        Pain = pain;
        Labs = new Dictionary<string, VitalRange>(labs ?? new Dictionary<string, VitalRange>(), StringComparer.Ordinal);
    }
}
