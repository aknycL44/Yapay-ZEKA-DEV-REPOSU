# Akıllı Hastane ve Otonom Acil Müdahale Sistemi

**Smart City Hospital AI | ISE 315 — Yapay Zekâya Giriş Dönem Projesi**

C# ve .NET 10 ile geliştirilen bu masaüstü uygulaması, kurgusal bir şehirde acil sağlık hizmetlerinin planlanmasını ve yönetilmesini simüle eder. Ambulans yönlendirme, hastane seçimi, sınırlı kaynakların değerlendirilmesi, kural tabanlı çıkarım ve bulanık aciliyet değerlendirmesi aynı sistemde bir araya getirilir. Karar süreçleri WPF arayüzünden incelenebilir.

> Bu proje eğitim amaçlı bir simülasyondur. Hasta verileri, hastaneler, tıbbi kurallar ve eşikler sentetiktir; gerçek tanı, tedavi veya acil müdahale kararları için kullanılmamalıdır.

## İçindekiler

- [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
- [Proje kapsamı](#proje-kapsamı)
- [Sistem mimarisi](#sistem-mimarisi)
- [Yapay zekâ yöntemleri](#yapay-zekâ-yöntemleri)
- [Simülasyon ve vaka yönetimi](#simülasyon-ve-vaka-yönetimi)
- [Arayüz ve demo](#arayüz-ve-demo)
- [Veri yapısı ve kalıcılık](#veri-yapısı-ve-kalıcılık)
- [Test ve doğrulama](#test-ve-doğrulama)
- [Ekip görevleri ve geliştirme](#ekip-görevleri-ve-geliştirme)
- [Bilinen sınırlamalar](#bilinen-sınırlamalar)

## Kurulum ve çalıştırma

| Gereksinim | Açıklama |
|---|---|
| İşletim sistemi | Windows; WPF masaüstü arayüzü |
| Programlama dili | C# |
| SDK | .NET 10, [global.json](global.json) içinde 10.0.203; latestFeature |
| IDE | Visual Studio, VS Code veya .NET CLI |
| Veritabanı | SQLite |
| Statik veri | JSON |

Git ve uyumlu .NET SDK kurulu olmalıdır. PowerShell'de:

```powershell
git clone https://github.com/aknycL44/Yapay-ZEKA-DEV-REPOSU.git
cd Yapay-ZEKA-DEV-REPOSU
git switch main
dotnet --version
dotnet restore SmartHospital.sln
dotnet build SmartHospital.sln -c Release
dotnet run --project src/UI/SmartHospital.UI.csproj -c Release
```

Depo özel ise erişim yetkisi gerekir. Depo zaten bilgisayarda bulunuyorsa yeniden klonlamak yerine `git pull --ff-only` kullanılabilir.

İlk paket geri yükleme sırasında internet bağlantısı gerekebilir. Gerekli paketler ve çalışma zamanı sağlandıktan sonra simülasyon yerel JSON ve SQLite verileriyle, harici bir web servisine ihtiyaç duymadan çalışır.

### Sık karşılaşılan kurulum sorunları

- SDK bulunamazsa `dotnet --list-sdks` ile kurulu sürümleri kontrol edin.
- WPF projesi Windows hedeflidir; Linux veya macOS üzerinde masaüstü arayüzünün doğrudan çalışması beklenmez.
- Statik veri hatalarında [data/](data/) klasörünün ve derleme çıktısındaki Data klasörünün içeriğini kontrol edin.
- Kayıt dosyası hatalarında uygulamanın yerel uygulama verileri klasörüne yazma iznini kontrol edin.

## Proje kapsamı

Sistem, beş ders modülünü ve bunların birlikte çalıştığı masaüstü arayüzünü kapsar.

| Modül | İçerik |
|---|---|
| 1 — Akıllı ajan | PEAS, ortam özellikleri, algı–karar–eylem döngüsü |
| 2 — Arama | BFS, DFS, UCS, Greedy Best-First Search, A* |
| 3 — Oyun teorisi | Minimax, Alfa-Beta budama, kaynak çatışması |
| 4 — Uzman sistem | IF–THEN kuralları, ileri zincirleme ve karar açıklaması |
| 5 — Bulanık mantık | Mamdani çıkarımı, üyelik fonksiyonları ve Centroid |
| Entegrasyon | WPF arayüzü, trafik, hasta yaşam döngüsü, SQLite, öğrenen ajan |

### Başlangıç veri seti

| Veri | Adet |
|---|---:|
| Şehir grafı düğümü | 58 |
| İsimlendirilmiş sokak | 31 |
| Harita bölgesi | 6 |
| Hastane | 3 |
| Ambulans | 3 (1–3 aktif araç seçilebilir) |
| Planlı operasyon talebi | 4 |
| Hasta üretim profili | 7 |
| Bilgi tabanındaki hastalık | 3 |
| Uzman sistem kuralı | 11 |
| Bulanık mantık kuralı | 13 |
| Ansiklopedi maddesi | 5 |

Sayılar depodaki başlangıç JSON dosyalarına aittir. Simülasyon sırasında üretilen hasta ve vaka sayısı bunlarla sınırlı değildir.

### PEAS

| Bileşen | Projedeki karşılığı |
|---|---|
| Performans (P) | Ulaşım süresi, rota maliyeti, uygun hastane seçimi, kapasite sınırları ve açıklanabilir kararlar |
| Ortam (E) | Şehir grafı, sokaklar, hastalar, hastaneler, ambulanslar ve değişken trafik |
| Eyleyiciler (A) | Ambulans atama, rota oluşturma, hastane seçme, kaynak ayırma/bırakma |
| Algılayıcılar (S) | Hasta gözlemleri, doğrulanmış geçmiş, araç konumları, trafik ve hastane kapasiteleri |

Ortam kısmen gözlemlenebilir, ardışık ve dinamiktir. Hasta üretimi ve trafik değişimi stokastik olabilir; sabit girdilerle yapılan algoritma karşılaştırmalarında deterministik sonuç hedeflenir.

## Sistem mimarisi

Modüler monolit yapı kullanılır. Dokuz sınıf kütüphanesi ve bir WPF uygulaması [SmartHospital.sln](SmartHospital.sln) çözümünde birleştirilir. Ortak modeller Core'dadır; UI algoritmaları yeniden hesaplamak yerine modüllerin sonuçlarını görüntüler. Uygulamanın bileşim noktası [AppServices.cs](src/UI/AppServices.cs) dosyasıdır.

```text
SmartHospital.sln
├── src/
│   ├── Core/          Ortak modeller ve arayüzler
│   ├── Environment/   Şehir grafı, sokaklar ve trafik
│   ├── Search/        Bilgisiz ve bilgili arama
│   ├── GameTheory/    Minimax, Alfa-Beta ve oyun ağacı
│   ├── ExpertSystem/  Bilgi tabanı, çıkarım ve açıklama
│   ├── Fuzzy/         Üyelik fonksiyonları ve triyaj
│   ├── Simulation/    Hasta, ambulans ve kaynak yönetimi
│   ├── Persistence/   JSON yükleme ve SQLite
│   ├── Learning/      İstatistik ve risk kümeleri
│   └── UI/            WPF / XAML masaüstü uygulaması
├── data/              Başlangıç JSON verileri
├── tests/             Konsol tabanlı kabul testleri
├── global.json
└── README.md
```

### Ortak veri sözleşmeleri

| Model | Görevi |
|---|---|
| `Graph`, `Node`, `Edge` | Yönlü graf ve yol ölçüleri |
| `SearchRequest`, `SearchResult` | Arama girdisi, rota, maliyet ve sayaçlar |
| `Patient`, `PatientCase`, `VitalSigns` | Kalıcı hasta kimliği, ayrı vaka ve ölçümler |
| `MedicalFact`, `MedicalRule`, `Fact` | Kural koşulları ve çıkarım olguları |
| `InferenceResult`, `TriageResult` | Çıkarım izi ve bulanık değerlendirme |
| `HospitalResource`, `ResourceAllocation` | Kaynak kapasitesi ve rezervasyon |
| `GameScenario`, `GameSearchResult` | Oyun girdisi ve karşılaştırılabilir sonuçlar |

## Yapay zekâ yöntemleri

### 1. Rota araması

| Algoritma | Seçim mantığı | En düşük maliyet garantisi |
|---|---|---|
| BFS | FIFO kuyruk; en az kenarlı yol | Kenar maliyetleri eşitse |
| DFS | LIFO yığın; derine ilerler | Yok |
| UCS | Birikmiş maliyet g(n) | Negatif olmayan maliyetlerde |
| Greedy Best-First | Sezgisel değer h(n) | Yok |
| A* | f(n) = g(n) + h(n) | Uygun sezgisel ve arama koşullarında |

Graf yönlüdür; mesafe metre, hız m/s, tahmini süre saniye olarak kullanılır. JSON'daki yol hızları km/sa olarak tanımlanır ve yüklenirken dönüştürülür.

Greedy ve A* için Manhattan veya Öklid sezgiseli seçilebilir. Mesafe sezgiseli hedefe geometrik uzaklığı; süre sezgiseli bu uzaklığın geçerli maksimum hıza bölünmesini temel alır. Manhattan kullanılırken grafın kenar geometrisiyle uyumlu olması gerekir.

Karşılaştırmalar aynı başlangıç, hedef, maliyet ölçütü ve graf üzerinden yapılır. Rota maliyeti, tahmini yolculuk süresi, işlem süresi, ziyaret/genişletme sayaçları ve seçilen rota ayrı değerlendirilir. OPEN/CLOSED izleri arama adımlarında incelenebilir.

Kaynaklar: [Search](src/Search), [Navigation](src/Core/Navigation), [arama testleri](tests/InformedSearchSmokeTest/README.md).

### 2. Minimax ve Alfa-Beta

Acil talepler MAX, planlı operasyon talepleri MIN olarak modellenir. Ameliyathane ve yoğun bakım kapasitesi ortak, sınırlı kaynaklardır. Oyuncular kendi tarafındaki uygun talepleri kabul ettirir; kapasiteye sığan hamleler oyun ağacına girer.

Net fayda = kabul edilen taleplerin yararı − kabul edilmeyen taleplerin erteleme cezası.

MAX açısından kök fayda = acil net fayda − planlı operasyon net faydası.

Minimax olası oyun dallarını değerlendirir. Alfa-Beta aynı ağaçta sonucu değiştirmeyecek dalları budar. Eşit kök fayda ve hamle ile ziyaret, yaprak ve budama sayaçları karşılaştırılır. Ziyaret tasarrufu doğrudan işlem süresi veya bellek tasarrufu anlamına gelmez. Oyun sonucu kaynak önerisidir; gerçek rezervasyon ayrıca yapılır.

Kaynaklar: [GameTheory](src/GameTheory), [Minimax testleri](tests/MinimaxSmokeTest/README.md), [Alfa-Beta testleri](tests/AlphaBetaSmokeTest/README.md).

### 3. IF–THEN uzman sistemi

Bilgi tabanı [medical-knowledge.json](data/medical-knowledge.json) dosyasından yüklenir. Ölçümler, gözlenen belirtiler ve doğrulanmış geçmiş başlangıç olgularını oluşturur.

İleri zincirleme döngüsünde koşulları sağlanan kurallar belirlenir, yüksek öncelikli kural seçilir ve yeni olgu çalışma belleğine eklenir. Öncelikler eşitse RuleId sırası kullanılır. Tetiklenen kurallar ve olgu kaynakları sonuç izinde saklanır.

Örnek kural zinciri: `R008 → R001 → R006 → R007`. Sistem türetilen olguların nedenlerini açıklayabilir. Üreticinin bildiği gizli hastalık kodu çıkarım girdisine verilmez; bilinmeyen belirti, yok olarak yorumlanmaz. Çıkarım sonucu olası tanıdır; doğrulanmış tanıyla aynı değildir.

Kaynaklar: [ExpertSystem](src/ExpertSystem), [bilgi tabanı testleri](tests/KnowledgeSmokeTest/README.md), [çıkarım testleri](tests/InferenceSmokeTest/README.md).

### 4. Mamdani bulanık mantık

[fuzzy-triage.json](data/fuzzy-triage.json) içindeki yapılandırma; vücut sıcaklığı, sistolik ve diyastolik tansiyon ile ağrı puanı girdilerini kullanır. Üçgen ve yamuk üyelik fonksiyonları, girdileri 0–1 üyelik derecelerine dönüştürür.

- AND koşulu: minimum; OR koşulu: maksimum.
- Kural çıktıları Mamdani kesme yöntemiyle oluşturulur.
- Çıktılar maksimum işlemiyle birleştirilir.
- Centroid ile ayrık aciliyet puanı hesaplanır: sum(x × üyelik) / sum(üyelik).

Başlangıç yapılandırması 0–100 çıktı ölçeğini ve 28, 55, 78 öncelik eşiklerini kullanır. Hiçbir kural tetiklenmezse puan belirsiz kalabilir. Üyelik dereceleri, kural güçleri ve birleştirilmiş çıktı grafiği Vaka Analizi ekranında gösterilir.

Kaynaklar: [Fuzzy](src/Fuzzy), [bulanık mantık testleri](tests/FuzzySmokeTest/README.md).

## Simülasyon ve vaka yönetimi

1. Manuel veya rastgele hasta/vaka oluşturulur.
2. Uygun boş ambulans belirlenir; A* ile olay yerine rota oluşturulur.
3. Olay yerinde gözlemlerden çıkarım ve bulanık triyaj yapılır.
4. Uzmanlık, donanım, boş kaynak ve erişilebilir rota açısından hastaneler değerlendirilir.
5. Uygun adaylar içinde en kısa tahmini ulaşım süresi tercih edilir; eşitlikte boş kapasite ve hastane adı dikkate alınır.
6. Kaynaklar ayrılır; hasta hastaneye taşınır. Yol kapanması halinde yeniden rota aranabilir.
7. Tıbbi değerlendirme, müdahale, taburcu ve geçmiş kaydı gerçekleştirilir.

Vaka durumları [CaseStatus.cs](src/Core/Patients/CaseStatus.cs) içinde sıralı tanımlanmıştır:

```text
Oluşturuldu → Ambulans atandı → Hastaya ulaşıldı
→ Hastane seçildi → Kaynak ayrıldı → Hastaneye taşınıyor
→ Hastaneye ulaşıldı → Tıbbi değerlendirme
→ Müdahale sürüyor → Müdahale tamamlandı → Taburcu edildi
```

Uygun araç veya hastane bulunamadığında vaka bekleyebilir. Hasta kimliği kalıcıdır; yeniden başvuru ayrı CaseId ile temsil edilir. Kaynak rezervasyonu ve hastane önerisi birbirinden ayrıdır.

### Öğrenen ajan

[RiskLearner](src/Learning/RiskLearner.cs), doğrulanmış vaka özetlerinden seçilen zaman penceresine ait hastalık bazlı sokak ve bölge istatistikleri üretir. Aynı hastalık koduyla ilişkili ve birbirine bağlı sokaklar eşik değerleri sağlandığında risk kümesi olarak gösterilebilir. Kullanıcının çizdiği risk alanları ayrı tutulur. Bu yöntem istatistiksel kümelendirmedir; sinir ağı veya pekiştirmeli öğrenme modeli değildir.

## Arayüz ve demo

WPF arayüzünde sekiz sekme bulunur.

| Sekme | İşlev |
|---|---|
| Şehir ve Simülasyon | Harita, hasta oluşturma, ambulanslar, trafik, kapasite ve olay günlüğü |
| Arama Karşılaştırma | Beş algoritmanın maliyet ve rota karşılaştırması |
| Vaka Analizi | Gözlemler, çıkarım adımları, triyaj ve hastane seçim gerekçesi |
| Kaynak Oyunu | Minimax/Alfa-Beta, oyun ağacı ve kaynak önerileri |
| Hastalar ve Geçmiş | Kayıtlı hastalar, vakalar ve doğrulanmış geçmiş |
| Öğrenme ve Risk | Sokak/bölge istatistikleri ve risk kümeleri |
| Ansiklopedi | Eğitim amaçlı hastalık bilgileri |
| PEAS ve Ortam | Akıllı ajan tanımı ve ortam karakterizasyonu |

### Örnek demo sırası

Şehir ve Simülasyon sekmesinde birkaç rastgele hasta oluşturun, aktif araç sayısını seçip simülasyonu başlatın. Bir vakayı seçerek ambulansın hareketini ve kaynak değişikliklerini izleyin. Arama Karşılaştırma sekmesinde aynı başlangıç ve hedefi kullanarak BFS, DFS, UCS, Greedy ve A* sonuçlarını inceleyin. Vaka Analizi'nde türetilen olguları ve bulanık puanı görüntüleyin. Kaynak Oyunu'nda Minimax ve Alfa-Beta'yı karşılaştırın. Vakalar tamamlandıktan sonra Hastalar ve Geçmiş ile Öğrenme ve Risk sekmelerini kontrol edin.

Bu sıralama demo çalıştırma rehberidir; sayısal sonuçlar seçilen vaka, trafik ve kaynak durumuna göre değişir.

## Veri yapısı ve kalıcılık

| Dosya | İçerik |
|---|---|
| [city-map.json](data/city-map.json) | Düğümler, sokaklar ve bölgeler |
| [simulation-setup.json](data/simulation-setup.json) | Hastaneler, ambulanslar ve planlı operasyonlar |
| [patient-profiles.json](data/patient-profiles.json) | Sentetik hasta üretim profilleri |
| [medical-knowledge.json](data/medical-knowledge.json) | Hastalıklar ve uzman sistem kuralları |
| [fuzzy-triage.json](data/fuzzy-triage.json) | Üyelik fonksiyonları ve bulanık kurallar |
| [disease-encyclopedia.json](data/disease-encyclopedia.json) | Eğitim amaçlı hastalık maddeleri |

SQLite katmanı [HospitalDatabase.cs](src/Persistence/HospitalDatabase.cs) üzerinden çalışır. Patients, Cases, History ve RiskZones tablolarında ilgili kayıtlar tutulur.

Windows'taki veritabanı yolu:

```text
%LOCALAPPDATA%\SmartHospitalAI\smart-hospital.db
```

Veritabanı uygulama tarafından oluşturulur. Simülasyonu sıfırlamak geçmiş hasta kayıtlarını otomatik olarak silmez. Veritabanını elle değiştirmeden önce uygulamayı kapatıp yedek alın. Gerçek kişisel sağlık verisi kullanmayın.

## Test ve doğrulama

Depo kökünden aşağıdaki test uygulamaları çalıştırılabilir. Release yapılandırması, karşılaştırmalarda aynı derleme koşullarını kullanmayı sağlar.

```powershell
dotnet build SmartHospital.sln -c Release
dotnet run --project tests/SystemIntegrationTest/SystemIntegrationTest.csproj -c Release -- data
dotnet run --project tests/KnowledgeSmokeTest/KnowledgeSmokeTest.csproj -c Release -- data/medical-knowledge.json
dotnet run --project tests/InferenceSmokeTest/InferenceSmokeTest.csproj -c Release -- data/medical-knowledge.json
dotnet run --project tests/FuzzySmokeTest/FuzzySmokeTest.csproj -c Release -- data/fuzzy-triage.json
dotnet run --project tests/MinimaxSmokeTest/MinimaxSmokeTest.csproj -c Release
dotnet run --project tests/AlphaBetaSmokeTest/AlphaBetaSmokeTest.csproj -c Release
dotnet run --project tests/InformedSearchSmokeTest/Rol4HeuristicCheck -c Release
dotnet run --project tests/InformedSearchSmokeTest/Rol4NavigationCheck -c Release
dotnet run --project tests/InformedSearchSmokeTest/Rol4GreedyCheck -c Release
dotnet run --project tests/InformedSearchSmokeTest/Rol4AStarCheck -c Release
dotnet run --project tests/InformedSearchSmokeTest/Rol4ComparisonCheck -c Release
dotnet run --project tests/InformedSearchSmokeTest/Rol4Benchmark -c Release
```

Main'deki sistem entegrasyon testinde isteğe bağlı 5.000 simülasyon koşusu da bulunmaktadır:

```powershell
dotnet run --project tests/SystemIntegrationTest/SystemIntegrationTest.csproj -c Release -- data --stress
```

Bu seçenek her koşuda vaka kapanışını, doğrulanmış tanıyı, geçmiş kaydını ve kaynakların iadesini kontrol eder. 5.000 koşunun kodda tanımlı olması, bunların bu commit üzerinde çalıştırılıp başarıyla tamamlandığı anlamına gelmez.

### Test kayıtları

| Doğrulama | Sonuç / kapsam | Kaynak sürüm |
|---|---|---|
| Entegre sistem kabulü | 75/75 sistem, 25/25 çıkarım, 28/28 bilgi tabanı, 16/16 bulanık mantık, 6/6 arama karşılaştırması, 45/45 Alfa-Beta | [e7d448b ve CI kaydı](https://github.com/aknycL44/Yapay-ZEKA-DEV-REPOSU/actions/runs/47837334889) |
| Bilgili arama | 61 test grubu, 96 otomatik optimalite karşılaştırması, 420 performans ölçümü | [Rol 4 kabul kaydı](tests/InformedSearchSmokeTest/README.md) |
| Ayrı düzeltme incelemesi | 11.527 stres, 284 ek ve 304 mevcut regresyon grubu başarılı; toplam 12.115 | [40df264 inceleme CI kaydı](https://github.com/aknycL44/Yapay-ZEKA-DEV-REPOSU/actions/runs/47880175852) |

Bu kayıtlar geçmişte belirtilen kaynak sürümlerine aittir. Bazı test grupları ortak senaryoları içerir. Performans ölçümü doğruluk testiyle aynı değildir. Main'in yüklenen ZIP kaynak tabanı a0208fa'dır ve 40df264 inceleme dalıyla aynı değildir; bu ZIP sürümünün güncel bağımsız CI sonucu henüz doğrulanmamıştır. README düzenlemesi kaynak kodunu değiştirmez ve yeni test sonucu oluşturmaz.

## Ekip görevleri ve geliştirme

| Rol | Görev | Çalışma dalı |
|---:|---|---|
| 1 | Mimari, PEAS ve entegrasyon koordinasyonu | dev |
| 2 | Harita ve graf altyapısı | feat/environment |
| 3 | BFS, DFS ve UCS | feat/uninformed-search |
| 4 | Greedy, A* ve sezgisel fonksiyonlar | feat/informed-search |
| 5 | Minimax ve kaynak oyunu | feat/minimax |
| 6 | Alfa-Beta budama | feat/alpha-beta |
| 7 | Tıbbi bilgi tabanı ve ortak gözlem modelleri | feat/knowledge-base |
| 8 | Çıkarım motoru ve açıklama | feat/inference-engine |
| 9 | Bulanık mantık | feat/fuzzy-logic |
| 10 | WPF, simülasyon ve modül entegrasyonu | feat/gui-demo |

Bu tablo görev dağılımını gösterir; bireysel katkının miktarı veya tüm işlerin tamamlandığına ilişkin beyan değildir.

Ekip üyeleri kendi branch'lerinde çalışır, dev hedefli pull request ile inceleme ve test kanıtlarını sunar. Main yayımlanan kaynak sürümünü, CI dalları bağımsız doğrulama çalışmalarını, review dalları inceleme adaylarını temsil eder. Geçmiş commit'ler ve ham test kayıtları korunur. Yardım ve katkılar doğru şekilde belirtilir; dersin akademik kurallarına uyulur.

Kullanıcı arayüzü, açıklamalar ve belgelerde Türkçe tercih edilir. C# sınıf/metot adları, veri anahtarları ve standart algoritma adları uyumluluk için korunur.

## Bilinen sınırlamalar

- Eğitim amaçlı tıbbi kurallar klinik olarak doğrulanmamıştır.
- Uygulama tam simülasyon durumunu kalıcılaştırmaz; kapatıldığında yarım kalan bir ambulans görevinin aynı noktadan devam etmesi desteklenmez.
- ZIP kaynak sürümünde rezervasyon ve vaka kimliği, trafik güncellemesi, zaman adımı ve geç doğrulama için ek korumalar vardır; bunların güncel bağımsız test sonuçları ayrıca doğrulanmalıdır.
- Bu kaynakta sayısal olgu ayrıştırması, laboratuvar kodu/birim sözleşmesi, yalnız kapanmış doğrulanmış vakaların öğrenmeye alınması, doğrudan pas hamlesi ve uç koordinatlar için geçmiş incelemelerde belirtilen ek sağlamlaştırmalar ayrı inceleme dalındadır.
- Hasta/vaka/geçmiş yazma işlemlerinin tamamını tek SQLite işlemi olarak birleştirme ve eski trafik karşılaştırma görüntüsünü arayüzde koruma da ayrı inceleme sürümünde ele alınmıştır. Bunlar mevcut main için uygulanmış özellikler olarak gösterilmez.
- Kullanılabilirlik ve görsel kalite için gerçek kullanıcıyla manuel demo kontrolü gerekir.

Bu README, silinen ayrı plan ve mimari belgelerinin yerine güncel kullanım ve teknik referans sunar. Kaynak dosyaları ve Git geçmişi ayrıntılı teknik inceleme için esas alınmalıdır.
