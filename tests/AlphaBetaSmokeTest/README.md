# Alfa-Beta kabul testleri

Depo kökünden:

```powershell
dotnet run --project tests/AlphaBetaSmokeTest/AlphaBetaSmokeTest.csproj -c Release
```

Minimax ve Alfa-Beta aynı hazırlanmış GameTree üzerinde çalışır. Güncel arayüz `AlphaBetaSearch.Search(GameTree tree, Guid? comparisonSessionId = null)` biçimindedir; ortak sonuç `GameSearchResult` tipindedir. Kök fayda, seçilen hamle, derinlik, ziyaret/genişletme ve yaprak sayaçları karşılaştırılır. Budanan düğüm sayısı, ağacın toplam düğüm sayısından ziyaret edilen düğüm sayısının çıkarılmasıyla hesaplanır.

Eşit kök fayda ve eşit hamle beklenir. Ziyaret sayısı tasarrufu doğrudan işlem süresi kazancı değildir. Önceki çalıştırmaların ham kayıtları [test-results.txt](test-results.txt) içinde korunur. Güncel sürümün sonucu için komutu yeniden çalıştırın.

[Proje README](../../README.md)
