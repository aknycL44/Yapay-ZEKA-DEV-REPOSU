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

            KontrolEt("T05 - Normal bulgularda Low öncelik ve Türkçe mesaj (Düşük)",
                dusukSonuc.UrgencyScore.HasValue &&
                dusukSonuc.Priority == TriagePriority.Low &&
                dusukSonuc.StatusMessage.Contains("Düşük") &&
                !dusukSonuc.StatusMessage.Contains("Low"));

            VitalSigns ortaHasta = new VitalSigns(115, 75, 37.9m, 2, new List<SymptomObservation>());
            TriageResult ortaSonuc = motor.Evaluate(new TriageInput(ortaHasta, 40));
            KontrolEt("T06 - Hafif ateşte Medium öncelik ve Türkçe mesaj (Orta)",
                ortaSonuc.UrgencyScore.HasValue &&
                ortaSonuc.Priority == TriagePriority.Medium &&
                ortaSonuc.StatusMessage.Contains("Orta") &&
                !ortaSonuc.StatusMessage.Contains("Medium"));

            VitalSigns yuksekHasta = new VitalSigns(115, 75, 39.2m, 2, new List<SymptomObservation>());
            TriageResult yuksekSonuc = motor.Evaluate(new TriageInput(yuksekHasta, 45));
            KontrolEt("T07 - Yüksek ateşte High öncelik ve Türkçe mesaj (Yüksek)",
                yuksekSonuc.UrgencyScore.HasValue &&
                yuksekSonuc.Priority == TriagePriority.High &&
                yuksekSonuc.StatusMessage.Contains("Yüksek") &&
                !yuksekSonuc.StatusMessage.Contains("High"));

            VitalSigns andHasta = new VitalSigns(125, 80, 38.6m, 9, new List<SymptomObservation>());
            TriageResult andSonuc = motor.Evaluate(new TriageInput(andHasta, 50));
            FuzzyRuleTrace? f002 = KuralBul(andSonuc.RuleTraces, "F002");

            VitalSigns kritikHasta = new VitalSigns(190, 95, 39.5m, 9, new List<SymptomObservation>());
            TriageResult kritikSonuc = motor.Evaluate(new TriageInput(kritikHasta, 60));
            KontrolEt("T08 - AND kuralında min hesabı, Critical öncelik ve Türkçe mesaj (Kritik)",
                f002 != null &&
                YakinMi(f002.FiringStrength, 0.5) &&
                kritikSonuc.Priority == TriagePriority.Critical &&
                kritikSonuc.StatusMessage.Contains("Kritik") &&
                !kritikSonuc.StatusMessage.Contains("Critical"));

            VitalSigns orHasta = new VitalSigns(174, 75, 36.6m, 1, new List<SymptomObservation>());
            TriageResult orSonuc = motor.Evaluate(new TriageInput(orHasta, 55));
            FuzzyRuleTrace? f001 = KuralBul(orSonuc.RuleTraces, "F001");
            KontrolEt("T09 - OR kuralında max hesabı",
                f001 != null && YakinMi(f001.FiringStrength, 0.6));

            // Kısmi eksik ölçümlerde null alanlar sıfır sayılmamalı
            VitalSigns kismiHasta1 = new VitalSigns(null, null, 39.5m, 9, new List<SymptomObservation>());
            TriageResult kismiSonuc1 = motor.Evaluate(new TriageInput(kismiHasta1, 40));
            bool tansiyonEklenmedi = true;
            for (int i = 0; i < kismiSonuc1.Memberships.Count; i++)
            {
                string ad = kismiSonuc1.Memberships[i].VariableName;
                if (ad == "SystolicBloodPressure" || ad == "DiastolicBloodPressure")
                {
                    tansiyonEklenmedi = false;
                }
            }

            VitalSigns kismiHasta2 = new VitalSigns(115, 75, null, null, new List<SymptomObservation>());
            TriageResult kismiSonuc2 = motor.Evaluate(new TriageInput(kismiHasta2, 35));
            bool sicaklikVeAgriEklenmedi = true;
            for (int i = 0; i < kismiSonuc2.Memberships.Count; i++)
            {
                string ad = kismiSonuc2.Memberships[i].VariableName;
                if (ad == "BodyTemperature" || ad == "PainScore")
                {
                    sicaklikVeAgriEklenmedi = false;
                }
            }
            FuzzyRuleTrace? kismiF003 = KuralBul(kismiSonuc2.RuleTraces, "F003");

            VitalSigns kismiHasta3 = new VitalSigns(190, null, null, null, new List<SymptomObservation>());
            TriageResult kismiSonuc3 = motor.Evaluate(new TriageInput(kismiHasta3));

            KontrolEt("T10 - Kısmi eksik ölçümlerin sıfır kabul edilmemesi",
                tansiyonEklenmedi &&
                kismiSonuc1.Priority == TriagePriority.Critical &&
                sicaklikVeAgriEklenmedi &&
                kismiF003 != null &&
                YakinMi(kismiF003.FiringStrength, 0.0) &&
                kismiSonuc2.Priority == TriagePriority.Indeterminate &&
                kismiSonuc3.Priority == TriagePriority.Critical);

            // Tamamen eksik ölçümlerde puan null ve durum Belirsiz olmalı
            VitalSigns tamEksikHasta = new VitalSigns(null, null, null, null, new List<SymptomObservation>());
            TriageResult tamEksikSonuc = motor.Evaluate(new TriageInput(tamEksikHasta));
            KontrolEt("T11 - Tamamen eksik ölçümlerde null puan ve Belirsiz durumu",
                tamEksikSonuc.Memberships.Count == 0 &&
                tamEksikSonuc.CentroidDenominator == 0.0 &&
                !tamEksikSonuc.UrgencyScore.HasValue &&
                tamEksikSonuc.Priority == TriagePriority.Indeterminate &&
                tamEksikSonuc.StatusMessage.Contains("Belirsiz"));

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
            KontrolEt("T12 - Kırpma, birleşim ve Centroid tutarlılığı",
                ciktiTutarli && andSonuc.UrgencyScore.HasValue && YakinMi(andSonuc.UrgencyScore.Value, hesaplananPuan));

            FuzzyTriageEngine sifirPaydaMotoru = new FuzzyTriageEngine(OrnekAyarOlustur());
            VitalSigns hafifAgrili = new VitalSigns(120, 80, 36.6m, 2, new List<SymptomObservation>());
            TriageResult sifirSonuc = sifirPaydaMotoru.Evaluate(new TriageInput(hafifAgrili));
            KontrolEt("T13 - Kural tetiklenmediğinde sıfır payda ve Indeterminate öncelik",
                sifirSonuc.CentroidDenominator == 0.0 &&
                !sifirSonuc.UrgencyScore.HasValue &&
                sifirSonuc.Priority == TriagePriority.Indeterminate);

            bool gecersizAralikEngellendi = false;
            try
            {
                FuzzyTriageConfig hataliAralik = OrnekAyarOlustur();
                hataliAralik.Inputs[0].Min = 20.0;
                hataliAralik.Inputs[0].Max = 10.0;
                FuzzyTriageEngine m1 = new FuzzyTriageEngine(hataliAralik);
            }
            catch (ArgumentException)
            {
                gecersizAralikEngellendi = true;
            }
            KontrolEt("T14 - Yapılandırmada geçersiz Min-Max aralığının engellenmesi", gecersizAralikEngellendi);

            bool tanimsizTerimEngellendi = false;
            bool tanimsizCikisEngellendi = false;
            try
            {
                FuzzyTriageConfig hataliTerim = OrnekAyarOlustur();
                hataliTerim.Rules[0].Conditions[0].Term = "OlmayanTerim";
                FuzzyTriageEngine m2 = new FuzzyTriageEngine(hataliTerim);
            }
            catch (ArgumentException)
            {
                tanimsizTerimEngellendi = true;
            }

            try
            {
                FuzzyTriageConfig hataliCikis = OrnekAyarOlustur();
                hataliCikis.Rules[0].OutputTerm = "OlmayanCikis";
                FuzzyTriageEngine m3 = new FuzzyTriageEngine(hataliCikis);
            }
            catch (ArgumentException)
            {
                tanimsizCikisEngellendi = true;
            }
            KontrolEt("T15 - Yapılandırmada tanımsız giriş ve çıkış terimlerinin engellenmesi",
                tanimsizTerimEngellendi && tanimsizCikisEngellendi);

            bool kucukAdimEngellendi = false;
            try
            {
                FuzzyTriageConfig kucukAdim = OrnekAyarOlustur();
                kucukAdim.SampleStep = 0.0001;
                FuzzyTriageEngine m4 = new FuzzyTriageEngine(kucukAdim);
            }
            catch (ArgumentException)
            {
                kucukAdimEngellendi = true;
            }
            KontrolEt("T16 - Yapılandırmada aşırı küçük örnekleme adımının engellenmesi", kucukAdimEngellendi);

            // Çıkış ölçeği, geometrik olarak geçerli olsa bile 0–100 dışına çıkmamalıdır.
            bool cikisOlcegiEngellendi = false;
            try
            {
                FuzzyTriageConfig farkliOlcek = OrnekAyarOlustur();
                farkliOlcek.Output.Max = 200.0;
                _ = new FuzzyTriageEngine(farkliOlcek);
            }
            catch (ArgumentException)
            {
                cikisOlcegiEngellendi = true;
            }
            KontrolEt("T17 - 0–100 dışındaki çıktı ölçeği reddedilir", cikisOlcegiEngellendi);

            // Kurucudan sonra yapılan geçersiz değişiklik de Evaluate aşamasında reddedilmelidir.
            FuzzyTriageConfig degisebilir = OrnekAyarOlustur();
            FuzzyTriageEngine degisebilirMotor = new FuzzyTriageEngine(degisebilir);
            degisebilir.Output.Max = 200.0;
            bool sonradanEngellendi = false;
            try
            {
                _ = degisebilirMotor.Evaluate(new TriageInput(hafifAgrili));
            }
            catch (ArgumentException)
            {
                sonradanEngellendi = true;
            }
            KontrolEt("T18 - Sonradan bozulan çıktı ölçeği reddedilir", sonradanEngellendi);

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

        private static FuzzyTriageConfig OrnekAyarOlustur()
        {
            FuzzyTriageConfig ayar = new FuzzyTriageConfig();
            ayar.SampleStep = 5.0;

            FuzzyVariableDefinition agri = new FuzzyVariableDefinition
            {
                VariableName = "PainScore",
                Min = 0.0,
                Max = 10.0
            };
            agri.Terms.Add(new FuzzyTermDefinition
            {
                Name = "Severe",
                Shape = "Trapezoid",
                Points = new List<double> { 7.0, 8.0, 10.0, 10.0 }
            });
            ayar.Inputs.Add(agri);

            ayar.Output = new FuzzyVariableDefinition
            {
                VariableName = "UrgencyScore",
                Min = 0.0,
                Max = 100.0
            };
            ayar.Output.Terms.Add(new FuzzyTermDefinition
            {
                Name = "Critical",
                Shape = "Trapezoid",
                Points = new List<double> { 80.0, 90.0, 100.0, 100.0 }
            });

            FuzzyRuleDefinition kural = new FuzzyRuleDefinition
            {
                RuleId = "Z001",
                RuleText = "Şiddetli ağrı varsa aciliyet kritiktir.",
                Operator = "AND",
                OutputTerm = "Critical"
            };
            kural.Conditions.Add(new FuzzyConditionDefinition { Variable = "PainScore", Term = "Severe" });
            ayar.Rules.Add(kural);

            return ayar;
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