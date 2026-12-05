# Alfa-Beta kabul testleri

Proje kökünde çalıştır:

```powershell
dotnet run --project tests/AlphaBetaSmokeTest/AlphaBetaSmokeTest.csproj
```

Testler kendi ağaç örneklerini kullanır. Beklenen kök puanı ve hamleyle birlikte
MAX/MIN budaması, sayaçlar, derinlik sınırı ve eşit puan davranışı kontrol edilir.

`AlphaBetaSearch.Search` çağrısına kök düğüm, derinlik sınırı, MAX/MIN seçimi,
çocuk düğümleri ve puanlama fonksiyonu verilir. Sonuçta kök puanı, seçilen çocuk,
ziyaret edilen ve değerlendirilen düğüm sayıları ile kesme sayısı bulunur.
Kesme sayısı, kardeş düğümlerin atlandığı noktaları sayar.
