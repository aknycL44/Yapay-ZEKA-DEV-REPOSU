using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;

namespace SmartHospital.UI;

/// <summary>
/// Bilgi tabanındaki teknik ifadeleri (ör. "FEVER Status = Present") kullanıcının anlayacağı
/// Türkçe cümlelere çevirir. Hem Ansiklopedi hem Vaka Analizi ekranı bu sınıfı kullanır.
/// Yalnızca gösterim yapar; çıkarım motorunun kararlarını değiştirmez.
/// </summary>
internal sealed class RuleTranslator
{
    // Hastalık kodunu (D001) Türkçe ada (Grip) çeviren fonksiyon. AppServices'ten verilir.
    private readonly Func<string, string> diseaseName;

    public RuleTranslator(Func<string, string> diseaseName)
    {
        this.diseaseName = diseaseName;
    }

    // Kural koşulunu Türkçe bir yan cümleye çevirir. Örnek: FEVER = Present → "ateş varsa".
    public string Condition(MedicalFact fact)
    {
        // Sayısal karşılaştırma koşulları (ör. BodyTemperature >= 38.0).
        if (fact.Predicate == "Comparison")
        {
            // Operatörü Türkçe kalıba çeviriyoruz.
            string pattern = fact.Operator switch
            {
                ">=" => "veya üzerindeyse",
                ">" => "üzerindeyse",
                "<=" => "veya altındaysa",
                "<" => "altındaysa",
                "==" => "ise",
                _ => fact.Operator ?? string.Empty
            };
            return $"{MeasurementName(fact.Subject)} {fact.Value} {pattern}";
        }

        // Önceki bir kuralın ürettiği olguya bağlı koşul (ör. R006: muhtemel hastalık grip ise).
        if (fact.Subject == "Disease")
        {
            return $"muhtemel hastalık {diseaseName(fact.Value)} ise";
        }

        if (fact.Subject == "Risk" && fact.Value == "NeedsClinicalReview")
        {
            return "klinik inceleme gerektiren bir risk varsa";
        }

        // Belirti koşulları: Present → "varsa", Absent → "yoksa".
        string state = fact.Value == "Present" ? "varsa" : fact.Value == "Absent" ? "yoksa" : fact.Value;
        return $"{Display.Symptom(fact.Subject)} {state}";
    }

    // Bir olguyu (kural sonucu veya hastanın bilinen bilgisi) Türkçe tam cümleye çevirir.
    public string Fact(MedicalFact fact)
    {
        // Özne + yüklem + değeri tek anahtarda birleştirip tanıdığımız sonuçlara bakıyoruz.
        string key = $"{fact.Subject}.{fact.Predicate}={fact.Value}";
        return key switch
        {
            "Patient.Referral=UrgentEvaluation" => "hasta acil değerlendirmeye sevk edilir",
            "Patient.Referral=ClinicalReview" => "hasta klinik değerlendirmeye sevk edilir",
            "Patient.ReviewStatus=NeedsReview" => "hastanın durumu yeniden gözden geçirilmeli",
            "Risk.Status=NeedsClinicalReview" => "klinik inceleme gerektiren bir risk var",
            "AgeGroup.Status=OlderAdult" => "hasta ileri yaş grubunda",
            "BloodPressure.ReviewStatus=ElevatedReading" => "tansiyon yüksek ölçülmüş, kontrol edilmeli",
            "Laboratory.ReviewStatus=GlucoseReviewRequired" => "kan şekeri sonucu incelenmeli",

            // Tabloda olmayan durumlar: tanı, ölçüm, geçmiş kaydı veya belirti.
            _ when fact.Subject == "Disease" => $"muhtemel hastalık: {diseaseName(fact.Value)}",
            _ when fact.Predicate == "Measurement" => $"{MeasurementName(fact.Subject)} = {fact.Value}",
            _ when fact.Subject.StartsWith("History.", StringComparison.Ordinal) =>
                $"geçmişte doğrulanmış tanı: {diseaseName(fact.Subject["History.".Length..])}",
            _ when fact.Value == "Present" => $"{Display.Symptom(fact.Subject)} var",
            _ when fact.Value == "Absent" => $"{Display.Symptom(fact.Subject)} yok",

            // Tanımadığımız yeni bir ifade gelirse teknik hâlini gösteriyoruz; bilgi kaybolmasın.
            _ => $"{fact.Subject} · {fact.Predicate} = {fact.Value}"
        };
    }

    /// <summary>
    /// "Neden?" sorusunun Türkçe cevabı: hedef olgudan geriye doğru, onu üreten kuralları
    /// ve o kuralların kullandığı olguları girinti ile sıralar. Başlangıç olgularına varınca durur.
    /// </summary>
    public string ExplainWhy(InferenceResult result, MedicalFact target)
    {
        var lines = new List<string> { $"Neden: {Capitalize(Fact(target))}?" };
        AppendCause(result, target, depth: 1, lines, visited: new HashSet<string>());
        return string.Join("\n", lines);
    }

    // Bir olgunun hangi adımda, hangi kuralla üretildiğini bulup yazar; sonra aynısını
    // o kuralın kullandığı olgular için tekrarlar (özyineleme).
    private void AppendCause(InferenceResult result, MedicalFact target, int depth, List<string> lines, HashSet<string> visited)
    {
        string indent = new(' ', depth * 3);

        // Bu olguyu üreten adımı arıyoruz.
        InferenceStep? step = result.Steps.FirstOrDefault(s => SameFact(s.ProducedFact.Proposition, target) && s.BlockingFact is null);
        if (step is null)
        {
            // Hiçbir kural üretmediyse olgu başlangıçta biliniyordu (gözlem veya geçmiş).
            Fact? initial = result.InitialFacts.FirstOrDefault(f => SameFact(f.Proposition, target));
            string source = initial?.Source == FactSource.History ? "hastanın geçmişinden" : "başlangıç gözlemi";
            lines.Add($"{indent}← {Fact(target)} ({source})");
            return;
        }

        // Aynı adımı iki kez yazmamak için kontrol (sonsuz döngüye karşı güvenlik).
        if (!visited.Add($"{step.StepNumber}"))
        {
            return;
        }

        lines.Add($"{indent}← Adım {step.StepNumber}: {step.SelectedRuleId} kuralı çalıştı, çünkü:");
        foreach (Fact used in step.UsedFacts)
        {
            AppendCause(result, used.Proposition, depth + 1, lines, visited);
        }
    }

    // İki olgunun aynı bilgi olup olmadığını özne, yüklem ve değerle karşılaştırır.
    private static bool SameFact(MedicalFact a, MedicalFact b) =>
        a.Subject == b.Subject && a.Predicate == b.Predicate && a.Value == b.Value;

    // Ölçümlerin bilgi tabanındaki adlarını Türkçe ada çevirir.
    public static string MeasurementName(string subject) => subject switch
    {
        "BodyTemperature" => "vücut sıcaklığı (°C)",
        "Age" => "yaş",
        "SystolicBloodPressure" => "büyük tansiyon",
        "DiastolicBloodPressure" => "küçük tansiyon",
        "PainScore" => "ağrı puanı",
        "Lab.GlucoseMgDl" => "kan şekeri (mg/dL)",
        _ => subject
    };

    // Cümlenin ilk harfini büyük yapar (Türkçe kurallarına göre: i → İ).
    public static string Capitalize(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0], Display.Tr) + text[1..];
}
