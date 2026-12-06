using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using SmartHospital.Core.Fuzzy;

namespace SmartHospital.Fuzzy
{
    public class FuzzyTriageEngine
    {
        private readonly FuzzyTriageConfig _config;

        public FuzzyTriageEngine(FuzzyTriageConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config), "Bulanık triyaj yapılandırması boş olamaz.");
            }

            if (config.Inputs == null || config.Inputs.Count == 0)
            {
                throw new ArgumentException("Giriş değişkenleri boş olamaz.", nameof(config));
            }

            if (config.Output == null || config.Output.Terms == null || config.Output.Terms.Count == 0)
            {
                throw new ArgumentException("Çıkış değişkeni ve terimleri boş olamaz.", nameof(config));
            }

            if (config.Rules == null || config.Rules.Count == 0)
            {
                throw new ArgumentException("Bulanık kural listesi boş olamaz.", nameof(config));
            }

            if (!double.IsFinite(config.SampleStep) || config.SampleStep <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(config), "Örnekleme adımı pozitif bir sayı olmalıdır.");
            }

            _config = config;
        }

        public static FuzzyTriageEngine LoadFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("JSON dosya yolu boş olamaz.", nameof(filePath));
            }

            string json = File.ReadAllText(filePath);
            return LoadFromJson(json);
        }

        public static FuzzyTriageEngine LoadFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("JSON içeriği boş olamaz.", nameof(json));
            }

            JsonSerializerOptions ayarlar = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            FuzzyTriageConfig? config = JsonSerializer.Deserialize<FuzzyTriageConfig>(json, ayarlar);
            if (config == null)
            {
                throw new ArgumentException("Bulanık yapılandırma JSON verisi okunamadı.", nameof(json));
            }

            return new FuzzyTriageEngine(config);
        }

        public TriageResult Evaluate(TriageInput input)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input), "Triyaj girdisi boş olamaz.");
            }

            // Hastadan gelen bilinen ölçümleri isimleriyle eşleştiriyoruz (null olanları sıfır saymıyoruz)
            Dictionary<string, double> olcumler = new Dictionary<string, double>();
            olcumler["BodyTemperature"] = (double)input.VitalSigns.BodyTemperature;
            olcumler["SystolicBloodPressure"] = input.VitalSigns.SystolicBloodPressure;
            olcumler["DiastolicBloodPressure"] = input.VitalSigns.DiastolicBloodPressure;

            if (input.VitalSigns.PainScore.HasValue)
            {
                olcumler["PainScore"] = input.VitalSigns.PainScore.Value;
            }

            if (input.Age.HasValue)
            {
                olcumler["Age"] = input.Age.Value;
            }

            //Bulanıklaştırma (Fuzzification)
            List<MembershipEvaluation> uyelikler = new List<MembershipEvaluation>();
            for (int i = 0; i < _config.Inputs.Count; i++)
            {
                FuzzyVariableDefinition degisken = _config.Inputs[i];
                if (!olcumler.ContainsKey(degisken.VariableName))
                {
                    continue;
                }

                double gercekDeger = olcumler[degisken.VariableName];
                double sinirliDeger = Math.Max(degisken.Min, Math.Min(degisken.Max, gercekDeger));

                for (int j = 0; j < degisken.Terms.Count; j++)
                {
                    FuzzyTermDefinition terim = degisken.Terms[j];
                    double derece = EvaluateTerm(terim, sinirliDeger);
                    uyelikler.Add(new MembershipEvaluation(degisken.VariableName, terim.Name, gercekDeger, derece));
                }
            }

            //Çıkış aralığını (0 - 100) eşit adımlarla örnekliyoruz
            List<double> ornekNoktalar = new List<double>();
            for (double x = _config.Output.Min; x <= _config.Output.Max + 0.000001; x += _config.SampleStep)
            {
                double temizX = Math.Round(x, 6);
                if (temizX > _config.Output.Max)
                {
                    temizX = _config.Output.Max;
                }

                ornekNoktalar.Add(temizX);
            }

            //Mamdani Kural Çıkarımı (AND -> min, OR -> max) ve Kırpma (Clipping -> min)
            List<FuzzyRuleTrace> kuralIzleri = new List<FuzzyRuleTrace>();
            for (int i = 0; i < _config.Rules.Count; i++)
            {
                FuzzyRuleDefinition kural = _config.Rules[i];
                List<MembershipEvaluation> eslesenKosullar = new List<MembershipEvaluation>();
                bool eksikVeriVar = false;

                for (int j = 0; j < kural.Conditions.Count; j++)
                {
                    FuzzyConditionDefinition kosul = kural.Conditions[j];
                    int indeks = FindMembershipIndex(uyelikler, kosul.Variable, kosul.Term);
                    if (indeks == -1)
                    {
                        eksikVeriVar = true;
                    }
                    else
                    {
                        eslesenKosullar.Add(uyelikler[indeks]);
                    }
                }

                if (eslesenKosullar.Count == 0)
                {
                    continue;
                }

                double ateslenmeGucu = 0.0;
                if (kural.Operator == "AND")
                {
                    if (!eksikVeriVar)
                    {
                        ateslenmeGucu = eslesenKosullar[0].Degree;
                        for (int j = 1; j < eslesenKosullar.Count; j++)
                        {
                            ateslenmeGucu = Math.Min(ateslenmeGucu, eslesenKosullar[j].Degree);
                        }
                    }
                }
                else if (kural.Operator == "OR")
                {
                    ateslenmeGucu = eslesenKosullar[0].Degree;
                    for (int j = 1; j < eslesenKosullar.Count; j++)
                    {
                        ateslenmeGucu = Math.Max(ateslenmeGucu, eslesenKosullar[j].Degree);
                    }
                }
                else
                {
                    throw new ArgumentException("Desteklenmeyen kural bağlacı: " + kural.Operator);
                }

                FuzzyTermDefinition cikisTerimi = FindOutputTerm(kural.OutputTerm);
                List<FuzzyPoint> kirpilmisCikti = new List<FuzzyPoint>();
                for (int p = 0; p < ornekNoktalar.Count; p++)
                {
                    double x = ornekNoktalar[p];
                    double terimUyeligi = EvaluateTerm(cikisTerimi, x);
                    double kirpilmisDeger = Math.Min(ateslenmeGucu, terimUyeligi);
                    kirpilmisCikti.Add(new FuzzyPoint(x, kirpilmisDeger));
                }

                kuralIzleri.Add(new FuzzyRuleTrace(
                    kural.RuleId,
                    kural.RuleText,
                    kural.Operator,
                    eslesenKosullar,
                    kural.OutputTerm,
                    ateslenmeGucu,
                    kirpilmisCikti));
            }

            //Birleştirme (Aggregation -> max) ve Centroid Durulaştırma (Pay / Payda)
            List<FuzzyPoint> birlesikCikti = new List<FuzzyPoint>();
            double pay = 0.0;
            double payda = 0.0;

            for (int p = 0; p < ornekNoktalar.Count; p++)
            {
                double x = ornekNoktalar[p];
                double enBuyukUyelik = 0.0;

                for (int r = 0; r < kuralIzleri.Count; r++)
                {
                    enBuyukUyelik = Math.Max(enBuyukUyelik, kuralIzleri[r].ClippedOutput[p].Membership);
                }

                birlesikCikti.Add(new FuzzyPoint(x, enBuyukUyelik));
                pay += x * enBuyukUyelik;
                payda += enBuyukUyelik;
            }

            if (payda == 0.0)
            {
                return new TriageResult(
                    null,
                    TriagePriority.Indeterminate,
                    "Hiçbir bulanık kural tetiklenmediği için Centroid paydası sıfır çıktı; aciliyet puanı hesaplanamadı.",
                    0.0,
                    0.0,
                    uyelikler,
                    kuralIzleri,
                    birlesikCikti);
            }

            double puan = pay / payda;
            TriagePriority oncelik = DeterminePriority(puan);
            string puanMetni = puan.ToString("F2", CultureInfo.InvariantCulture);
            string durumMesaji = "Bulanık triyaj değerlendirmesi tamamlandı. Aciliyet puanı: " + puanMetni + " (" + oncelik + ").";

            return new TriageResult(
                puan,
                oncelik,
                durumMesaji,
                pay,
                payda,
                uyelikler,
                kuralIzleri,
                birlesikCikti);
        }

        private static TriagePriority DeterminePriority(double score)
        {
            if (score >= 78.0)
            {
                return TriagePriority.Critical;
            }

            if (score >= 55.0)
            {
                return TriagePriority.High;
            }

            if (score >= 28.0)
            {
                return TriagePriority.Medium;
            }

            return TriagePriority.Low;
        }

        private static int FindMembershipIndex(List<MembershipEvaluation> memberships, string variableName, string termName)
        {
            for (int i = 0; i < memberships.Count; i++)
            {
                if (memberships[i].VariableName == variableName && memberships[i].TermName == termName)
                {
                    return i;
                }
            }

            return -1;
        }

        private FuzzyTermDefinition FindOutputTerm(string termName)
        {
            for (int i = 0; i < _config.Output.Terms.Count; i++)
            {
                if (_config.Output.Terms[i].Name == termName)
                {
                    return _config.Output.Terms[i];
                }
            }

            throw new ArgumentException("Çıkış terimi bulunamadı: " + termName);
        }

        private static double EvaluateTerm(FuzzyTermDefinition term, double x)
        {
            if (term.Shape == "Triangle")
            {
                if (term.Points == null || term.Points.Count != 3)
                {
                    throw new ArgumentException("Üçgen terimi 3 nokta içermelidir: " + term.Name);
                }

                return MembershipFunctions.Triangle(x, term.Points[0], term.Points[1], term.Points[2]);
            }

            if (term.Shape == "Trapezoid")
            {
                if (term.Points == null || term.Points.Count != 4)
                {
                    throw new ArgumentException("Yamuk terimi 4 nokta içermelidir: " + term.Name);
                }

                return MembershipFunctions.Trapezoid(x, term.Points[0], term.Points[1], term.Points[2], term.Points[3]);
            }

            throw new ArgumentException("Desteklenmeyen üyelik şekli: " + term.Shape);
        }
    }
}