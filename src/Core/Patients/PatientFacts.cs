
using System.Collections.Generic;

namespace SmartHospital.Core.Patients
{
    public class PatientFacts
    {
        public int Age { get; set; }

        public SymptomStatus ChestPain { get; set; } = SymptomStatus.Unknown;

        public List<string> LabResults { get; set; } = new List<string>();
    }
}
