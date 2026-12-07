using SmartHospital.Core.Contracts;
using SmartHospital.Core.Fuzzy;

namespace SmartHospital.Fuzzy
{
    /// <summary>
    /// Mamdani triyaj motorunu Simulation'ın kullandığı ITriageEvaluator sözleşmesine bağlar.
    /// </summary>
    public sealed class FuzzyTriageEvaluator : ITriageEvaluator
    {
        private readonly FuzzyTriageEngine engine;

        public FuzzyTriageEvaluator(FuzzyTriageEngine engine)
        {
            this.engine = engine ?? throw new System.ArgumentNullException(nameof(engine));
        }

        public TriageResult Evaluate(TriageInput input) => engine.Evaluate(input);
    }
}
