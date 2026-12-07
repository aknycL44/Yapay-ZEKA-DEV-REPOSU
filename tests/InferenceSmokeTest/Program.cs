using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;
using SmartHospital.ExpertSystem;

namespace SmartHospital.InferenceSmokeTest
{
    internal static class Program
    {
        private static int _passed;
        private static int _total;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            string catalogPath = args.Length > 0
                ? args[0]
                : Path.Combine("data", "medical-knowledge.json");

            if (!File.Exists(catalogPath))
            {
                Console.WriteLine("BAŞARISIZ: Bilgi tabanı dosyası bulunamadı: " + catalogPath);
                return 1;
            }

            MedicalKnowledgeLoader loader = new MedicalKnowledgeLoader();
            MedicalKnowledgeCatalog catalog = loader.LoadFromFile(catalogPath);
            ConditionMatcher matcher = new ConditionMatcher();
            ForwardChainingEngine engine = new ForwardChainingEngine(matcher);
            InferenceExplainer explainer = new InferenceExplainer();

            RunConditionMatcherTests(matcher, catalog);
            RunWorkingMemoryTests();
            RunLoaderValidationTests(loader, File.ReadAllText(catalogPath));
            RunForwardChainingAndExplainerTests(engine, explainer, catalog);
            RunCoreGuardTests();

            Console.WriteLine($"Toplam: {_passed}/{_total} test başarılı.");
            return _passed == _total ? 0 : 1;
        }

        private static void Check(string name, bool success)
        {
            _total++;
            if (success)
                _passed++;

            Console.WriteLine($"{(success ? "BAŞARILI" : "BAŞARISIZ")}: {name}");
        }

        private static bool Throws<TException>(Action action)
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

        private static Fact MakeInput(string subject, string predicate, string value)
        {
            return new Fact(new MedicalFact(subject, predicate, value), FactSource.Input);
        }

        private static Fact MakeHistory(string subject, string predicate, string value)
        {
            return new Fact(new MedicalFact(subject, predicate, value), FactSource.History);
        }

        private static MedicalRule? FindRule(MedicalKnowledgeCatalog catalog, string ruleId)
        {
            foreach (MedicalRule rule in catalog.Rules)
            {
                if (string.Equals(rule.RuleId, ruleId, StringComparison.Ordinal))
                    return rule;
            }

            return null;
        }

        private static void RunConditionMatcherTests(
            ConditionMatcher matcher,
            MedicalKnowledgeCatalog catalog)
        {
            MedicalFact feverPresentCondition = new MedicalFact("FEVER", "Status", "Present");
            MedicalFact feverAbsentCondition = new MedicalFact("FEVER", "Status", "Absent");

            List<Fact> feverPresentFacts = new List<Fact>
            {
                MakeInput("FEVER", "Status", "Present")
            };
            List<Fact> feverAbsentFacts = new List<Fact>
            {
                MakeInput("FEVER", "Status", "Absent")
            };
            List<Fact> emptyFacts = new List<Fact>();

            Check(
                "FEVER Present koşulu Present olgusuyla eşleşir",
                matcher.TryMatchCondition(feverPresentCondition, feverPresentFacts, out _));

            Check(
                "FEVER Present koşulu Absent olgusuyla eşleşmez",
                !matcher.TryMatchCondition(feverPresentCondition, feverAbsentFacts, out _));

            Check(
                "FEVER Absent koşulu Absent olgusuyla eşleşir",
                matcher.TryMatchCondition(feverAbsentCondition, feverAbsentFacts, out _));

            Check(
                "Belirti bellekte yokken (Unknown) eşleşmez",
                !matcher.TryMatchCondition(feverPresentCondition, emptyFacts, out _) &&
                !matcher.TryMatchCondition(feverAbsentCondition, emptyFacts, out _));

            MedicalFact tempGe38 = new MedicalFact("BodyTemperature", "Comparison", "38.0", ">=");
            MedicalFact tempGt38 = new MedicalFact("BodyTemperature", "Comparison", "38.0", ">");
            MedicalFact tempEq38 = new MedicalFact("BodyTemperature", "Comparison", "38", "==");
            MedicalFact ageLt10 = new MedicalFact("Age", "Comparison", "10", "<");

            Check(
                "Sayısal karşılaştırma 38.3 >= 38.0 doğru",
                matcher.TryMatchCondition(
                    tempGe38,
                    new List<Fact> { MakeInput("BodyTemperature", "Measurement", "38.3") },
                    out _));

            Check(
                "Sayısal karşılaştırma 38.0 >= 38.0 doğru, > 38.0 yanlış",
                matcher.TryMatchCondition(
                    tempGe38,
                    new List<Fact> { MakeInput("BodyTemperature", "Measurement", "38.0") },
                    out _) &&
                !matcher.TryMatchCondition(
                    tempGt38,
                    new List<Fact> { MakeInput("BodyTemperature", "Measurement", "38.0") },
                    out _));

            Check(
                "Sayısal karşılaştırma 38.0 == 38 doğru",
                matcher.TryMatchCondition(
                    tempEq38,
                    new List<Fact> { MakeInput("BodyTemperature", "Measurement", "38.0") },
                    out _));

            Check(
                "Ölçüm yokken karşılaştırma yanlış (sıfır varsayılmaz)",
                !matcher.TryMatchCondition(ageLt10, emptyFacts, out _));

            MedicalRule? r010 = FindRule(catalog, "R010");
            Check("R010 kuralı katalogda mevcut", r010 != null);

            if (r010 != null)
            {
                bool matched145_90 = matcher.TryMatchRule(
                    r010,
                    new List<Fact>
                    {
                        MakeInput("SystolicBloodPressure", "Measurement", "145"),
                        MakeInput("DiastolicBloodPressure", "Measurement", "90")
                    },
                    out List<Fact> usedFacts);

                Check(
                    "R010 (145/90) eşleşir ve 2 olgu döndürür",
                    matched145_90 && usedFacts.Count == 2);

                bool matched145_85 = matcher.TryMatchRule(
                    r010,
                    new List<Fact>
                    {
                        MakeInput("SystolicBloodPressure", "Measurement", "145"),
                        MakeInput("DiastolicBloodPressure", "Measurement", "85")
                    },
                    out _);

                Check(
                    "R010 (145/85) tüm koşullar sağlanmadığı için eşleşmez",
                    !matched145_85);
            }

            CultureInfo previousCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                bool trMatch = matcher.TryMatchCondition(
                    tempGe38,
                    new List<Fact> { MakeInput("BodyTemperature", "Measurement", "38.5") },
                    out _);

                Check("tr-TR kültüründe 38.5 >= 38.0 doğru değerlendirilir", trMatch);
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        private static void RunWorkingMemoryTests()
        {
            WorkingMemory memory = new WorkingMemory();
            Fact urgent = new Fact(
                new MedicalFact("Patient", "Referral", "UrgentEvaluation"),
                FactSource.Derived,
                "R004",
                1);
            Fact clinical = new Fact(
                new MedicalFact("Patient", "Referral", "ClinicalReview"),
                FactSource.Derived,
                "R007",
                5);

            bool firstAdded = memory.TryAdd(urgent, out Fact? firstBlocking);
            bool secondAdded = memory.TryAdd(clinical, out Fact? secondBlocking);

            Check(
                "Tek değerli olgu çelişkisinde ilk türetilen korunur ve engelleyen olgu kaydedilir",
                firstAdded &&
                firstBlocking == null &&
                !secondAdded &&
                ReferenceEquals(secondBlocking, urgent) &&
                memory.Facts.Count == 1);

            WorkingMemory inputMemory = new WorkingMemory(new List<Fact>
            {
                MakeInput("Patient", "Referral", "UrgentEvaluation")
            });
            bool derivedBlockedByInput = !inputMemory.TryAdd(clinical, out Fact? inputBlocking);

            Check(
                "Girdi-türetilmiş çelişkisinde girdi olgusu korunur",
                derivedBlockedByInput &&
                inputBlocking != null &&
                inputBlocking.Source == FactSource.Input);

            WorkingMemory diagnosisMemory = new WorkingMemory();
            Fact d1 = new Fact(new MedicalFact("Disease", "PossibleDiagnosis", "D001"), FactSource.Derived, "R001", 1);
            Fact d2 = new Fact(new MedicalFact("Disease", "PossibleDiagnosis", "D002"), FactSource.Derived, "R002", 2);
            Fact d1Again = new Fact(new MedicalFact("Disease", "PossibleDiagnosis", "D001"), FactSource.Derived, "R999", 3);

            bool addD1 = diagnosisMemory.TryAdd(d1, out _);
            bool addD2 = diagnosisMemory.TryAdd(d2, out _);
            bool addD1Duplicate = !diagnosisMemory.TryAdd(d1Again, out Fact? dupBlocking);

            Check(
                "Disease.PossibleDiagnosis çok değerlidir; farklı tanılar çelişkisiz eklenir, aynı tanı yinelenmez",
                addD1 && addD2 && addD1Duplicate && dupBlocking == null && diagnosisMemory.Facts.Count == 2);
        }

        private static void RunLoaderValidationTests(
            MedicalKnowledgeLoader loader,
            string validJson)
        {
            Check(
                "Bilgi tabanı kataloğu 3 hastalık ve 11 kural ile yüklenir",
                catalogHasExpectedCounts(loader, validJson));

            string comparisonConclusionJson = validJson.Replace(
                "\"Predicate\": \"PossibleDiagnosis\"",
                "\"Predicate\": \"Comparison\"");

            Check(
                "Kural sonucunda Comparison bulunan JSON reddedilir",
                Throws<InvalidDataException>(() => loader.LoadFromJson(comparisonConclusionJson)));

            string duplicateRuleJson = validJson.Replace(
                "\"RuleId\": \"R002\"",
                "\"RuleId\": \"R001\"");

            Check(
                "Tekrarlanan RuleId içeren JSON reddedilir",
                Throws<InvalidDataException>(() => loader.LoadFromJson(duplicateRuleJson)));

            static bool catalogHasExpectedCounts(MedicalKnowledgeLoader l, string j)
            {
                MedicalKnowledgeCatalog c = l.LoadFromJson(j);
                return c.Diseases.Count == 3 && c.Rules.Count == 11;
            }
        }

        private static void RunForwardChainingAndExplainerTests(
            ForwardChainingEngine engine,
            InferenceExplainer explainer,
            MedicalKnowledgeCatalog catalog)
        {
            // Senaryo 1: R001 ve R005 eşit öncelikli -> RuleId sırasıyla R001 önce, ardından R005/R006/R007
            List<Fact> scenario1Facts = new List<Fact>
            {
                MakeInput("Age", "Measurement", "42"),
                MakeInput("SystolicBloodPressure", "Measurement", "120"),
                MakeInput("DiastolicBloodPressure", "Measurement", "80"),
                MakeInput("BodyTemperature", "Measurement", "38.2"),
                MakeInput("CHEST_PAIN", "Status", "Absent"),
                MakeInput("Lab.GlucoseMgDl", "Measurement", "95"),
                MakeInput("FEVER", "Status", "Present"),
                MakeInput("COUGH", "Status", "Present")
            };

            InferenceResult s1 = engine.Run("SENARYO-1", scenario1Facts, catalog);
            Check(
                "Senaryo 1: R001 -> R005/R006 -> R007 zinciri çalışır ve D001 tanısı üretilir",
                s1.Method == InferenceMethod.Forward &&
                s1.Steps.Count == 4 &&
                s1.Steps[0].SelectedRuleId == "R001" &&
                s1.Hypotheses.Count == 1 &&
                s1.Hypotheses[0].DiseaseId == "D001" &&
                ContainsProposition(s1.FinalFacts, "Patient", "Referral", "ClinicalReview"));

            // Senaryo 2: Devir notundaki kesin 6 adımlı iz + çelişki kaydı + 7. turda durma
            List<Fact> scenario2Facts = new List<Fact>
            {
                MakeInput("Age", "Measurement", "59"),
                MakeInput("SystolicBloodPressure", "Measurement", "145"),
                MakeInput("DiastolicBloodPressure", "Measurement", "90"),
                MakeInput("BodyTemperature", "Measurement", "38.3"),
                MakeInput("CHEST_PAIN", "Status", "Present"),
                MakeInput("Lab.GlucoseMgDl", "Measurement", "110"),
                MakeInput("FEVER", "Status", "Present"),
                MakeInput("COUGH", "Status", "Present")
            };

            InferenceResult s2 = engine.Run("SENARYO-2", scenario2Facts, catalog);
            bool s2OrderOk =
                s2.Steps.Count == 6 &&
                s2.Steps[0].SelectedRuleId == "R004" &&
                s2.Steps[1].SelectedRuleId == "R001" &&
                s2.Steps[2].SelectedRuleId == "R005" &&
                s2.Steps[3].SelectedRuleId == "R006" &&
                s2.Steps[4].SelectedRuleId == "R007" &&
                s2.Steps[5].SelectedRuleId == "R010";

            bool s2ConflictOk =
                s2.Steps[4].HasConflict &&
                s2.Steps[4].ProducedFact.Proposition.Value == "ClinicalReview" &&
                s2.Steps[4].BlockingFact != null &&
                s2.Steps[4].BlockingFact!.Proposition.Value == "UrgentEvaluation" &&
                s2.Steps[4].BlockingFact!.RuleId == "R004" &&
                ContainsProposition(s2.FinalFacts, "Patient", "Referral", "UrgentEvaluation") &&
                !ContainsProposition(s2.FinalFacts, "Patient", "Referral", "ClinicalReview");

            Check(
                "Senaryo 2: R004, R001, R005, R006, R007 (BlockingFact), R010 sırasıyla 7. turda durur",
                s2OrderOk && s2ConflictOk);

            // Senaryo 3: Sayısal karşılaştırmalar + Unknown belirti + sınır altı glikoz
            List<Fact> scenario3Facts = new List<Fact>
            {
                MakeInput("Age", "Measurement", "70"),
                MakeInput("SystolicBloodPressure", "Measurement", "158"),
                MakeInput("DiastolicBloodPressure", "Measurement", "96"),
                MakeInput("BodyTemperature", "Measurement", "37.2"),
                MakeInput("Lab.GlucoseMgDl", "Measurement", "175"),
                MakeInput("COUGH", "Status", "Absent")
            };

            InferenceResult s3 = engine.Run("SENARYO-3", scenario3Facts, catalog);
            Check(
                "Senaryo 3: R009 (OlderAdult) ve R010 (ElevatedReading) tetiklenir; R004/R008/R011 tetiklenmez",
                s3.Steps.Count == 2 &&
                ContainsProposition(s3.FinalFacts, "AgeGroup", "Status", "OlderAdult") &&
                ContainsProposition(s3.FinalFacts, "BloodPressure", "ReviewStatus", "ElevatedReading") &&
                !ContainsProposition(s3.FinalFacts, "FEVER", "Status", "Present") &&
                !ContainsProposition(s3.FinalFacts, "Laboratory", "ReviewStatus", "GlucoseReviewRequired"));

            // R008 -> R001 -> R006 -> R007 + R011 + History kaynağı
            List<Fact> chainAndLabFacts = new List<Fact>
            {
                MakeInput("BodyTemperature", "Measurement", "38.5"),
                MakeHistory("COUGH", "Status", "Present"),
                MakeInput("Lab.GlucoseMgDl", "Measurement", "195")
            };

            InferenceResult chainResult = engine.Run("ZINCIR-LAB", chainAndLabFacts, catalog);
            Check(
                "Sıcaklıktan çok adımlı R008 -> R001 -> R005 -> R006 -> R007 zinciri ve R011 glikoz kuralı çalışır",
                chainResult.Steps.Count == 6 &&
                chainResult.Steps[0].SelectedRuleId == "R008" &&
                chainResult.Steps[1].SelectedRuleId == "R001" &&
                chainResult.Steps[2].SelectedRuleId == "R005" &&
                chainResult.Steps[3].SelectedRuleId == "R006" &&
                chainResult.Steps[4].SelectedRuleId == "R007" &&
                chainResult.Steps[5].SelectedRuleId == "R011" &&
                ContainsProposition(chainResult.FinalFacts, "FEVER", "Status", "Present") &&
                ContainsProposition(chainResult.FinalFacts, "Disease", "PossibleDiagnosis", "D001") &&
                ContainsProposition(chainResult.FinalFacts, "Patient", "Referral", "ClinicalReview") &&
                ContainsProposition(chainResult.FinalFacts, "Laboratory", "ReviewStatus", "GlucoseReviewRequired"));

            string whyD001 = explainer.ExplainWhy(
                chainResult,
                new MedicalFact("Disease", "PossibleDiagnosis", "D001"));

            Check(
                "Neden açıklaması D001 sonucunu R001 ve R008 üzerinden Girdi/Geçmiş olgularına kadar izler",
                whyD001.Contains("R001", StringComparison.Ordinal) &&
                whyD001.Contains("R008", StringComparison.Ordinal) &&
                whyD001.Contains("[Girdi]", StringComparison.Ordinal) &&
                whyD001.Contains("[Geçmiş]", StringComparison.Ordinal));

            string s2Report = explainer.ExplainResult(s2);
            Check(
                "Açıklama raporu Türkçe yöntem/kaynak adlarını ve çelişki kaydını içerir",
                s2Report.Contains("İleri Zincirleme", StringComparison.Ordinal) &&
                s2Report.Contains("[Girdi]", StringComparison.Ordinal) &&
                s2Report.Contains("Çelişki kaydı", StringComparison.Ordinal) &&
                !s2Report.Contains("[Input]", StringComparison.Ordinal) &&
                !s2Report.Contains("[Derived]", StringComparison.Ordinal));
        }

        private static void RunCoreGuardTests()
        {
            Check(
                "Fact kurucusu Comparison önermesini reddeder",
                Throws<ArgumentException>(() =>
                    new Fact(
                        new MedicalFact("BodyTemperature", "Comparison", "38.0", ">="),
                        FactSource.Input)));
        }

        private static bool ContainsProposition(
            IReadOnlyList<Fact> facts,
            string subject,
            string predicate,
            string value)
        {
            foreach (Fact fact in facts)
            {
                if (string.Equals(fact.Proposition.Subject, subject, StringComparison.Ordinal) &&
                    string.Equals(fact.Proposition.Predicate, predicate, StringComparison.Ordinal) &&
                    string.Equals(fact.Proposition.Value, value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
