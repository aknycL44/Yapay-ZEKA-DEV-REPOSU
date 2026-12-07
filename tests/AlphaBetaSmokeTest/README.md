# Alfa-Beta kabul testleri

Proje kökünden çalıştır:

```powershell
dotnet run --project tests/AlphaBetaSmokeTest/AlphaBetaSmokeTest.csproj -c Release
```

Güncel ortak arayüz: `AlphaBetaSearch.Search(GameTree tree, Guid? comparisonSessionId = null)`.
Minimax ve Alfa-Beta aynı hazırlanmış ağacı kullanır; iki yöntem de `GameSearchResult` döndürür.

Kontroller kök faydasını, ilk hamleyi, ziyaret edilen ve genişletilen düğümleri, değerlendirilen yaprakları, ulaşılan derinliği ve gerçekten budanan düğüm sayısını kapsar. Budanan düğüm sayısı, hazırlanmış ağacın toplam düğüm sayısından Alfa-Beta'nın ziyaret ettiği düğüm sayısı çıkarılarak hesaplanır.

Eski test kayıtları tarihsel kanıt olarak korunur.
