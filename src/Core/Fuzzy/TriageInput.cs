using System;
using SmartHospital.Core.Patients;

namespace SmartHospital.Core.Fuzzy
{
    public class TriageInput
    {
        public VitalSigns VitalSigns { get; }
        public int? Age { get; }

        public TriageInput(VitalSigns vitalSigns, int? age = null)
        {
            if (vitalSigns == null)
            {
                throw new ArgumentNullException(nameof(vitalSigns), "Hasta bulguları boş olamaz.");
            }

            if (vitalSigns.SystolicBloodPressure.HasValue && vitalSigns.SystolicBloodPressure.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vitalSigns), "Büyük tansiyon pozitif olmalıdır.");
            }

            if (vitalSigns.DiastolicBloodPressure.HasValue && vitalSigns.DiastolicBloodPressure.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vitalSigns), "Küçük tansiyon pozitif olmalıdır.");
            }

            if (vitalSigns.BodyTemperature.HasValue && vitalSigns.BodyTemperature.Value <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(vitalSigns), "Vücut sıcaklığı pozitif olmalıdır.");
            }

            if (vitalSigns.PainScore.HasValue && (vitalSigns.PainScore.Value < 0 || vitalSigns.PainScore.Value > 10))
            {
                throw new ArgumentOutOfRangeException(nameof(vitalSigns), "Ağrı puanı 0 ile 10 arasında olmalıdır.");
            }

            if (age.HasValue && (age.Value < 0 || age.Value > 120))
            {
                throw new ArgumentOutOfRangeException(nameof(age), "Yaş 0 ile 120 arasında olmalıdır.");
            }

            VitalSigns = vitalSigns;
            Age = age;
        }
    }
}