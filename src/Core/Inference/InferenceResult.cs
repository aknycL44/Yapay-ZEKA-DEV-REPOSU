using System;
using System.Collections.Generic;
using SmartHospital.Core.Knowledge;

namespace SmartHospital.Core.Inference
{
    /// <summary>
    /// Çıkarım motorunun çıktısı: başlangıç ve son olgular, olası tanılar
    /// ve sıralı adımlar. Açıklayıcı ve arayüz yalnızca bu nesneyi okur.
    /// İleri zincirlemede hedef olgu yoktur; geri zincirlemede zorunludur.
    /// </summary>
    public class InferenceResult
    {
        public InferenceMethod Method { get; }
        public MedicalFact? Goal { get; }
        public string CaseId { get; }
        public IReadOnlyList<Fact> InitialFacts { get; }
        public IReadOnlyList<Fact> FinalFacts { get; }
        public IReadOnlyList<DiseaseHypothesis> Hypotheses { get; }
        public IReadOnlyList<InferenceStep> Steps { get; }

        public InferenceResult(
            InferenceMethod method,
            MedicalFact? goal,
            string caseId,
            List<Fact> initialFacts,
            List<Fact> finalFacts,
            List<DiseaseHypothesis> hypotheses,
            List<InferenceStep> steps)
        {
            if (!Enum.IsDefined(method))
                throw new ArgumentOutOfRangeException(
                    nameof(method),
                    "Tanımsız çıkarım yöntemi.");

            if (method == InferenceMethod.Forward && goal != null)
                throw new ArgumentException(
                    "İleri zincirlemede hedef olgu verilemez.",
                    nameof(goal));

            if (method == InferenceMethod.Backward && goal == null)
                throw new ArgumentException(
                    "Geri zincirlemede hedef olgu zorunludur.",
                    nameof(goal));

            if (string.IsNullOrWhiteSpace(caseId))
                throw new ArgumentException(
                    "Vaka kimliği boş olamaz.",
                    nameof(caseId));

            if (initialFacts == null || initialFacts.Exists(fact => fact is null))
                throw new ArgumentException(
                    "Başlangıç olguları null olamaz ve null öğe içeremez.",
                    nameof(initialFacts));

            if (finalFacts == null || finalFacts.Exists(fact => fact is null))
                throw new ArgumentException(
                    "Son olgular null olamaz ve null öğe içeremez.",
                    nameof(finalFacts));

            if (hypotheses == null || hypotheses.Exists(hypothesis => hypothesis is null))
                throw new ArgumentException(
                    "Olası tanılar null olamaz ve null öğe içeremez.",
                    nameof(hypotheses));

            if (steps == null || steps.Exists(step => step is null))
                throw new ArgumentException(
                    "Adımlar null olamaz ve null öğe içeremez.",
                    nameof(steps));

            foreach (Fact fact in initialFacts)
            {
                if (fact.Source == FactSource.Derived)
                    throw new ArgumentException(
                        "Başlangıç olguları türetilmiş olamaz.",
                        nameof(initialFacts));
            }

            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].StepNumber != i + 1)
                    throw new ArgumentException(
                        "Adımlar 1'den başlayarak sırayla numaralanmalıdır.",
                        nameof(steps));
            }

            for (int i = 0; i < hypotheses.Count; i++)
            {
                if (hypotheses[i].StepNumber > steps.Count)
                    throw new ArgumentException(
                        "Olası tanının adım numarası adım sayısını aşamaz: " + hypotheses[i].DiseaseId,
                        nameof(hypotheses));

                for (int j = i + 1; j < hypotheses.Count; j++)
                {
                    if (string.Equals(hypotheses[i].DiseaseId, hypotheses[j].DiseaseId, StringComparison.Ordinal))
                        throw new ArgumentException(
                            "Olası tanılarda tekrar eden hastalık: " + hypotheses[i].DiseaseId,
                            nameof(hypotheses));
                }
            }

            Method = method;
            Goal = goal;
            CaseId = caseId.Trim();
            InitialFacts = new List<Fact>(initialFacts).AsReadOnly();
            FinalFacts = new List<Fact>(finalFacts).AsReadOnly();
            Hypotheses = new List<DiseaseHypothesis>(hypotheses).AsReadOnly();
            Steps = new List<InferenceStep>(steps).AsReadOnly();
        }
    }
}
