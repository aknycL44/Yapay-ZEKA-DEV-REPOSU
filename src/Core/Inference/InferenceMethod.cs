namespace SmartHospital.Core.Inference
{
    /// <summary>
    /// Çıkarımın hangi yöntemle yapıldığını belirtir.
    /// </summary>
    public enum InferenceMethod
    {
        /// <summary>
        /// İleri zincirleme: bilinen olgulardan başlar, yeni olgu
        /// çıkmayana kadar kuralları tetikler. Hedef olgu yoktur.
        /// </summary>
        Forward = 0,

        /// <summary>
        /// Geri zincirleme: verilen hedef olgudan başlar, onu
        /// destekleyen kuralları geriye doğru arar. Hedef olgu zorunludur.
        /// </summary>
        Backward = 1
    }
}
