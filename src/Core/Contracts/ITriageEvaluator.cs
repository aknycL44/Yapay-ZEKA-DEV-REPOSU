using SmartHospital.Core.Fuzzy;

namespace SmartHospital.Core.Contracts;

/// <summary>
/// Simulation'ın bulanık triyaj motorunu proje referansı olmadan kullanmasını sağlar.
/// Uygulaması Fuzzy modülündedir; sonuç rezervasyon yapmaz.
/// </summary>
public interface ITriageEvaluator
{
    TriageResult Evaluate(TriageInput input);
}
