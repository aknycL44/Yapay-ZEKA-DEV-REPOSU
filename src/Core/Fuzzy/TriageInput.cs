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

            if (vitalSigns.SystolicBloodPressure <=0 || vitalSigns.DiastolicBloodPressure <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vitalSigns), "Tansiyon değerleri pozitif olmalıdır.");
            }

            if (vitalSigns.BodyTemperature <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(vitalSigns), "Vücut sıcaklığı pozitif olmalıdır.");
            }

            if (age.HasValue && (age.Value <0 || age.Value > 120))
            {
                throw new ArgumentOutOfRangeException(nameof(age), "Yaş 0 ile 120 arasında olmalıdır.");
            }

            VitalSigns = vitalSigns;
            Age = age;
        }
    }
}