# Smart City Hospital AI — Mimari ve Core referansı

Bu dosya kalıcı mimari referansı ve öğrenci uygulama rehberidir; teslim edilecek teknik rapor veya kaynak kodu değildir. Onaylanan tasarımı kaydeder. Aşağıdaki hedef model dosyaları tasarım referansıdır; uygulanma durumu PROGRESS.md ve güncel kaynak koduyla karşılaştırılır.

Kapsam: [PROJECT_PLAN.md](PROJECT_PLAN.md). Görev sırası ve branch eşlemesi: [TASKS.md](TASKS.md). Güncel gerçekleşme durumu: [PROGRESS.md](PROGRESS.md). Kurallar: [CONSTRAINTS.md](CONSTRAINTS.md).

## Güncel entegrasyon notu

7 Aralık 2026 itibarıyla dev e7d448b üzerinde on kaynak proje entegre edilmiştir. UI bileşim noktası AppServices; şehir verileri JSON, hasta ve vaka kayıtları SQLite üzerinden yüklenir. İnceleme dalındaki önerilen ortak çıkarım dönüşümü, InferenceInput ve Core InferenceInputFacts üzerinden Simulation ile ExpertSystem arasında tek bir gözlem sözleşmesi oluşturur. Bu öneri, inceleme ve test tamamlanmadan nihai teslim kabulü değildir.

## 1. Korunan mimari

- Tek yerel, çevrimdışı WPF uygulaması; modüler monolit.
- Core ve diğer kütüphaneler `net10.0`; UI `net10.0-windows`.
- Core başka projeye bağımlı değildir. Ortak modeller, enumlar, küçük girdi/çıktı kayıtları ve ihtiyaç duyulan modül arayüzleri burada bulunur.
- Simulation, Environment, Search, GameTheory, ExpertSystem, Fuzzy, Persistence ve Learning yalnızca Core'a proje referansı verir.
- UI bileşim noktasıdır; bütün kütüphaneleri referanslar ve uygulamaları bağlar. İlk aşamada kurucu üzerinden elle bağlantı yeterlidir.
- Simulation koordinasyonu Core arayüzleriyle yapar. Veri akışı, modüller arasında yeni proje referansı eklemek anlamına gelmez.
- WPF kontrolleri, ViewModel'ler, `ObservableCollection`, SQLite bağlantıları ve SQL Core'a girmez.
- Hastane seçimi, navigasyon ve kaynak tahsisi ayrı karar süreçleridir. Yeni servis projeleri açılmaz.

| Modül | Sorumluluk |
|---|---|
| Core | Ortak veri dili, enumlar ve modül sözleşmeleri |
| Simulation | Vaka akışı, üretim, araç atamaları ve kabul edilmiş kararların uygulanması |
| Environment | Şehir grafı, sokaklar ve P2 harita değişiklikleri |
| Search | BFS, DFS, UCS, Greedy Best-First ve A*; rota ve arama izleri |
| GameTheory | Acil/planlı taleplerin iki oyunculu kaynak çatışması; Minimax/Alfa-Beta |
| ExpertSystem | IF–THEN çıkarımı ve kural açıklamaları |
| Fuzzy | Mamdani min–max, Centroid ve ara hesaplama açıklamaları |
| Persistence | SQLite kayıtları ve ortak statik verilerin okunması |
| Learning | P2 doğrulanmış vaka istatistikleri ve bağlı sokak risk kümeleri |
| UI | WPF/XAML harita, kullanıcı işlemleri ve hazır sonuçların gösterimi |

### PEAS ve ortam için korunacak çalışma kabulleri

Bu kısa notlar uygulama kararlarının kontrol listesidir; öğrencilerin teslim edeceği rapor metni değildir. Ayrı bir kalıcı PEAS modeli veya ajan altyapısı kodlamak gerekmez.

| PEAS bileşeni | Projedeki karşılık |
|---|---|
| Performans | Uygun hastaneye erişim, rota maliyeti/ulaşım süresi, kapasiteye uyum, algoritma süresi/düğüm sayısı ve açıklanabilir karar |
| Ortam | İki boyutlu şehir, hastalar, hastaneler, kaynaklar ve ambulanslar |
| Eyleyiciler | Rota/hastane/görev önerisi; kabul edilmiş talebi ayırma veya erteleme |
| Algılar | Yaş, gözlemler, bilinen geçmiş, harita, kapasite ve araç konumu; P2 trafik/risk verileri |

| Hocanın istediği ortam özelliği | Tasarım kabulü ve gerekçesi |
|---|---|
| Tam/kısmi gözlemlenebilirlik | Sağlık değerlendirmesi kısmen gözlenebilir: gerçek hastalık üreticide gizlidir. Harita ve kapasite görünür simülasyon verileridir. |
| Deterministik/stokastik | Hasta üretimi rastgele olabilir. Sabit girdili arama aynı sıralama ve ayarlarla deterministik değerlendirilebilir; bu iki süreç ayrılır. |
| Epizodik/ardışık | Süreç ardışıktır: atama ve tahsis sonraki kararların kaynaklarını değiştirir. |
| Statik/dinamik | Karşılaştırma girdisi sabittir; P2 canlı trafik/kapanma değişiklikleri ortamı dinamik yapar. |
| Tekli/çoklu ajan | Başlangıçta tek koordinatör ve tek araç; P2'de koordineli araçlar. Minimax alt problemi ayrıca iki karşıt oyuncudur. |

## 2. Girdi–çıktı sözleşmeleri

Bu tablo davranış sınırıdır; hazır metot veya algoritma uygulaması değildir. Arayüz dosyaları, ilgili görevde gerekli hale geldiğinde `src/Core/Contracts/` altında tanımlanır. Baştan boş arayüzler çoğaltılmaz.

| Süreç | Girdi | Çıktı / sınır |
|---|---|---|
| Environment | Statik harita veya kullanıcı/simülasyon değişikliği | Güncel Graph; karşılaştırma için değişmeyen kopya |
| Hasta üretimi — Simulation | Manuel gözlem veya PatientProfile; gerekirse rastgelelik tohumu | Vaka ve gözlemler; gizli gerçek Simulation içinde kalır |
| ExpertSystem | InferenceInput: vaka kimliği, yaş, gözlemler ve bilinen geçmiş olguları | InferenceResult; gerçek senaryo, profil/varyant kimliği veya tohum almaz |
| Fuzzy | TriageInput: gözlemlenmiş sayısal veriler ve gerekli yaş bağlamı | TriageResult; rezervasyon yapmaz |
| Search | SearchRequest: sabit Graph, başlangıç/hedef, algoritma, CostMetric, HeuristicOptions, ComparisonSessionId | SearchResult ve SearchStep kayıtları |
| GameTheory | Aynı GameScenario, derinlik sınırı ve oturum | Bir kez hazırlanmış aynı küçük oyun ağacının Minimax/Alfa-Beta sonuçları |
| Hastane seçimi — Simulation | İhtiyaçlar, uzmanlık/donanım/kapasite ve hazır ulaşım sonuçları | HospitalSelectionResult; rota hesaplamaz ve kaynak ayırmaz |
| Tahsis uygulama — Simulation | Kabul edilmiş ResourceRequest ve güncel kaynak miktarları | ResourceAllocation veya açıklanabilir başarısızlık; kapasite yeniden kontrol edilir |
| Learning | VerifiedCaseSummary kayıtları, sokak/bölge bağlantıları ve tarih aralığı | AreaStatistics, öğrenilmiş risk alanları ve RiskCluster kayıtları |
| Persistence | Okuma/kaydetme isteği ve Core verisi | Kayıt veya işlem sonucu; algoritmik karar vermez |
| UI | Kullanıcı işlemleri ve modüllerin sonuçları | Harita/iz/karşılaştırma ekranları; hesapları yeniden üretmez |

## 3. Ortak model kataloğu ve aşamalar

Yollar depo köküne göredir. Her adı verilen `.cs` ayrı hedef dosyadır. Bir modelin erken temel biçimi bulunabilir; onu kullanan P1/P2 davranışı erkenden geliştirilmez. Enumlar ilgili model klasöründe kendi adıyla tutulur.

### P0 — önce oluşturulacak ortak tipler

| Hedef dosya veya dosyalar | Sorumluluk |
|---|---|
| `src/Core/Navigation/MapPoint.cs` | Metre cinsinden koordinat |
| `src/Core/Navigation/Node.cs`, `NodeKind.cs` | Düğüm kimliği, adı, türü ve konumu |
| `src/Core/Navigation/Edge.cs` | Yönlü bağlantı, uzunluk ve serbest akış hızı |
| `src/Core/Navigation/Graph.cs` | Düğüm/kenar bütünü ve tutarlı harita girdisi |
| `src/Core/Search/HeuristicKind.cs`, `HeuristicOptions.cs` | Manhattan/Euclidean ortak veri sözleşmesi |
| `src/Core/Search/SearchRequest.cs` | Beş arama yönteminin ortak girdisi |
| `src/Core/Search/SearchResult.cs`, `RouteSegment.cs` | Sonuç, sıra korunmuş yol kesimleri, maliyet ve süreler |
| `src/Core/Search/SearchStep.cs`, `SearchEntry.cs` | OPEN/CLOSED sırası, ebeveyn ve varsa g/h/f bilgileri |
| `src/Core/Comparison/ComparisonSession.cs` | Aynı girdiyi kullanan karşılaştırmayı gruplama |
| `src/Core/Patients/VitalSigns.cs`, `SymptomObservation.cs` | Ölçüm, ağrı ve var/yok/bilinmiyor ayrımlı belirtiler |
| `src/Core/Knowledge/Disease.cs` | Küçük sabit hastalık kataloğu; tam ansiklopedi henüz gerekmez |
| `src/Core/Inference/Fact.cs`, `InferenceInput.cs` | Olgular ve gizli senaryodan arındırılmış girdi |
| `src/Core/Inference/DiseaseHypothesis.cs`, `InferenceResult.cs` | Çıkarım adayları ve açıklamalı sonuç |
| `src/Core/Inference/InferenceStep.cs`, `RuleCandidateInfo.cs` | Kural tetiklenme sırası, yeni olgular ve çatışma gerekçesi |
| `src/Core/Fuzzy/TriageInput.cs`, `TriageResult.cs` | Bulanık girdiler, öncelik ve açıklamalı sonuç |
| `src/Core/Fuzzy/MembershipEvaluation.cs`, `FuzzyRuleTrace.cs`, `FuzzyPoint.cs` | Üyelikler, min–max izi ve çıktı örnekleri |
| `src/Core/Hospitals/ResourceRequirement.cs`, `ResourceRequest.cs` | Kaynak miktarları ve acil/planlı talepler |
| `src/Core/GameTheory/GameScenario.cs`, `ResourceGameState.cs`, `ResourceGameMove.cs`, `GameSearchResult.cs` | Ortak oyun girdisi, durum, hamle ve ölçümler |

P0 InferenceInput, henüz uygulanmayan MedicalHistory veya PatientProfile tiplerine bağımlı yapılmaz. Yaş, VitalSigns ve `KnownHistoryFacts` yeterlidir. P1'de geçmiş kayıtları bu girdiye dönüştürülür. RouteSegment P0'da kenar bilgilerini taşır; sokak kimliği/adı P1'de tamamlanır.

### P1 — hasta akışı, sokaklar ve kalıcılık

| Hedef dosya veya dosyalar | Sorumluluk |
|---|---|
| `src/Core/Patients/Patient.cs` | Kalıcı PatientId |
| `src/Core/Patients/PatientCase.cs`, `CaseStatus.cs` | Yeni CaseId, hasta ilişkisi ve yaşam döngüsü |
| `src/Core/Patients/MedicalHistory.cs` | Hastaya bağlı geçmiş; kaynak vaka bağlantısı |
| `src/Core/Patients/PatientProfile.cs`, `PresentationVariant.cs`, `VitalRange.cs` | Yaş aralığı, tutarlı belirti demeti ve ölçüm aralıkları |
| `src/Core/Navigation/Street.cs` | İsimlendirilmiş sokak; Edge.StreetId bağlantısı |
| `src/Core/Navigation/MapPosition.cs` | Düğüm veya kenar üzerindeki araç konumu |
| `src/Core/Hospitals/Hospital.cs`, `HospitalResource.cs` | Hastane, uzmanlık, donanım ve kapasite |
| `src/Core/Hospitals/ResourceAllocation.cs` | RequestId üzerinden rezervasyon, kullanım ve serbest bırakma |
| `src/Core/Hospitals/HospitalCandidateEvaluation.cs`, `HospitalSelectionResult.cs` | Donanım/uzmanlık/yatak/ulaşım uygunluğu ve seçim gerekçesi |
| `src/Core/Simulation/Ambulance.cs` | İlk çalışan akışta tek araç durumu |
| `src/Core/Simulation/SimulationState.cs`, `SimulationEvent.cs` | Güncel durum ve basit olay günlüğü |

CaseGroundTruth, Simulation'ın özel kaydıdır; Core'un ortak çıkarım girdilerine eklenmez. Manuel vakada gizli gerçek zorunlu değildir. MedicalHistory'nin ve mevcut PatientCase'in tanıları, açık doğrulama olmadan üretici etiketinden doldurulmaz.

### P2 — onaylı gelişmiş özellikler

| Hedef dosya veya dosyalar | Sorumluluk |
|---|---|
| Mevcut `src/Core/Navigation/Edge.cs` | Trafik çarpanı ve yol kapanması alanları |
| `src/Core/Navigation/MapRegion.cs`, `RiskZone.cs` | Sabit bölge ve kaynağı belirtilen risk alanı |
| `src/Core/Learning/VerifiedCaseSummary.cs`, `AreaStatistics.cs` | Doğrulanmış veri ve sokak/bölge özeti |
| `src/Core/Learning/RiskCluster.cs`, `RiskClusterOptions.cs` | Bağlı sokak kümeleri, kanıtlar ve basit eşikler |
| `src/Core/Learning/LearningSummary.cs` | İstatistikler, risk önerileri ve kümeler |
| Mevcut `src/Core/Simulation/Ambulance.cs` ve SimulationState | 1–3 aracın atama/rota yönetimi |
| `src/Core/Knowledge/KnowledgeSource.cs` ve mevcut Disease | Kaynaklı eğitim açıklamaları, müdahale kategorileri, uzmanlık ihtiyaçları |

## 4. Korunan karar ve veri sınırları

### Arama sonuçları

SearchResult; algoritma, durum, ComparisonSessionId, başlangıç/hedef, CostMetric, toplam maliyet, mesafe, tahmini yolculuk süresi, gerçek geçen işlem süresi, genişletilen düğüm sayısı, RouteSegments ve Steps taşır. `ElapsedMilliseconds` ile `EstimatedTravelSeconds` ayrı anlamlardadır.

RouteSegment sıra, kenar ve P1'de sokak kimliği/adını korur. UI'da bir algoritmaya tıklamak kayıtlı sonucu açar. SearchStep, eylem sonrası OPEN/CLOSED görüntüsünü taşır; OPEN'ın seçim sırası kaybolmaz. BFS kuyruk, DFS yığın, UCS g, Greedy h, A* g+h düzenini açıklar. Kullanılmayan h/f alanları null olur.

Karşılaştırmada aynı graf kopyası, başlangıç/hedef, maliyet ölçütü ve sabit komşu sırası kullanılır. Hazırlama, UI çizimi ve SQLite yazımı işlem süresine katılmaz; iz toplama ayarı karşılaştırılan yöntemlerde aynıdır.

### Kaynak oyunu

MAX acil talepleri, MIN planlı operasyon taleplerini temsil eder. Ortak fayda acil net puanı ile planlı net puanın farkıdır; diğer oyuncunun faydası bunun negatifidir. Oyun değerlendirme puanı, Learning için ödül mekanizması değildir.

ResourceRequest; talep sahibi, isteğe bağlı CaseId, ihtiyaç miktarları, yarar ve erteleme cezasını taşır. Planlı talep için PatientCase zorunlu değildir. Gerçek ResourceAllocation, RequestId üzerinden bağlanır.

GameSearchResult; aynı GameTreeId ve ComparisonSessionId, algoritma, derinlik sınırı/ulaşılan derinlik, en iyi hamle, fayda, ziyaret/genişletme/yaprak/budanan düğüm sayıları, süre ve durum taşır. İki yöntem aynı küçük, bir kez hazırlanmış, derinliği sınırlı ağaçta çalışır. Budanan sayısı kesme sayısı değildir; derinlik sınırının dışındaki düğümler budanmış sayılmaz.

Ziyaret tasarruf yüzdesi, Minimax ve Alfa-Beta'nın ziyaret sayaçları arasındaki farkın Minimax sayısına oranıdır. Payda sıfırsa null olur. Bu değer işlem süresi kazancı değildir; yarıda kalan arama tamamlanmış sonuçla eşdeğer karşılaştırılmaz.

### Çıkarım ve bulanık açıklama

InferenceResult başlangıç/son olguları, adayları ve sıralı InferenceStep listesini içerir. Adım; aday kurallar, seçilen kural, kullanılan olgular, yeni olgular ve çatışma gerekçesini taşır. İlk seçim politikası yüksek öncelik, eşitlikte sabit RuleId sırasıdır. Olgu çelişkileri sessizce üzerine yazılmaz.

TriageResult üyelik sonuçları, tetiklenen kurallar, min ile kırpılmış çıktılar, max ile birleşim, Centroid pay/payda/sonuç ve önceliği taşır. AND için min, kullanılıyorsa OR için max uygulanacak sözleşmedir. Eşit aralıklı örneklerde Centroid payı x ile üyelik çarpımlarının toplamı, paydası üyeliklerin toplamıdır. Sıfır paydada puan null olur. Bu dosya hesaplama uygulaması içermez.

VitalSigns ağrı puanını (0–10 veya null) ve belirtileri içerir. Bilinmeyen belirti yok kabul edilmez. PatientProfile, yaşa uygun tutarlı PresentationVariant seçimine veri sağlar; her belirti bağımsız rastgele seçilmez.

### P2 risk kümeleri

İlk benzerlik ölçütü aynı doğrulanmış DiseaseId'dir. RiskCluster; ClusterId, DiseaseId, StreetIds, tekil EvidenceCaseIds, FromUtc, ToUtc ve CalculatedAtUtc taşır. Vaka sayısı tekil kanıtlardan türetilir. RiskClusterOptions yalnız asgari doğrulanmış vaka/sokak ve asgari sokak sayısı eşiklerini taşır.

Küme sokakları aynı pencerede koşulları sağlamalı ve ortak kavşaklarla bağlı olmalıdır. Koşulları sağlamayan ara sokak atlanarak bağlantı kurulmaz. Geçici kapanma fiziksel sokak komşuluğunu değiştirmez. Yeni çokgen keşfi gerekmez; üye sokaklar birlikte vurgulanır.

Kullanıcı RiskZone kayıtları ile öğrenilmiş alanlar kaynak etiketiyle ayrılır. Öğrenme kullanıcı alanını değiştirmez. Yetersiz veri düşük risk değildir; kayıt sıklığı toplumdaki hastalık olasılığı değildir. RL, politika ve ödül kayıtları yoktur.

## 5. Vaka yaşam döngüsü — P1

Bu durumlar ve geçişler öğrencilerin uygulayacağı sözleşmedir; bir workflow motoru gerektirmez.

| Geçiş | Koşul ve etki |
|---|---|
| Yeni vaka → Created | PatientId mevcut/yeni; yeni CaseId ve geçerli gözlemler |
| Created → AmbulanceAssigned | Uygun araç ve erişilebilir rota; çelişkili görev yok |
| AmbulanceAssigned → PatientReached | Araç olay konumuna ulaşmış |
| PatientReached → HospitalSelected | Ön triyaj ihtiyaçlarına uygun hastane seçilmiş |
| HospitalSelected → ResourcesReserved | Gerekli bütün kaynaklar birlikte rezerve edilmiş |
| ResourcesReserved → InTransport | Hasta, araç, hedef, rezervasyon ve rota tutarlı |
| InTransport → HospitalReached | Seçilen hastaneye ulaşılmış; rezervasyon kullanıma alınır; araç taşıma görevinden ayrılır |
| HospitalReached → MedicallyEvaluated | Hastanedeki değerlendirme kaydedilmiş |
| MedicallyEvaluated → InterventionInProgress | Senaryonun eğitim müdahale kategorisi ve kaynakları belirlenmiş |
| InterventionInProgress → InterventionCompleted | Eğitim senaryosunun müdahale aşaması tamamlanmış |
| InterventionCompleted → Discharged | Kapanış/geçmiş kaydı ve kaynakların serbest bırakılması tamamlanmış |

Hastane öncesi triyaj, hastanedeki MedicallyEvaluated aşaması değildir. Uygun araç/hastane bulunamaması veya başarısız rezervasyon mevcut durumu korur ve gerekçe döndürür. Kısmi rezervasyon bırakılmaz. P2 yol kapanmasında araç konumu korunur; rota aynı taşıma aşamasında yenilenir veya beklenir. Taburcu, tanıyı otomatik doğrulamaz. Yeniden çağrılan hasta aynı PatientId ve yeni CaseId alır.

## 6. Statik veri, kalıcılık ve geçmiş

- JSON: statik şehir/sokak verileri, başlangıç hastaneleri, profiller, hastalık kataloğu, kurallar ve üyelik tanımları. Modüle özel şemalar ilgili modülün sorumluluğundadır.
- SQLite (P1): hasta, vaka, geçmiş, ölçümler, doğrulanmış sonuçlar ve saklanması istenen çalışma/karşılaştırma kayıtları.
- Aynı canlı veri JSON ve SQLite'ta bağımsız güncellenen iki kaynak haline getirilmez.
- Graf sürüm zinciri tutulmaz. Karşılaştırma için alınmış tek görüntü, tekrar açılması gerekiyorsa JSON olarak saklanabilir.
- SimulationEvent basit günlüktür; olaylardan tüm sistemi yeniden kurma veya tam deterministik devam etme altyapısı yoktur.
- Kaynak URL'leri bibliyografik bilgidir; uygulama çevrimiçi bağlantıya ihtiyaç duymaz.

## 7. P0-01 Navigation uygulama rehberi

Bu bölüm altı ana tipin sorumluluğunu ve kabul beklentisini verir. Öğrenciler sınıfları ve testleri kendileri yazacaktır. Algoritma, hazır C# sınıfı veya test kaynak kodu verilmez.

Altı ana tip: MapPoint, Node, Edge, Graph, HeuristicKind, HeuristicOptions. Node'un önceden onaylanan Kind alanı için küçük destek enum'u NodeKind de Node ile birlikte tanımlanır; ayrı özellik veya model ailesi değildir.

### 7.1 MapPoint

**Dosya:** `src/Core/Navigation/MapPoint.cs`

**Sorumluluk:** UI'dan bağımsız, metre cinsinden şehir koordinatı.

| Alan | C# türü | Koşul |
|---|---|---|
| XMetres | double | Sonlu |
| YMetres | double | Sonlu |

Negatif koordinat geçerlidir. Koordinatın başlangıç noktası keyfî olabilir. NaN ve pozitif/negatif sonsuz reddedilir. WPF Point, piksel ve zoom bilgisi bu modelde bulunmaz.

**Kabul:** NAV-01 normal ve negatif koordinatı kabul; NAV-02 NaN/sonsuz koordinatı reddetme. Sonraki UI entegrasyonunda zoom değişiminin bu değerleri değiştirmediği doğrulanır.

### 7.2 Node

**Dosya:** `src/Core/Navigation/Node.cs`

**Sorumluluk:** Kavşak veya bir erişim noktasını kimlik ve konumuyla tanımlamak.

| Alan | C# türü | Koşul |
|---|---|---|
| NodeId | Guid | Guid.Empty olamaz |
| Name | string | Null, boş veya yalnız boşluk olamaz |
| Kind | NodeKind | Tanımlı enum değeri |
| Position | MapPoint | Bulunmalı ve geçerli olmalı |

`src/Core/Navigation/NodeKind.cs` destek enum'u: Intersection, HospitalEntrance, AmbulanceStation. Bu alan hastane veya ambulans yönetimini P0'a taşımaz; yalnız noktanın türünü belirtir.

Ad benzersiz olmak zorunda değildir; kimlik graf içinde benzersizdir. Node tek başına graf içi benzersizliği denetleyemez.

**Kabul:** NAV-03 boş kimlik/ad, eksik konum ve tanımsız tür reddedilir. NAV-04 aynı ada fakat farklı kimliğe sahip iki düğüm kabul edilir.

### 7.3 Edge

**Dosya:** `src/Core/Navigation/Edge.cs`

**Sorumluluk:** Tek yönlü yol bağlantısının fiziksel mesafe ve hız verisini taşımak.

| Alan | C# türü | Koşul |
|---|---|---|
| EdgeId | Guid | Boş olamaz |
| FromNodeId | Guid | Boş olamaz |
| ToNodeId | Guid | Boş olamaz; başlangıçtan farklı |
| LengthMetres | double | Sonlu ve pozitif |
| FreeFlowSpeedMetresPerSecond | double | Sonlu ve pozitif |

Bu şehir modelinde aynı düğüme dönen tek kenar kullanılmaz; birden çok düğümden geçen döngüler geçerlidir. A→B, otomatik B→A oluşturmaz. Farklı EdgeId'ler aynı uçlar arasında paralel yolları temsil edebilir. Uçların Graph'ta bulunması Graph bağlamında doğrulanır.

Serbest akış süresi uzunluk/hız ilişkisinden türetilir; ikinci bağımsız süre alanı güncellenmez. Türetilen sürenin de sonlu kalması gerekir.

**Kabul:** NAV-05 boş kimlik, aynı başlangıç/bitiş, sıfır/negatif/NaN/sonsuz uzunluk veya hız reddedilir. NAV-06 yalnız A→B verisi B→A varmış gibi yorumlanmaz. NAV-07 farklı kimlikli paralel yollar kabul edilir.

StreetId P1'de, trafik/kapanma alanları P2'de tamamlanır. İlk görev Street, RiskZone veya hasta modeli gerektirmez.

### 7.4 Graph

**Dosya:** `src/Core/Navigation/Graph.cs`

**Sorumluluk:** Kimlikleri ve referansları tutarlı düğüm/kenar bütünü sağlamak.

| Alan | C# türü | Koşul |
|---|---|---|
| GraphId | Guid | Boş olamaz |
| Nodes | IReadOnlyDictionary<Guid, Node> | Null olamaz; anahtarlar NodeId ile aynı |
| Edges | IReadOnlyDictionary<Guid, Edge> | Null olamaz; anahtarlar EdgeId ile aynı |

Doğrulamalar:

- Aynı kimlik eklenirken önceki kayıt sessizce üzerine yazılmaz. JSON/liste girdisindeki tekrar, dictionary oluşturulmadan veya yeni kayıt eklenirken yakalanır; önceden üzerine yazılmış bir dictionary kaybolan eski girdiyi sonradan gösteremez.
- Her Edge'in iki ucu Nodes içinde bulunur.
- Koleksiyonlarda null nesne bulunmaz; bütün alt modeller geçerlidir.
- Yol uzunluğu, uçlarının kuş uçuşu uzaklığından küçük olamaz. Kayan nokta toleransı ekipçe tek ve tutarlı biçimde uygulanır.
- Grafın bütünü bağlı olmak zorunda değildir. Birden çok bileşen ve izole düğüm geçerlidir.
- Boş koleksiyon model düzeyinde taşınabilir; başlangıç/hedef isteyen SearchRequest, olmayan düğümlerle çalışamaz.
- Bir karşılaştırmada kullanılan görüntü daha sonra değişmemelidir. Kalıcı GraphVersion zinciri eklenmez.

IReadOnlyDictionary veya record kullanmak iç nesneleri kendiliğinden değişmez yapmaz. Tam değişmez iç değerler güvenle paylaşılabilir; değişebilir nesneler kullanılıyorsa karşılaştırma kopyası bunların değişikliklerinden de yalıtılır. Kopyalama koordinasyon işi Environment/Simulation sınırında ele alınır; Graph'a arama algoritması konmaz.

**Model kabulü:** NAV-08 eksik uç, anahtar/kimlik uyumsuzluğu ve yinelenen kimlik reddedilir. NAV-09 kopuk graf kabul edilir. NAV-10 uzunluğu geometrik uzaklıktan kısa kenar reddedilir.

**P0-02 koordinasyon entegrasyonu kabulü:** NAV-11 canlı grafın koleksiyonu veya iç nesnesi değiştirildiğinde önceki karşılaştırma görüntüsü değişmez. Bu davranış P0-01 için yeni bir kopyalama altyapısı geliştirme şartı değildir.

### 7.5 HeuristicKind

**Dosya:** `src/Core/Search/HeuristicKind.cs`

**Sorumluluk:** Manhattan veya Euclidean seçimini taşımak; hesaplama yapmamak.

Yalnız iki tanımlı değer kullanılır: Manhattan, Euclidean. Dışarıdan gelen tanımsız sayısal enum değeri geçersizdir. BFS, DFS ve UCS bu seçimi kullanmaz.

**Kabul:** NAV-12 iki geçerli seçim kabul edilir; tanımsız enum değeri reddedilir.

### 7.6 HeuristicOptions

**Dosya:** `src/Core/Search/HeuristicOptions.cs`

**Sorumluluk:** A* ve Greedy'nin ortak sezgisel ayarlarını taşımak.

| Alan | C# türü | Tek başına doğrulama |
|---|---|---|
| Kind | HeuristicKind | Tanımlı değer |
| MaximumSpeedMetresPerSecond | double? | Verilmişse sonlu ve pozitif |

CostMetric burada tekrar tutulmaz; P0-02'de SearchRequest.CostMetric esas alınır. Tek başına seçenek nesnesi, graf hızlarını veya istenen maliyeti bilmez.

SearchRequest ve Graph birlikte bulunduğunda doğrulanacak koşullar:

- Mesafe maliyetinde sezgisel metre üretir; hız üst sınırı zorunlu değildir.
- Süre maliyetinde hız üst sınırı zorunlu, sonlu, pozitif ve ilgili bütün yol hızlarına üst sınır olmalıdır. Sezgisel uzaklık bu hıza göre saniye anlamına dönüştürülür.
- A* için g ve h aynı birimdedir; Greedy aynı h sözleşmesini kullanır.
- Euclidean için Graph'ın geometrik uzunluk koşulu sağlanır.
- Manhattan için her yol uzunluğu, uçları arasındaki L1 uzaklığından küçük olmamalıdır. Eksenlere paralel yollar bunun basit örneğidir. Her çapraz kenar otomatik geçersiz değildir; önemli olan alt sınır koşuludur.
- Geçersiz seçim sessizce başka sezgisele çevrilmez; gerekçe gösterilir ve uygun ayar istenir.
- Bileşik maliyet ayrıca kullanılırsa metre/saniye ile boyutsuz puan doğrudan toplanmaz; aynı birimde alt sınır tanımlanmadan sezgisel uyumlu sayılmaz. Bu görev yeni bileşik maliyet tasarlamaz.

**İlk görev kabulü:** NAV-13 verilmiş sıfır/negatif/NaN/sonsuz hız reddedilir; hız yokken geçerli seçenek nesnesi oluşturulabilir.

**Sonraki Search bağlamı kabulü:** NAV-14 süre maliyetinde eksik hız reddedilir. NAV-15 graf hızı 8 m/s iken 5 m/s üst sınırı reddedilir. NAV-16 aynı karşılaştırmada A*/Greedy aynı ayarları alır; hedefte h sıfır, değerler sonlu ve negatif olmayan olmalıdır.

### 7.7 Hesaplama sözleşmesini açıklayan örnekler

Bu beklenen değerler hazır algoritma değildir. Sayısal sezgisel hesapları `feat/informed-search` uygulaması geldiğinde sınanır; DTO'ların yazılması bu testlerin geçtiği anlamına gelmez.

| Durum | Beklenen anlam |
|---|---|
| (0,0) ile (3,4), mesafe | Euclidean 5 metre; Manhattan 7 metre |
| Aynı noktalar, 5 m/s hız üst sınırı | Aritmetik değerler 1 saniye ve 1,4 saniye; Manhattan ayrıca graf uygunluğu ister |
| İki nokta arasında 5 metrelik çapraz kenar | 7 metrelik Manhattan tahmini güvenli alt sınır kabul edilmez |
| Aynı düğümden kendisine | Her iki sezgisel sıfır |
| WPF zoom veya pencere boyutu değişmiş | Metre koordinatları ve sezgisel sonuç değişmez |

Temel kavramsal kaynak: [Berkeley CS188 — Informed Search](https://inst.eecs.berkeley.edu/~cs188/textbook/search/informed.html). Projeye özgü birim, veri ve doğrulama tercihleri yukarıda ayrıca belirtilmiştir.

### 7.8 Öğrenci uygulama sırası ve görev bitişi

1. Ortak isimleri, metre/saniye birimlerini ve kimlik kurallarını ekip içinde sabitleyin.
2. MapPoint alanlarını ve sonluluk doğrulamalarını yazın.
3. NodeKind ve Node'u ekleyin; kimlik/ad/konum doğrulamalarını tamamlayın.
4. Edge'i ekleyin; yön, pozitif uzunluk/hız ve kimlik koşullarını sınayın.
5. Graph'ı ekleyin; referans/benzersizlik/geometri kontrollerini sınayın.
6. HeuristicKind ve HeuristicOptions'ı ekleyin; yalnız nesnenin kendi koşullarını doğrulayın.
7. Core ve Solution derlemesini çalıştırın. Mevcut şablon Class1.cs'nin artık gerekip gerekmediğini öğrenciler gerçek değişiklik kapsamında değerlendirsin; bu rehber onu silmez.
8. Anlamlı model kabul testlerini ayrı test projesinde yazın. Search bağlamı, sezgisel hesapları ve karşılaştırma kopyası davranışının entegrasyon testlerini ilgili sonraki göreve bağlayın.

Görev bitişi: alan/türler anlaşılır, Core bağımsız, model düzeyi kontroller başarılı ve derleme hatasızdır. P1/P2 tipleri, harita sürüm sistemi, arama algoritmaları veya SQLite bu görevin bitiş şartı değildir.

Öğrencilerin daha sonra çalıştıracağı komutlar:

```powershell
dotnet build src/Core/SmartHospital.Core.csproj
dotnet build SmartHospital.sln
```

Test projesi Solution'a eklendikten ve derlendikten sonra:

```powershell
dotnet test SmartHospital.sln --no-build
```

Boş tests klasöründe başarılı test komutu anlamlı doğrulama değildir. Test sayısı ve kapsanan NAV senaryoları kaydedilir. Taslağın ilk hazırlanmasında bu komutlar çalıştırılmadı; sonraki gerçek build/test kontrollerinin kanıtı PROGRESS.md içinde tutulur.
