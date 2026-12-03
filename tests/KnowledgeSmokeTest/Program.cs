using SmartHospital.Core.Patients;
using System.Text.Json;
using System;
using System.IO;
using SmartHospital.Core.Knowledge;

string json = File.ReadAllText(args[0]);
int passed = 0;

void Test(string name, string data, bool shouldPass)
{
    try
    {
        MedicalKnowledgeCatalogValidator.Validate(data);

        if (shouldPass)
        {
            Console.WriteLine($"PASS: {name}");
            passed++;
        }
        else
        {
            Console.WriteLine($"FAIL: {name}");
        }
    }
    catch (InvalidDataException)
    {
        if (!shouldPass)
        {
            Console.WriteLine($"PASS: {name}");
            passed++;
        }
        else
        {
            Console.WriteLine($"FAIL: {name}");
        }
    }
}

Test("Valid catalog", json, true);

Test("Duplicate DiseaseId",
    json.Replace("\"DiseaseId\": \"D002\"",
                 "\"DiseaseId\": \"D001\""), false);

Test("Duplicate RuleId",
    json.Replace("\"RuleId\": \"R002\"",
                 "\"RuleId\": \"R001\""), false);

Test("Invalid disease reference",
    json.Replace("\"Value\": \"D002\"",
                 "\"Value\": \"D999\""), false);

Console.WriteLine($"Tests passed: {passed}/4");

if (passed != 4)
    Environment.ExitCode = 1;

MedicalRule CreateRule(string id, int priority)
{
    return new MedicalRule(
        id,
        id,
        new System.Collections.Generic.List<MedicalFact>
        {
            new MedicalFact("FEVER", "Status", "Present")
        },
        new MedicalFact("Disease", "PossibleDiagnosis", "D001"),
        priority
    );
}

var lowPriority = CreateRule("R010", 2);
var highPriority = CreateRule("R020", 5);

var priorityWinner = MedicalRule.ResolveConflict(
    new System.Collections.Generic.List<MedicalRule>
    {
        lowPriority, highPriority
    });

bool priorityPassed = priorityWinner.RuleId == "R020";

Console.WriteLine(priorityPassed
    ? "PASS: Higher priority wins"
    : "FAIL: Higher priority wins");

var ruleA = CreateRule("R002", 3);
var ruleB = CreateRule("R001", 3);

var winner1 = MedicalRule.ResolveConflict(
    new System.Collections.Generic.List<MedicalRule> { ruleA, ruleB });

var winner2 = MedicalRule.ResolveConflict(
    new System.Collections.Generic.List<MedicalRule> { ruleB, ruleA });

bool tiePassed = winner1.RuleId == "R001" &&
                 winner2.RuleId == "R001";

Console.WriteLine(tiePassed
    ? "PASS: RuleId tie-breaking is deterministic"
    : "FAIL: RuleId tie-breaking is deterministic");

if (!priorityPassed || !tiePassed)
    Environment.ExitCode = 1;

var testRule = CreateRule("R100", 1);

bool conditionsProtected = false;

try
{
    var list = (System.Collections.Generic.IList<MedicalFact>)
        testRule.Conditions;

    list.Add(new MedicalFact("COUGH", "Status", "Present"));
}
catch (NotSupportedException)
{
    conditionsProtected = true;
}

Console.WriteLine(conditionsProtected
    ? "PASS: Conditions are read-only"
    : "FAIL: Conditions are read-only");

var symptoms = new System.Collections.Generic.List<SymptomObservation>
{
    new SymptomObservation("COUGH", SymptomStatus.Present)
};

var vitalSigns = new VitalSigns(120, 80, 37.0m, null, symptoms);

bool symptomsProtected = false;

try
{
    var list = (System.Collections.Generic.IList<SymptomObservation>)
        vitalSigns.Symptoms;

    list.Add(new SymptomObservation("FEVER", SymptomStatus.Present));
}
catch (NotSupportedException)
{
    symptomsProtected = true;
}

Console.WriteLine(symptomsProtected
    ? "PASS: Symptoms are read-only"
    : "FAIL: Symptoms are read-only");

if (!conditionsProtected || !symptomsProtected)
    Environment.ExitCode = 1;

void CheckComparison(
    string testName,
    string predicate,
    string value,
    string? op,
    bool shouldSucceed)
{
    bool succeeded;

    try
    {
        _ = new MedicalFact(
            "BodyTemperature",
            predicate,
            value,
            op);

        succeeded = true;
    }
    catch (ArgumentException)
    {
        succeeded = false;
    }

    bool passed = succeeded == shouldSucceed;

    Console.WriteLine(
        $"{(passed ? "PASS" : "FAIL")}: {testName}");

    if (!passed)
        Environment.ExitCode = 1;
}

CheckComparison(
    "Valid numeric comparison",
    "Comparison", "38.0", ">=", true);

CheckComparison(
    "Invalid comparison operator rejected",
    "Comparison", "38.0", "INVALID", false);

CheckComparison(
    "Non-numeric comparison rejected",
    "Comparison", "abc", ">=", false);

CheckComparison(
    "Operator on status rejected",
    "Status", "Present", ">=", false);

using var catalog = JsonDocument.Parse(json);

int comparisonCount = 0;
bool comparisonsValid = true;

foreach (var rule in catalog.RootElement
    .GetProperty("Rules").EnumerateArray())
{
    foreach (var condition in rule
        .GetProperty("Conditions").EnumerateArray())
    {
        if (condition.GetProperty("Predicate").GetString()
            != "Comparison")
            continue;

        try
        {
            var fact = new MedicalFact(
                condition.GetProperty("Subject").GetString()!,
                condition.GetProperty("Predicate").GetString()!,
                condition.GetProperty("Value").GetString()!,
                condition.GetProperty("Operator").GetString());

            comparisonCount++;
        }
        catch (ArgumentException)
        {
            comparisonsValid = false;
        }
    }
}

bool catalogComparisonsPassed =
    comparisonsValid && comparisonCount == 5;

Console.WriteLine(catalogComparisonsPassed
    ? "PASS: All 5 catalog comparisons are valid"
    : "FAIL: Catalog comparison validation");

if (!catalogComparisonsPassed)
    Environment.ExitCode = 1;

