using System.Windows;
using System.Windows.Controls;
using SmartHospital.Core.Patients;
using SmartHospital.Simulation;

namespace SmartHospital.UI.Views;

/// <summary>
/// P1 kalıcı hasta kimliği ve sağlık geçmişi: SQLite'taki hastalar, vakaları ve geçmişleri.
/// Eski hasta çağrıldığında aynı PatientId ile yeni CaseId açılır; önceki vakalar değişmez.
/// </summary>
public partial class PatientsView : UserControl
{
    private AppServices services = null!;
    private PatientRow[] all = [];

    public PatientsView()
    {
        InitializeComponent();
    }

    public event Action<CaseRecord>? CaseCreated;

    public void Initialize(AppServices appServices)
    {
        services = appServices;
        Reload();
    }

    public void Reload()
    {
        Guid? selected = services.SelectedPatient?.PatientId;
        DateOnly today = DateOnly.FromDateTime(services.Engine.NowUtc.UtcDateTime);
        all = services.Database.GetPatients().Select(p => new PatientRow(p, p.FullName, p.BirthDate.ToString("dd.MM.yyyy"),
            p.AgeOn(today), p.Sex == PatientSex.Female ? "Kadın" : "Erkek", p.PatientId.ToString()[..8])).ToArray();
        (int patients, int cases, int history) = services.Database.Counts();
        DbText.Text = $"{patients} hasta · {cases} vaka · {history} geçmiş kaydı · {services.Database.FilePath}";
        ApplyFilter();
        PatientGrid.SelectedItem = PatientGrid.Items.OfType<PatientRow>().FirstOrDefault(r => r.Patient.PatientId == selected);
    }

    private void ApplyFilter()
    {
        string filter = FilterBox.Text.Trim();
        PatientGrid.ItemsSource = string.IsNullOrEmpty(filter)
            ? all
            : all.Where(r => r.Name.Contains(filter, StringComparison.CurrentCultureIgnoreCase)).ToArray();
    }

    private void Filter_Changed(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void Refresh_Click(object sender, RoutedEventArgs e) => Reload();

    private void Patient_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (PatientGrid.SelectedItem is not PatientRow row)
        {
            return;
        }

        services.SelectedPatient = row.Patient;
        IReadOnlyList<PatientCase> cases = services.Database.GetCases(row.Patient.PatientId);
        CasesTitle.Text = $"{row.Name} · {cases.Count} vaka";
        CaseGrid.ItemsSource = cases.OrderByDescending(c => c.CreatedAtUtc).Select(c => new CaseRow(c,
            c.CreatedAtUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
            c.Origin switch { CaseOrigin.Manual => "Manuel", CaseOrigin.Recalled => "Yeniden çağrı", _ => "Rastgele" },
            CaseStatusRules.DisplayName(c.Status), Display.Priority(c.TriagePriority), services.HospitalName(c.SelectedHospitalId),
            services.DiseaseName(c.VerifiedDiseaseId), c.CaseId.ToString()[..8])).ToArray();
        HistoryGrid.ItemsSource = services.Database.GetHistory(row.Patient.PatientId).Entries.OrderByDescending(h => h.RecordedAtUtc)
            .Select(h => new HistoryRow(h.RecordedAtUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm"), h.IsVerified ? "Evet" : "Hayır", h.Summary)).ToArray();
        CaseDetail.Text = string.Empty;
    }

    private void Case_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (CaseGrid.SelectedItem is CaseRow row)
        {
            CaseDetail.Text = $"{Display.Vitals(row.Case)}\nOlay yeri: {services.NodeName(row.Case.IncidentNodeId)} · çıkarım önerileri: " +
                              (row.Case.SuspectedDiseaseIds.Count == 0 ? "yok" : string.Join(", ", row.Case.SuspectedDiseaseIds.Select(services.DiseaseName))) +
                              (row.Case.LastNote is null ? string.Empty : "\nSon not: " + row.Case.LastNote);
        }
    }

    private void Recall_Click(object sender, RoutedEventArgs e)
    {
        if (services.SelectedPatient is not { } patient)
        {
            MessageBox.Show("Önce listeden bir hasta seçin.", "Hasta çağırma", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (services.Engine.Records.Any(r => r.Patient.PatientId == patient.PatientId && r.Case.IsActive))
        {
            MessageBox.Show($"{patient.FullName} için zaten açık bir vaka var.", "Hasta çağırma", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            CaseRecord record = services.Engine.AddGenerated(services.Generator.Recall(services.Random, patient, services.Engine.NowUtc));
            Reload();
            CaseCreated?.Invoke(record);
        }
        catch (InvalidOperationException error)
        {
            MessageBox.Show(error.Message, "Hasta çağırma", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private sealed record PatientRow(Patient Patient, string Name, string Birth, int Age, string Sex, string Id);
    private sealed record CaseRow(PatientCase Case, string Date, string Origin, string Status, string Priority, string Hospital, string Diagnosis, string Id);
    private sealed record HistoryRow(string Date, string Verified, string Summary);
}
