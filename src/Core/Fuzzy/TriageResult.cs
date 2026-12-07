using System;
using System.Collections.Generic;

namespace SmartHospital.Core.Fuzzy
{
    public class TriageResult
    {
        public double? UrgencyScore { get; }
        public TriagePriority Priority { get; }
        public string StatusMessage { get; }
        public double CentroidNumerator { get; }
        public double CentroidDenominator { get; }
        public IReadOnlyList<MembershipEvaluation> Memberships { get; }
        public IReadOnlyList<FuzzyRuleTrace> RuleTraces { get; }
        public IReadOnlyList<FuzzyRuleTrace> TriggeredRules { get; }
        public IReadOnlyList<FuzzyPoint> AggregatedOutput { get; }

        public TriageResult(
            double? urgencyScore,
            TriagePriority priority,
            string statusMessage,
            double centroidNumerator,
            double centroidDenominator,
            List<MembershipEvaluation> memberships,
            List<FuzzyRuleTrace> ruleTraces,
            List<FuzzyPoint> aggregatedOutput)
        {
          if (!Enum.IsDefined(typeof(TriagePriority), priority))
            {
                throw new ArgumentOutOfRangeException(nameof(priority), "Tanımsız triyaj önceliği.");
            }

            if (string.IsNullOrWhiteSpace(statusMessage))
            {
                throw new ArgumentException("Durum açıklaması boş olamaz.", nameof(statusMessage));
            }

            if (!double.IsFinite(centroidNumerator) || centroidNumerator < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(centroidNumerator), "Centroid payı negatif olmayan sonlu bir sayı olmalıdır.");
            }

            if (!double.IsFinite(centroidDenominator) || centroidDenominator < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(centroidDenominator), "Centroid paydası negatif olmayan sonlu bir sayı olmalıdır.");
            }

            if (centroidDenominator == 0)
            {
                if (urgencyScore.HasValue || priority != TriagePriority.Indeterminate)
                {
                    throw new ArgumentException("Payda sıfırken puan null ve öncelik Indeterminate olmalıdır.");
                }
            }
            else
            {
                if (!urgencyScore.HasValue || !double.IsFinite(urgencyScore.Value) || urgencyScore.Value < 0.0 || urgencyScore.Value > 100.0)
                {
                    throw new ArgumentException("Payda pozitifken 0–100 arasında geçerli bir aciliyet puanı verilmelidir.");
                }

                double beklenen = centroidNumerator / centroidDenominator;
                if (Math.Abs(urgencyScore.Value - beklenen) > 0.01)
                {
                    throw new ArgumentException("Aciliyet puanı Centroid pay ve payda bölümüyle tutarlı olmalıdır.");
                }
            }

            if (memberships == null)
            {
                throw new ArgumentNullException(nameof(memberships), "Üyelik listesi boş olamaz.");
            }

            for (int i = 0; i < memberships.Count; i++)
            {
                if (memberships[i] == null)
                {
                    throw new ArgumentException("Üyelik listesinde boş eleman olamaz.", nameof(memberships));
                }
            }

            if (ruleTraces == null)
            {
                throw new ArgumentNullException(nameof(ruleTraces), "Kural izleri boş olamaz.");
            }

            List<FuzzyRuleTrace> tetiklenenler = new List<FuzzyRuleTrace>();
            for (int i = 0; i < ruleTraces.Count; i++)
            {
                if (ruleTraces[i] == null)
                {
                    throw new ArgumentException("Kural izlerinde boş eleman olamaz.", nameof(ruleTraces));
                }

                if (ruleTraces[i].IsTriggered)
                {
                    tetiklenenler.Add(ruleTraces[i]);
                }
            }

            if (aggregatedOutput == null)
            {
                throw new ArgumentNullException(nameof(aggregatedOutput), "Birleştirilmiş çıktı listesi boş olamaz.");
            }

            for (int i = 0; i < aggregatedOutput.Count; i++)
            {
                if (aggregatedOutput[i] == null)
                {
                    throw new ArgumentException("Birleştirilmiş çıktıda boş nokta olamaz.", nameof(aggregatedOutput));
                }
            }

            UrgencyScore = urgencyScore;
            Priority = priority;
            StatusMessage = statusMessage;
            CentroidNumerator = centroidNumerator;
            CentroidDenominator = centroidDenominator;
            Memberships = new List<MembershipEvaluation>(memberships).AsReadOnly();
            RuleTraces = new List<FuzzyRuleTrace>(ruleTraces).AsReadOnly();
            TriggeredRules = tetiklenenler.AsReadOnly();
            AggregatedOutput = new List<FuzzyPoint>(aggregatedOutput).AsReadOnly();
        } 
    }
}