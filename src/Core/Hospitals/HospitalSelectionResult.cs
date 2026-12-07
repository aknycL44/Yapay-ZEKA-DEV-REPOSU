namespace SmartHospital.Core.Hospitals;

/// <summary>
/// Hastane seçimi önerisi. Seçim kendi başına rezervasyon değildir; tahsis ayrı adımda yapılır.
/// </summary>
public sealed class HospitalSelectionResult
{
    public Guid CaseId { get; }
    public IReadOnlyList<HospitalCandidateEvaluation> Candidates { get; }
    public Guid? SelectedHospitalId { get; }
    public string Explanation { get; }

    public HospitalSelectionResult(Guid caseId, IEnumerable<HospitalCandidateEvaluation> candidates, Guid? selectedHospitalId, string explanation)
    {
        if (caseId == Guid.Empty)
        {
            throw new ArgumentException("Vaka kimliği boş olamaz.", nameof(caseId));
        }

        HospitalCandidateEvaluation[] list = (candidates ?? throw new ArgumentNullException(nameof(candidates))).ToArray();
        if (selectedHospitalId is { } selected && !list.Any(candidate => candidate.HospitalId == selected && candidate.IsEligible))
        {
            throw new ArgumentException("Seçilen hastane uygun adaylar arasında bulunmalıdır.", nameof(selectedHospitalId));
        }

        CaseId = caseId;
        Candidates = Array.AsReadOnly(list);
        SelectedHospitalId = selectedHospitalId;
        Explanation = explanation ?? string.Empty;
    }

    public bool Succeeded => SelectedHospitalId.HasValue;
}
