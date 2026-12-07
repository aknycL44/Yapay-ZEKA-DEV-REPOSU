namespace SmartHospital.Core.Hospitals;

/// <summary>
/// Hastanenin üç kaynak türünün miktarı: normal yatak, yoğun bakım yatağı ve ameliyathane.
/// Hem toplam kapasite hem de bir vakanın ihtiyacı bu tiple ifade edilir.
/// </summary>
public sealed class HospitalResource
{
    public static HospitalResource None { get; } = new(0, 0, 0);

    public int GeneralBeds { get; }
    public int IcuBeds { get; }
    public int OperatingRooms { get; }

    public HospitalResource(int generalBeds, int icuBeds, int operatingRooms)
    {
        if (generalBeds < 0 || icuBeds < 0 || operatingRooms < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(generalBeds), "Kaynak miktarları negatif olamaz.");
        }

        GeneralBeds = generalBeds;
        IcuBeds = icuBeds;
        OperatingRooms = operatingRooms;
    }

    public bool IsEmpty => GeneralBeds == 0 && IcuBeds == 0 && OperatingRooms == 0;

    public bool CanCover(HospitalResource need) =>
        GeneralBeds >= need.GeneralBeds && IcuBeds >= need.IcuBeds && OperatingRooms >= need.OperatingRooms;

    public HospitalResource Add(HospitalResource other) =>
        new(GeneralBeds + other.GeneralBeds, IcuBeds + other.IcuBeds, OperatingRooms + other.OperatingRooms);

    public HospitalResource Subtract(HospitalResource other)
    {
        if (!CanCover(other))
        {
            throw new InvalidOperationException("Kaynak miktarı negatife düşemez.");
        }

        return new(GeneralBeds - other.GeneralBeds, IcuBeds - other.IcuBeds, OperatingRooms - other.OperatingRooms);
    }

    /// <summary>Oyun modülünün kullandığı ameliyathane / yoğun bakım görünümü.</summary>
    public ResourceRequirement ToGameRequirement() => new(OperatingRooms, IcuBeds);

    public override string ToString() => $"Yatak {GeneralBeds} · YB {IcuBeds} · Ameliyathane {OperatingRooms}";
}
