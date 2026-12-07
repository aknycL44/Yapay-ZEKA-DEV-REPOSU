using System.Collections.Generic;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Inference;

namespace SmartHospital.ExpertSystem
{
    /// <summary>
    /// İleri zincirleme motorunu Simulation'ın kullandığı IDiagnosisAdvisor sözleşmesine bağlar.
    /// Motor ve katalog değişmeden kullanılır.
    /// </summary>
    public sealed class ForwardChainingAdvisor : IDiagnosisAdvisor
    {
        private readonly ForwardChainingEngine engine;

        public ForwardChainingAdvisor(MedicalKnowledgeCatalog catalog, ForwardChainingEngine? engine = null)
        {
            Catalog = catalog ?? throw new System.ArgumentNullException(nameof(catalog));
            this.engine = engine ?? new ForwardChainingEngine();
        }

        public MedicalKnowledgeCatalog Catalog { get; }

        public InferenceResult Infer(string caseId, IReadOnlyList<Fact> initialFacts) =>
            engine.Run(caseId, initialFacts, Catalog);
    }
}
