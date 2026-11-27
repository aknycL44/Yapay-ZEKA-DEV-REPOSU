# Smart City Hospital AI — Ekip Görevleri

Durum: kalıcı görev referansı. Bu dosya görevlerin önerilen sahipliğini, sırasını ve kabul koşullarını tanımlar; tamamlandıklarına ilişkin kanıt değildir. Gerçekleşen durum [PROGRESS.md](PROGRESS.md) içinde güncellenir.

Kapsam [PROJECT_PLAN.md](PROJECT_PLAN.md), ortak modeller ve ilk Navigation uygulama rehberi [ARCHITECTURE.md](ARCHITECTURE.md), çalışma kuralları [CONSTRAINTS.md](CONSTRAINTS.md) ile birlikte okunmalıdır. Teslim kaynakları ve algoritmaları öğrenciler uygulayacaktır.

## Branch bazlı görev dağılımı

Aşağıdaki branch adları doğrulanmıştır. İş dağılımı öneridir; branch adlarından kişi isimleri veya kesin insan sahipliği çıkarılmamıştır. `main` geliştirme görevi atanan bir ekip branch'i değildir; entegrasyon `dev` üzerinden yürütülür.

| Mevcut branch | Önerilen sorumluluk | Öncelik / ortak çalışma |
|---|---|---|
| `dev` | Core sözleşmelerinin ortak sahipliği ve entegrasyonu; aşama kabul kayıtlarının koordinasyonu | Bütün aşamalar; Simulation/Persistence/Learning sahipliğini ilgili ekiplerle açıkça paylaştırır |
| `feat/environment` | Şehir grafı, geometrik veri tutarlılığı, sokaklar; ileride trafik/kapanma ve risk geometrisi | P0-01, P1-01, P2-01, P2-02, P2-03 |
| `feat/uninformed-search` | BFS, DFS, UCS; ortak arama sonucu, OPEN/CLOSED ve ölçüm sözleşmelerini tüketme | P0-02, P0-05; P1 rota ayrıntıları |
| `feat/informed-search` | Greedy ve A*; Manhattan/kuş uçuşu sözleşmesi ve birim tutarlılığı | P0-01, P0-02, P0-05; P1 rota ayrıntıları |
| `feat/minimax` | Kaynak çatışması senaryosu ve Minimax; ortak oyun sonucu/sayaç sözleşmesi | P0-03, P0-05; Alfa-Beta ekibiyle aynı ağaç ve değerlendirme tanımı |
| `feat/alpha-beta` | Aynı oyun üzerinde Alfa-Beta; budama sayımı ve karşılaştırma ölçümleri | P0-03, P0-05; Minimax ekibiyle birlikte kabul |
| `feat/knowledge-base` | Hastalık/olgu kodlarının tutarlılığı, kural verisi ve hasta profil içerikleri; eğitim ansiklopedisi kaynakları | P0-04, P1-01, P2-05; doğrulanmış hastalık kodları için P2-03 katkısı |
| `feat/inference-engine` | IF-THEN çıkarımı, yeni olgular ve sıralı açıklama kayıtları; gizli senaryodan arındırılmış girdi | P0-04, P0-05; P1 hasta geçmişinden girdi oluşturma sözleşmesi |
| `feat/fuzzy-logic` | Üyelikler, Mamdani min–max ve Centroid; hesaplama açıklama kayıtları | P0-04, P0-05; P1 ön değerlendirme entegrasyonu |
| `feat/gui-demo` | WPF/XAML gösterimi, sonuç seçimi, açıklama panelleri; modül uygulamalarının bağlanması | P0-05; P1 kullanıcı akışları; P2 ilgili görünümler |

Ayrı `feat/core`, `feat/simulation`, `feat/persistence` veya `feat/learning` branch'i mevcut değildir. Bu isimler varmış gibi kullanılmamalıdır. Bu katmanların uygulama işi kaybolmaz: DEV entegratörü, ilgili mevcut branch ekipleriyle uygulama sahipliğini belirler. Bu görev listesi yeni branch oluşturma işlemi değildir.

Core tipi her ekipte ayrı bir kopya olarak oluşturulmaz. Ortak ad, alan ve birimler kesinleştirildikten sonra bütün tüketiciler aynı tanımı kullanır. Çalışma sırasında başkasının kaydedilmemiş değişikliği silinmez; anlaşmazlık veya Git çakışması dosyalar korunarak bildirilir.

## Sıralı geliştirme görevleri

| Aşama | Öğrencilerin görevi | Bağımlılık ve kabul koşulu |
|---|---|---|
| **S0 — Başlangıç** | Git/SDK/çözüm durumunu incelemek; ekipçe adlandırma ve PEAS kabullerini teyit etmek | Mevcut çözüm derlenir; Core'da başka projeye bağımlılık bulunmaz. Gerçek durum PROGRESS'e kanıtıyla kaydedilir. |
| **P0-01 — Navigation sözleşmeleri** | MapPoint, Node, Edge, Graph, HeuristicKind ve HeuristicOptions modellerini rehbere göre uygulamak | İlk P0 görevidir. Kimlik, koordinat, uç referansı, yol ölçüleri ve seçeneklerin kendi alan kontrolleri geçer; P1/P2 modellerine zorunlu bağımlılık kurulmaz. Sezgisel seçimin gerçek Graph/CostMetric bağlamında doğrulanması P0-02'de tamamlanır. |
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

## İlk görev: P0-01 uygulama sırası

Alanlar, doğrulamalar ve örnek kabul testleri için [ARCHITECTURE.md](ARCHITECTURE.md) içindeki Navigation rehberi esas alınır. Bu liste kaynak kodu değildir.

Her oturumda PROGRESS.md ve mevcut öğrenci kodundan sıradaki tamamlanmamış model belirlenir. Öğrenci bir modeli yazdıktan sonra alan/doğrulama incelemesi, Core/Solution derlemesi ve mevcut kabul testleri kontrol edilir; sonuç kaydedilerek sonraki modele geçilir. Henüz yazılmamış kod veya çalıştırılmamış test tamamlandı sayılmaz.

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

## Derleme ve kabul yöntemi

Aşağıdaki komutlar öğrencilerin ilgili kodlama aşamalarında çalıştıracağı komutlardır; bu komut listesi testlerin geçtiğini göstermez.

Her ortak model aşamasında:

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
