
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

            // Model kodu öneksiz tutulur. Önceki SQLite kayıtlarındaki Lab. öneki burada normalleştirilir.
            string code = labCode.Trim();
            if (code.StartsWith("Lab.", StringComparison.Ordinal))
                code = code[4..];
            if (string.IsNullOrWhiteSpace(code) || code.StartsWith("Lab.", StringComparison.Ordinal))
                throw new ArgumentException("Laboratuvar kodu geçersiz.", nameof(labCode));
            LabCode = code;
            Value = value;
            Unit = unit.Trim();
        }
    }
}
