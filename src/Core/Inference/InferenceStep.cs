using System;
using System.Collections.Generic;

namespace SmartHospital.Core.Inference
{
    /// <summary>
    /// Çıkarımın bir turunun kaydı: çatışma kümesi, seçilen kural ve
    /// gerekçesi, koşulları karşılayan olgular ve kuralın ürettiği olgu.
    /// Her adım bir olgu üretir. Üretilen olgu belleğe eklendiyse
    /// BlockingFact null olur; bellekteki tek değerli bir olguyla
    /// çeliştiği için eklenmediyse BlockingFact o olguyu, o anki
    /// haliyle gösterir.
    /// </summary>
    public class InferenceStep
    {
        public int StepNumber { get; }
        public IReadOnlyList<RuleCandidateInfo> Candidates { get; }
        public string SelectedRuleId { get; }
        public string SelectionReason { get; }
        public IReadOnlyList<Fact> UsedFacts { get; }
        public Fact ProducedFact { get; }
        public Fact? BlockingFact { get; }

        public bool HasConflict
        {
            get { return BlockingFact != null; }
        }

        public InferenceStep(
            int stepNumber,
            List<RuleCandidateInfo> candidates,
            string selectedRuleId,
            string selectionReason,
            List<Fact> usedFacts,
            Fact producedFact,
            Fact? blockingFact)
        {
            if (stepNumber < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(stepNumber),
                    "Adım numarası en az 1 olmalıdır.");

            if (candidates == null || candidates.Count == 0)
                throw new ArgumentException(
                    "Aday kural listesi boş olamaz.",
                    nameof(candidates));

            if (candidates.Exists(candidate => candidate is null))
                throw new ArgumentException(
                    "Aday kural listesi null öğe içeremez.",
                    nameof(candidates));

            if (string.IsNullOrWhiteSpace(selectedRuleId))
                throw new ArgumentException(
                    "Seçilen kural kimliği boş olamaz.",
                    nameof(selectedRuleId));

            string selected = selectedRuleId.Trim();
            bool selectedIsCandidate = false;

            for (int i = 0; i < candidates.Count; i++)
            {
                for (int j = i + 1; j < candidates.Count; j++)
                {
                    if (string.Equals(candidates[i].RuleId, candidates[j].RuleId, StringComparison.Ordinal))
                        throw new ArgumentException(
                            "Aday kural listesinde tekrar eden kural: " + candidates[i].RuleId,
                            nameof(candidates));
                }

                if (string.Equals(candidates[i].RuleId, selected, StringComparison.Ordinal))
                    selectedIsCandidate = true;
            }

            if (!selectedIsCandidate)
                throw new ArgumentException(
                    "Seçilen kural aday listesinde yok: " + selected,
                    nameof(selectedRuleId));

            if (string.IsNullOrWhiteSpace(selectionReason))
                throw new ArgumentException(
                    "Seçim gerekçesi boş olamaz.",
                    nameof(selectionReason));

            if (usedFacts == null || usedFacts.Count == 0)
                throw new ArgumentException(
                    "Kullanılan olgu listesi boş olamaz.",
                    nameof(usedFacts));

            if (usedFacts.Exists(fact => fact is null))
                throw new ArgumentException(
                    "Kullanılan olgu listesi null öğe içeremez.",
                    nameof(usedFacts));

            if (producedFact == null)
                throw new ArgumentNullException(
                    nameof(producedFact),
                    "Üretilen olgu boş olamaz.");

            if (producedFact.Source != FactSource.Derived ||
                !string.Equals(producedFact.RuleId, selected, StringComparison.Ordinal) ||
                producedFact.StepNumber != stepNumber)
                throw new ArgumentException(
                    "Üretilen olgu, bu adımda seçilen kuraldan türetilmiş olmalıdır.",
                    nameof(producedFact));

            if (blockingFact != null)
            {
                // Engelleyen olgu aynı Subject + Predicate için farklı bir değerdir
                // ve bu adımdan önce bellekte bulunmalıdır.
                if (!string.Equals(blockingFact.Proposition.Subject, producedFact.Proposition.Subject, StringComparison.Ordinal) ||
                    !string.Equals(blockingFact.Proposition.Predicate, producedFact.Proposition.Predicate, StringComparison.Ordinal))
                    throw new ArgumentException(
                        "Engelleyen olgu, üretilen olguyla aynı özne ve yüklemi taşımalıdır.",
                        nameof(blockingFact));

                if (string.Equals(blockingFact.Proposition.Value, producedFact.Proposition.Value, StringComparison.Ordinal))
                    throw new ArgumentException(
                        "Engelleyen olgunun değeri üretilen olgudan farklı olmalıdır.",
                        nameof(blockingFact));

                if (blockingFact.Source == FactSource.Derived && blockingFact.StepNumber >= stepNumber)
                    throw new ArgumentException(
                        "Engelleyen olgu bu adımdan önce türetilmiş olmalıdır.",
                        nameof(blockingFact));
            }

            StepNumber = stepNumber;
            Candidates = new List<RuleCandidateInfo>(candidates).AsReadOnly();
            SelectedRuleId = selected;
            SelectionReason = selectionReason.Trim();
            UsedFacts = new List<Fact>(usedFacts).AsReadOnly();
            ProducedFact = producedFact;
            BlockingFact = blockingFact;
        }
    }
}
