namespace SmartHospital.Core.Hospitals;

public enum AllocationStatus
{
    Reserved = 0,
    InUse = 1,
    Released = 2
}

/// <summary>
/// Kabul edilmiş bir talebin gerçek rezervasyonu. RequestId üzerinden bağlanır; aynı talep iki kez rezerve edilmez.
/// </summary>
public sealed class ResourceAllocation
{
    public Guid AllocationId { get; }
    public Guid RequestId { get; }
    public Guid HospitalId { get; }
    public Guid? CaseId { get; }
    public HospitalResource Amount { get; }
    public AllocationStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; }

    public ResourceAllocation(Guid allocationId, Guid requestId, Guid hospitalId, Guid? caseId, HospitalResource amount, DateTimeOffset createdAtUtc)
    {
        if (allocationId == Guid.Empty || requestId == Guid.Empty || hospitalId == Guid.Empty || caseId == Guid.Empty)
        {
            throw new ArgumentException("Rezervasyon kimlikleri boş olamaz.");
        }

        AllocationId = allocationId;
        RequestId = requestId;
        HospitalId = hospitalId;
        CaseId = caseId;
        Amount = amount ?? throw new ArgumentNullException(nameof(amount));
        CreatedAtUtc = createdAtUtc;
        Status = AllocationStatus.Reserved;
    }

    public bool IsActive => Status != AllocationStatus.Released;

    public void MarkInUse()
    {
        if (Status != AllocationStatus.Reserved)
        {
            throw new InvalidOperationException("Yalnızca rezerve edilmiş kaynak kullanıma alınabilir.");
        }

        Status = AllocationStatus.InUse;
    }

    public void Release()
    {
        if (Status == AllocationStatus.Released)
        {
            throw new InvalidOperationException("Kaynak zaten serbest bırakılmış.");
        }

        Status = AllocationStatus.Released;
    }
}
