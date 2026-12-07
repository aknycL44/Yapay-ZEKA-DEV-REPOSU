using System.Windows.Controls;
using SmartHospital.Core.Knowledge;

namespace SmartHospital.UI.Views;

/// <summary>P2 genişletilebilir hastalık ve eğitim amaçlı tedavi ansiklopedisi; bilgi tabanı kurallarıyla birlikte.</summary>
public partial class EncyclopediaView : UserControl
{
    private AppServices services = null!;

    // Teknik kural ifadelerini Türkçe cümleye çeviren ortak yardımcı (RuleTranslator.cs).
    private RuleTranslator translator = null!;

    public EncyclopediaView()
    {
        InitializeComponent();
    }

    public void Initialize(AppServices appServices)
    {
        services = appServices;
        translator = new RuleTranslator(services.DiseaseName);
        EntryList.ItemsSource = services.Encyclopedia;
        RuleList.ItemsSource = services.Catalog.Rules.OrderByDescending(r => r.Priority).ThenBy(r => r.RuleId)
            // Listede İngilizce kural adı yerine kuralın Türkçe sonucunu gösteriyoruz: "R003 → Muhtemel hastalık: Migren".
            .Select(r => new RuleOption(r, $"{r.RuleId} → {RuleTranslator.Capitalize(translator.Fact(r.Conclusion))} (öncelik {r.Priority})")).ToArray();
        EntryList.SelectedIndex = 0;
        RuleList.SelectedIndex = 0;
    }

    private void Entry_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (EntryList.SelectedItem is not DiseaseEncyclopediaEntry entry)
        {
            return;
        }

        NameText.Text = $"{entry.TurkishName}  ({entry.DiseaseId})";
        CategoryText.Text = entry.Category;
        SummaryText.Text = entry.Summary;
        FindingsText.Text = "• " + string.Join("\n• ", entry.TypicalFindings);
        CareText.Text = $"Uzmanlık: {entry.RequiredSpecialty}\nEğitim müdahale kategorisi: {entry.EducationalInterventionCategory}";
        string[] profiles = services.Profiles.Where(p => p.HiddenDiseaseId == entry.DiseaseId)
            .Select(p => $"{p.ProfileId} · {p.Name} ({p.MinimumAge}–{p.MaximumAge} yaş, {p.Variants.Count} varyant)").ToArray();
        string[] rules = services.Catalog.Rules.Where(r => r.Conclusion.Value == entry.DiseaseId).Select(r => r.RuleId).ToArray();
        ProfileText.Text = (profiles.Length == 0 ? "Bu hastalık için üretim profili yok." : string.Join("\n", profiles)) +
                           (rules.Length == 0 ? "\nBilgi tabanında bu hastalığı doğrudan öneren kural yok; sevk kuralları ve hastane değerlendirmesi kullanılır."
                                              : $"\nÖneren kurallar: {string.Join(", ", rules)}");
        SourcesText.Text = entry.Sources.Count == 0 ? "Kaynak belirtilmemiş." : string.Join("\n", entry.Sources.Select(s => "• " + s));
    }

    // Listeden bir kural seçildiğinde çalışır ve alttaki metin kutusunu (RuleText) doldurur.
    private void Rule_Changed(object sender, SelectionChangedEventArgs e)
    {
        // Seçili öğe bir kural değilse (ör. liste boşsa) hiçbir şey yapma.
        if (RuleList.SelectedItem is RuleOption { Rule: var rule })
        {
            // 1) Türkçe açıklama: her koşulu düz cümleye çevirip "ve" ile birleştiriyoruz.
            //    Örnek: "baş ağrısı varsa ve ışık hassasiyeti varsa"
            string turkceKosullar = string.Join(" ve ", rule.Conditions.Select(translator.Condition));

            // 2) Teknik hâl: bilgi tabanındaki asıl biçim (ekip arkadaşlarımız için korunuyor).
            string teknikKosullar = string.Join("\n  VE ", rule.Conditions.Select(Format));

            // 3) İkisini tek metinde birleştirip ekrana yazıyoruz. "\n" yeni satır demek.
            RuleText.Text =
                $"{rule.RuleId} · öncelik {rule.Priority}\n\n" +
                $"Ne anlama geliyor?\n" +
                $"  Eğer hastada {turkceKosullar}\n" +
                $"  → {translator.Fact(rule.Conclusion)}\n\n" +
                $"Bilgi tabanındaki teknik hâli ({rule.RuleName}):\n" +
                $"EĞER\n  {teknikKosullar}\nO HALDE\n  {Format(rule.Conclusion)}";
        }
    }

    private string Format(MedicalFact fact)
    {
        string value = fact.Subject == "Disease" ? $"{fact.Value} ({services.DiseaseName(fact.Value)})" : fact.Value;
        return fact.Predicate == "Comparison"
            ? $"{fact.Subject} {fact.Operator} {fact.Value}"
            : $"{Display.Symptom(fact.Subject)} · {fact.Predicate} = {value}";
    }

    private sealed record RuleOption(MedicalRule Rule, string Label);
}
