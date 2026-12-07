namespace SmartHospital.Core.Inference
{
    /// <summary>
    /// Çalışma belleğindeki bir olgunun nereden geldiğini belirtir.
    /// Açıklayıcı bir sonucu geriye doğru izlerken Input veya History
    /// kaynaklı bir olguya ulaştığında o dalda durur.
    /// </summary>
    public enum FactSource
    {
        /// <summary>
        /// Bu vakanın gözlemi: yaş, vital bulgu, laboratuvar sonucu
        /// ya da Present/Absent belirti. Unknown belirti ve ölçülmemiş
        /// değer olgu olarak eklenmez.
        /// </summary>
        Input = 0,

        /// <summary>
        /// Hastanın bilinen geçmişinden gelen olgu; MedicalFact aynen eklenir.
        /// </summary>
        History = 1,

        /// <summary>
        /// Bir kuralın tetiklenmesiyle türetilen olgu. Bu kaynaktaki
        /// olgunun RuleId ve StepNumber bilgisi dolu olmak zorundadır.
        /// </summary>
        Derived = 2
    }
}
