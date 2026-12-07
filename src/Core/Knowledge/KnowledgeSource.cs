namespace SmartHospital.Core.Knowledge;

/// <summary>
/// Ansiklopedi girdisinin bibliyografik kaynağı. URL yalnızca bilgi amaçlıdır;
/// uygulamanın çalışması bağlantının açılmasına bağlı değildir.
/// </summary>
public sealed class KnowledgeSource
{
    public string Title { get; }
    public string Publisher { get; }
    public string? Url { get; }

    public KnowledgeSource(string title, string publisher, string? url)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(publisher))
        {
            throw new ArgumentException("Kaynak başlığı ve yayıncısı boş olamaz.");
        }

        Title = title.Trim();
        Publisher = publisher.Trim();
        Url = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
    }

    public override string ToString() => Url is null ? $"{Title} — {Publisher}" : $"{Title} — {Publisher} ({Url})";
}

/// <summary>
/// Eğitim amaçlı hastalık ansiklopedisi girdisi. İlaç/doz veya gerçek klinik protokol içermez.
/// </summary>
public sealed class DiseaseEncyclopediaEntry
{
    public string DiseaseId { get; }
    public string TurkishName { get; }
    public string Category { get; }
    public string Summary { get; }
    public IReadOnlyList<string> TypicalFindings { get; }
    public string RequiredSpecialty { get; }
    public string EducationalInterventionCategory { get; }
    public IReadOnlyList<KnowledgeSource> Sources { get; }

    public DiseaseEncyclopediaEntry(string diseaseId, string turkishName, string category, string summary,
        IEnumerable<string> typicalFindings, string requiredSpecialty, string educationalInterventionCategory,
        IEnumerable<KnowledgeSource> sources)
    {
        if (string.IsNullOrWhiteSpace(diseaseId) || string.IsNullOrWhiteSpace(turkishName) ||
            string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(summary))
        {
            throw new ArgumentException("Ansiklopedi girdisinin kimlik, ad, kategori ve özeti boş olamaz.");
        }

        DiseaseId = diseaseId.Trim();
        TurkishName = turkishName.Trim();
        Category = category.Trim();
        Summary = summary.Trim();
        TypicalFindings = (typicalFindings ?? []).ToArray();
        RequiredSpecialty = requiredSpecialty?.Trim() ?? string.Empty;
        EducationalInterventionCategory = educationalInterventionCategory?.Trim() ?? string.Empty;
        Sources = (sources ?? []).ToArray();
    }
}
