using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Patients;

namespace SmartHospital.UI;

/// <summary>
/// Elle hasta ve vaka girişi (P1 manuel üretim). Girilen değerler Core modellerinin kendi
/// doğrulamalarından geçer; geçersiz değer açıklamalı hata olarak gösterilir.
/// </summary>
public partial class ManualCaseWindow : Window
{
    private readonly AppServices services;
    private readonly SymptomChoice[] symptoms;

    public ManualCaseWindow(AppServices services)
    {
        InitializeComponent();
        this.services = services;
        SexBox.ItemsSource = new[] { "Kadın", "Erkek" };
        SexBox.SelectedIndex = 0;
        symptoms = Display.SymptomCodes.Select(code => new SymptomChoice(code, Display.Symptom(code))).ToArray();
        symptoms.First(s => s.Code == "FEVER").Selected = "Var";
        symptoms.First(s => s.Code == "COUGH").Selected = "Var";
        SymptomList.ItemsSource = symptoms;
        PatientPicker.ItemsSource = services.Database.GetPatients()
            .Select(p => new PatientOption(p, $"{p.FullName} · doğum {p.BirthDate:yyyy} · {p.PatientId.ToString()[..8]}")).ToArray();
        StreetPicker.ItemsSource = services.Map.Streets.OrderBy(s => s.Name, StringComparer.Create(Display.Tr, false)).ToArray();
        StreetPicker.SelectedIndex = 0;
    }

    public (Patient Patient, PatientCase Case)? Result { get; private set; }

    private void PatientMode_Changed(object sender, RoutedEventArgs e)
    {
        if (NewPatientPanel is null)
        {
            return;
        }

        bool existing = ExistingPatient.IsChecked == true;
        NewPatientPanel.Visibility = existing ? Visibility.Collapsed : Visibility.Visible;
        PatientPicker.Visibility = existing ? Visibility.Visible : Visibility.Collapsed;
        if (existing && PatientPicker.SelectedIndex < 0 && PatientPicker.Items.Count > 0)
        {
            PatientPicker.SelectedIndex = 0;
        }
    }

    private void Street_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (StreetPicker.SelectedItem is Street street)
        {
            NodePicker.ItemsSource = services.Map.NodesOf(street).Select(id => services.Map.BaseGraph.Nodes[id])
                .Where(n => n.Kind == NodeKind.Intersection).ToArray();
            NodePicker.SelectedIndex = 0;
        }
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            DateTimeOffset now = services.Engine.NowUtc;
            Patient patient;
            int age;
            CaseOrigin origin;
            if (ExistingPatient.IsChecked == true)
            {
                patient = (PatientPicker.SelectedItem as PatientOption)?.Patient ?? throw new ArgumentException("Kayıtlı bir hasta seçin.");
                if (services.Engine.Records.Any(r => r.Patient.PatientId == patient.PatientId && r.Case.IsActive))
                {
                    throw new ArgumentException("Bu hasta için zaten açık bir vaka var.");
                }

                age = patient.AgeOn(DateOnly.FromDateTime(now.UtcDateTime));
                origin = CaseOrigin.Recalled;
            }
            else
            {
                age = ParseInt(AgeBox.Text, "Yaş") ?? throw new ArgumentException("Yaş girilmelidir.");
                if (age is < 0 or > 120)
                {
                    throw new ArgumentException("Yaş 0 ile 120 arasında olmalıdır.");
                }

                DateOnly today = DateOnly.FromDateTime(now.UtcDateTime);
                patient = new Patient(Guid.NewGuid(), NameBox.Text, today.AddYears(-age).AddDays(-1),
                    SexBox.SelectedIndex == 1 ? PatientSex.Male : PatientSex.Female, now);
                origin = CaseOrigin.Manual;
            }

            // "Bilinmiyor" seçilen belirti kaydedilmez; yok (Absent) anlamına gelmez.
            var observations = symptoms
                .Select(s => new SymptomObservation(s.Code, s.Selected switch { "Var" => SymptomStatus.Present, "Yok" => SymptomStatus.Absent, _ => SymptomStatus.Unknown }))
                .Where(s => s.Status != SymptomStatus.Unknown)
                .ToList();
            var vitals = new VitalSigns(ParseInt(SystolicBox.Text, "Sistolik"), ParseInt(DiastolicBox.Text, "Diyastolik"),
                ParseDecimal(TemperatureBox.Text, "Ateş"), ParseInt(PainBox.Text, "Ağrı"), observations);
            decimal? glucose = ParseDecimal(GlucoseBox.Text, "Glikoz");
            // Negatif ölçümü kayıt oluşmadan reddet; Lab. öneki olgu dönüştürülürken eklenir.
            if (glucose is < 0m)
                throw new ArgumentException("Glikoz değeri negatif olamaz.");
            LabResult[] labs = glucose is { } g ? [new LabResult("GlucoseMgDl", g, "mg/dL")] : [];

            Street street = StreetPicker.SelectedItem as Street ?? throw new ArgumentException("Olay yeri sokağını seçin.");
            Node node = NodePicker.SelectedItem as Node ?? throw new ArgumentException("Olay yeri kavşağını seçin.");
            var patientCase = new PatientCase(Guid.NewGuid(), patient.PatientId, origin, now, age, vitals, labs, node.NodeId);
            patientCase.SetIncidentStreet(street.StreetId);
            Result = (patient, patientCase);
            DialogResult = true;
        }
        catch (Exception error) when (error is ArgumentException or FormatException or InvalidOperationException)
        {
            ErrorText.Text = error.Message;
        }
    }

    private static int? ParseInt(string text, string label)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return int.TryParse(text.Trim(), NumberStyles.Integer, Display.Tr, out int value)
            ? value
            : throw new FormatException($"{label} bir tam sayı olmalıdır.");
    }

    private static decimal? ParseDecimal(string text, string label)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        string normalised = text.Trim().Replace('.', ',');
        return decimal.TryParse(normalised, NumberStyles.Number, Display.Tr, out decimal value)
            ? value
            : throw new FormatException($"{label} sayısal olmalıdır.");
    }

    private sealed record PatientOption(Patient Patient, string Label);

    private sealed class SymptomChoice(string code, string label) : INotifyPropertyChanged
    {
        private string selected = "Bilinmiyor";

        public string Code { get; } = code;
        public string Label { get; } = label;
        public string[] Options { get; } = ["Var", "Yok", "Bilinmiyor"];

        public string Selected
        {
            get => selected;
            set
            {
                selected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
