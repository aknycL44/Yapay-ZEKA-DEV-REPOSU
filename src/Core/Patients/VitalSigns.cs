
using System.Collections.Generic;

namespace SmartHospital.Core.Patients
{
    public class VitalSigns
    {
        public int? PainScore { get; set; }

        public List<SymptomObservation> Symptoms { get; set; } = new List<SymptomObservation>();
    }
}
