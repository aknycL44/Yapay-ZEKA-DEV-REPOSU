namespace SmartHospital.Core.Search;

public enum HeuristicKind
{
    // Yatay ve düşey uzaklıkların toplamı (|dx| + |dy|).
    Manhattan = 0,
    // İki nokta arasındaki kuş uçuşu uzaklık.
    Euclidean = 1
}
