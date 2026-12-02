
using System;

namespace SmartHospital.Core.Patients
{
    public enum SymptomStatus
    {
        Unknown = 0,
        Present = 1,
        Absent = 2
    }

    public class SymptomObservation
    {
        public string SymptomCode { get; }
        public SymptomStatus Status { get; }

        public SymptomObservation(string symptomCode, SymptomStatus status)
        {
            if (string.IsNullOrWhiteSpace(symptomCode))
                throw new ArgumentException("Symptom code cannot be empty.", nameof(symptomCode));

            if (!Enum.IsDefined(status))
                throw new ArgumentOutOfRangeException(nameof(status), "Invalid symptom status.");

            SymptomCode = symptomCode.Trim();
            Status = status;
        }
    }
}
