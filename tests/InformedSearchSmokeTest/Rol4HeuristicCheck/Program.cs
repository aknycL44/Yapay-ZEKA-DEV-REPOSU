using System;
using SmartHospital.Core.Search;

int passed = 0;
int failed = 0;

// Her test ayrı çalışır; bir hata diğer testlerin çalışmasını engellemez.
void Test(string name, Action action)
{
    try
    {
        action();
        passed++;
        Console.WriteLine($"[BAŞARILI] {name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"[BAŞARISIZ] {name}: {ex.Message}");
    }
}

// Geçerli ayarların nesneye doğru aktarıldığı kontrol edilir.
void ExpectAccepted(HeuristicKind kind, double? speed)
{
    var options = new HeuristicOptions(kind, speed);

    if (options.Kind != kind ||
        options.MaximumSpeedMetresPerSecond != speed)
    {
        throw new Exception("Ayar değerleri doğru saklanmadı.");
    }
}

// Geçersiz girdi için doğru parametrenin reddedilmesi de beklenir.
void ExpectRejected(
    HeuristicKind kind,
    double? speed,
    string expectedParameter)
{
    try
    {
        _ = new HeuristicOptions(kind, speed);
    }
    catch (ArgumentOutOfRangeException ex)
    {
        if (ex.ParamName != expectedParameter)
        {
            throw new Exception("Yanlış parametre reddedildi.");
        }

        return;
    }

    throw new Exception("Geçersiz değer kabul edildi.");
}

// Hız mesafe hesabında isteğe bağlıdır; verilirse geçerli olmalıdır.
Test("NAV-12: Manhattan seçimi", () =>
    ExpectAccepted(HeuristicKind.Manhattan, 10));

Test("NAV-12: Euclidean seçimi", () =>
    ExpectAccepted(HeuristicKind.Euclidean, 20));

Test("NAV-13: Manhattan, hız belirtilmemiş", () =>
    ExpectAccepted(HeuristicKind.Manhattan, null));

Test("NAV-13: Euclidean, hız belirtilmemiş", () =>
    ExpectAccepted(HeuristicKind.Euclidean, null));

Test("NAV-13: Sıfır hız", () =>
    ExpectRejected(HeuristicKind.Manhattan, 0,
        "maximumSpeedMetresPerSecond"));

Test("NAV-13: Negatif hız", () =>
    ExpectRejected(HeuristicKind.Manhattan, -5,
        "maximumSpeedMetresPerSecond"));

Test("NAV-13: NaN hız", () =>
    ExpectRejected(HeuristicKind.Euclidean, double.NaN,
        "maximumSpeedMetresPerSecond"));

Test("NAV-13: Pozitif sonsuz hız", () =>
    ExpectRejected(HeuristicKind.Euclidean,
        double.PositiveInfinity,
        "maximumSpeedMetresPerSecond"));

Test("NAV-13: Negatif sonsuz hız", () =>
    ExpectRejected(HeuristicKind.Euclidean,
        double.NegativeInfinity,
        "maximumSpeedMetresPerSecond"));

Test("NAV-12: Tanımsız enum (2)", () =>
    ExpectRejected((HeuristicKind)2, 10, "kind"));

Test("NAV-12: Tanımsız enum (-1)", () =>
    ExpectRejected((HeuristicKind)(-1), 10, "kind"));

Console.WriteLine();
Console.WriteLine($"Toplam test: {passed + failed}");
Console.WriteLine($"Başarılı: {passed}");
Console.WriteLine($"Başarısız: {failed}");

return failed == 0 ? 0 : 1;
