using SmartHospital.Core.Inference;

namespace SmartHospital.Core.Contracts;

/// <summary>
/// Simulation'ın çıkarım motorunu proje referansı olmadan kullanmasını sağlar.
/// Uygulaması ExpertSystem'dedir; UI bağlar. Girdi yalnızca gözlem ve bilinen geçmiş olgularıdır.
/// </summary>
public interface IDiagnosisAdvisor
{
    InferenceResult Infer(string caseId, IReadOnlyList<Fact> initialFacts);
}
