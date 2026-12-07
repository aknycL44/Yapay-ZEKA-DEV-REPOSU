using SmartHospital.Core.Hospitals;

namespace SmartHospital.Simulation;

/// <summary>
/// Hastane kaynaklarının tek doğruluk kaynağı. Kullanılabilir kapasite ayrı sayaç olarak tutulmaz;
/// toplam − hizmet dışı − etkin rezervasyonlar olarak hesaplanır. Rezervasyon atomik ve RequestId'ye göre tekrarsızdır.
/// </summary>
public sealed class ResourceLedger
{
    private readonly Dictionary<Guid, Hospital> hospitals;
    private readonly Dictionary<Guid, ResourceAllocation> allocations = new();
    private readonly object gate = new();

    public ResourceLedger(IEnumerable<Hospital> hospitals)
    {
        this.hospitals = (hospitals ?? throw new ArgumentNullException(nameof(hospitals))).ToDictionary(h => h.HospitalId);
    }

    public IReadOnlyCollection<Hospital> Hospitals => hospitals.Values;

    public Hospital Get(Guid hospitalId) =>
        hospitals.TryGetValue(hospitalId, out Hospital? hospital) ? hospital : throw new KeyNotFoundException("Hastane bulunamadı.");

    public IReadOnlyList<ResourceAllocation> Allocations
    {
        get
        {
            lock (gate)
            {
                return allocations.Values.ToArray();
            }
        }
    }

    public HospitalResource Available(Guid hospitalId)
    {
        lock (gate)
        {
            Hospital hospital = Get(hospitalId);
            HospitalResource used = allocations.Values.Where(a => a.HospitalId == hospitalId && a.IsActive)
                .Aggregate(HospitalResource.None, (sum, a) => sum.Add(a.Amount));
            HospitalResource blocked = hospital.OutOfService.Add(used);
            return hospital.TotalCapacity.CanCover(blocked) ? hospital.TotalCapacity.Subtract(blocked) : HospitalResource.None;
        }
    }

    /// <summary>
    /// Talebin bütün kaynaklarını birlikte ayırır. Aynı RequestId tekrar gelirse mevcut rezervasyon döner,
    /// kapasite ikinci kez düşmez. Yetersiz kapasitede hiçbir şey ayrılmaz.
    /// </summary>
    public bool TryReserve(Guid requestId, Guid hospitalId, Guid? caseId, HospitalResource need, DateTimeOffset nowUtc,
        out ResourceAllocation? allocation, out string reason)
    {
        ArgumentNullException.ThrowIfNull(need);
        lock (gate)
        {
            if (allocations.TryGetValue(requestId, out ResourceAllocation? existing))
            {
                // Tekrar deneme ancak aynı hastane, vaka ve miktar için idempotent olabilir.
                bool same = existing.HospitalId == hospitalId && existing.CaseId == caseId &&
                    existing.Amount.GeneralBeds == need.GeneralBeds &&
                    existing.Amount.IcuBeds == need.IcuBeds &&
                    existing.Amount.OperatingRooms == need.OperatingRooms;
                if (!same || !existing.IsActive)
                {
                    allocation = null;
                    reason = same ? "Talep daha önce kapatılmış." : "Talep kimliği farklı bir rezervasyona ait.";
                    return false;
                }
                allocation = existing;
                reason = "Talep zaten rezerve edilmiş; kapasite tekrar düşürülmedi.";
                return true;
            }

            HospitalResource available = Available(hospitalId);
            if (!available.CanCover(need))
            {
                allocation = null;
                reason = $"{Get(hospitalId).Name}: yetersiz kapasite (gereken {need}, boş {available}).";
                return false;
            }

            allocation = new ResourceAllocation(Guid.NewGuid(), requestId, hospitalId, caseId, need, nowUtc);
            allocations.Add(requestId, allocation);
            reason = $"{Get(hospitalId).Name}: {need} ayrıldı.";
            return true;
        }
    }

    public void MarkInUse(Guid requestId)
    {
        lock (gate)
        {
            if (allocations.TryGetValue(requestId, out ResourceAllocation? allocation) && allocation.Status == AllocationStatus.Reserved)
            {
                allocation.MarkInUse();
            }
        }
    }

    /// <summary>Vakaya ait bütün etkin rezervasyonları bırakır. Tekrar çağrılması zararsızdır.</summary>
    public int ReleaseCase(Guid caseId)
    {
        lock (gate)
        {
            ResourceAllocation[] active = allocations.Values.Where(a => a.CaseId == caseId && a.IsActive).ToArray();
            foreach (ResourceAllocation allocation in active)
            {
                allocation.Release();
            }

            return active.Length;
        }
    }
}
