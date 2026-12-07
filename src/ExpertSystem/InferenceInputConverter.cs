using System.Collections.Generic;
using SmartHospital.Core.Inference;

namespace SmartHospital.ExpertSystem
{
    /// <summary>
    /// Mevcut çıkarım API'sini korur. Olgu dönüştürme Core'da tek yerde yapılır;
    /// Simulation ve ExpertSystem aynı ölçüm ve birim doğrulamasını kullanır.
    /// </summary>
    public class InferenceInputConverter
    {
        public List<Fact> ToFacts(InferenceInput input) => new InferenceInputFacts().ToFacts(input);
    }
}
