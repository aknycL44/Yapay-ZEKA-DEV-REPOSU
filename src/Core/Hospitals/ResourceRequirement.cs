namespace SmartHospital.Core.Hospitals;

// Kaynak miktari: kac ameliyathane, kac yogun bakim yatagi.
// Hem bir talebin ihtiyacini hem de hastanenin bos kapasitesini anlatmak icin kullanilir.
// Nesne olustuktan sonra degismez; Minimax agacinda her dal kendi kopyasiyla ilerler.
public class ResourceRequirement
{
    public int OperatingRooms { get; }
    public int IcuBeds { get; }

    public ResourceRequirement(int operatingRooms, int icuBeds)
    {
        if (operatingRooms < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(operatingRooms), "Ameliyathane sayısı negatif olamaz.");
        }

        if (icuBeds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(icuBeds), "Yoğun bakım yatağı sayısı negatif olamaz.");
        }

        OperatingRooms = operatingRooms;
        IcuBeds = icuBeds;
    }

    public bool IsEmpty => OperatingRooms == 0 && IcuBeds == 0;

    // Bu kapasite verilen ihtiyaci karsilayabiliyor mu?
    public bool CanCover(ResourceRequirement need)
    {
        ArgumentNullException.ThrowIfNull(need);
        return OperatingRooms >= need.OperatingRooms && IcuBeds >= need.IcuBeds;
    }

    // Ihtiyac dusuldukten sonra kalan kapasite. Kapasite asilamaz.
    public ResourceRequirement Subtract(ResourceRequirement need)
    {
        if (!CanCover(need))
        {
            throw new InvalidOperationException("Kapasite aşılamaz.");
        }

        return new ResourceRequirement(OperatingRooms - need.OperatingRooms, IcuBeds - need.IcuBeds);
    }

    public override string ToString() => $"Ameliyathane={OperatingRooms}, YoğunBakım={IcuBeds}";
}
