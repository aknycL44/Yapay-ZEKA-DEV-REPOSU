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
            ValidateConfig(config);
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
            ValidateConfig(_config);
            
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input), "Triyaj girdisi boş olamaz.");
            }

            // Yalnızca ölçülmüş değerleri ekliyoruz, null gelenleri sıfır kabul etmiyoruz
            Dictionary<string, double> olcumler = new Dictionary<string, double>();

            if (input.VitalSigns.BodyTemperature.HasValue)
            {
                olcumler["BodyTemperature"] = (double)input.VitalSigns.BodyTemperature.Value;
            }

            if (input.VitalSigns.SystolicBloodPressure.HasValue)
            {
                olcumler["SystolicBloodPressure"] = input.VitalSigns.SystolicBloodPressure.Value;
            }

            if (input.VitalSigns.DiastolicBloodPressure.HasValue)
            {
                olcumler["DiastolicBloodPressure"] = input.VitalSigns.DiastolicBloodPressure.Value;
            }

            if (input.VitalSigns.PainScore.HasValue)
            {
                olcumler["PainScore"] = input.VitalSigns.PainScore.Value;
            }

            if (input.Age.HasValue)
            {
                olcumler["Age"] = input.Age.Value;
            }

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
                string belirsizMesaj = "Mevcut ölçümlerle hiçbir bulanık kural tetiklenmediği için aciliyet puanı hesaplanamadı (Belirsiz).";
                if (olcumler.Count == 0)
                {
                    belirsizMesaj = "Hasta için geçerli ölçüm girilmediğinden aciliyet puanı hesaplanamadı (Belirsiz).";
                }

                return new TriageResult(
                    null,
                    TriagePriority.Indeterminate,
                    belirsizMesaj,
                    0.0,
                    0.0,
                    uyelikler,
                    kuralIzleri,
                    birlesikCikti);
            }

            double puan = pay / payda;
            TriagePriority oncelik = DeterminePriority(puan);
            string oncelikMetni = GetPriorityText(oncelik);
            string puanMetni = puan.ToString("F2", CultureInfo.InvariantCulture);
            string durumMesaji = "Bulanık triyaj değerlendirmesi tamamlandı. Aciliyet puanı: " + puanMetni + " (" + oncelikMetni + ").";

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

        private static void ValidateConfig(FuzzyTriageConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config), "Bulanık triyaj yapılandırması boş olamaz.");
            }

            if (config.Inputs == null || config.Inputs.Count == 0)
            {
                throw new ArgumentException("Giriş değişkenleri boş olamaz.", nameof(config));
            }

            if (config.Output == null)
            {
                throw new ArgumentException("Çıkış değişkeni boş olamaz.", nameof(config));
            }

            ValidateVariable(config.Output);

            // Öncelik eşikleri ve arayüz 0–100 ölçeğine göre tanımlanmıştır.
            if (config.Output.Min != 0.0 || config.Output.Max != 100.0)
            {
                throw new ArgumentException("Aciliyet çıkış aralığı 0–100 olmalıdır.", nameof(config));
            }

            if (!double.IsFinite(config.SampleStep) || config.SampleStep < 0.01)
            {
                throw new ArgumentOutOfRangeException(nameof(config), "Örnekleme adımı en az 0.01 olmalıdır.");
            }

            double cikisAraligi = config.Output.Max - config.Output.Min;
            if (config.SampleStep > cikisAraligi)
            {
                throw new ArgumentOutOfRangeException(nameof(config), "Örnekleme adımı çıkış aralığından büyük olamaz.");
            }

            if ((cikisAraligi / config.SampleStep) > 10000.0)
            {
                throw new ArgumentOutOfRangeException(nameof(config), "Örnekleme adımı çok küçük; en fazla 10000 nokta üretilebilir.");
            }

            List<string> girisAdlari = new List<string>();
            for (int i = 0; i < config.Inputs.Count; i++)
            {
                FuzzyVariableDefinition giris = config.Inputs[i];
                ValidateVariable(giris);

                // Yalnızca Evaluate tarafından ölçülebilen girişler tanımlanabilir.
                if (giris.VariableName is not ("BodyTemperature" or "SystolicBloodPressure" or "DiastolicBloodPressure" or "PainScore" or "Age"))
                {
                    throw new ArgumentException("Desteklenmeyen giriş değişkeni: " + giris.VariableName, nameof(config));
                }

                if (girisAdlari.Contains(giris.VariableName))
                {
                    throw new ArgumentException("Tekrar eden giriş değişkeni: " + giris.VariableName, nameof(config));
                }

                girisAdlari.Add(giris.VariableName);
            }

            if (config.Rules == null || config.Rules.Count == 0)
            {
                throw new ArgumentException("Bulanık kural listesi boş olamaz.", nameof(config));
            }

            List<string> kuralIdleri = new List<string>();
            for (int i = 0; i < config.Rules.Count; i++)
            {
                FuzzyRuleDefinition kural = config.Rules[i];
                if (kural == null || string.IsNullOrWhiteSpace(kural.RuleId))
                {
                    throw new ArgumentException("Kural kimliği boş olamaz.", nameof(config));
                }

                if (kuralIdleri.Contains(kural.RuleId))
                {
                    throw new ArgumentException("Tekrar eden kural kimliği: " + kural.RuleId, nameof(config));
                }

                kuralIdleri.Add(kural.RuleId);

                if (string.IsNullOrWhiteSpace(kural.RuleText))
                {
                    throw new ArgumentException("Kural metni boş olamaz: " + kural.RuleId, nameof(config));
                }

                if (kural.Operator != "AND" && kural.Operator != "OR")
                {
                    throw new ArgumentException("Desteklenmeyen kural bağlacı: " + kural.Operator, nameof(config));
                }

                if (kural.Conditions == null || kural.Conditions.Count == 0)
                {
                    throw new ArgumentException("Kural koşulları boş olamaz: " + kural.RuleId, nameof(config));
                }

                for (int j = 0; j < kural.Conditions.Count; j++)
                {
                    FuzzyConditionDefinition kosul = kural.Conditions[j];
                    if (kosul == null || string.IsNullOrWhiteSpace(kosul.Variable) || string.IsNullOrWhiteSpace(kosul.Term))
                    {
                        throw new ArgumentException("Kural koşulu boş alan içeremez: " + kural.RuleId, nameof(config));
                    }

                    FuzzyVariableDefinition? girisDegiskeni = FindInputVariable(config.Inputs, kosul.Variable);
                    if (girisDegiskeni == null)
                    {
                        throw new ArgumentException("Tanımsız giriş değişkeni: " + kosul.Variable, nameof(config));
                    }

                    if (!HasTerm(girisDegiskeni, kosul.Term))
                    {
                        throw new ArgumentException("Tanımsız giriş terimi: " + kosul.Term, nameof(config));
                    }
                }

                if (string.IsNullOrWhiteSpace(kural.OutputTerm) || !HasTerm(config.Output, kural.OutputTerm))
                {
                    throw new ArgumentException("Tanımsız çıkış terimi: " + kural.OutputTerm, nameof(config));
                }
            }
        }

        private static void ValidateVariable(FuzzyVariableDefinition degisken)
        {
            if (degisken == null || string.IsNullOrWhiteSpace(degisken.VariableName))
            {
                throw new ArgumentException("Değişken adı boş olamaz.");
            }

            if (!double.IsFinite(degisken.Min) || !double.IsFinite(degisken.Max) || degisken.Min >= degisken.Max)
            {
                throw new ArgumentException("Değişken aralığı geçersiz: " + degisken.VariableName);
            }

            if (degisken.Terms == null || degisken.Terms.Count == 0)
            {
                throw new ArgumentException("Değişkenin terim listesi boş olamaz: " + degisken.VariableName);
            }

            List<string> terimAdlari = new List<string>();
            for (int i = 0; i < degisken.Terms.Count; i++)
            {
                FuzzyTermDefinition terim = degisken.Terms[i];
                ValidateTerm(terim, degisken.Min, degisken.Max);

                if (terimAdlari.Contains(terim.Name))
                {
                    throw new ArgumentException("Tekrar eden terim adı: " + terim.Name);
                }

                terimAdlari.Add(terim.Name);
            }
        }

        private static void ValidateTerm(FuzzyTermDefinition terim, double min, double max)
        {
            if (terim == null || string.IsNullOrWhiteSpace(terim.Name))
            {
                throw new ArgumentException("Terim adı boş olamaz.");
            }

            if (terim.Points == null)
            {
                throw new ArgumentException("Terim noktaları boş olamaz: " + terim.Name);
            }

            for (int i = 0; i < terim.Points.Count; i++)
            {
                double nokta = terim.Points[i];
                if (!double.IsFinite(nokta) || nokta < min || nokta > max)
                {
                    throw new ArgumentException("Terim noktaları değişken sınırları dışında: " + terim.Name);
                }
            }

            if (terim.Shape == "Triangle")
            {
                if (terim.Points.Count != 3)
                {
                    throw new ArgumentException("Üçgen terimi 3 nokta içermelidir: " + terim.Name);
                }

                if (terim.Points[0] > terim.Points[1] || terim.Points[1] > terim.Points[2] || terim.Points[0] == terim.Points[2])
                {
                    throw new ArgumentException("Üçgen terim noktaları geçersiz: " + terim.Name);
                }
            }
            else if (terim.Shape == "Trapezoid")
            {
                if (terim.Points.Count != 4)
                {
                    throw new ArgumentException("Yamuk terimi 4 nokta içermelidir: " + terim.Name);
                }

                if (terim.Points[0] > terim.Points[1] || terim.Points[1] > terim.Points[2] || terim.Points[2] > terim.Points[3] || terim.Points[0] == terim.Points[3])
                {
                    throw new ArgumentException("Yamuk terim noktaları geçersiz: " + terim.Name);
                }
            }
            else
            {
                throw new ArgumentException("Desteklenmeyen üyelik şekli: " + terim.Shape);
            }
        }

        private static FuzzyVariableDefinition? FindInputVariable(List<FuzzyVariableDefinition> degiskenler, string degiskenAdi)
        {
            for (int i = 0; i < degiskenler.Count; i++)
            {
                if (degiskenler[i].VariableName == degiskenAdi)
                {
                    return degiskenler[i];
                }
            }

            return null;
        }

        private static bool HasTerm(FuzzyVariableDefinition degisken, string terimAdi)
        {
            for (int i = 0; i < degisken.Terms.Count; i++)
            {
                if (degisken.Terms[i].Name == terimAdi)
                {
                    return true;
                }
            }

            return false;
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

        private static string GetPriorityText(TriagePriority oncelik)
        {
            if (oncelik == TriagePriority.Low)
            {
                return "Düşük";
            }

            if (oncelik == TriagePriority.Medium)
            {
                return "Orta";
            }

            if (oncelik == TriagePriority.High)
            {
                return "Yüksek";
            }

            if (oncelik == TriagePriority.Critical)
            {
                return "Kritik";
            }

            return "Belirsiz";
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
                return MembershipFunctions.Triangle(x, term.Points[0], term.Points[1], term.Points[2]);
            }

            if (term.Shape == "Trapezoid")
            {
                return MembershipFunctions.Trapezoid(x, term.Points[0], term.Points[1], term.Points[2], term.Points[3]);
            }

            throw new ArgumentException("Desteklenmeyen üyelik şekli: " + term.Shape);
        }
    }
}