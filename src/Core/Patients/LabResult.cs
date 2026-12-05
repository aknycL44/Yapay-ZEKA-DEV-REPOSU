
using System;

namespace SmartHospital.Core.Patients
{
    public class LabResult
    {
        public string LabCode { get; }

        public decimal Value { get; }

        public string Unit { get; }

        public LabResult(
            string labCode,
            decimal value,
            string unit)
        {
            if (string.IsNullOrWhiteSpace(labCode))
            {
                throw new ArgumentException(
                    "Laboratuvar kodu boş olamaz.",
                    nameof(labCode));
            }

            if (string.IsNullOrWhiteSpace(unit))
            {
                throw new ArgumentException(
                    "Ölçüm birimi boş olamaz.",
                    nameof(unit));
            }

            LabCode = labCode.Trim();
            Value = value;
            Unit = unit.Trim();
        }
    }
}
