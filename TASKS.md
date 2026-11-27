# Smart City Hospital AI — Ekip Görevleri

Durum: kalıcı görev referansı. Bu dosya kesinleşen rol ayrımını, branch bazlı uygulama paketlerini, sırasını ve kabul koşullarını tanımlar; tamamlandıklarına ilişkin kanıt değildir. Başlangıç paketleri ve dosya sahiplikleri branch düzeyinde kesinleştirilmiştir. Bildirilmemiş kişi adları atanmış gibi yazılmaz; ek modül önerileri ayrıca ayrılır. Gerçekleşen durum [PROGRESS.md](PROGRESS.md) içinde güncellenir.

Kapsam [PROJECT_PLAN.md](PROJECT_PLAN.md), ortak modeller ve ilk Navigation uygulama rehberi [ARCHITECTURE.md](ARCHITECTURE.md), çalışma kuralları [CONSTRAINTS.md](CONSTRAINTS.md) ile birlikte okunmalıdır. Teslim kaynakları ve algoritmaları öğrenciler uygulayacaktır.

## Güncel kişisel sorumluluk: Rol 1 ve Modül 1

Kullanıcı yalnız **Rol 1 — Proje Koordinatörü ve Sistem Mimarı** ile **Modül 1 — Ajan Mimarisi ve PEAS Tasarımı** sorumlusudur. Bundan sonraki kullanıcı çalışmalarında bu kapsam önceliklidir. Ekipte tamamlanmamış bir Core modeli bulunması, kullanıcının o modeli uygulaması gerektiği anlamına gelmez.

| Kullanıcının işi | Sınır ve kabul beklentisi |
|---|---|
| Mimari ve kapsam koordinasyonu | Onaylı 21 özellik, modüler monolit, Core bağımsızlığı ve modüller arası girdi/çıktı sınırlarını korumak; mimariyi yeniden kurmamak |
| Ajan mimarisini açıklama | ARCHITECTURE.md içindeki mevcut algı → modül kararı → eylem → sonraki durum ilişkisini örnek bir senaryo üzerinden kendi cümleleriyle açıklamak; yeni ajan sınıfı veya framework geliştirmek gerekmez |
| PEAS ve ortam karakterizasyonu | Mevcut PEAS bileşenlerini ve beş ortam özelliğini gerekçeleriyle açıklamak; sabit karşılaştırma girdisini canlı simülasyondan, gözlenen bilgiyi gizli hastalıktan ayırmak |
| Uygulama sahipliği ve teslim koordinasyonu | Dosya/branch sahiplerini ve kabul koşullarını belirlemek; aynı Core tipinin ekiplerde ayrı kopyalarını önlemek; uygulamayı ilgili ekip üyesine bırakmak |
| Mimari inceleme ve entegrasyon kabulü | Ekip teslimlerinin sözleşme uyumunu ve gerçek build/test kanıtlarını değerlendirmek; Git işlemlerini yalnız kullanıcı yetkisi kapsamında yapmak |

Tamamlanan MapPoint ve mevcut altyapı korunur. MapPoint katkısı kullanıcının bütün Navigation modellerini üstlenmesi anlamına gelmez. Rol 2 Navigation/graf uygulamasını, Rol 4 Heuristic uygulamasını yürütür. Rol 1 bu paketleri mimari uygunluk ve entegrasyon açısından koordine eder.

## Branch bazlı görev dağılımı

Aşağıdaki branch adları uzak depodan doğrulanmıştır. Kullanıcının Rol 1/Modül 1 kapsamı ile Rol 2 ve Rol 4 uygulama ayrımı kesindir; bunlar mevcut branch sorumluluklarıyla eşleştirilmiştir. Diğer başlangıç paketlerinin birincil uygulama branch'leri de aşağıdaki gibi kesinleştirilmiştir; henüz paylaşılmayan kişi isimleri veya rol numaraları atanmış sayılmaz. `main` geliştirme görevi atanan bir ekip branch'i değildir; entegrasyon `dev` üzerinden yürütülür.

| Mevcut branch | Sorumlu / atama durumu | Uygulama veya koordinasyon paketi | Öncelik / kabul |
|---|---|---|---|
| `dev` | Kullanıcı — Rol 1 ve Modül 1 | Mimari, PEAS, kapsam, ortak sözleşme incelemesi ve entegrasyon koordinasyonu; bütün Core sınıflarının uygulama sahipliği verilmez | Tüm aşamalarda koordinasyon; gerçek teslim/build/test kanıtı |
| `feat/environment` | Rol 2 | MapPoint'i koruyarak NodeKind, Node, Edge, Graph; P1 Street/MapPosition ve onaylı P2 trafik/risk geometrisi | P0-01 NAV-03–10; P1-01, P2-01/02/03 katkısı |
| `feat/informed-search` | Rol 4 | HeuristicKind, HeuristicOptions; Greedy ve A*. Ortak arama modellerinin tüketimi ve incelemesi | P0-01 NAV-12–13; P0-02 ortak birim/graf uygunluğu; P0-05 |
| `feat/uninformed-search` | Branch sahipliği kesin; kişi adı bildirilmedi | BFS/DFS/UCS; SearchRequest, SearchResult, RouteSegment, SearchStep, SearchEntry ve ComparisonSession için birincil ortak model uygulaması | P0-02; Rol 4 ortak arama sözleşmelerini inceler, diğer karşılaştırma tüketicileri uyumu kontrol eder |
| `feat/minimax` | Branch sahipliği kesin; kişi adı bildirilmedi | ResourceRequirement/Request, GameScenario, ResourceGameState/Move; Minimax uygulaması | P0-03; Alfa-Beta ile aynı ağaç, derinlik ve değerlendirme tanımı |
| `feat/alpha-beta` | Branch sahipliği kesin; kişi adı bildirilmedi | Alfa-Beta; GameSearchResult ve karşılaştırma sayaçları için birincil ortak model uygulaması | P0-03; Minimax aynı sonucu tüketir, sonuç ve sayaçlar birlikte doğrulanır |
| `feat/knowledge-base` | Branch sahipliği kesin; kişi adı bildirilmedi | Disease, VitalSigns/SymptomObservation ortak veri tipleri; kural/profil içeriği; P2 KnowledgeSource | P0-04; inference/fuzzy ekipleri gözlem sözleşmesini inceler; P1-01 ve P2-05 |
| `feat/inference-engine` | Branch sahipliği kesin; kişi adı bildirilmedi | Fact, InferenceInput, DiseaseHypothesis, InferenceResult, InferenceStep, RuleCandidateInfo; IF-THEN motoru | P0-04/05; gizli senaryo ayrımı, kural sırası ve çatışma açıklamaları |
| `feat/fuzzy-logic` | Branch sahipliği kesin; kişi adı bildirilmedi | TriageInput/Result, MembershipEvaluation, FuzzyRuleTrace, FuzzyPoint; Mamdani ve Centroid | P0-04/05; üyelik, min–max ve Centroid izleri |
| `feat/gui-demo` | Branch sahipliği kesin; kişi adı bildirilmedi | WPF/XAML, harita/sonuç gösterimi, açıklama panelleri ve modüllerin bağlanması | P0-05; P1/P2 ilgili görünümler; algoritma hesaplarını UI'da tekrarlamama |

Ayrı `feat/core`, `feat/simulation`, `feat/persistence` veya `feat/learning` branch'i 27 Kasım 2026 uzak branch kontrolünde bulunmamıştır. Bu isimler varmış gibi kullanılmamalıdır. Hasta/hastane yaşam döngüsü, Simulation, Persistence/SQLite ve Learning için aşağıdaki ek modül dağılımı önerilmiştir; kişi ataması henüz kesinleşmemiştir. Rol 1 dağıtımı koordine eder; bu uygulamalar kendiliğinden kullanıcının kodlama görevi olmaz. Özellikler kapsamda kalır. Bu görev listesi yeni branch oluşturma veya ekip üyelerine mesaj gönderme işlemi değildir.

Her ortak Core dosyası için bir birincil uygulama branch'i belirlenir; diğer tüketiciler incelemeci olur. Core tipi her ekipte ayrı bir kopya olarak oluşturulmaz. Ortak ad, alan ve birimler kesinleştirildikten sonra bütün tüketiciler aynı tanımı kullanır. Çalışma sırasında başkasının kaydedilmemiş değişikliği silinmez; anlaşmazlık veya Git çakışması dosyalar korunarak bildirilir. Yukarıdaki paketler dağıtıma hazır görev notlarıdır; henüz uygulama veya teslim yapılmış sayılmaz.

## Sıralı geliştirme görevleri

| Aşama | Öğrencilerin görevi | Bağımlılık ve kabul koşulu |
|---|---|---|
| **S0 — Başlangıç** | Git/SDK/çözüm durumunu incelemek; ekipçe adlandırma ve PEAS kabullerini teyit etmek | Mevcut çözüm derlenir; Core'da başka projeye bağımlılık bulunmaz. Gerçek durum PROGRESS'e kanıtıyla kaydedilir. |
| **P0-01 — Navigation sözleşmeleri** | Rol 2: MapPoint'i koruyarak NodeKind, Node, Edge, Graph. Rol 4: HeuristicKind ve HeuristicOptions. Rol 1: sözleşme ve kabul koordinasyonu | İlk P0 ekip görevidir; kullanıcının bütün modelleri yazma görevi değildir. Kimlik, koordinat, uç referansı, yol ölçüleri ve seçeneklerin kendi alan kontrolleri geçer; P1/P2 modellerine zorunlu bağımlılık kurulmaz. Sezgisel seçimin gerçek Graph/CostMetric bağlamında doğrulanması P0-02'de tamamlanır. |
| **P0-02 — Arama sözleşmeleri ve yöntemler** | SearchRequest, SearchResult, RouteSegment, SearchStep, SearchEntry ve ComparisonSession ortaklarını tamamlamak; ekipler kendi arama yöntemlerini uygular | P0-01'e dayanır. Aynı graf/baslangıç/hedef/maliyetle beş yöntem karşılaştırılır. OPEN/CLOSED gerçek seçim sırasını taşır; süre ve tahmini yolculuk süresi ayrılır. |
| **P0-03 — Kaynak oyunu** | ResourceRequirement/Request, GameScenario, ResourceGameState/Move ve GameSearchResult ortaklarını tamamlamak; iki ekip aynı ağacı kullanır | Kaynaklar için soyut kapasite girdisi yeterlidir; tam hastane sistemi beklenmez. Kapasite aşılmaz; tamamlanan Minimax/Alfa-Beta kök faydaları eşittir; sayaç tanımları uyumludur. |
| **P0-04 — Çıkarım ve bulanık sözleşmeler** | Gözlem, Fact, InferenceInput ve açıklama kayıtları; TriageInput, TriageResult ve hesaplama kayıtlarını tamamlamak | Küçük sabit örnekler kullanılabilir. Gizli hastalık girdiye sızmaz; kural sırası ve yeni olgular gösterilir; üyelik/min–max/Centroid izi taşınır. |
| **P0-05 — WPF entegrasyonu** | Algoritma sonuçlarını ve açıklamaları çalışan arayüzde göstermek | P0-02/03/04 çıktıları kullanılır. UI hesapları yeniden yapmaz. Sekiz P0 özelliğinin gösterimi ve ilgili kabul senaryoları tamamlanır. |
| **P1-01 — Hasta, sokak ve kalıcılık** | Patient/PatientCase/MedicalHistory; yaşa uygun profiller; manuel/rastgele üretim; Street ve ayrıntılı rota; SQLite kayıtlarını tamamlamak | P0 akışı korunur. Aynı hastaya yeni vaka açılır; önceki kayıtlar değişmez. Uygulama yeniden açıldığında kayıtlar sürer. Algoritmaya tıklamak ilgili kayıtlı rotayı açar. |
| **P1-02 — Hastane ve yaşam döngüsü** | Tek ambulansla hastaya ulaşma, hastane seçimi, rezervasyon, taşıma, değerlendirme, müdahale ve taburcu akışını bağlamak | Seçim, navigasyon ve tahsis ayrı kalır. İzin verilmeyen geçişler reddedilir. Rezervasyonun tümü birlikte uygulanır; tekrar edilen talep kapasiteyi iki kez azaltmaz. |
| **P2-01 — Trafik ve yol kapanması** | Canlı Edge durumlarını ve yeniden yönlendirme bağlantısını tamamlamak | P0/P1 regresyonları korunur. Karşılaştırma kopyası değişmez; kapanmada aracın konumu sıçratılmaz. |
| **P2-02 — Risk alanı boyama** | Kullanıcı risk geometrisini ve kaynak ayrımını tamamlamak | Kullanıcı alanı UserDefined olarak kaydedilir/gösterilir; öğrenilmiş alanla karıştırılmaz. |
| **P2-03 — İstatistikler ve risk kümeleri** | Doğrulanmış vaka özetleri, sokak/bölge istatistikleri ve bağlı sokak kümelerini tamamlamak | Aynı vaka tek sayılır; zaman penceresi, hastalık ölçütü, yeterli örnek ve fiziksel bağlantı koşulları sağlanır. Kullanıcı risk alanları değişmez. RL/ödül/politika eklenmez. |
| **P2-04 — Çoklu ambulans** | Aynı yaşam döngüsünü 1–3 araç için koordine etmek | Aynı vakaya çelişkili araç ataması olmaz; araç ve kaynak kapasiteleri aşılmaz; bir aracın değişikliği diğerinin konumunu bozmaz. |
| **P2-05 — Eğitim ansiklopedisi** | Disease içeriğini eğitim kategorileri, uzmanlık ihtiyaçları ve kaynaklarla genişletmek | İçerik JSON üzerinden genişletilebilir ve çevrimdışı okunabilir. Kaynak bağlantısını açmak uygulamanın çalışma şartı değildir. |

P0-03 ve P0-04, gereken ortak tipler kesinleştiğinde paralel yürütülebilir. Aynı Core dosyasının eşzamanlı farklı tanımları üretilmemelidir. P0-05 ilgili modül sonuçlarını bekler; P1 ve P2 işleri kendi öncelik sınırında tutulur.

## Ekip uygulama görevi: P0-01 sırası

Alanlar, doğrulamalar ve örnek kabul testleri için [ARCHITECTURE.md](ARCHITECTURE.md) içindeki Navigation rehberi esas alınır. Bu liste kaynak kodu değildir.

Her oturumda önce PROGRESS.md içindeki güncel rol ayrımı okunur. Kullanıcının kişisel devam noktası Rol 1 ve Modül 1'dir; aşağıdaki sıra Rol 2 ve Rol 4'ün ekip uygulama paketidir. Ekip teslimleri geldiğinde kullanıcı kapsamındaki mimari inceleme ve entegrasyon kontrolleri toplu yürütülür. Yetkilendirilmiş küçük işlemler veya her model için ayrı onay beklenmez. Aşağıdaki sıra tipler arasındaki bağımlılıkları gösterir; ayrı ayrı teslim/onay zorunluluğu değildir. Henüz yazılmamış kod veya çalıştırılmamış test tamamlandı sayılmaz.

1. Ortak kimlik, koordinat birimi ve hata bildirme kurallarını okumak.
2. `src/Core/Navigation/MapPoint.cs`: sonlu metre koordinatlarını temsil etmek.
3. `src/Core/Navigation/Node.cs`: düğüm kimliği, türü ve konumu temsil etmek. Onaylı tür alanının küçük destek enum'u `src/Core/Navigation/NodeKind.cs` aynı adımda tanımlanır; ayrı özellik değildir.
4. `src/Core/Navigation/Edge.cs`: yönlü uçlar ve pozitif yol ölçülerini temsil etmek.
5. `src/Core/Navigation/Graph.cs`: düğüm/kenar bütününü ve referans doğrulamasını tamamlamak.
6. `src/Core/Search/HeuristicKind.cs`: Manhattan ve Euclidean seçeneklerini tanımlamak.
7. `src/Core/Search/HeuristicOptions.cs`: ortak ayarları ve kendi alan doğrulamalarını tanımlamak. SearchRequest/CostMetric bağlamındaki birim koşulları ve gerçek sezgisel hesaplama P0-02'de informed-search ekibiyle tamamlanır.
8. Küçük geçerli/geçersiz veri örnekleriyle sözleşmeleri doğrulamak; Core ve çözümü derlemek.
9. ENV, IS ve US ekipleriyle girdi uyumluluğunu; UI ekibiyle metre/piksel ayrımını kontrol etmek.
10. Çalıştırılan doğrulamaları ve henüz çalıştırılmayan davranış testlerini ayırarak PROGRESS'e yazmak.

Bu görevde Street, Patient, MedicalHistory, hasta üreticisi, SQLite, risk kümeleri veya filo davranışı uygulanmaz. P0 sonucunda gereken RouteSegment daha sonra temel kenar bilgileriyle oluşturulabilir; sokak alanları P1'de tamamlanır.

### P0-01 toplu uygulama ve inceleme paketi

MapPoint kabul edildi; mevcut uygulaması korunur. Kalan altı boş iskelet oluşturulmuştur; Navigation/graf içeriklerini Rol 2, Heuristic içeriklerini Rol 4 yazar. Kullanıcı Rol 1 kapsamında sözleşme ve kabul koordinasyonunu yürütür. Alan/tür ve modül sözleşmelerinin kaynağı ARCHITECTURE.md bölüm 7'dir. Navigation tipleri `SmartHospital.Core.Navigation`, sezgisel tipler `SmartHospital.Core.Search` namespace'ini kullanır.

| Öğrenci dosyası | Uygulama sahibi / branch | Toplu incelemede aranacak davranış | Kabul |
|---|---|---|---|
| `src/Core/Navigation/NodeKind.cs` | Rol 2 / `feat/environment` | Üç onaylı nokta türü; tanımsız değerin Node tarafından reddi | NAV-03 ile birlikte |
| `src/Core/Navigation/Node.cs` | Rol 2 / `feat/environment` | Kimlik/ad/tür/konum doğrulaması; aynı ad ve farklı kimlik kabulü | NAV-03–04 |
| `src/Core/Navigation/Edge.cs` | Rol 2 / `feat/environment` | Yönlü uçlar, pozitif sonlu uzunluk/hız, sonlu türetilmiş süre, paralel yollar | NAV-05–07 |
| `src/Core/Navigation/Graph.cs` | Rol 2 / `feat/environment` | Kimlik/anahtar eşleşmesi, eksik uç ve tekrar reddi, geometrik alt sınır; kopuk graf kabulü | NAV-08–10 |
| `src/Core/Search/HeuristicKind.cs` | Rol 4 / `feat/informed-search` | Manhattan/Euclidean seçimi; tanımsız değerin seçeneklerde reddi | NAV-12 |
| `src/Core/Search/HeuristicOptions.cs` | Rol 4 / `feat/informed-search` | Geçerli seçim; belirtilmiş hızın sonlu ve pozitif olması, null hız kabulü | NAV-12–13 |

Öğrenciler önce nesnenin kendi alanlarını, sonra Graph içindeki ilişkileri doğrular. Liste/JSON'daki yinelenen kimlik sözlüğe aktarılırken sessizce ezilmez. IReadOnlyDictionary tek başına iç verinin değişmezliğini sağlamaz. Karşılaştırma kopyasının yalıtımı NAV-11, graf/maliyet bağlamındaki sezgisel kontroller NAV-14–16 ile P0-02 ve ilgili arama entegrasyonunda tamamlanır.

Toplu teslimde kod incelemesi, iki derleme, uygulanmış model kabul kontrolleri ve dosya bazında sonuç raporu hazırlanır. Yalnız boş dosyalar varsa iskelet kurulumu kaydedilir; model uygulaması ve ilgili kabul kontrolleri bekliyor kalır. Teslim kaynakları ve algoritmalar öğrenciler tarafından yazılır.

## Ekiplere verilecek başlangıç paketleri

Bu bölüm mevcut mimariyi uygulama dosyalarına ve teslimlere bağlar. Klasörler çalışma alanını belirtir; henüz olmayan dosyalar uygulanmış sayılmaz. Aynı klasörde çalışan ekipler yalnız kendilerine ayrılmış dosyaları değiştirir. Ortak tipler `src/Core` içinde bir kez tanımlanır; modüllerde kopyaları oluşturulmaz. İlgili enumlar kendi model paketinin sahibindedir. Diğer ekipler bu tipleri tüketir ve inceler.

### Çalışma alanı ve ortak sözleşme sahipliği

| Branch | Birincil çalışma alanı / yazacağı ortak dosyalar | Kullanacağı veya inceleyeceği sözleşmeler |
|---|---|---|
| `dev` — Rol 1 / Modül 1 | Kök yönetim belgeleri; mevcut PEAS/ajan akışı ve teslim koordinasyonu | ARCHITECTURE.md bölüm 1–2 ve bütün ekip teslimlerinin sözleşme uyumu; algoritma/model uygulaması diğer sahiplerdedir |
| `feat/environment` — Rol 2 | `src/Environment/`, `src/Core/Navigation/`; P0'da NodeKind, Node, Edge, Graph. MapPoint korunur. P1 Street/MapPosition; P2 MapRegion/RiskZone ve trafik alanları. Harita JSON içeriği `data/` | MapPoint → Node/Edge → Graph; SearchRequest'e sabit graf, UI'a metre koordinatları; P2 Learning'e fiziksel sokak bağlantıları |
| `feat/informed-search` — Rol 4 | `src/Core/Search/HeuristicKind.cs`, `HeuristicOptions.cs`; `src/Search/` içinde Greedy/A* uygulamaları | Graph, SearchRequest/Result, RouteSegment, SearchStep/Entry ve ComparisonSession; ortak arama tiplerini uninformed ekibi yazar, Rol 4 inceler |
| `feat/uninformed-search` | `src/Search/` içinde BFS/DFS/UCS; `src/Core/Search/` içinde SearchRequest/Result, RouteSegment, SearchStep/Entry; `src/Core/Comparison/ComparisonSession.cs` | Environment grafı, HeuristicOptions alanını taşıyan ortak istek; sonuçlar UI/Simulation tarafından tüketilir. Heuristic dosyaları Rol 4'e aittir |
| `feat/minimax` | `src/GameTheory/` içinde Minimax ve iki oyunun kullanacağı ortak ağaç hazırlığı; `src/Core/Hospitals/ResourceRequirement.cs`, `ResourceRequest.cs`; `src/Core/GameTheory/GameScenario.cs`, `ResourceGameState.cs`, `ResourceGameMove.cs` | ComparisonSession ve Alfa-Beta ekibinin GameSearchResult sözleşmesi; P0'da soyut kapasite yeterli, gerçek tahsis yapılmaz |
| `feat/alpha-beta` | `src/GameTheory/` içinde Alfa-Beta; `src/Core/GameTheory/GameSearchResult.cs` | Minimax ekibinin tek ortak oyun ağacı, GameScenario, durum/hamle ve aynı değerlendirme; sayaç tanımlarını iki ekip birlikte inceler |
| `feat/knowledge-base` | `src/Core/Knowledge/Disease.cs`; `src/Core/Patients/VitalSigns.cs`, `SymptomObservation.cs`; `data/` içinde küçük katalog ve kural içeriği. P1 profil tipleri, P2 KnowledgeSource | InferenceInput ve TriageInput için ortak gözlem dili; kural biçimini inference ekibiyle eşleştirir. Ayrı Knowledge projesi açılmaz; JSON okuyucu uygulaması Persistence kapsamındadır |
| `feat/inference-engine` | `src/Core/Inference/`, `src/ExpertSystem/`; kural yürütme ve açıklama izleri | VitalSigns/SymptomObservation, Disease, yalnız gözlenen yaş/veri ve KnownHistoryFacts; Simulation'ın gizli senaryosunu alamaz |
| `feat/fuzzy-logic` | `src/Core/Fuzzy/`, `src/Fuzzy/`; `data/` içinde üyelik/kural tanımları | VitalSigns, TriageInput/Result, MembershipEvaluation, FuzzyRuleTrace, FuzzyPoint; UI hesaplanmış üyelik/min–max/Centroid izini tüketir |
| `feat/gui-demo` | `src/UI/` içindeki WPF/XAML, ViewModel ve uygulamaları bağlayan kod | Graph ve modüllerin Core girdi/çıktıları; P0'da sabit örnekler, P1'de hasta/sokak/hastane kayıtları, P2'de risk/filo verileri. Algoritma ve SQL UI'a taşınmaz |

`src/Search/` ve `src/GameTheory/` ortak klasörlerinde iki ekip aynı algoritma dosyasını yazmaz. `data/` içeriğinin alan sahibi harita için environment, katalog/profil için knowledge-base, çıkarım kurallarının yürütme anlamı için inference-engine, üyelikler için fuzzy-logic ekibidir. Ortak JSON okuma altyapısını Persistence sahibi uygular; modüle özel biçimler içerik sahibiyle kontrol edilir. `tests/` altında test sahipliği aynı paketleri izler; ortak test projesi/Solution değişiklikleri Rol 1 tarafından koordine edilir. Bu hazırlıkta yeni test projesi veya kaynak oluşturulmaz.

### İlk teslim ve kabul kriterleri

Aşağıdaki kriterler çalıştırılmış test sonuçları değildir. Her ekip kendi tesliminde komut, beklenen/gözlenen sonuç ve gerçek test sayısını bildirir. P0-03 ve P0-04, P0-01/02'deki bütün algoritmaların bitmesini beklemeden kendi sabit girdileriyle ilerleyebilir.

| Branch | İlk teslim ve bağımlılığı | Teslimin kabulü |
|---|---|---|
| `dev` | Mevcut referanslar üzerinden görev sahipliği ve Modül 1 kişisel açıklama hazırlığı | 21 özellik korunmuş; birincil dosya sahibi belli; öğrencinin algı → karar → eylem → yeni durum örneği ve beş ortam özelliğinin gerekçesi incelenmiş olmalı. Kişisel açıklama henüz teslim edilmedi |
| `feat/environment` | MapPoint üzerine NodeKind → Node → Edge → Graph; P0-01 | NAV-03–10; geçersiz kimlik/tür/uç/geometri reddi, yönlülük, paralel kenar ve kopuk graf kabulü. MapPoint NAV-01/02 davranışı korunur. Sonraki P0-02'de NAV-11 karşılaştırma yalıtımı |
| `feat/informed-search` | HeuristicKind → HeuristicOptions; P0-01. Ardından ortak SearchRequest ve Graph ile Greedy/A* | Önce NAV-12/13; sonra NAV-14–16 ve Manhattan graf uygunluğu. Mesafede metre, sürede saniye; hedefte h=0. Küçük doğrulanabilir örnekte A* maliyeti UCS ile eşleşir; Greedy için en iyi rota garantisi ileri sürülmez |
| `feat/uninformed-search` | Ortak arama/iz/karşılaştırma kayıtları → Graph hazır olduğunda BFS/DFS/UCS; P0-02 | Aynı girdi ve komşu sırası, gerçek OPEN/CLOSED sırası, doğru rota bağlantıları; erişilemeyen hedef ve başlangıç=hedef ayrımı. BFS adım sayısını, UCS seçilen maliyeti en aza indirir; DFS'e optimal maliyet iddiası yüklenmez. Süre, rota maliyeti ve sayaçlar ayrı doğrulanır |
| `feat/minimax` | Kaynak talebi/durum/hamle → tek küçük sınırlı oyun ağacı → Minimax; P0-03 | MAX acil, MIN planlı talepler; sıfır toplamlı fayda, geçerli hamleler ve kapasite sınırı. Yaprak/derinlik sınırı örneklerinin beklenen kök faydası bilinir; tamamlanan Alfa-Beta sonucu aynı faydayı verir |
| `feat/alpha-beta` | GameSearchResult → ortak ağaç üzerinde Alfa-Beta; P0-03 | Aynı GameTreeId/oturum/derinlik/değerlendirme; Minimax ile aynı kök fayda. Budanan düğüm ile kesme ayrılır, sınır dışı düğüm sayılmaz. Ziyaret tasarrufunda sıfır payda null; süre kazancı diye sunulmaz |
| `feat/knowledge-base` | Küçük Disease kataloğu ve gözlem modelleri; P0-04 | Boş/tekrarlı katalog kimlikleri ve gözlemde tekrarlı belirti kodları reddedilir; ağrı 0–10 veya null, sayısal ölçümler sonlu; bilinmeyen belirti yok sayılmaz. P1 profili ve P2 ansiklopedisi bu teslimin ön koşulu değildir |
| `feat/inference-engine` | Fact/InferenceInput → sonuç/iz → sabit örnekler üzerinde IF–THEN; P0-04 | Kural tetiklenme sırası, kullanılan/yeni olgular ve çatışma gerekçesi görünür. Öncelik ve eşitlikte RuleId sırası korunur; çelişki sessizce ezilmez. Gerçek hastalık, profil/varyant kimliği ve tohum girdiye sızmaz |
| `feat/fuzzy-logic` | Girdi/sonuç/ara iz modelleri → sabit örneklerle Mamdani/Centroid; P0-04 | Üyelikler 0–1; AND min, kullanılan OR max; kırpma/birleşim ve Centroid pay/payda/sonuç tutarlı. Sıfır paydada puan null ve açıklayıcı durum |
| `feat/gui-demo` | Önce WPF başlangıç ve sabit örnek görünümü; gerçek sonuçlar geldikçe P0-05 | Windows'ta uygulama açılır; sonuç/iz ekranları ilgili çıktıyı gösterir; algoritma UI'da tekrar hesaplanmaz. Gerçek modül bağlantısı ve elle ekran kontrolü olmadan P0-05 tamamlandı sayılmaz |

Her kod tesliminde Core ve Solution derlemesi, ilgili uygulanmış kabul testleri ve Core'un proje bağımsızlığı kontrol edilir. Boş dosya derlenmesi kabul değildir. Karşılaştırma girdisinin kopyası Environment tarafından sağlanır; Simulation gereken koordinasyonu Core sözleşmeleriyle yapar, UI uygulamaları bağlar. Tam hasta yaşam döngüsü P1'e kadar bekler.

## Simulation, Persistence ve Learning için iş yükü önerisi

Bu dağılım, mevcut branch'lerde üç farklı birincil uygulama sahibi önerir; yeni rol/kişi ataması veya yeni branch oluşturmaz. Her ekip P1/P2 uygulamasına geçmeden önce kendi P0 teslimini tamamlar. P1/P2 işlerinin süresi görülünce koordinatör yükü yeniden değerlendirir; modellerin mimarisi değişmez. Kullanıcı bu modüllerin kodlama sahibi değildir.

**Henüz atanmamış ek sorumluluklar:** Aşağıdaki Simulation, Persistence ve Learning paketleri için kesin sorumlu kişi/ekip teyidi alınmamıştır; tablolar öneridir. Simulation'ın P0 karşılaştırma koordinasyonu sahibi P0-05 entegrasyonundan önce, Persistence sahibi P1'e geçmeden, Learning sahibi P2-03 başlamadan kesinleştirilmelidir. Bu eksikler bağımsız P0 Navigation/arama/oyun/çıkarım/bulanık model çalışmalarını durdurmaz.

| Modül / aşama | Önerilen birincil branch | Destek ve gerekçe | Kabul sınırı |
|---|---|---|---|
| Simulation — P0'da gereken karşılaştırma koordinasyonu; ağırlık P1, filo P2 | `feat/minimax` | Mevcut kaynak talepleri/durum bilgisiyle ilişkili. knowledge-base profil/gözlem içeriğini; environment konum/grafı; gui-demo bağlantı ve gösterimi sağlar | P1'de manuel/rastgele üretim, Created → Discharged, aynı hastaya yeni CaseId, tek araç akışı. Seçim/rota/tahsis ayrıdır; başarısız veya yinelenen rezervasyon kapasiteyi bozmaz. P2'de 1–3 aracın atamaları çakışmaz |
| Persistence — P1 | `feat/uninformed-search` | P0 arama/iz sözleşmelerinden sonra kayıt işi; bütün kalıcılık GUI/koordinatöre yüklenmez. knowledge-base statik içerik, inference-engine gözlem/geçmiş dönüşümü incelemesiyle destek verir | SQLite yeniden açıldığında PatientId/geçmiş korunur, yeni vaka ayrı kimlik alır; ilişkiler/benzersizlik ve iz sırası korunur. Statik JSON ile canlı SQLite verisi ayrılır. Gizli senaryoya erişim çıkarım motoruna verilmez |
| Learning — P2 | `feat/alpha-beta` | P0 oyun ölçümleri bittikten sonra bağımsız istatistik paketi. Persistence doğrulanmış kayıtları, environment fiziksel komşuluğu, inference-engine doğrulama ayrımı incelemesini sağlar | Aynı vaka tek sayılır; tarih aralığı ve örnek sayısı görünür. Aynı doğrulanmış DiseaseId ve eşikleri sağlayan bağlı sokaklar kümelenir; yetersiz ara sokak atlanmaz. Kullanıcı risk alanları korunur; RL/ödül/politika yoktur |

Ek paketlerde de tek dosya sahibi korunur:

| Önerilen sahibi | Aşaması geldiğinde yazacağı Core sözleşmeleri ve modül alanı |
|---|---|
| `feat/minimax` | `src/Simulation/`; `src/Core/Simulation/` Ambulance, SimulationState, SimulationEvent; `src/Core/Patients/PatientCase.cs`, CaseStatus; `src/Core/Hospitals/` Hospital, HospitalResource, ResourceAllocation, HospitalCandidateEvaluation, HospitalSelectionResult. CaseGroundTruth yalnız Simulation içinde özel kalır |
| `feat/uninformed-search` | `src/Persistence/`; `src/Core/Patients/Patient.cs`, MedicalHistory. Model kurallarını Simulation ve knowledge-base ile inceler; SQL/SQLite kodu Core'a girmez |
| `feat/knowledge-base` | P1 `src/Core/Patients/PatientProfile.cs`, PresentationVariant, VitalRange ve `data/` profil içeriği. Üretim davranışı Simulation sahibindedir; her belirti bağımsız rastgele seçilmez |
| `feat/alpha-beta` | P2 `src/Learning/`, `src/Core/Learning/` VerifiedCaseSummary, AreaStatistics, RiskCluster, RiskClusterOptions, LearningSummary. RiskZone/MapRegion modellerinin sahibi environment olarak kalır |

Gereken modül arayüzü ancak ilgili görevde `src/Core/Contracts/` altında yazılır; sağlayıcı modülün sahibi uygular, tüketici inceler. UI bu uygulamaları bağlar. Destek ilişkisi yeni proje referansı veya aynı dosyanın iki sahibinin olması anlamına gelmez. P0'ı başlatmak için P1/P2 tiplerinin boş kopyaları oluşturulmaz.

## Ekip branch'lerini dev ile eşitleme planı

**27 Kasım 2026 ilk eşitleme öncesi tarihsel gözlem:** Yerel `dev` ve uzak `dev`, `4386a7b9a160e06b52e9911b07bac8978f7fe874` commit'indeydi. Dokuz uzak `feat/*` branch'i `b8582181804dc923cb8bdf2c66836a8e6a4a39ee` commit'indeydi; bu commit dev'in atası ve 3 commit gerisiydi. `main` de aynı eski commit'teydi ve eşitleme hedefi değildi. Sonraki başlangıç yayını `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` ile dev ve dokuz ekip branch'i fast-forward eşitlendi; gerçekleşen kontrol kanıtları PROGRESS.md'dedir. Son belge commit'i dahil güncel ref'ler Git üzerinden kontrol edilir; bu tarihsel paragraf güncel uzak durumun yerine kullanılmaz.

**Kapanış için güncel yetki:** Kullanıcının son talimatı mevcut ilgili yönetim belgelerini, korunmuş MapPoint'i ve altı boş iskeleti dev üzerinde yayımlamayı; ardından dokuz ekip branch'ini yalnız fast-forward ile eşitlemeyi kapsar. Main değişmez, force push kullanılmaz. Önceki turdaki yayımlama yasağı bu açık talimatla mevcut kapanış için kaldırılmıştır. Gerçekleşen yayın ve eşitleme sonuçları PROGRESS.md'de tutulur.

1. Koordinatör yalnız yetkilendirilen ilgili dosyaları inceleyip dev üzerinde yayımlar ve ekibin kullanacağı dev commit kimliğini kaydeder. Kapsam dışı yerel değişiklikler stage edilmez.
2. Her üye kendi kopyasında `git status --short --branch` ile değişikliklerini kontrol eder. Kaydedilmemiş/commit edilmemiş çalışma varsa korunur ve güvenceye alınmadan eşitleme başlatılmaz; otomatik stash/reset/clean kullanılmaz.
3. Sonradan yetkilendirilen eşitlemede `git fetch origin` çalıştırılır. Üye yalnız kendi mevcut branch'ine geçer; yerelde yoksa onun uzak karşılığını izleyen yerel branch açılır. Başka üyenin veya main'in branch'ine işlem yapılmaz.
4. Kendi branch'i ve `origin/dev` farkı incelenir. Ekip branch'i dev'in atasıysa `git merge --ff-only origin/dev` uygundur. Eşitse işlem gerekmez. Dev'de bulunmayan bağımsız commit varsa branch ileride de olsa ayrışmış da olsa eşitleme yapılmaz; fark bildirilir. Normal merge, rebase veya tarihçe yeniden yazma ile bu koşul aşılmaz. Çakışmada işlemler durur ve dosyalar korunur. Koordinatör uzak branch'leri aynı ata kontrolü ve normal, zorlamasız push ile fast-forward ilerletebilir; yerel çalışma branch'lerini açıp değiştirmesi gerekmez.
5. Kullanılacak dev commit'inin `git merge-base --is-ancestor <yayımlanmış-dev-commit> HEAD` ile içerildiği doğrulanır. Core/Solution derlenir, mevcut ilgili kabul testleri çalıştırılır. Öğrenci yalnız kendi paketini uygular; yeni ortak sözleşmeler dev'e kabul edildikçe tüketici ekipler aynı kontrolü tekrarlar.
6. Daha sonraki push yetkisi yalnız ilgili hedef için kullanılır. Ekibin dev'i alması, feature branch'in dev'e birleştirilmesi değildir; entegrasyon ayrı inceleme ve kullanıcı talimatı gerektirir. Force push yapılmaz.

Bu adımlar yöntemdir; tamamlanma kanıtı değildir. Gerçekleşen işlem ve commit bilgisi PROGRESS.md'ye ayrı yazılır. Uzak branch'in güncellenmesi ekip üyelerinin bilgisayarlarındaki çalışma kopyalarını değiştirmez; üyeler kendi kaydedilmemiş çalışmalarını koruyarak güncel uzak branch'i alır.

## Derleme ve kabul yöntemi

Aşağıdaki komutlar öğrencilerin ilgili kodlama aşamalarında çalıştıracağı komutlardır; bu komut listesi testlerin geçtiğini göstermez.

Her toplu uygulama aşamasında:

```powershell
dotnet build src/Core/SmartHospital.Core.csproj
dotnet build SmartHospital.sln
```

Ayrı test projeleri `tests` altında oluşturulup çözüm dosyasına eklendikten ve derlendikten sonra:

```powershell
dotnet test SmartHospital.sln --no-build
```

Başlangıçta `tests` altında yalnızca `.gitkeep` vardır. Test projesi olmadan başarılı bir komut çıkışı test kapsamı kanıtı sayılmaz. Çalıştırılan test sayısı, senaryolar ve sonuçlar kaydedilmelidir.

Core aşamasında alanlar, birimler, ilişkiler, kayıt sırası ve veri aktarımı sınanır. Gerçek algoritmanın rota/çıkarım/puan doğruluğu, ilgili ekip uygulaması bağlandığında sınanır. Örnek bir sonuç DTO'sunun düzgün taşınması algoritmanın doğru çalıştığını kanıtlamaz.

WPF kabulünde uygulamanın açılması, haritanın görünmesi, sonuç seçimi ve açıklama gösterimi ayrıca denenir. Derlemenin başarılı olması bu kullanıcı akışlarının çalıştığı anlamına gelmez. Yeni değişiklikten etkilenen kontroller tamamlandıktan sonra aynı testler gerekçesiz tekrar çalıştırılmaz.
