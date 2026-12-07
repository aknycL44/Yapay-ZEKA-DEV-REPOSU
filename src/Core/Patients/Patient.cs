namespace SmartHospital.Core.Patients;

public enum PatientSex
{
    Female = 0,
    Male = 1
}

/// <summary>
/// Kalıcı hasta kimliği. Her yeni başvuru ayrı bir PatientCase olarak açılır; PatientId değişmez.
/// </summary>
public sealed class Patient
{
    public Guid PatientId { get; }
    public string FullName { get; }
    public DateOnly BirthDate { get; }
    public PatientSex Sex { get; }
    public DateTimeOffset CreatedAtUtc { get; }

    public Patient(Guid patientId, string fullName, DateOnly birthDate, PatientSex sex, DateTimeOffset createdAtUtc)
    {
        if (patientId == Guid.Empty)
        {
            throw new ArgumentException("Hasta kimliği boş olamaz.", nameof(patientId));
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("Hasta adı boş olamaz.", nameof(fullName));
        }

        if (!Enum.IsDefined(sex))
        {
            throw new ArgumentOutOfRangeException(nameof(sex), "Tanımsız cinsiyet değeri.");
        }

        // Simülasyon tarihiyle uyumlu doğum tarihi gerekir; gelecekte doğmuş hasta oluşturulamaz.
        if (birthDate > DateOnly.FromDateTime(createdAtUtc.UtcDateTime))
            throw new ArgumentOutOfRangeException(nameof(birthDate), "Doğum tarihi kayıt tarihinden sonra olamaz.");

        PatientId = patientId;
        FullName = fullName.Trim();
        BirthDate = birthDate;
        Sex = sex;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Yaş, vaka tarihine göre hesaplanır.</summary>
    public int AgeOn(DateOnly date)
    {
        int age = date.Year - BirthDate.Year;
        if (date < BirthDate.AddYears(age))
        {
            age--;
        }

        return Math.Max(0, age);
    }
}
