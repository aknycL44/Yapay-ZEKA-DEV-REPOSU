using System;
using System.Collections.Generic;
using System.IO;
using SmartHospital.Core.Fuzzy;
using SmartHospital.Core.Patients;
using SmartHospital.Fuzzy;

namespace FuzzySmokeTest
{
    public static class Program
    {
        private static int gecenSayisi = 0;
        private static int toplamSayisi = 0;
        private static List<string> ciktiSatirlari = new List<string>();

        public static int Main(string[] args)
        {
            string jsonYolu = "data/fuzzy-triage.json";
            if (args.Length > 0)
            {
                jsonYolu = args[0];
            }

            Yazdir("Bulanık Mantık Doğrulama Testleri");
            Yazdir("---------------------------------");

            // Üçgen ve yamuk üyelik hesapları
            double ucgenTepe = MembershipFunctions.Triangle(37.9, 37.1, 37.9, 38.6);
            double ucgenOrta = MembershipFunctions.Triangle(37.5, 37.1, 37.9, 38.6);
            double ucgenDis = MembershipFunctions.Triangle(39.0, 37.1, 37.9, 38.6);
            KontrolEt("T01 - Üçgen üyelik fonksiyonu hesabı",
                YakinMi(ucgenTepe, 1.0) && YakinMi(ucgenOrta, 0.5) && YakinMi(ucgenDis, 0.0));

            double yamukSag = MembershipFunctions.Trapezoid(10.0, 6.0, 8.0, 10.0, 10.0);
            double yamukSol = MembershipFunctions.Trapezoid(32.0, 32.0, 32.0, 35.0, 35.8);
            double yamukEgim = MembershipFunctions.Trapezoid(7.0, 6.0, 8.0, 10.0, 10.0);
            KontrolEt("T02 - Yamuk üyelik fonksiyonu hesabı",
                YakinMi(yamukSag, 1.0) && YakinMi(yamukSol, 1.0) && YakinMi(yamukEgim, 0.5));

            // 0-1 dışındaki üyelik değerini reddetmeli
            bool hataYakalandi = false;
            try
            {
                FuzzyPoint hatali = new FuzzyPoint(50.0, 1.2);
            }
            catch (ArgumentException)
            {
                hataYakalandi = true;
            }
            KontrolEt("T03 - 0-1 dışı üyelik değerinin reddedilmesi", hataYakalandi);

            FuzzyTriageEngine motor = FuzzyTriageEngine.LoadFromFile(jsonYolu);

            VitalSigns normalHasta = new VitalSigns(115, 75, 36.6m, 1, new List<SymptomObservation>());
            TriageResult dusukSonuc = motor.Evaluate(new TriageInput(normalHasta, 30));

            bool uyeliklerSinirda = dusukSonuc.Memberships.Count > 0;
            for (int i = 0; i < dusukSonuc.Memberships.Count; i++)
            {
                double derece = dusukSonuc.Memberships[i].Degree;
                if (derece < 0.0 || derece > 1.0)
                {
                    uyeliklerSinirda = false;
                }
            }
            KontrolEt("T04 - JSON okuma ve üyeliklerin 0-1 aralığında kalması", uyeliklerSinirda);

            // Farklı hasta profillerinde öncelik seviyeleri
            KontrolEt("T05 - Normal bulgularda Low öncelik",
                dusukSonuc.UrgencyScore.HasValue && dusukSonuc.Priority == TriagePriority.Low);

            VitalSigns ortaHasta = new VitalSigns(115, 75, 37.9m, 2, new List<SymptomObservation>());
            TriageResult ortaSonuc = motor.Evaluate(new TriageInput(ortaHasta, 40));
            KontrolEt("T06 - Hafif ateşte Medium öncelik",
                ortaSonuc.UrgencyScore.HasValue && ortaSonuc.Priority == TriagePriority.Medium);

            VitalSigns yuksekHasta = new VitalSigns(115, 75, 39.2m, 2, new List<SymptomObservation>());
            TriageResult yuksekSonuc = motor.Evaluate(new TriageInput(yuksekHasta, 45));
            KontrolEt("T07 - Yüksek ateşte High öncelik",
                yuksekSonuc.UrgencyScore.HasValue && yuksekSonuc.Priority == TriagePriority.High);

            // Mamdani AND (min) ve OR (max) kontrolü
            VitalSigns andHasta = new VitalSigns(125, 80, 38.6m, 9, new List<SymptomObservation>());
            TriageResult andSonuc = motor.Evaluate(new TriageInput(andHasta, 50));
            FuzzyRuleTrace? f002 = KuralBul(andSonuc.RuleTraces, "F002");

            VitalSigns kritikHasta = new VitalSigns(190, 95, 39.5m, 9, new List<SymptomObservation>());
            TriageResult kritikSonuc = motor.Evaluate(new TriageInput(kritikHasta, 60));
            KontrolEt("T08 - AND kuralında min hesabı ve Critical öncelik",
                f002 != null && YakinMi(f002.FiringStrength, 0.5) && kritikSonuc.Priority == TriagePriority.Critical);

            VitalSigns orHasta = new VitalSigns(174, 75, 36.6m, 1, new List<SymptomObservation>());
            TriageResult orSonuc = motor.Evaluate(new TriageInput(orHasta, 55));
            FuzzyRuleTrace? f001 = KuralBul(orSonuc.RuleTraces, "F001");
            KontrolEt("T09 - OR kuralında max hesabı",
                f001 != null && YakinMi(f001.FiringStrength, 0.6));

            // Ağrı ölçülmemişse (null) sıfır kabul edilmemeli
            VitalSigns agrisizHasta = new VitalSigns(115, 75, 36.6m, null, new List<SymptomObservation>());
            TriageResult agrisizSonuc = motor.Evaluate(new TriageInput(agrisizHasta, 25));
            bool agriEklenmedi = true;
            for (int i = 0; i < agrisizSonuc.Memberships.Count; i++)
            {
                if (agrisizSonuc.Memberships[i].VariableName == "PainScore")
                {
                    agriEklenmedi = false;
                }
            }
            KontrolEt("T10 - Null ağrı değerinin sıfır sayılmaması", agriEklenmedi);

            // Kırpma, birleştirme ve Centroid (pay / payda) uyumu
            bool ciktiTutarli = andSonuc.AggregatedOutput.Count > 0 && andSonuc.CentroidDenominator > 0;
            for (int p = 0; p < andSonuc.AggregatedOutput.Count; p++)
            {
                double enBuyuk = 0.0;
                for (int r = 0; r < andSonuc.RuleTraces.Count; r++)
                {
                    enBuyuk = Math.Max(enBuyuk, andSonuc.RuleTraces[r].ClippedOutput[p].Membership);
                }

                if (!YakinMi(andSonuc.AggregatedOutput[p].Membership, enBuyuk))
                {
                    ciktiTutarli = false;
                }
            }
            double hesaplananPuan = andSonuc.CentroidNumerator / andSonuc.CentroidDenominator;
            KontrolEt("T11 - Kırpma, birleşim ve Centroid tutarlılığı",
                ciktiTutarli && andSonuc.UrgencyScore.HasValue && YakinMi(andSonuc.UrgencyScore.Value, hesaplananPuan));

            // Hiçbir kural çalışmadığında payda 0, puan null olmalı
            FuzzyTriageConfig tekKuralliAyar = new FuzzyTriageConfig();
            tekKuralliAyar.SampleStep = 5.0;

            FuzzyVariableDefinition agriDegiskeni = new FuzzyVariableDefinition
            {
                VariableName = "PainScore",
                Min = 0.0,
                Max = 10.0
            };
            agriDegiskeni.Terms.Add(new FuzzyTermDefinition
            {
                Name = "Severe",
                Shape = "Trapezoid",
                Points = new List<double> { 7.0, 8.0, 10.0, 10.0 }
            });
            tekKuralliAyar.Inputs.Add(agriDegiskeni);

            tekKuralliAyar.Output = new FuzzyVariableDefinition
            {
                VariableName = "UrgencyScore",
                Min = 0.0,
                Max = 100.0
            };
            tekKuralliAyar.Output.Terms.Add(new FuzzyTermDefinition
            {
                Name = "Critical",
                Shape = "Trapezoid",
                Points = new List<double> { 80.0, 90.0, 100.0, 100.0 }
            });

            FuzzyRuleDefinition tekKural = new FuzzyRuleDefinition
            {
                RuleId = "Z001",
                RuleText = "Şiddetli ağrı varsa aciliyet kritiktir.",
                Operator = "AND",
                OutputTerm = "Critical"
            };
            tekKural.Conditions.Add(new FuzzyConditionDefinition { Variable = "PainScore", Term = "Severe" });
            tekKuralliAyar.Rules.Add(tekKural);

            FuzzyTriageEngine sifirPaydaMotoru = new FuzzyTriageEngine(tekKuralliAyar);
            VitalSigns hafifAgrili = new VitalSigns(120, 80, 36.6m, 2, new List<SymptomObservation>());
            TriageResult sifirSonuc = sifirPaydaMotoru.Evaluate(new TriageInput(hafifAgrili));

            KontrolEt("T12 - Sıfır paydada null puan ve Indeterminate öncelik",
                sifirSonuc.CentroidDenominator == 0.0 &&
                !sifirSonuc.UrgencyScore.HasValue &&
                sifirSonuc.Priority == TriagePriority.Indeterminate);

            Yazdir("---------------------------------");
            Yazdir("Sonuç: " + gecenSayisi + "/" + toplamSayisi + " test geçti.");

            if (Directory.Exists("tests/FuzzySmokeTest"))
            {
                File.WriteAllLines("tests/FuzzySmokeTest/test-results.txt", ciktiSatirlari);
            }

            if (gecenSayisi == toplamSayisi)
            {
                return 0;
            }

            return 1;
        }

        private static FuzzyRuleTrace? KuralBul(IReadOnlyList<FuzzyRuleTrace> izler, string kuralId)
        {
            for (int i = 0; i < izler.Count; i++)
            {
                if (izler[i].RuleId == kuralId)
                {
                    return izler[i];
                }
            }

            return null;
        }

        private static bool YakinMi(double a, double b)
        {
            return Math.Abs(a - b) < 0.0001;
        }

        private static void KontrolEt(string testAdi, bool basariliMi)
        {
            toplamSayisi++;
            if (basariliMi)
            {
                gecenSayisi++;
                Yazdir("[GEÇTİ] " + testAdi);
            }
            else
            {
                Yazdir("[KALDI] " + testAdi);
            }
        }

        private static void Yazdir(string satir)
        {
            Console.WriteLine(satir);
            ciktiSatirlari.Add(satir);
        }
    }
}