# Rol 4 — Bilgili Arama Algoritmaları

**Öğrenci:** Ali Alper Yıldız

**Öğrenci No:** b241200038

**Çalışma branch'i:** `feat/informed-search`

## 1. Görev tanımı

Rol 4 kapsamında ambulansların hedefe ulaşması için kullanılan Greedy Best-First Search ve A* algoritmaları ele alınmıştır. Algoritmaların mesafe ve süre üzerinden çalışması, Manhattan ve Öklid sezgisel fonksiyonlarını desteklemesi ve diğer arama algoritmalarıyla karşılaştırılabilmesi amaçlanmıştır.

## 2. Kullanılan teknoloji ve dosya yapısı

C# ve .NET 10 altyapısı kullanılmıştır. Algoritmalar ortak `ISearchAlgorithm` arayüzüne uygun çalışmaktadır.

| Dosya | Görevi |
|---|---|
| HeuristicKind.cs | Sezgisel fonksiyon türleri |
| HeuristicOptions.cs | Sezgisel fonksiyon ve hız ayarları |
| SearchRequest.cs | Ortak arama isteğine sezgisel ayar desteği |
| HeuristicEvaluator.cs | Sezgisel maliyet hesaplamaları |
| GreedyBestFirstSearch.cs | Greedy algoritması |
| AStarSearch.cs | A* algoritması |

## 3. Sezgisel fonksiyonlar

Manhattan uzaklığı (`abs(dx) + abs(dy)`), iki nokta arasındaki yatay ve düşey uzaklıkların mutlak değerlerinin toplamıdır. Öklid uzaklığı (`√(dx² + dy²)`) ise iki nokta arasındaki kuş uçuşu mesafedir.

Mesafe tabanlı aramada sezgisel değer metre cinsinden hesaplanır. Süre tabanlı aramada bu değer bütün yol hızlarını kapsayan maksimum hız sınırına bölünerek saniye cinsinden tahmini süre bulunur.

Örneğin (0,0) ve (3,4) koordinatları arasındaki uzaklık Manhattan ile 7 metre, Öklid ile 5 metredir.

## 4. Arama algoritmaları

### 4.1. Greedy Best-First Search

Greedy algoritması hedefe kalan tahmini maliyeti, yani h değerini kullanarak düğüm seçer. Gerçekleşen rota maliyeti seçim önceliğini etkilemez.

Bu nedenle hedefe hızlı yönelmesine rağmen her zaman en düşük maliyetli rotayı bulamaz.

### 4.2. A* Search

A* algoritması gerçekleşen maliyet ile hedefe kalan tahmini maliyeti birlikte değerlendirir.

- g(n): Başlangıçtan mevcut düğüme kadar gerçekleşen maliyet.
- h(n): Mevcut düğümden hedefe kalan tahmini maliyet.
- f(n): g(n) + h(n).

Daha düşük maliyetli bir yol bulunduğunda ilgili düğümün maliyeti ve ebeveyn bilgisi güncellenir. Pozitif kenar maliyetleri ve gerçek kalan maliyeti aşmayan bir sezgisel fonksiyon altında, daha düşük maliyetle ulaşılan kapalı düğümlerin yeniden açılabildiği A* uygulaması en düşük maliyetli rotayı bulur. Hedef ilk keşfedildiğinde değil, OPEN listesinden seçildiğinde arama tamamlanır.

Her iki algoritmada da OPEN ve CLOSED listeleri kullanılır. Bu listelerin durumları isteğe bağlı olarak kaydedilir ve arayüzde gösterilebilir.

## 5. Algoritma karşılaştırması

Dört düğümden oluşan örnek test grafında iki alternatif rota bulunmaktadır:

| Rota | Mesafe |
|---|---:|
| S → A → H | 24 m |
| S → B → H | 11 m |

Algoritmaların sonuçları:

| Algoritma | Mesafe | Yolculuk süresi | İşlem süresi (ms) | Genişletilen düğüm |
|---|---:|---:|---:|---:|
| BFS | 24 m | 4,8 sn | 1,351600 | 4 |
| DFS | 24 m | 4,8 sn | 0,139200 | 3 |
| UCS | 11 m | 2,2 sn | 0,854500 | 4 |
| Greedy | 24 m | 4,8 sn | 0,459100 | 3 |
| A* | 11 m | 2,2 sn | 0,574400 | 4 |

İşlem süreleri 5 Aralık 2026 tarihli `Rol4ComparisonCheck` çalıştırmasının Manhattan / Distance senaryosundan alınmıştır. Bunlar algoritmanın kendi zamanlayıcısıyla ölçülen tek çalıştırma süreleridir; ambulansın yolculuk süresi veya CPU zamanı değildir. İlk çalıştırma ve çalışma zamanı ısınması ölçümleri etkileyebilir.

Manhattan sezgiseliyle A düğümünün hedefe uzaklığı 1 m, B düğümünün uzaklığı ise 8 m olarak hesaplanır. Greedy önce A düğümünü seçer ve hedefe ulaşan 24 metrelik rotayı bulur. A* da önce A düğümünü seçer; ancak hedefin toplam maliyeti 24 m iken B düğümünün f değeri 11 m olduğundan B üzerinden aramaya devam eder. Hedefe daha düşük maliyetli bir yol bulununca kayıt güncellenir ve 11 metrelik rota elde edilir.

### 5.1. Şehir haritası entegrasyonu

Rol 10'un entegrasyon raporunda, Kuzeydoğu Ambulans İstasyonu ile Merkez Şehir Hastanesi arasında süre ölçütü ve Manhattan sezgiseli kullanılarak yapılan karşılaştırmanın sonuçları şöyledir:

| Algoritma | Yolculuk süresi | Genişletilen düğüm |
|---|---:|---:|
| BFS | 130,1 sn | 32 |
| DFS | 143,2 sn | 57 |
| UCS | 109,7 sn | 24 |
| Greedy | 130,1 sn | 8 |
| A* | 109,7 sn | 13 |

Bu senaryoda A* ve UCS aynı maliyeti bulmuştur. A* algoritması UCS'ye göre yaklaşık %45,8 daha az düğüm genişletmiştir.

## 6. Testler

Test uygulamaları `tests/InformedSearchSmokeTest` klasöründe bulunmaktadır.

5 Aralık 2026 tarihinde gerçekleştirilen yerel doğrulamada 10 projenin Release derlemesi başarılı olmuştur. Yorumlar eklendikten sonra altı test uygulaması yeniden çalıştırılmıştır:

| Test uygulaması | Sonuç |
|---|---:|
| HeuristicCheck | 11/11 |
| NavigationCheck | 21/21 |
| GreedyCheck | 12/12 |
| AStarCheck | 11/11 |
| ComparisonCheck | 6/6 |
| Toplam | 61/61 |

A* testleri kapsamında 24 farklı graf, iki sezgisel fonksiyon ve iki maliyet ölçütü kullanılarak 96 otomatik karşılaştırma yapılmıştır. A* sonuçları UCS ve bağımsız Bellman-Ford hesaplamalarıyla karşılaştırılmıştır.

Performans testlerinde 225 ve 1.225 düğümlü graflar kullanılmıştır. Beş algoritma için toplam 420 performans ölçümü tamamlanmıştır. Dört senaryonun tamamında A* ve UCS aynı maliyeti bulmuştur. Her senaryoda 5 ısınma turunun ardından 21 ölçüm alınmış ve ölçümlerin ortancası kullanılmıştır. İz kaydı ölçüm sırasında kapalı tutulmuştur.

### 6.1. Performans karşılaştırması

5 Aralık 2026 tarihli son `Rol4Benchmark` çalıştırmasında `Search()` çağrısının tamamı için ölçülen ortanca süreler (ms):

| Algoritma | 225 düğüm, mesafe | 225 düğüm, süre | 1.225 düğüm, mesafe | 1.225 düğüm, süre |
|---|---:|---:|---:|---:|
| BFS | 0,2076 | 0,1775 | 0,6949 | 0,4473 |
| DFS | 0,3156 | 0,2421 | 1,1064 | 0,6777 |
| UCS | 0,3352 | 0,4750 | 4,5720 | 3,6621 |
| Greedy | 0,2739 | 0,2626 | 1,1831 | 0,5670 |
| A* | 1,3596 | 0,9815 | 5,9320 | 2,8415 |

Bu dört senaryoda bilgili aramalar Öklid sezgiseliyle çalıştırılmıştır. A* büyük grafın süre ölçütünde UCS'den daha kısa işlem süresine sahipken diğer üç senaryoda daha uzun sürmüştür. Greedy daha az düğüm genişletmesine rağmen süre ölçütünde UCS ve A* ile aynı en düşük rota maliyetini bulamamıştır. Ölçümler sentetik graflara ve kullanılan bilgisayara özgüdür.

## 7. Teknik sorunlar ve çözümler

- Geometrik olarak uygun olmayan Manhattan tahminlerinin kullanılmasını önlemek için kenar uzunlukları kontrol edilmektedir.
- Süre tahmininin gerçek maliyeti aşma riskini azaltmak için maksimum hızın bütün yol hızlarını kapsaması gerekmektedir.
- Öklid uzaklığındaki küçük sayısal toleranslar için ortak bir ölçek katsayısı kullanılmaktadır.
- Döngülü graflarda tekrar eden düğümler kontrol edilmektedir.
- A* algoritmasında daha düşük maliyetli yollar bulunduğunda mevcut kayıtlar güncellenmektedir.

Bu kontroller sayesinde geçersiz sezgisel ayarlar, paralel kenarlar, erişilemeyen hedefler ve başlangıcın hedefe eşit olması gibi durumlar ayrı testlerle doğrulanmıştır.

## 8. Bilinen sınırlar

Greedy ilk keşfedilen yolu koruduğu için daha düşük maliyetli alternatifleri kaçırabilir. A* algoritmasının etkinliği kullanılan sezgisel fonksiyona ve graf yapısına bağlıdır.

Algoritmaların işlem süreleri graf yapısına, donanıma ve sezgisel fonksiyona göre değişebilir. A* algoritmasının her senaryoda UCS'den daha hızlı çalışacağı söylenemez.

## 9. Kaynaklar ve doğrulama kayıtları

- Rol 4 kabul testleri: `tests/InformedSearchSmokeTest/README.md`
- Sistem entegrasyon testleri: `tests/SystemIntegrationTest`
- Rol 10 entegrasyon raporu: `docs/rapor/rol-10-arayuz-entegrasyon-test.md`
- Pull Request #13
- Commit: `a1159ab`, `224182e`

Geliştirme, kod inceleme, test hazırlığı ve rapor düzenleme aşamalarında ChatGPT’nin sohbet ve kodlama araçlarından destek alınmıştır. Yerel testlerin çalıştırılması ve commit/push işlemleri öğrenci tarafından gerçekleştirilmiştir. Proje içi belgeler ve test kayıtları dışında başka bir kaynak kullanılmamıştır.
