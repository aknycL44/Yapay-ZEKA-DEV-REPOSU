namespace SmartHospital.Core.GameTheory;

public enum GameSearchStatus
{
    Completed = 0,       // Agac tamamen degerlendirildi, en iyi hamle bulundu
    RootIsTerminal = 1   // Kokte hic hamle yok; fayda kokun kendi degeri, en iyi hamle null
}
