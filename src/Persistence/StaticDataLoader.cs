using System.Text.Json;
using SmartHospital.Core;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Patients;

namespace SmartHospital.Persistence;

/// <summary>Ambulansın başlangıç tanımı (istasyon düğümü haritadaki anahtarla bulunur).</summary>
public sealed record AmbulanceSetup(Guid AmbulanceId, string Name, Guid StationNodeId);

/// <summary>simulation-setup.json içeriği.</summary>
public sealed record SimulationSetup(
    IReadOnlyList<Hospital> Hospitals,
    IReadOnlyList<AmbulanceSetup> Ambulances,
    IReadOnlyList<ResourceRequest> PlannedOperations);

/// <summary>
/// Statik JSON verilerini (başlangıç hastaneleri, profiller, ansiklopedi) okuyan ortak altyapı.
/// Algoritmik karar vermez; yalnızca veri sözleşmesine dönüştürür ve doğrular.
/// </summary>
public static class StaticDataLoader
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static SimulationSetup LoadSetup(string path)
    {
        SetupDocument document = Read<SetupDocument>(path);
        if (document.Hospitals.Count == 0 || document.Ambulances.Count == 0)
        {
            throw new InvalidDataException("Başlangıç verisinde en az bir hastane ve bir ambulans olmalıdır.");
        }

        Hospital[] hospitals = document.Hospitals.Select(item => new Hospital(
            StableIds.Hospital(item.Key), item.Name, StableIds.Node(item.EntranceNodeKey), item.Specialties, item.Equipment,
            new HospitalResource(item.GeneralBeds, item.IcuBeds, item.OperatingRooms))).ToArray();
        EnsureUnique(hospitals.Select(h => h.HospitalId), "hastane");

        AmbulanceSetup[] ambulances = document.Ambulances.Select(item => new AmbulanceSetup(
            StableIds.Ambulance(item.Key), item.Name, StableIds.Node(item.StationNodeKey))).ToArray();
        EnsureUnique(ambulances.Select(a => a.AmbulanceId), "ambulans");

        ResourceRequest[] planned = document.PlannedOperations.Select((item, index) => new ResourceRequest(
            StableIds.From("planned-operation", $"{index}:{item.Label}"), RequestSide.Planned, null, item.Label,
            new ResourceRequirement(item.OperatingRooms, item.IcuBeds), item.Benefit, item.DelayPenalty)).ToArray();

        return new SimulationSetup(hospitals, ambulances, planned);
    }

    public static IReadOnlyList<PatientProfile> LoadProfiles(string path)
    {
        ProfilesDocument document = Read<ProfilesDocument>(path);
        PatientProfile[] profiles = document.Profiles.Select(ToProfile).ToArray();
        if (profiles.Length == 0)
        {
            throw new InvalidDataException("En az bir hasta profili gereklidir.");
        }

        if (profiles.Select(p => p.ProfileId).Distinct(StringComparer.Ordinal).Count() != profiles.Length)
        {
            throw new InvalidDataException("Profil kimlikleri tekrarlanamaz.");
        }

        return profiles;
    }

    public static IReadOnlyList<DiseaseEncyclopediaEntry> LoadEncyclopedia(string path)
    {
        EncyclopediaDocument document = Read<EncyclopediaDocument>(path);
        DiseaseEncyclopediaEntry[] entries = document.Entries.Select(item => new DiseaseEncyclopediaEntry(
            item.DiseaseId, item.TurkishName, item.Category, item.Summary, item.TypicalFindings, item.RequiredSpecialty,
            item.EducationalInterventionCategory,
            item.Sources.Select(source => new KnowledgeSource(source.Title, source.Publisher, source.Url)))).ToArray();
        if (entries.Select(e => e.DiseaseId).Distinct(StringComparer.Ordinal).Count() != entries.Length)
        {
            throw new InvalidDataException("Ansiklopedide aynı hastalık kimliği iki kez bulunamaz.");
        }

        return entries;
    }

    private static PatientProfile ToProfile(ProfileDocument item) => new(
        item.ProfileId, item.Name, item.HiddenDiseaseId, item.MinimumAge, item.MaximumAge, item.Weight, item.HotspotRegionKey,
        item.RequiredSpecialty, item.RequiredEquipment,
        new HospitalResource(item.Need.GeneralBeds, item.Need.IcuBeds, item.Need.OperatingRooms),
        item.InterventionCategory, item.InterventionMinutes,
        item.Variants.Select(variant => new PresentationVariant(
            variant.VariantId,
            variant.Name,
            variant.Symptoms.ToDictionary(
                pair => pair.Key,
                pair => Enum.TryParse(pair.Value, true, out SymptomStatus status) && Enum.IsDefined(status)
                    ? status
                    : throw new InvalidDataException($"{variant.VariantId}: geçersiz belirti durumu '{pair.Value}'.")),
            Range(variant.Systolic), Range(variant.Diastolic), Range(variant.Temperature), Range(variant.Pain),
            variant.Labs?.ToDictionary(pair => pair.Key, pair => Range(pair.Value)!))));

    private static VitalRange? Range(double[]? values)
    {
        if (values is null)
        {
            return null;
        }

        if (values.Length != 2)
        {
            throw new InvalidDataException("Ölçüm aralığı iki sayıdan oluşmalıdır.");
        }

        return new VitalRange(values[0], values[1]);
    }

    private static T Read<T>(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Veri dosyası bulunamadı: {path}", path);
        }

        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options)
            ?? throw new InvalidDataException($"Veri dosyası boş: {path}");
    }

    private static void EnsureUnique(IEnumerable<Guid> ids, string label)
    {
        Guid[] list = ids.ToArray();
        if (list.Distinct().Count() != list.Length)
        {
            throw new InvalidDataException($"Yinelenen {label} anahtarı.");
        }
    }

    private sealed class SetupDocument
    {
        public List<HospitalDocument> Hospitals { get; set; } = [];
        public List<AmbulanceDocument> Ambulances { get; set; } = [];
        public List<PlannedDocument> PlannedOperations { get; set; } = [];
    }

    private sealed class HospitalDocument
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string EntranceNodeKey { get; set; } = string.Empty;
        public List<string> Specialties { get; set; } = [];
        public List<string> Equipment { get; set; } = [];
        public int GeneralBeds { get; set; }
        public int IcuBeds { get; set; }
        public int OperatingRooms { get; set; }
    }

    private sealed class AmbulanceDocument
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string StationNodeKey { get; set; } = string.Empty;
    }

    private sealed class PlannedDocument
    {
        public string Label { get; set; } = string.Empty;
        public int OperatingRooms { get; set; }
        public int IcuBeds { get; set; }
        public double Benefit { get; set; }
        public double DelayPenalty { get; set; }
    }

    private sealed class ProfilesDocument
    {
        public List<ProfileDocument> Profiles { get; set; } = [];
    }

    private sealed class ProfileDocument
    {
        public string ProfileId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string HiddenDiseaseId { get; set; } = string.Empty;
        public int MinimumAge { get; set; }
        public int MaximumAge { get; set; }
        public double Weight { get; set; } = 1;
        public string? HotspotRegionKey { get; set; }
        public string RequiredSpecialty { get; set; } = string.Empty;
        public List<string> RequiredEquipment { get; set; } = [];
        public NeedDocument Need { get; set; } = new();
        public string InterventionCategory { get; set; } = string.Empty;
        public double InterventionMinutes { get; set; }
        public List<VariantDocument> Variants { get; set; } = [];
    }

    private sealed class NeedDocument
    {
        public int GeneralBeds { get; set; }
        public int IcuBeds { get; set; }
        public int OperatingRooms { get; set; }
    }

    private sealed class VariantDocument
    {
        public string VariantId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Dictionary<string, string> Symptoms { get; set; } = [];
        public double[]? Systolic { get; set; }
        public double[]? Diastolic { get; set; }
        public double[]? Temperature { get; set; }
        public double[]? Pain { get; set; }
        public Dictionary<string, double[]>? Labs { get; set; }
    }

    private sealed class EncyclopediaDocument
    {
        public List<EntryDocument> Entries { get; set; } = [];
    }

    private sealed class EntryDocument
    {
        public string DiseaseId { get; set; } = string.Empty;
        public string TurkishName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public List<string> TypicalFindings { get; set; } = [];
        public string RequiredSpecialty { get; set; } = string.Empty;
        public string EducationalInterventionCategory { get; set; } = string.Empty;
        public List<SourceDocument> Sources { get; set; } = [];
    }

    private sealed class SourceDocument
    {
        public string Title { get; set; } = string.Empty;
        public string Publisher { get; set; } = string.Empty;
        public string? Url { get; set; }
    }
}
