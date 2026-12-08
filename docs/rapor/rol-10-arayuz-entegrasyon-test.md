# Rol 10 — Arayüz (GUI) & Entegrasyon / Test Sorumlusu

**Öğrenci:** Kerim Açıkgöz · **Öğrenci No:** b241200020
**Çalışma branch'i:** `feat/gui-demo`

## 1. Görev tanımı

Rol matrisinde bu rolün görevi "çalışır canlı arayüzün geliştirilmesi ve kıyaslama senaryolarının işletimi" olarak tanımlanmıştır. Bu kapsamda üç iş yürütülmüştür:

1. Ekip arkadaşlarının geliştirdiği arama, oyun, uzman sistem ve bulanık mantık modüllerinin tek bir masaüstü uygulamasında birlikte çalıştırılması,
2. Bu modüllerin sonuçlarının ve açıklamalarının kullanıcıya anlaşılır biçimde gösterilmesi,
3. Modüllerin birlikte doğru çalıştığının testlerle doğrulanması.

## 2. Kullanılan teknoloji ve genel yapı

Arayüz C# ile **WPF (XAML)** kullanılarak `net10.0-windows` hedefiyle geliştirilmiştir. Proje bir **modüler monolit** olarak kurulmuştur: her yapay zekâ yöntemi kendi kütüphane projesindedir (Search, GameTheory, ExpertSystem, Fuzzy), ortak veri tipleri ise Core projesindedir. Arayüz projesi (UI) bu kütüphanelerin hepsini referans alan tek "birleştirme noktasıdır".

Bu yapıda temel kural şudur: **arayüz hiçbir hesap yapmaz.** Rota, kök fayda, çıkarım adımları veya aciliyet puanı arayüzde yeniden hesaplanmaz; ilgili modülün ürettiği sonuç nesnesi olduğu gibi ekrana aktarılır. Böylece ekranda görülen değer ile modülün testlerde doğrulanan değeri her zaman aynıdır ve bir algoritma değiştiğinde arayüzün değişmesi gerekmez.

Modüllerin birbirine bağlanması `AppServices` sınıfında yapılır. Uygulama açılırken bu sınıf statik verileri (şehir haritası, hastaneler, hasta profilleri, kural tabanı, bulanık üyelik tanımları) JSON dosyalarından okur ve modülleri oluşturup birbirine verir. Simülasyon, çıkarım ve triyaj motorlarını doğrudan tanımaz; Core'daki `IDiagnosisAdvisor`, `ITriageEvaluator` ve `ISearchAlgorithm` arayüzleri üzerinden kullanır. Bu sayede Core projesi başka hiçbir projeye bağımlı değildir.

## 3. Ekranlar

| Sekme | Gösterdiği modül | Kullanıcının yapabildikleri |
|---|---|---|
| Şehir ve Simülasyon | Tüm modüllerin birlikte çalışması | Rastgele veya elle hasta ekleme, simülasyon hızı, ambulans sayısı (1–3), yol kapatma, trafik yoğunluğu, risk alanı çizme |
| Arama Karşılaştırma | Modül 2 | Başlangıç/hedef, maliyet ölçütü (süre/mesafe), sezgisel (Manhattan/Öklid) seçimi; beş algoritmanın metrik tablosu, rota ve OPEN/CLOSED adımları |
| Vaka Analizi | Modül 4 ve 5 | Kural zinciri, "Neden?" açıklaması, bulanık üyelikler, Centroid grafiği, hastane seçim gerekçesi |
| Kaynak Oyunu | Modül 3 | Hastane ve derinlik seçimi; Minimax ve Alfa-Beta karşılaştırması, oyun ağacı |
| Hastalar ve Geçmiş | Kalıcılık | Kayıtlı hastalar, vakaları ve sağlık geçmişi; eski hastayı yeniden çağırma |
| Öğrenme ve Risk | Ek özellik | Doğrulanmış vakalardan sokak/bölge istatistikleri |
| Ansiklopedi | Modül 4 (kural tabanı) | Hastalık açıklamaları ve kuralların Türkçe okunuşu |
| PEAS ve Ortam | Modül 1 | PEAS tablosu ve ortam karakterizasyonu |

## 4. Kıyaslama senaryoları

### 4.1 Arama algoritmaları

Beş algoritma **aynı graf kopyası**, aynı başlangıç/hedef ve aynı maliyet ölçütüyle çalıştırılmıştır. Örnek senaryo: Kuzeydoğu Ambulans İstasyonu → Merkez Şehir Hastanesi, maliyet ölçütü süre (saniye), sezgisel Manhattan.

| Yöntem | Maliyet (sn) | Mesafe (m) | Yol parçası | Genişletilen düğüm |
|---|---|---|---|---|
| BFS | 130,1 | 1330 | 7 | 32 |
| DFS | 143,2 | 2190 | 10 | 57 |
| UCS | 109,7 | 1330 | 7 | 24 |
| Greedy Best-First | 130,1 | 1330 | 7 | 8 |
| A* | 109,7 | 1330 | 7 | 13 |

Gözlemler:
- **UCS ve A\*** aynı en düşük maliyeti (109,7 sn) bulmuştur. A* bunu UCS'den 11 düğüm daha az genişleterek yapmıştır; bunun nedeni sezgisel fonksiyonun aramayı hedefe yönlendirmesidir.
- **Greedy** en az düğümü (8) genişletmiş, fakat daha pahalı bir rota bulmuştur. Yalnızca hedefe tahmini uzaklığa baktığı için en iyi rotayı garanti etmez.
- **BFS** en az yol parçası sayısını hedeflediği için yol süresini dikkate almaz.
- **DFS** en uzun rotayı bulmuş ve en çok düğümü genişletmiştir.

Tabloda iki farklı süre ayrı tutulmuştur: **Yolculuk** ambulansın rotayı ne kadar sürede gideceğinin tahminidir; **Süre (ms)** algoritmanın bilgisayarda çalışma süresidir. İşlem süreleri bu senaryoda 1 milisaniyenin altında kalmıştır ve ölçümler arasında küçük farklar gösterebilir.

### 4.2 Minimax ve Alfa-Beta

Merkez Şehir Hastanesi'nin 2 ameliyathane ve 2 yoğun bakım yatağı için 3 acil talep (MAX) ve 4 planlı operasyon (MIN) ile derinlik sınırı 4 olan bir senaryo kullanılmıştır. Oyun ağacında 28 düğüm vardır.

| Yöntem | Kök fayda | Ziyaret edilen | Genişletilen | Yaprak | Budanan |
|---|---|---|---|---|---|
| Minimax | 8 | 28 | 14 | 14 | 0 |
| Alfa-Beta | 8 | 19 | 11 | 8 | 9 |

İki yöntem aynı ağaçta aynı kök faydayı ve aynı ilk hamleyi bulmuştur. Alfa-Beta 9 düğümü budayarak ziyaret edilen düğüm sayısını **%32,1** azaltmıştır. Bu oran ziyaret sayısındaki tasarruftur; işlem süresi kazancı olarak yorumlanmamıştır.

## 5. Test

Entegrasyonun doğruluğu için `tests/SystemIntegrationTest` projesi hazırlanmıştır. Çalıştırma komutu:

```
dotnet run --project tests/SystemIntegrationTest/SystemIntegrationTest.csproj -- data
```

Sonuç: **75 kontrolün 75'i başarılı.** Başlıca kontroller:
- Beş algoritmanın gerçek şehir haritasında rota bulması; A* ile UCS maliyetinin eşitliği (süre ve mesafe ölçütü, Manhattan ve Öklid sezgiseli için ayrı ayrı),
- Trafik veya yol kapanması sonrası eski karşılaştırma grafiğinin değişmemesi,
- Hastanın gizli gerçek hastalığının çıkarım girdisine sızmaması,
- Kaynak ayırmada kapasitenin aşılmaması ve aynı talebin kapasiteyi iki kez düşürmemesi,
- Bir vakanın yaşam döngüsündeki 11 durumdan sırayla geçmesi,
- 1–3 ambulansta aynı vakaya iki araç atanmaması,
- Minimax ve Alfa-Beta'nın aynı kök faydayı vermesi ve Alfa-Beta'nın budama yapması.

Ekip arkadaşlarının kendi test programları da entegrasyondan sonra yeniden çalıştırılmış ve hepsi başarılı olmuştur: Alfa-Beta 45/45, Minimax 28/28, bulanık mantık 16/16, çıkarım motoru 25/25, bilgi tabanı 28/28, bilgili arama testleri (A* 11/11 grup, Greedy 12/12, sezgisel 11/11, navigasyon 21/21, beş algoritma karşılaştırması 6/6).

Arayüz ayrıca uygulama açılarak elle denenmiştir: hasta ekleme, simülasyonu başlatma, trafik oluşturma ve bütün sekmeler arasında geçiş.

## 6. Karşılaşılan sorunlar ve çözümler

- **Okunmayan yazılar:** Koyu temada bazı sekme başlıkları ve etiketler arka planla aynı renkte görünüyordu. Neden, yazı renginin sekme öğesinden miras alınmasıydı. Renk sekme başlığı şablonuna ve her ekranın kök öğesine ayrı ayrı verilerek çözüldü.
- **Teknik ifadelerin anlaşılmaması:** Kural tabanındaki ifadeler ("FEVER Status = Present", "MildFever", "AND") kullanıcıya anlamsız geliyordu. Bunları ekranda Türkçe cümleye çeviren bir yardımcı sınıf (`RuleTranslator`) yazıldı. Örneğin R003 kuralı artık "Eğer hastada baş ağrısı varsa ve ışık hassasiyeti varsa → muhtemel hastalık: Migren" şeklinde görünür. Çeviri yalnızca ekranda yapılır; veri dosyaları ve modüllerin kodu değiştirilmez.
- **Kural çalışmayan vakada boş ekran:** Bilgi tabanındaki hiçbir kuralın koşulunu sağlamayan bir vakada açıklama alanı boş kalıyordu ve hata gibi görünüyordu. Bu durumda kullanıcıya hiçbir kuralın çalışmadığını ve nedenini söyleyen bir mesaj eklendi.
- **Eski sonuçların gösterilmesi:** Trafik değiştikten sonra karşılaştırma tablosu eski grafiğe ait kalıyordu. Kullanıcıyı yeniden karşılaştırma yapmaya yönlendiren bir uyarı eklendi.

## 7. Bilinen sınırlar

- Göğüs ağrısı için bilgi tabanında yalnızca sevk kuralı (R004: acil değerlendirmeye sevk) vardır; bir tanı kuralı bulunmaz. Bu hastalarda açıklama sevk kararını gösterir, olası tanı üretilmez.
- Uygulama simülasyon sürerken kapatılırsa, devam eden vakalar son durumlarıyla kaydedilir ancak yeniden açılışta kaldıkları yerden sürdürülmez.
- Tüm tıbbi değerler eğitim amaçlı ve sentetiktir; klinik olarak doğrulanmamıştır.


