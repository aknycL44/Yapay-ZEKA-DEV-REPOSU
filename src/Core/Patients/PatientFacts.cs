using System.Collections.Generic;

namespace SmartHospital.Core.Patients
{
    public class PatientFacts
    {
        public int Age { get; set; }

        public int SystolicBloodPressure { get; set; }

        public int DiastolicBloodPressure { get; set; }

        public decimal BodyTemperature { get; set; }

        public bool ChestPain { get; set; }

        public List<string> LabResults { get; set; } = new List<string>();
    }
}