# Hastane kaynaklarının paylaşımı: Minimax

ISE 315 — Modül 3 / Rol 5

Geliştirme sorumlusu: Yusuf Serdar Çetin (B241200052)

Çalışma dalı: `feat/minimax`

Teknoloji: C# / .NET 10

## Kaynak paylaşımının oyun olarak modellenmesi

Hastanede ameliyathane ve yoğun bakım yatağı sayısı sınırlıdır. Acil vakalar ile planlı operasyonların aynı kaynaklara ihtiyaç duyması durumunda, hangi talebin önce karşılanacağı bir karar problemine dönüşür. Bu problem iki oyunculu, sıfır toplamlı bir oyun olarak modellenmiştir. MAX acil talepleri, MIN ise planlı operasyon taleplerini temsil eder. MAX ortak faydayı artırmaya, MIN azaltmaya çalışır.

Her talebin kaynak ihtiyacı, kabul edildiğinde sağladığı yarar ve ertelendiğinde oluşturduğu ceza vardır. Bir hamle, sıradaki oyuncunun kendi tarafındaki henüz kabul edilmemiş bir talebi seçmesidir. Talebin karşılanabilmesi için iki kaynak türünde de yeterli kapasite bulunmalıdır. Oyuncunun uygun talebi yoksa ancak rakibinin varsa pas geçilir. Her iki tarafın da karşılanabilir talebi kalmadığında oyun sona erer.

## Fayda hesabı ve örnek karar

Acil tarafın net puanı, kabul edilen acil taleplerin yararları toplamından kabul edilmeyen acil taleplerin erteleme cezalarının çıkarılmasıyla bulunur. Planlı tarafın net puanı da aynı şekilde hesaplanır. Değerlendirme fonksiyonu MAX açısından tanımlanmıştır:

```text
U(s) = Acil net puan - Planlı net puan
```

MIN açısından fayda `-U(s)` olduğundan model sıfır toplamlıdır. Derinlik sınırına ulaşıldığında henüz kabul edilmemiş talepler o an için ertelenmiş kabul edilir ve aynı fonksiyon uygulanır.

Rol 5'in kabul testi dokümantasyonundaki örnekte başlangıç kapasitesi bir ameliyathane ve bir yoğun bakım yatağıdır.

| Talep | İhtiyaç | Yarar | Erteleme cezası |
|---|---|---:|---:|
| Acil-1 | 1 ameliyathane | 10 | 8 |
| Acil-2 | 1 yoğun bakım yatağı | 6 | 4 |
| Planlı-1 | 1 ameliyathane | 7 | 2 |
| Planlı-2 | 1 yoğun bakım yatağı | 5 | 3 |

```text
                      MAX: 3
                     /      \
              Acil-1        Acil-2
               MIN: 3        MIN: -6
                  |             |
               Planlı-2      Planlı-1
                 U=3          U=-6
```

Acil-1 seçilirse ameliyathane kullanılmış olur ve MIN yalnızca Planlı-2 talebini kabul edebilir. Acil net puanı `10 - 4 = 6`, planlı net puanı `5 - 2 = 3` olur. Sonuç `6 - 3 = 3` değeridir.

Acil-2 seçilirse yoğun bakım yatağı kullanılır. MIN, Planlı-1 talebini kabul eder. Acil net puanı `6 - 8 = -2`, planlı net puanı `7 - 3 = 4` olur. Sonuç `-2 - 4 = -6` değeridir.

MAX iki dalın büyük değerini seçtiği için kök faydası 3 ve en iyi ilk hamle Acil-1'dir. Bu ağaçta 5 düğüm ziyaret edilir, 3 düğüm genişletilir ve 2 yaprak değerlendirilir. Derinlik sınırı 1 olduğunda MIN hamleleri ağaca dahil edilmez; iki dalın değerleri 11 ve 3 olur. Kök değerinin 11'e yükselmesi, derinlik sınırındaki tahminin tam oyun sonucundan farklı olabileceğini gösterir.

## Modelden çalışan algoritmaya

**Kaynak ve durum:** `ResourceRequirement` ameliyathane ve yoğun bakım miktarlarını tutar. `CanCover` iki miktarı ayrı ayrı kontrol eder; `Subtract` kapasiteyi aşan çıkarma işlemlerini reddeder ve yeni bir nesne döndürür. `ResourceRequest` talebin tarafını, kimliğini, ihtiyacını ve puanlarını taşır. Negatif kapasite, boş ihtiyaç ve geçersiz puanlar kabul edilmez.

`GameScenario` başlangıç kapasitesini, sıralı talepleri, derinlik sınırını ve ilk oyuncuyu saklar. `ResourceGameState` ise kalan kapasiteyi, kabul edilen talepleri, oyuncu sırasını ve mevcut derinliği temsil eder. Her hamlede yeni durum nesnesi üretilmesi sayesinde bir oyun dalındaki kaynak değişimi diğer dalları etkilemez.

**Hamleler ve oyun ağacı:** `ResourceGameRules.GetLegalMoves` senaryo sırasına göre geçerli hamleleri oluşturur. `Apply` kabul edilen talebi kaydeder, kapasiteyi azaltır ve oyuncu sırasını değiştirir. `GameTree.Build` ağacı derinlik öncelikli biçimde oluşturur. Oyun bitmişse veya derinlik sınırına ulaşılmışsa `Evaluate` ile yaprak faydası hesaplanır. Her düğüm kendi durumunu ve ebeveyninden gelen hamleyi saklar.

**Minimax araması:** `MinimaxSearch.Value` özyinelemeli olarak alt düğümleri değerlendirir. Yaprakta hazır fayda değeri döndürülür. MAX düğümünde çocuk değerlerinin en büyüğü, MIN düğümünde en küçüğü seçilir. Kök düğüm ayrıca ele alınarak en iyi ilk hamle de belirlenir. Eşit fayda durumunda senaryoda önce gelen hamle korunur; böylece aynı ağaçta seçim tekrarlanabilir.

Ortak `GameSearchResult` nesnesinde kök faydası, en iyi hamle, ziyaret edilen düğüm sayısı, genişletilen düğüm sayısı, yaprak sayısı, budama sayısı ve işlem süresi bulunur. Minimax oluşturulmuş ağacın tamamını ziyaret ettiğinden budanan düğüm sayısı sıfırdır. Her ziyaret edilen düğüm ya genişletilen bir iç düğüm ya da değerlendirilen yapraktır.

## Doğrulama ve karşılaştırma

4 Aralık 2026 tarihli kabul testlerinde 28 kontrolün tamamının başarılı olduğu öğrenci README'sinde kayıtlıdır. PR #7 üzerindeki bağımsız ekip kabulünde de 28/28 Minimax testi ve 0 hata, 0 uyarıyla Solution derlemesi bildirilmiştir.

| Kontrol | Sonuç |
|---|---:|
| Tam ağaç ve kök faydası | 6/6 |
| Derinlik sınırı | 3/3 |
| Yalnız yoğun bakım kapasitesi | 2/2 |
| Zorunlu pas | 2/2 |
| Sıfır kapasite | 2/2 |
| Kapasitenin korunması | 1/1 |
| Tekrarlanabilirlik | 1/1 |
| Eşit faydalı hamleler | 1/1 |
| Geçersiz girdilerin reddedilmesi | 8/8 |
| Ziyaret tasarrufu hesabı | 2/2 |
| **Toplam** | **28/28** |

Testler depo kökünden aşağıdaki komutla çalıştırılabilir:

```powershell
dotnet run --project tests/MinimaxSmokeTest/MinimaxSmokeTest.csproj
```

Minimax ve Rol 6'nın Alfa-Beta algoritması aynı `GameTree` nesnesi üzerinde çalışır. Ağaç oluşturma maliyeti algoritmanın kendi arama süresine dahil edilmez. Bu ayrım, önceden hazırlanmış ağaç üzerindeki arama performansının karşılaştırılmasını sağlar.

Rol 10'un entegrasyon raporundaki ayrı bir deneyde 2 ameliyathane, 2 yoğun bakım yatağı, 3 acil ve 4 planlı talep ile derinlik sınırı 4 kullanılmıştır.

| Ölçüt | Minimax | Alfa-Beta |
|---|---:|---:|
| Kök faydası | 8 | 8 |
| Ziyaret edilen düğüm | 28 | 19 |
| Genişletilen düğüm | 14 | 11 |
| Yaprak | 14 | 8 |
| Budanan düğüm | 0 | 9 |

Her iki yöntem aynı kök faydasına ulaşmıştır. Alfa-Beta'nın ziyaret tasarrufu `(28 - 19) / 28 × 100 = %32,14` olarak hesaplanır. Bu değer işlem süresindeki veya toplam bellek kullanımındaki azalmayı ifade etmez. Sayısal işlem süresi bu deneyin raporunda verilmediği için burada tahmini bir ölçüm kullanılmamıştır.

## Uygulama sınırları

İncelenen ilk Rol 5 sürümünde `Apply` doğrudan çağrıldığında kurallara aykırı pas hamlesi reddedilmemektedir. PR #7 kabul yorumunda da bu durum belirtilmiştir. Oyun ağacı yalnızca `GetLegalMoves` tarafından oluşturulan hamleleri kullandığından mevcut ağaç araması bu çağrı biçiminden etkilenmez. Bu bulgu ilk teslim sürümüne aittir; sonraki ortak entegrasyon sürümleri için ayrı doğrulama gerekir.

Talep sayısı ve derinlik sınırı büyüdükçe ağacın önceden oluşturulması daha fazla zaman ve bellek gerektirebilir. Minimax'ın optimal kararı, oluşturulan oyun ağacına ve kullanılan değerlendirme fonksiyonuna göredir. Senaryo faydaları ve cezaları eğitim amaçlıdır; klinik olarak doğrulanmış öncelik puanları değildir.

## Geliştirme kayıtları

Rol 5'in dört öğrenci commit'iyle eklenen 17 dosya, kaynak ve talep modellerini (3), ortak oyun modellerini (7), oyun kuralları ve ağaç yapısını (3), Minimax algoritmasını (1), test ve dokümantasyonu (3) kapsar. Toplam 1.032 satır eklenmiştir. İlk teslim PR #7 ile ortak geliştirme dalına birleştirilmiştir.

| Commit | İçerik |
|---|---|
| `ab73b95d` | Kaynak talebi modelleri |
| `fda888dd` | Oyun senaryosu, durum, hamle ve sonuç modelleri |
| `f074c0f8` | Oyun kuralları, oyun ağacı ve Minimax |
| `19e95381` | Kabul testleri |

Geliştirme kaynağı: öğrencinin beyanına göre ders slaytları. Teknik kayıtlar:

- [Rol 5 teslimi ve ekip kabulü (PR #7)](https://github.com/aknycL44/Yapay-ZEKA-DEV-REPOSU/pull/7)
- [Minimax kabul testleri ve örnek hesap](https://github.com/aknycL44/Yapay-ZEKA-DEV-REPOSU/blob/c44d429b024249eda8279828859f24bd7bbafdac/tests/MinimaxSmokeTest/README.md)
- [Bağımsız kabul kontrolü](https://github.com/aknycL44/Yapay-ZEKA-DEV-REPOSU/actions/runs/47412672477)
- [Rol 10 entegrasyon raporu](https://github.com/aknycL44/Yapay-ZEKA-DEV-REPOSU/blob/dev/docs/rapor/rol-10-arayuz-entegrasyon-test.md)

Belge, `c44d429b` sürümündeki öğrenci katkıları, PR açıklamaları ve kayıtlı test sonuçları esas alınarak ChatGPT desteğiyle derlenmiştir. Geliştirme sırasında yapay zekâ kullanılmadığı öğrencinin beyanıdır; belge hazırlama desteği bundan ayrıdır. Bu incelemede testler yeniden çalıştırılmamıştır.
