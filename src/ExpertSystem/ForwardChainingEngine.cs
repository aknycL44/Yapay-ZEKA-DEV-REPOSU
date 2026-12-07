using System;
using System.Collections.Generic;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;

namespace SmartHospital.ExpertSystem
{
    /// <summary>
    /// İleri zincirleme (Forward Chaining) çıkarım motoru.
    /// Bilinen olgulardan başlayarak yeni olgu türetilemeyene kadar kuralları çalıştırır,
    /// çatışmaları <see cref="MedicalRule.ResolveConflict"/> politikasıyla çözer ve
    /// tek değerli olgu çelişkilerini mevcut olguyu ezmeden kaydeder.
    /// </summary>
    public class ForwardChainingEngine
    {
        private readonly ConditionMatcher _conditionMatcher;

        public ForwardChainingEngine()
            : this(new ConditionMatcher())
        {
        }

        public ForwardChainingEngine(ConditionMatcher conditionMatcher)
        {
            if (conditionMatcher == null)
                throw new ArgumentNullException(
                    nameof(conditionMatcher),
                    "Koşul eşleştirici boş olamaz.");

            _conditionMatcher = conditionMatcher;
        }

        /// <summary>
        /// Hasta gözlemlerini başlangıç olgularına dönüştürerek ileri zincirlemeyi yürütür.
        /// </summary>
        public InferenceResult Run(
            InferenceInput input,
            MedicalKnowledgeCatalog catalog)
        {
            if (input == null)
                throw new ArgumentNullException(
                    nameof(input),
                    "Çıkarım girdisi boş olamaz.");

            List<Fact> initialFacts = new InferenceInputConverter().ToFacts(input);
            return Run(input.CaseId, initialFacts, catalog);
        }

        /// <summary>
        /// Verilen başlangıç olguları ve bilgi tabanı kataloğu üzerinde ileri zincirleme yürütür.
        /// </summary>
        public InferenceResult Run(
            string caseId,
            IReadOnlyList<Fact> initialFacts,
            MedicalKnowledgeCatalog catalog)
        {
            if (string.IsNullOrWhiteSpace(caseId))
                throw new ArgumentException(
                    "Vaka kimliği boş olamaz.",
                    nameof(caseId));

            if (initialFacts == null)
                throw new ArgumentNullException(
                    nameof(initialFacts),
                    "Başlangıç olguları boş olamaz.");

            foreach (Fact fact in initialFacts)
            {
                if (fact == null)
                    throw new ArgumentException(
                        "Başlangıç olguları null öğe içeremez.",
                        nameof(initialFacts));

                if (fact.Source == FactSource.Derived)
                    throw new ArgumentException(
                        "Başlangıç olguları türetilmiş olamaz.",
                        nameof(initialFacts));
            }

            if (catalog == null)
                throw new ArgumentNullException(
                    nameof(catalog),
                    "Bilgi tabanı kataloğu boş olamaz.");

            WorkingMemory workingMemory = new WorkingMemory(initialFacts);
            List<Fact> recordedInitialFacts = new List<Fact>(workingMemory.Facts);
            List<InferenceStep> steps = new List<InferenceStep>();
            List<DiseaseHypothesis> hypotheses = new List<DiseaseHypothesis>();

            HashSet<string> firedRuleIds = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> recordedDiseaseIds = new HashSet<string>(StringComparer.Ordinal);

            int stepNumber = 1;

            while (true)
            {
                List<MedicalRule> candidateRules = new List<MedicalRule>();
                Dictionary<string, List<Fact>> matchedFactsByRule =
                    new Dictionary<string, List<Fact>>(StringComparer.Ordinal);

                foreach (MedicalRule rule in catalog.Rules)
                {
                    if (firedRuleIds.Contains(rule.RuleId))
                        continue;

                    if (workingMemory.ContainsExact(rule.Conclusion))
                        continue;

                    if (_conditionMatcher.TryMatchRule(rule, workingMemory.Facts, out List<Fact> usedFacts))
                    {
                        candidateRules.Add(rule);
                        matchedFactsByRule[rule.RuleId] = usedFacts;
                    }
                }

                if (candidateRules.Count == 0)
                    break;

                List<RuleCandidateInfo> candidateInfos = new List<RuleCandidateInfo>();
                foreach (MedicalRule candidate in candidateRules)
                {
                    candidateInfos.Add(new RuleCandidateInfo(
                        candidate.RuleId,
                        candidate.RuleName,
                        candidate.Priority));
                }

                MedicalRule selectedRule = MedicalRule.ResolveConflict(candidateRules);
                string selectionReason = BuildSelectionReason(candidateRules, selectedRule);

                firedRuleIds.Add(selectedRule.RuleId);

                Fact producedFact = new Fact(
                    selectedRule.Conclusion,
                    FactSource.Derived,
                    selectedRule.RuleId,
                    stepNumber);

                bool added = workingMemory.TryAdd(producedFact, out Fact? blockingFact);

                steps.Add(new InferenceStep(
                    stepNumber,
                    candidateInfos,
                    selectedRule.RuleId,
                    selectionReason,
                    matchedFactsByRule[selectedRule.RuleId],
                    producedFact,
                    blockingFact));

                if (added &&
                    string.Equals(producedFact.Proposition.Subject, "Disease", StringComparison.Ordinal) &&
                    string.Equals(producedFact.Proposition.Predicate, "PossibleDiagnosis", StringComparison.Ordinal))
                {
                    string diseaseId = producedFact.Proposition.Value;
                    if (recordedDiseaseIds.Add(diseaseId))
                    {
                        string diseaseName = catalog.FindDiseaseName(diseaseId) ?? diseaseId;
                        hypotheses.Add(new DiseaseHypothesis(
                            diseaseId,
                            diseaseName,
                            selectedRule.RuleId,
                            stepNumber));
                    }
                }

                stepNumber++;
            }

            return new InferenceResult(
                InferenceMethod.Forward,
                null,
                caseId.Trim(),
                recordedInitialFacts,
                new List<Fact>(workingMemory.Facts),
                hypotheses,
                steps);
        }

        private static string BuildSelectionReason(
            List<MedicalRule> candidates,
            MedicalRule selectedRule)
        {
            if (candidates.Count == 1)
            {
                return $"Tek aday kural seçildi: {selectedRule.RuleId} ({selectedRule.RuleName}, öncelik {selectedRule.Priority}).";
            }

            int highestPriorityCount = 0;
            foreach (MedicalRule candidate in candidates)
            {
                if (candidate.Priority == selectedRule.Priority)
                    highestPriorityCount++;
            }

            if (highestPriorityCount == 1)
            {
                return $"En yüksek öncelik ({selectedRule.Priority}) nedeniyle seçildi: {selectedRule.RuleId} ({selectedRule.RuleName}).";
            }

            return $"Aynı en yüksek önceliğe ({selectedRule.Priority}) sahip {highestPriorityCount} aday arasından RuleId sırasıyla seçildi: {selectedRule.RuleId} ({selectedRule.RuleName}).";
        }
    }
}
