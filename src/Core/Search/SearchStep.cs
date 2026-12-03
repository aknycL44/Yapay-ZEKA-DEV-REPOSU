using System;
using System.Collections.Generic;
using System.Text;
using System.Collections.ObjectModel;

namespace SmartHospital.Core.Search;
//Hafta 4 slaytindaki OPEN/CLOSED tablosunu olusturur.
//Algoritma adim attiginda OPEN ve Closed listesindeki gercek secim sirasini kaydeder.
public class SearchStep
{
    public int StepNumber { get; }
    public string Action { get; }
    public Guid? CurrentNodeId { get; }
    public IReadOnlyList<SearchEntry> OpenList { get; }
    public IReadOnlyList<SearchEntry> ClosedList { get; }

    public SearchStep(
        int stepNumber,
        string action,
        Guid? currentNodeId,
        IEnumerable<SearchEntry> openList,
        IEnumerable<SearchEntry> closedList)
    {
        if (stepNumber < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stepNumber), "Adım numarası negatif olamaz.");
        }

        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Adım açıklaması boş olamaz.", nameof(action));
        }

        if (currentNodeId.HasValue && currentNodeId.Value == Guid.Empty)
        {
            throw new ArgumentException("Geçerli düğüm kimliği Guid.Empty olamaz.", nameof(currentNodeId));
        }

        if (openList is null)
        {
            throw new ArgumentNullException(nameof(openList));
        }

        if (closedList is null)
        {
            throw new ArgumentNullException(nameof(closedList));
        }

        var openCopy = new List<SearchEntry>();
        foreach (var entry in openList)
        {
            if (entry is null)
            {
                throw new ArgumentException("OPEN listesi null eleman içeremez.", nameof(openList));
            }
            openCopy.Add(entry);
        }

        var closedCopy = new List<SearchEntry>();
        foreach (var entry in closedList)
        {
            if (entry is null)
            {
                throw new ArgumentException("CLOSED listesi null eleman içeremez.", nameof(closedList));
            }
            closedCopy.Add(entry);
        }

        StepNumber = stepNumber;
        Action = action.Trim();
        CurrentNodeId = currentNodeId;
        OpenList = new ReadOnlyCollection<SearchEntry>(openCopy);
        ClosedList = new ReadOnlyCollection<SearchEntry>(closedCopy);
    }
}
