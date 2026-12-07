
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Patients;

if (args.Length == 0 || !File.Exists(args[0]))
{
    Console.WriteLine("BAŞARISIZ: Katalog dosyası bulunamadı");
    Environment.ExitCode = 1;
    return;
}

string json = File.ReadAllText(args[0]);

int passed = 0;
int total = 0;

void Check(string name, bool success)
{
    total++;

    if (success)
        passed++;
    else
        Environment.ExitCode = 1;

    Console.WriteLine(
        $"{(success ? "BAŞARILI" : "BAŞARISIZ")}: {name}");
}

bool Throws<TException>(Action action)
    where TException : Exception
{
    try
    {
        action();
        return false;
    }
    catch (TException)
    {
        return true;
    }
}

void TestCatalog(
    string name,
    string data,
    bool shouldPass)
{
    bool succeeded;

    try
    {
        MedicalKnowledgeCatalogValidator.Validate(data);
        succeeded = true;
    }
    catch (InvalidDataException)
    {
        succeeded = false;
    }

    Check(name, succeeded == shouldPass);
}

// 1. Katalog doğrulaması

TestCatalog("Geçerli katalog", json, true);

TestCatalog(
    "Tekrarlanan DiseaseId reddedildi",
    json.Replace(
        "\"DiseaseId\": \"D002\"",
        "\"DiseaseId\": \"D001\""),
    false);

TestCatalog(
    "Tekrarlanan RuleId reddedildi",
    json.Replace(
        "\"RuleId\": \"R002\"",
        "\"RuleId\": \"R001\""),
    false);

TestCatalog(
    "Geçersiz hastalık başvurusu reddedildi",
    json.Replace(
        "\"Value\": \"D002\"",
        "\"Value\": \"D999\""),
    false);

// Kural sonuçlarında Comparison yasaktır

JsonNode invalidConclusion = JsonNode.Parse(json)!;

invalidConclusion["Rules"]![0]!["Conclusion"]!["Predicate"]
    = "Comparison";

TestCatalog(
    "Kural sonucunda Comparison reddedildi",
    invalidConclusion.ToJsonString(),
    false);

// 2. Kural önceliği ve çakışma çözümü

MedicalRule CreateRule(string id, int priority)
{
    return new MedicalRule(
        id,
        id,
        new List<MedicalFact>
        {
            new MedicalFact(
                "FEVER",
                "Status",
                "Present")
        },
        new MedicalFact(
            "Disease",
            "PossibleDiagnosis",
            "D001"),
        priority
    );
}

// MedicalRule seviyesinde Comparison kontrolü

bool comparisonConclusionRejected =
    Throws<ArgumentException>(() =>
    {
        _ = new MedicalRule(
            "R101",
            "Karşılaştırma sonucu içeren geçersiz kural",
            new List<MedicalFact>
            {
                new MedicalFact(
                    "FEVER",
                    "Status",
                    "Present")
            },
            new MedicalFact(
                "BodyTemperature",
                "Comparison",
                "38.0",
                ">="),
            1);
    });

Check(
    "MedicalRule sonucunda Comparison reddedildi",
    comparisonConclusionRejected);

bool comparisonConditionAccepted =
    !Throws<ArgumentException>(() =>
    {
        _ = new MedicalRule(
            "R102",
            "Karşılaştırma koşulu içeren geçerli kural",
            new List<MedicalFact>
            {
                new MedicalFact(
                    "BodyTemperature",
                    "Comparison",
                    "38.0",
                    ">=")
            },
            new MedicalFact(
                "Disease",
                "PossibleDiagnosis",
                "D001"),
            1);
    });

Check(
    "MedicalRule koşulunda Comparison kabul edildi",
    comparisonConditionAccepted);

var lowPriority = CreateRule("R010", 2);
var highPriority = CreateRule("R020", 5);

var priorityWinner = MedicalRule.ResolveConflict(
    new List<MedicalRule>
    {
        lowPriority,
        highPriority
    });

Check(
    "Yüksek öncelikli kural seçildi",
    priorityWinner.RuleId == "R020");

var ruleA = CreateRule("R002", 3);
var ruleB = CreateRule("R001", 3);

var winner1 = MedicalRule.ResolveConflict(
    new List<MedicalRule> { ruleA, ruleB });

var winner2 = MedicalRule.ResolveConflict(
    new List<MedicalRule> { ruleB, ruleA });

Check(
    "RuleId eşitlik çözümü tutarlı",
    winner1.RuleId == "R001" &&
    winner2.RuleId == "R001");

// 3. Salt okunur koleksiyonlar

var testRule = CreateRule("R100", 1);

bool conditionsProtected =
    Throws<NotSupportedException>(() =>
    {
        var list = (IList<MedicalFact>)
            testRule.Conditions;

        list.Add(
            new MedicalFact(
                "COUGH",
                "Status",
                "Present"));
    });

Check(
    "Koşullar salt okunur",
    conditionsProtected);

var symptoms = new List<SymptomObservation>
{
    new SymptomObservation(
        "COUGH",
        SymptomStatus.Present)
};

var vitalSigns = new VitalSigns(
    120, 80, 37.0m, null, symptoms);

bool symptomsProtected =
    Throws<NotSupportedException>(() =>
    {
        var list = (IList<SymptomObservation>)
            vitalSigns.Symptoms;

        list.Add(
            new SymptomObservation(
                "FEVER",
                SymptomStatus.Present));
    });

Check(
    "Belirtiler salt okunur",
    symptomsProtected);


// 4. Karşılaştırma doğrulaması

bool ComparisonAccepted(
    string predicate,
    string value,
    string? op)
{
    try
    {
        _ = new MedicalFact(
            "BodyTemperature",
            predicate,
            value,
            op);

        return true;
    }
    catch (ArgumentException)
    {
        return false;
    }
}

Check(
    "Geçerli ondalık karşılaştırma",
    ComparisonAccepted(
        "Comparison", "38.5", ">="));

Check(
    "Tam sayı karşılaştırması kabul edildi",
    ComparisonAccepted(
        "Comparison", "38", ">="));

Check(
    "Sıfır karşılaştırma değeri kabul edildi",
    ComparisonAccepted(
        "Comparison", "0", ">="));

Check(
    "Virgüllü ondalık değer reddedildi",
    !ComparisonAccepted(
        "Comparison", "38,5", ">="));

Check(
    "Negatif sayısal değer reddedildi",
    !ComparisonAccepted(
        "Comparison", "-38.5", ">="));

Check(
    "Geçersiz karşılaştırma işleci reddedildi",
    !ComparisonAccepted(
        "Comparison", "38.0", "INVALID"));

Check(
    "Sayısal olmayan karşılaştırma reddedildi",
    !ComparisonAccepted(
        "Comparison", "abc", ">="));

Check(
    "Durum bilgisinde işleç reddedildi",
    !ComparisonAccepted(
        "Status", "Present", ">="));


// 5. Katalog sayısal koşulları

using var catalog = JsonDocument.Parse(json);

int comparisonCount = 0;
bool comparisonsValid = true;

foreach (var rule in catalog.RootElement
    .GetProperty("Rules").EnumerateArray())
{
    foreach (var condition in rule
        .GetProperty("Conditions").EnumerateArray())
    {
        if (condition
            .GetProperty("Predicate")
            .GetString() != "Comparison")
        {
            continue;
        }

        try
        {
            _ = new MedicalFact(
                condition
                    .GetProperty("Subject")
                    .GetString()!,
                condition
                    .GetProperty("Predicate")
                    .GetString()!,
                condition
                    .GetProperty("Value")
                    .GetString()!,
                condition
                    .GetProperty("Operator")
                    .GetString());

            comparisonCount++;
        }
        catch (ArgumentException)
        {
            comparisonsValid = false;
        }
    }
}

Check(
    "Katalogdaki 5 karşılaştırma geçerli",
    comparisonsValid && comparisonCount == 5);

// 6. Boş olabilen yaşamsal ölçümler

var unknownVitals = new VitalSigns(
    null,
    null,
    null,
    null,
    new List<SymptomObservation>());

Check(
    "Eksik yaşamsal ölçümler kabul edildi",
    unknownVitals.SystolicBloodPressure == null &&
    unknownVitals.DiastolicBloodPressure == null &&
    unknownVitals.BodyTemperature == null);

Check(
    "Sıfır kan basıncı reddedildi",
    Throws<ArgumentException>(() =>
    {
        _ = new VitalSigns(
            0, 80, 37.0m, null,
            new List<SymptomObservation>());
    }));

Check(
    "Geçersiz kan basıncı sıralaması reddedildi",
    Throws<ArgumentException>(() =>
    {
        _ = new VitalSigns(
            80, 120, 37.0m, null,
            new List<SymptomObservation>());
    }));

Check(
    "Negatif vücut sıcaklığı reddedildi",
    Throws<ArgumentException>(() =>
    {
        _ = new VitalSigns(
            120, 80, -1m, null,
            new List<SymptomObservation>());
    }));

// 7. Türkçe kültüründe kod normalleştirmesi

CultureInfo originalCulture =
    CultureInfo.CurrentCulture;

bool normalizationPassed;

try
{
    CultureInfo.CurrentCulture =
        CultureInfo.GetCultureInfo("tr-TR");

    var observation = new SymptomObservation(
        "chest_pain",
        SymptomStatus.Present);

    normalizationPassed =
        observation.SymptomCode == "CHEST_PAIN";
}
finally
{
    CultureInfo.CurrentCulture = originalCulture;
}

Check(
    "Belirti kodu kültürden bağımsız büyük harfe dönüştürüldü",
    normalizationPassed);

// 8. Laboratuvar sonuçları

var labResult = new LabResult(
    "GlucoseMgDl",
    175m,
    "mg/dL");

Check(
    "LabResult değerleri doğru saklıyor",
    labResult.LabCode == "GlucoseMgDl" &&
    labResult.Value == 175m &&
    labResult.Unit == "mg/dL");

Check(
    "Boş LabCode reddedildi",
    Throws<ArgumentException>(() =>
    {
        _ = new LabResult(
            "",
            175m,
            "mg/dL");
    }));

Check(
    "Boş laboratuvar birimi reddedildi",
    Throws<ArgumentException>(() =>
    {
        _ = new LabResult(
            "GlucoseMgDl",
            175m,
            "");
    }));

// Sonuçlar

Console.WriteLine();
Console.WriteLine(
    $"TOPLAM: {passed}/{total} test başarıyla tamamlandı");

if (passed != total)
    Environment.ExitCode = 1;
