using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using SmartHospital.Core.Fuzzy;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Patients;
using SmartHospital.ExpertSystem;
using SmartHospital.Simulation;

namespace SmartHospital.UI.Views;

/// <summary>
/// Karar açıklama ekranı: çıkarım, bulanık triyaj ve hastane seçimi sonuçlarını ilgili modüllerin
/// ürettiği izlerden gösterir. Hiçbir hesap burada tekrarlanmaz.
/// </summary>
public partial class CaseView : UserControl
{
    private readonly InferenceExplainer explainer = new();
    private AppServices services = null!;

    // Teknik olguları Türkçe cümleye çeviren ortak yardımcı (RuleTranslator.cs).
    private RuleTranslator translator = null!;
    private CaseRecord? current;

    public CaseView()
    {
        InitializeComponent();
    }

    public void Initialize(AppServices appServices)
    {
        services = appServices;
        translator = new RuleTranslator(services.DiseaseName);
        VerifyPicker.ItemsSource = services.Encyclopedia;
        RefreshCases();
    }

    public void ShowCase(CaseRecord record)
    {
        RefreshCases();
        CasePicker.SelectedItem = CasePicker.Items.OfType<CaseOption>().FirstOrDefault(o => o.Record.Case.CaseId == record.Case.CaseId);
    }

    public void RefreshCases()
    {
        Guid? selected = current?.Case.CaseId;
        CaseOption[] options = services.Engine.Records.OrderByDescending(r => r.Case.CreatedAtUtc)
            .Select(r => new CaseOption(r, $"{r.Patient.FullName} ({r.Case.AgeAtCase}) · {CaseStatusRules.DisplayName(r.Case.Status)}")).ToArray();
        CasePicker.ItemsSource = options;
        CasePicker.SelectedItem = options.FirstOrDefault(o => o.Record.Case.CaseId == selected) ?? options.FirstOrDefault();
        if (options.Length == 0)
        {
            Show(null);
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshCases();

    private void Case_Changed(object sender, SelectionChangedEventArgs e) => Show((CasePicker.SelectedItem as CaseOption)?.Record);

    private void Show(CaseRecord? record)
    {
        current = record;
        if (record is null)
        {
            Summary.Text = "Henüz vaka yok. “Şehir ve Simülasyon” sekmesinden hasta ekleyin.";
            StepGrid.ItemsSource = null;
            MembershipGrid.ItemsSource = null;
            RuleGrid.ItemsSource = null;
            CandidateGrid.ItemsSource = null;
            FuzzyCanvas.Children.Clear();
            return;
        }

        PatientCase c = record.Case;
        Summary.Text = $"{record.Patient.FullName} · {c.AgeAtCase} yaş · {CaseStatusRules.DisplayName(c.Status)} · olay yeri {services.NodeName(c.IncidentNodeId)}\n{Display.Vitals(c)}";
        ShowInference(record);
        ShowTriage(record.Triage);
        ShowSelection(record);
    }

    private void ShowInference(CaseRecord record)
    {
        InferenceResult? result = record.Inference;
        FactsText.Text = record.InitialFacts.Count == 0
            ? "Çıkarım olay yerine ulaşıldığında, yalnızca gözlenen bulgular ve doğrulanmış geçmişle çalışır (gizli senaryo kullanılmaz)."
            // Başlangıç olgularını da Türkçe gösteriyoruz: "ateş var, yaş = 33" gibi.
            : "Başlangıçta bilinenler: " + string.Join(", ", record.InitialFacts.Select(f => translator.Fact(f.Proposition)));
        if (result is null)
        {
            StepGrid.ItemsSource = null;
            WhyPicker.ItemsSource = null;
            ExplanationBox.Text = string.Empty;
            return;
        }

        // Hiçbir kural çalışmadıysa boş tablo yerine kullanıcıya nedenini söylüyoruz.
        if (result.Steps.Count == 0)
        {
            StepGrid.ItemsSource = null;
            WhyPicker.ItemsSource = null;
            ExplanationBox.Text =
                "Bu hasta için hiçbir kural çalışmadı.\n\n" +
                "Bilgi tabanındaki kuralların hiçbirinin koşulu bu hastanın bilinen bulgularıyla tam olarak sağlanmadı. " +
                "Bu yüzden açıklanacak bir sonuç yok. Hastane seçimi yine de belirtilere göre yapıldı (sağdaki panel).";
            return;
        }

        // Adım tablosu: her satır bir kuralın çalışmasıdır. "Yeni olgu" sütunu Türkçe cümle olarak gösterilir.
        StepGrid.ItemsSource = result.Steps.Select(step => new StepRow(
            step.StepNumber,
            $"{step.SelectedRuleId} · {step.SelectionReason}",
            string.Join(", ", step.Candidates.Select(c => $"{c.RuleId}(ö{c.Priority})")),
            RuleTranslator.Capitalize(translator.Fact(step.ProducedFact.Proposition)),
            step.HasConflict && step.BlockingFact is { } b ? $"Engelleyen: {translator.Fact(b.Proposition)}" : "—")).ToArray();

        // "Neden?" listesi: kuralların ürettiği her yeni bilgi, Türkçe cümlesiyle bir seçenek olur.
        WhyPicker.ItemsSource = result.FinalFacts.Where(f => f.Source == FactSource.Derived)
            .Select(f => new WhyOption(f.Proposition, RuleTranslator.Capitalize(translator.Fact(f.Proposition))))
            .ToArray();
        WhyPicker.SelectedIndex = WhyPicker.Items.Count > 0 ? 0 : -1;

        string hypotheses = result.Hypotheses.Count == 0
            ? "Hiçbir hastalık kuralı tetiklenmedi."
            : "Olası tanılar (doğrulanmış değil): " + string.Join(", ", result.Hypotheses.Select(h => $"{services.DiseaseName(h.DiseaseId)} [{h.RuleId}]"));
        ExplanationBox.Text = hypotheses + "\n\n" + explainer.ExplainResult(result);
    }

    private void Why_Click(object sender, RoutedEventArgs e)
    {
        if (current?.Inference is { } result && WhyPicker.SelectedItem is WhyOption option)
        {
            // Önce Türkçe neden zinciri, altında çıkarım motorunun kendi teknik açıklaması.
            ExplanationBox.Text = translator.ExplainWhy(result, option.Proposition) +
                                  "\n\n— Teknik ayrıntı (çıkarım motorunun kaydı) —\n" +
                                  explainer.ExplainWhy(result, option.Proposition);
        }
    }

    private void ShowTriage(TriageResult? triage)
    {
        if (triage is null)
        {
            TriageText.Text = "Bulanık triyaj olay yerinde yapılır.";
            MembershipGrid.ItemsSource = null;
            RuleGrid.ItemsSource = null;
            FuzzyCanvas.Children.Clear();
            return;
        }

        TriageText.Text = $"Öncelik: {Display.Priority(triage.Priority)} · aciliyet puanı {Display.Number(triage.UrgencyScore, "0.0")}\n" +
                          $"Centroid = Σ(x·μ) / Σμ = {Display.Number(triage.CentroidNumerator, "0.0")} / {Display.Number(triage.CentroidDenominator, "0.00")} · {triage.StatusMessage}";
        MembershipGrid.ItemsSource = triage.Memberships.Where(m => m.Degree > 0).Select(m => new MembershipRow(
            Display.FuzzyVariable(m.VariableName), Display.FuzzyTerm(m.TermName), Display.Number(m.InputValue, "0.#"), Display.Number(m.Degree, "0.00"))).ToArray();
        RuleGrid.ItemsSource = triage.RuleTraces.OrderByDescending(r => r.FiringStrength).Select(r => new RuleRow(
            $"{r.RuleId}: {r.RuleText}", $"{Display.FuzzyOperator(r.Operator)} → {Display.Number(r.FiringStrength, "0.00")}",
            Display.FuzzyTerm(r.OutputTerm) + (r.IsTriggered ? " ✓" : string.Empty))).ToArray();
        DrawFuzzy();
    }

    private void FuzzyCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => DrawFuzzy();

    private void DrawFuzzy()
    {
        FuzzyCanvas.Children.Clear();
        if (current?.Triage is not { } triage || triage.AggregatedOutput.Count == 0)
        {
            return;
        }

        double w = Math.Max(FuzzyCanvas.ActualWidth, 100), h = Math.Max(FuzzyCanvas.ActualHeight, 60);
        double minX = triage.AggregatedOutput.Min(p => p.X), maxX = Math.Max(triage.AggregatedOutput.Max(p => p.X), minX + 1);
        Point Map(double x, double m) => new(8 + (x - minX) / (maxX - minX) * (w - 16), h - 16 - m * (h - 26));

        var fill = new Polygon { Fill = new SolidColorBrush(Color.FromArgb(90, 0x4F, 0xD8, 0xB0)), Stroke = new SolidColorBrush(Color.FromRgb(0x4F, 0xD8, 0xB0)), StrokeThickness = 1.5 };
        fill.Points.Add(Map(minX, 0));
        foreach (FuzzyPoint point in triage.AggregatedOutput)
        {
            fill.Points.Add(Map(point.X, point.Membership));
        }

        fill.Points.Add(Map(maxX, 0));
        FuzzyCanvas.Children.Add(fill);
        FuzzyCanvas.Children.Add(new Line { X1 = 8, X2 = w - 8, Y1 = h - 16, Y2 = h - 16, Stroke = Brushes.Gray });
        foreach (double tick in new[] { 0, 25, 50, 75, 100 }.Where(t => t >= minX && t <= maxX))
        {
            var label = new TextBlock { Text = tick.ToString(Display.Tr), FontSize = 9, Foreground = Brushes.Gray };
            Canvas.SetLeft(label, Map(tick, 0).X - 6);
            Canvas.SetTop(label, h - 14);
            FuzzyCanvas.Children.Add(label);
        }

        if (triage.UrgencyScore is { } score)
        {
            Point top = Map(score, 1), bottom = Map(score, 0);
            FuzzyCanvas.Children.Add(new Line { X1 = top.X, X2 = bottom.X, Y1 = top.Y, Y2 = bottom.Y, Stroke = Brushes.Gold, StrokeThickness = 2, StrokeDashArray = [3, 2] });
            var text = new TextBlock { Text = $"Centroid {Display.Number(score, "0.0")}", Foreground = Brushes.Gold, FontSize = 10.5 };
            Canvas.SetLeft(text, Math.Min(top.X + 4, w - 90));
            Canvas.SetTop(text, top.Y);
            FuzzyCanvas.Children.Add(text);
        }
    }

    private void ShowSelection(CaseRecord record)
    {
        NeedText.Text = record.Need is { } need
            ? $"İhtiyaç: {need.Specialty}{(need.Equipment.Count > 0 ? " + " + string.Join(", ", need.Equipment) : string.Empty)} · {need.Resources}\n{need.Rationale}"
            : "Hastane ihtiyacı olay yerindeki değerlendirmeden sonra belirlenir.";
        HospitalSelectionResult? selection = record.Selection;
        CandidateGrid.ItemsSource = selection?.Candidates.Select(c => new CandidateRow(
            (c.HospitalId == selection.SelectedHospitalId ? "★ " : string.Empty) + c.HospitalName,
            Display.Minutes(c.TravelSeconds), c.Available.ToString(), c.Reason)).ToArray();
        SelectionText.Text = selection?.Explanation ?? record.ProblemNote ?? string.Empty;

        PatientCase c = record.Case;
        VerifiedText.Text = c.VerifiedDiseaseId is null
            ? "Henüz doğrulanmış tanı yok. Çıkarım sonucu tek başına doğrulanmış tanı sayılmaz; öğrenen ajan yalnızca doğrulanmış kayıtları kullanır."
            : $"{services.DiseaseName(c.VerifiedDiseaseId)} · kaynak: {c.VerificationSource}";
        VerifyPanel.Visibility = c.VerifiedDiseaseId is null && c.Status >= CaseStatus.MedicallyEvaluated ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Verify_Click(object sender, RoutedEventArgs e)
    {
        if (current is null || VerifyPicker.SelectedItem is not DiseaseEncyclopediaEntry entry)
        {
            return;
        }

        services.Engine.VerifyManually(current, entry.DiseaseId);
        ShowSelection(current);
        services.NotifyDataChanged();
    }

    private sealed record CaseOption(CaseRecord Record, string Label);
    private sealed record WhyOption(MedicalFact Proposition, string Label);
    private sealed record StepRow(int Step, string Rule, string Candidates, string Produced, string Conflict);
    private sealed record MembershipRow(string Variable, string Term, string Input, string Degree);
    private sealed record RuleRow(string Rule, string Strength, string Output);
    private sealed record CandidateRow(string Name, string Travel, string Free, string Reason);
}
