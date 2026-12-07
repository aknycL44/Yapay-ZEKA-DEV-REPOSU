using System.Globalization;
using System.Windows.Media;
using SmartHospital.Core.Fuzzy;
using SmartHospital.Core.GameTheory;
using SmartHospital.Core.Patients;
using SmartHospital.Core.Search;

namespace SmartHospital.UI;

/// <summary>Arayüzde kullanılan Türkçe etiketler ve sayı biçimleri.</summary>
internal static class Display
{
    public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static string Number(double? value, string format = "0.##") => value?.ToString(format, Tr) ?? "—";

    public static string Minutes(double? seconds) => seconds is null ? "—" : (seconds.Value / 60).ToString("0.0", Tr) + " dk";

    public static string Algorithm(SearchAlgorithm algorithm) => algorithm switch
    {
        SearchAlgorithm.Bfs => "BFS",
        SearchAlgorithm.Dfs => "DFS",
        SearchAlgorithm.Ucs => "UCS",
        SearchAlgorithm.GreedyBestFirst => "Greedy Best-First",
        SearchAlgorithm.AStar => "A*",
        _ => algorithm.ToString()
    };

    public static string AlgorithmOrder(SearchAlgorithm algorithm) => algorithm switch
    {
        SearchAlgorithm.Bfs => "OPEN kuyruk (FIFO)",
        SearchAlgorithm.Dfs => "OPEN yığın (LIFO)",
        SearchAlgorithm.Ucs => "OPEN g'ye göre",
        SearchAlgorithm.GreedyBestFirst => "OPEN h'ye göre",
        SearchAlgorithm.AStar => "OPEN f = g + h'ye göre",
        _ => string.Empty
    };

    public static string Status(SearchStatus status) => status switch
    {
        SearchStatus.PathFound => "Rota bulundu",
        SearchStatus.AlreadyAtGoal => "Zaten hedefte",
        SearchStatus.TargetUnreachable => "Hedefe ulaşılamadı",
        _ => status.ToString()
    };

    public static string Priority(TriagePriority? priority) => priority switch
    {
        TriagePriority.Critical => "Kritik",
        TriagePriority.High => "Yüksek",
        TriagePriority.Medium => "Orta",
        TriagePriority.Low => "Düşük",
        TriagePriority.Indeterminate => "Belirsiz",
        _ => "—"
    };

    public static Color PriorityColor(TriagePriority? priority) => priority switch
    {
        TriagePriority.Critical => Color.FromRgb(0xEF, 0x4B, 0x4B),
        TriagePriority.High => Color.FromRgb(0xF2, 0x8C, 0x38),
        TriagePriority.Medium => Color.FromRgb(0xF2, 0xD0, 0x44),
        TriagePriority.Low => Color.FromRgb(0x5C, 0xD6, 0x7A),
        _ => Color.FromRgb(0xB8, 0xC4, 0xCE)
    };

    public static string Symptom(string code) => code switch
    {
        "FEVER" => "Ateş",
        "COUGH" => "Öksürük",
        "HEADACHE" => "Baş ağrısı",
        "LIGHT_SENSITIVITY" => "Işık hassasiyeti",
        "CHEST_PAIN" => "Göğüs ağrısı",
        "EXCESSIVE_THIRST" => "Aşırı susama",
        "FREQUENT_URINATION" => "Sık idrara çıkma",
        "ABDOMINAL_PAIN" => "Karın ağrısı",
        _ => code
    };

    public static readonly string[] SymptomCodes =
        ["FEVER", "COUGH", "HEADACHE", "LIGHT_SENSITIVITY", "CHEST_PAIN", "EXCESSIVE_THIRST", "FREQUENT_URINATION", "ABDOMINAL_PAIN"];

    public static string SymptomStatusText(SymptomStatus status) => status switch
    {
        SymptomStatus.Present => "Var",
        SymptomStatus.Absent => "Yok",
        _ => "Bilinmiyor"
    };

    public static string Vitals(PatientCase c)
    {
        VitalSigns v = c.Observations;
        string symptoms = v.Symptoms.Count == 0
            ? "belirti kaydı yok"
            : string.Join(", ", v.Symptoms.Select(s => $"{Symptom(s.SymptomCode)}: {SymptomStatusText(s.Status)}"));
        string labs = c.LabResults.Count == 0 ? string.Empty : " · " + string.Join(", ", c.LabResults.Select(l => $"{l.LabCode} {l.Value.ToString(Tr)} {l.Unit}"));
        return $"Tansiyon {v.SystolicBloodPressure?.ToString() ?? "?"}/{v.DiastolicBloodPressure?.ToString() ?? "?"} · Ateş {v.BodyTemperature?.ToString(Tr) ?? "?"} °C · Ağrı {v.PainScore?.ToString() ?? "?"}/10{labs}\n{symptoms}";
    }

    // Bulanık mantık terimlerini (data/fuzzy-triage.json içindeki İngilizce adları) Türkçeye çevirir.
    // Aynı ad farklı değişkenlerde aynı anlama geldiği için tek tablo yeterli (ör. High = Yüksek).
    public static string FuzzyTerm(string term) => term switch
    {
        "Low" => "Düşük",
        "Normal" => "Normal",
        "MildFever" => "Hafif ateş",
        "HighFever" => "Yüksek ateş",
        "High" => "Yüksek",
        "CriticalHigh" => "Kritik yüksek",
        "Mild" => "Hafif",
        "Moderate" => "Orta",
        "Severe" => "Şiddetli",
        "Medium" => "Orta",
        "Critical" => "Kritik",
        _ => term // Tanımadığımız yeni bir terim gelirse olduğu gibi gösterilir.
    };

    // Bulanık kural operatörü: AND minimum, OR maksimum ile hesaplanır.
    public static string FuzzyOperator(string op) => op switch
    {
        "AND" => "VE (min)",
        "OR" => "VEYA (max)",
        _ => op
    };

    // Oyun hamlesini Türkçe yazar. Max = acil talepler, Min = planlı operasyonlar.
    public static string GameMove(ResourceGameMove? move)
    {
        if (move is null)
        {
            return "—";
        }

        string side = move.Player == GamePlayer.Max ? "Acil taraf (MAX)" : "Planlı taraf (MIN)";
        return move.IsPass ? $"{side} pas geçer" : $"{side} kabul eder: {move.Label}";
    }

    public static string FuzzyVariable(string name) => name switch
    {
        "BodyTemperature" => "Vücut sıcaklığı",
        "SystolicBloodPressure" => "Sistolik tansiyon",
        "DiastolicBloodPressure" => "Diyastolik tansiyon",
        "PainScore" => "Ağrı puanı",
        "Age" => "Yaş",
        "UrgencyScore" => "Aciliyet puanı",
        _ => name
    };
}
