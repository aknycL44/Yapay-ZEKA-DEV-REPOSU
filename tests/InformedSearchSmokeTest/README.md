# Bilgili Arama (Rol 4) - Kabul Testleri

Greedy Best-First Search ve A* algoritmaları ortak `ISearchAlgorithm` arayüzünü kullanır. Greedy seçimde h, A* ise g + h değerini kullanır. Greedy en düşük maliyetli rotayı garanti etmez.

## Kullanım

`SearchRequest` içine graf, başlangıç ve hedef düğümleri, algoritma, maliyet ölçütü ve `HeuristicOptions` verilir. Mesafe metre, süre saniye cinsindedir. Süre ölçütünde maksimum hız (m/s) tüm kenar hızlarını kapsamalıdır. Manhattan seçimi için kenar uzunlukları Manhattan uzaklığından kısa olmamalıdır. Euclidean seçimi geometrik uzaklığı kullanır.

`GreedyBestFirstSearch.Search` ve `AStarSearch.Search` metotları `SearchResult` döndürür. Rota, maliyet, yolculuk süresi, işlem süresi ve düğüm sayacı bu sonuçta yer alır. `RecordSteps` açıkken OPEN/CLOSED kayıtları da tutulur. Beş algoritma karşılaştırılırken aynı graf, başlangıç, hedef, maliyet ölçütü, oturum kimliği ve iz ayarı kullanılmalıdır. Greedy ve A* aynı sezgisel ayarları almalıdır.

## Çalıştırma

.NET 10 SDK ile depo kök klasöründen:

```powershell
dotnet run --project tests/InformedSearchSmokeTest/Rol4HeuristicCheck -c Release
dotnet run --project tests/InformedSearchSmokeTest/Rol4NavigationCheck -c Release
dotnet run --project tests/InformedSearchSmokeTest/Rol4GreedyCheck -c Release
dotnet run --project tests/InformedSearchSmokeTest/Rol4AStarCheck -c Release
dotnet run --project tests/InformedSearchSmokeTest/Rol4ComparisonCheck -c Release
```

Performans karşılaştırması:

```powershell
dotnet run --project tests/InformedSearchSmokeTest/Rol4Benchmark -c Release
```

## Test kapsamı

| Test uygulaması | Test grubu |
|---|---:|
| HeuristicCheck | 11 |
| NavigationCheck | 21 |
| GreedyCheck | 12 |
| AStarCheck | 11 |
| ComparisonCheck | 6 |
| Toplam | 61 |

A* testinde UCS ve Bellman-Ford ile 96 otomatik karşılaştırma yapılır. Performans testinde 225 ve 1.225 düğümlü sentetik graflarda, iz kaydı kapalı olarak 420 ölçüm alınır. Toplam süre `Search()` çağrısını kapsar; tahsis edilen bellek toplam RAM tüketimi değildir.

## Örnek

| Rota | Mesafe |
|---|---:|
| S → A → H | 24 m (4 + 20) |
| S → B → H | 11 m (3 + 8) |

Bu test grafında Greedy 24 m, A* ve UCS 11 m maliyetli rota bulur.

## Sonuç

5 Aralık 2026 tarihinde depo içerisinden çalıştırılan altı doğrulama uygulamasının tamamı başarılıdır.

- Fonksiyonel test grupları: 61/61
- Otomatik optimalite karşılaştırmaları: 96/96
- Performans ölçümleri: 420/420
