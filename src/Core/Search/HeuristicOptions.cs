using System;

namespace SmartHospital.Core.Search;

public class HeuristicOptions
{
    // Ayarlar oluşturulduktan sonra değiştirilmez.
    public HeuristicKind Kind { get; }

    // Mesafe hesabında hız gerekmez; süre hesabında yol hızlarını
    // kapsayan bir üst sınır kullanılır.
    public double? MaximumSpeedMetresPerSecond { get; }

    public HeuristicOptions(
        HeuristicKind kind,
        double? maximumSpeedMetresPerSecond = null)
    {
        if (!Enum.IsDefined(typeof(HeuristicKind), kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                "Tanımsız sezgisel fonksiyon türü.");
        }

        if (maximumSpeedMetresPerSecond.HasValue)
        {
            double speed = maximumSpeedMetresPerSecond.Value;

            // NaN, sonsuz ve pozitif olmayan hızlar geçerli bir süre hesabı vermez.
            if (!double.IsFinite(speed) || speed <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maximumSpeedMetresPerSecond),
                    "Maksimum hız sonlu ve pozitif olmalıdır.");
            }
        }

        Kind = kind;
        MaximumSpeedMetresPerSecond = maximumSpeedMetresPerSecond;
    }
}
