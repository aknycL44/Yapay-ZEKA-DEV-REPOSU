using System;
using System.Collections.Generic;
using System.Text;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;

namespace SmartHospital.ExpertSystem
{
    /// <summary>
    /// Yalnızca <see cref="InferenceResult"/> üzerinden adım adım çıkarım izini
    /// ve bir sonucun geriye dönük "Neden?" açıklamasını üretir.
    /// </summary>
    public class InferenceExplainer
    {
        /// <summary>
        /// Çıkarım sonucunun tamamını (başlangıç olguları, adımlar, çelişkiler ve tanılar)
        /// okunabilir Türkçe rapor olarak üretir.
        /// </summary>
        public string ExplainResult(InferenceResult result)
        {
            if (result == null)
                throw new ArgumentNullException(
                    nameof(result),
                    "Açıklanacak çıkarım sonucu boş olamaz.");

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Vaka: {result.CaseId}");
            sb.AppendLine($"Yöntem: {FormatMethod(result.Method)}");

            if (result.Goal != null)
                sb.AppendLine($"Hedef: {FormatProposition(result.Goal)}");

            sb.AppendLine($"Başlangıç olguları ({result.InitialFacts.Count}):");
            if (result.InitialFacts.Count == 0)
            {
                sb.AppendLine("  (Yok)");
            }
            else
            {
                foreach (Fact fact in result.InitialFacts)
                {
                    sb.AppendLine($"  - [{FormatSource(fact.Source)}] {FormatProposition(fact.Proposition)}");
                }
            }

            sb.AppendLine();
            sb.AppendLine($"Çıkarım adımları ({result.Steps.Count}):");
            if (result.Steps.Count == 0)
            {
                sb.AppendLine("  Tetiklenen kural yok.");
            }
            else
            {
                foreach (InferenceStep step in result.Steps)
                {
                    sb.AppendLine($"  Adım {step.StepNumber}: Seçilen kural {step.SelectedRuleId}");
                    sb.AppendLine($"    Adaylar: {FormatCandidates(step.Candidates)}");
                    sb.AppendLine($"    Seçim gerekçesi: {step.SelectionReason}");
                    sb.AppendLine($"    Kullanılan olgular: {FormatUsedFacts(step.UsedFacts)}");
                    sb.AppendLine($"    Üretilen olgu: {FormatProposition(step.ProducedFact.Proposition)}");

                    if (step.HasConflict && step.BlockingFact != null)
                    {
                        sb.AppendLine(
                            $"    Çelişki kaydı: Bellekteki [{FormatSource(step.BlockingFact.Source)}] " +
                            $"{FormatProposition(step.BlockingFact.Proposition)} olgusu korundu, üzerine yazılmadı.");
                    }
                }
            }

            sb.AppendLine();
            sb.AppendLine($"Olası tanılar ({result.Hypotheses.Count}):");
            if (result.Hypotheses.Count == 0)
            {
                sb.AppendLine("  Olası hastalık tanısı türetilmedi.");
            }
            else
            {
                foreach (DiseaseHypothesis hypothesis in result.Hypotheses)
                {
                    sb.AppendLine(
                        $"  - {hypothesis.DiseaseName} ({hypothesis.DiseaseId}) " +
                        $"[Kural: {hypothesis.RuleId}, Adım: {hypothesis.StepNumber}]");

                    MedicalFact diagnosisFact = new MedicalFact(
                        "Disease",
                        "PossibleDiagnosis",
                        hypothesis.DiseaseId);

                    sb.AppendLine("    Neden açıklaması:");
                    string why = ExplainWhy(result, diagnosisFact);
                    foreach (string line in why.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        sb.AppendLine("      " + line);
                    }
                }
            }

            return sb.ToString().TrimEnd();
        }

        /// <summary>
        /// Belirli bir önermenin neden türetildiğini (veya çelişki nedeniyle neden engellendiğini)
        /// başlangıç girdi/geçmiş olgularına kadar geriye doğru izler.
        /// </summary>
        public string ExplainWhy(InferenceResult result, MedicalFact targetProposition)
        {
            if (result == null)
                throw new ArgumentNullException(
                    nameof(result),
                    "Açıklanacak çıkarım sonucu boş olamaz.");

            if (targetProposition == null)
                throw new ArgumentNullException(
                    nameof(targetProposition),
                    "Hedef önerme boş olamaz.");

            Fact? finalFact = FindFactInList(result.FinalFacts, targetProposition);
            if (finalFact != null)
            {
                StringBuilder sb = new StringBuilder();
                HashSet<string> visitedKeys = new HashSet<string>(StringComparer.Ordinal);
                AppendFactTrace(result, finalFact, 0, visitedKeys, sb);
                return sb.ToString().TrimEnd();
            }

            InferenceStep? blockedStep = FindBlockedStep(result.Steps, targetProposition);
            if (blockedStep != null && blockedStep.BlockingFact != null)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(
                    $"{FormatProposition(targetProposition)} önermesi Adım {blockedStep.StepNumber}'de " +
                    $"{blockedStep.SelectedRuleId} kuralıyla üretildi ancak çalışma belleğine eklenmedi.");
                sb.AppendLine(
                    $"Engelleyen mevcut olgu: [{FormatSource(blockedStep.BlockingFact.Source)}] " +
                    $"{FormatProposition(blockedStep.BlockingFact.Proposition)}");
                sb.AppendLine("Üretici kuralın dayandığı olgular:");

                HashSet<string> visitedKeys = new HashSet<string>(StringComparer.Ordinal);
                foreach (Fact usedFact in blockedStep.UsedFacts)
                {
                    AppendFactTrace(result, usedFact, 1, visitedKeys, sb);
                }

                return sb.ToString().TrimEnd();
            }

            return $"Belirtilen önerme bu çıkarım sonucunda bulunmuyor: {FormatProposition(targetProposition)}";
        }

        private static void AppendFactTrace(
            InferenceResult result,
            Fact fact,
            int depth,
            HashSet<string> visitedKeys,
            StringBuilder sb)
        {
            string indent = new string(' ', depth * 2);

            if (fact.Source == FactSource.Input)
            {
                sb.AppendLine($"{indent}- [Girdi] {FormatProposition(fact.Proposition)} (başlangıç gözlemi)");
                return;
            }

            if (fact.Source == FactSource.History)
            {
                sb.AppendLine($"{indent}- [Geçmiş] {FormatProposition(fact.Proposition)} (bilinen hasta geçmişi)");
                return;
            }

            string key = $"{fact.StepNumber}:{fact.Proposition.Subject}|{fact.Proposition.Predicate}|{fact.Proposition.Value}";
            if (!visitedKeys.Add(key))
            {
                sb.AppendLine(
                    $"{indent}- [Türetilmiş] {FormatProposition(fact.Proposition)} " +
                    $"(Kural: {fact.RuleId}, Adım: {fact.StepNumber} — yukarıda açıklandı)");
                return;
            }

            InferenceStep? step = FindStep(result.Steps, fact.StepNumber);
            if (step == null)
            {
                sb.AppendLine(
                    $"{indent}- [Türetilmiş] {FormatProposition(fact.Proposition)} " +
                    $"(Kural: {fact.RuleId}, Adım: {fact.StepNumber})");
                return;
            }

            sb.AppendLine(
                $"{indent}- [Türetilmiş] {FormatProposition(fact.Proposition)} " +
                $"(Kural: {step.SelectedRuleId}, Adım: {step.StepNumber}; {step.SelectionReason})");

            foreach (Fact usedFact in step.UsedFacts)
            {
                AppendFactTrace(result, usedFact, depth + 1, visitedKeys, sb);
            }
        }

        private static Fact? FindFactInList(IReadOnlyList<Fact> facts, MedicalFact proposition)
        {
            foreach (Fact fact in facts)
            {
                if (string.Equals(fact.Proposition.Subject, proposition.Subject, StringComparison.Ordinal) &&
                    string.Equals(fact.Proposition.Predicate, proposition.Predicate, StringComparison.Ordinal) &&
                    string.Equals(fact.Proposition.Value, proposition.Value, StringComparison.Ordinal))
                {
                    return fact;
                }
            }

            return null;
        }

        private static InferenceStep? FindBlockedStep(
            IReadOnlyList<InferenceStep> steps,
            MedicalFact proposition)
        {
            foreach (InferenceStep step in steps)
            {
                if (step.HasConflict &&
                    string.Equals(step.ProducedFact.Proposition.Subject, proposition.Subject, StringComparison.Ordinal) &&
                    string.Equals(step.ProducedFact.Proposition.Predicate, proposition.Predicate, StringComparison.Ordinal) &&
                    string.Equals(step.ProducedFact.Proposition.Value, proposition.Value, StringComparison.Ordinal))
                {
                    return step;
                }
            }

            return null;
        }

        private static InferenceStep? FindStep(IReadOnlyList<InferenceStep> steps, int? stepNumber)
        {
            if (!stepNumber.HasValue)
                return null;

            foreach (InferenceStep step in steps)
            {
                if (step.StepNumber == stepNumber.Value)
                    return step;
            }

            return null;
        }

        private static string FormatCandidates(IReadOnlyList<RuleCandidateInfo> candidates)
        {
            List<string> parts = new List<string>();
            foreach (RuleCandidateInfo candidate in candidates)
            {
                parts.Add($"{candidate.RuleId} (öncelik {candidate.Priority})");
            }

            return string.Join(", ", parts);
        }

        private static string FormatUsedFacts(IReadOnlyList<Fact> usedFacts)
        {
            List<string> parts = new List<string>();
            foreach (Fact fact in usedFacts)
            {
                parts.Add($"[{FormatSource(fact.Source)}] {FormatProposition(fact.Proposition)}");
            }

            return string.Join(", ", parts);
        }

        private static string FormatProposition(MedicalFact proposition)
        {
            return $"{proposition.Subject} {proposition.Predicate} = {proposition.Value}";
        }

        public static string FormatSource(FactSource source)
        {
            switch (source)
            {
                case FactSource.Input:
                    return "Girdi";
                case FactSource.History:
                    return "Geçmiş";
                case FactSource.Derived:
                    return "Türetilmiş";
                default:
                    return "Bilinmeyen";
            }
        }

        public static string FormatMethod(InferenceMethod method)
        {
            switch (method)
            {
                case InferenceMethod.Forward:
                    return "İleri Zincirleme";
                case InferenceMethod.Backward:
                    return "Geri Zincirleme";
                default:
                    return "Bilinmeyen";
            }
        }
    }
}
