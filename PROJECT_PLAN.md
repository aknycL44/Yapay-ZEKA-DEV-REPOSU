# Smart City Hospital AI — Proje Planı

Durum: ekip içi çalışma taslağı. Bu dosya onaylanmış kapsamı kaydeder; teslim edilecek teknik rapor değildir. Kaynak kodu veya algoritma uygulaması içermez.

Bu plan, kesinleştirilmiş 21 özellik ile bunlara ilişkin onaylı son düzenlemeleri esas alır. Uygulama sırası [TASKS.md](TASKS.md), model ve sözleşmeler [ARCHITECTURE.md](ARCHITECTURE.md), gerçekleşen çalışmalar [PROGRESS.md](PROGRESS.md), çalışma kuralları [CONSTRAINTS.md](CONSTRAINTS.md) içinde tutulur.

## Proje standartları

| Konu | Onaylanan karar |
|---|---|
| Proje adı | Smart City Hospital AI |
| Ekip | 10 kişilik üniversite dönem projesi ekibi |
| Programlama dili | C# |
| Framework | .NET 10 |
| Kaynak projeleri | Dokuz Class Library: Core, Simulation, Environment, Search, GameTheory, ExpertSystem, Fuzzy, Persistence, Learning |
| Arayüz projesi | UI — WPF / XAML, `net10.0-windows` |
| Kütüphane hedefi | `net10.0` |
| SDK seçimi | Mevcut `global.json`: `10.0.203`, `rollForward: latestFeature` |
| Veritabanı | SQLite; uygulama P1 aşamasında |
| Statik veri | JSON |
| Mimari | Modüler monolit |
| Çalışma biçimi | Yerel ve çevrimdışı |
| Harita | GTA tarzı, üstten görünüşlü iki boyutlu şehir haritası |
| Repository | `aknycL44/Yapay-ZEKA-DEV-REPOSU` |
| Entegrasyon branch'i | `dev` |
| Çözüm | `SmartHospital.sln` |

Başlangıç ölçeği: **40–60 graf düğümü, 25–35 isimlendirilmiş sokak, 3 hastane, 1–3 ambulans ve 6–8 hasta profili**. P0/P1 ilk çalışan akışı tek ambulansla kurulabilir; çoklu araç davranışı P2'de tamamlanır.

## Kesinleşmiş 21 özellik

P0 ve P1 geliştirme önceliğidir. P2 de onaylanmış kapsamın parçasıdır; gerekli bağlantılar tasarımda düşünülür, davranışları gereksiz yere erken geliştirilmez.

| No. | Öncelik | Özellik | Başlıca modüller |
|---|---|---|---|
| 1 | P0 | PEAS ve ortam karakterizasyonu | Core sözleşmeleri, Simulation, Environment; öğrencilerin açıklaması |
| 2 | P0 | BFS, DFS, UCS, Greedy Best-First Search ve A* algoritmaları | Search |
| 3 | P0 | OPEN/CLOSED listeleri ve algoritmaların performans karşılaştırması | Search, Simulation, UI |
| 4 | P0 | Minimax ve Alfa-Beta budama | GameTheory |
| 5 | P0 | IF-THEN kuralları ve mantıksal çıkarım | ExpertSystem |
| 6 | P0 | Mamdani bulanık mantık ve Centroid yöntemi | Fuzzy |
| 7 | P0 | Karar açıklama mekanizması | Search, GameTheory, ExpertSystem, Fuzzy, UI |
| 8 | P0 | Çalışan C# grafiksel arayüzü | UI, Simulation |
| 9 | P1 | İsimlendirilmiş sokaklar | Environment, Search, UI |
| 10 | P1 | Algoritmaya tıklayarak ayrıntılı rota ve kullanılan sokakların incelenmesi | UI, Search |
| 11 | P1 | Donanım, uzmanlık, yatak kapasitesi ve ulaşım süresine göre hastane seçimi | Simulation, Search |
| 12 | P1 | Manuel ve rastgele hasta üretimi | Simulation, UI |
| 13 | P1 | Yaşa uygun, birbiriyle tutarlı hasta profilleri | Simulation |
| 14 | P1 | Kalıcı hasta ID ve sağlık geçmişi | Persistence, Simulation |
| 15 | P1 | Eski hastayı tekrar çağırma ve yeni vaka oluşturma | Persistence, Simulation, UI |
| 16 | P1 | SQLite veritabanı | Persistence |
| 17 | P2 | Dinamik trafik ve yol kapanması | Environment, Simulation, Search, UI |
| 18 | P2 | Haritada risk alanı boyama | UI, Environment |
| 19 | P2 | Geçmiş doğrulanmış vakalardan bölgesel istatistikler çıkaran öğrenen ajan | Learning, Persistence, Environment, UI |
| 20 | P2 | Çoklu ambulans yönetimi | Simulation, Search, UI |
| 21 | P2 | Genişletilebilir hastalık ve eğitim amaçlı tedavi ansiklopedisi | Knowledge verisi, Persistence, ExpertSystem, UI |

Tablodaki “Knowledge verisi” ayrı bir proje değildir; ortak hastalık verisi Core modelleri ve statik JSON üzerinden kullanılır. `feat/knowledge-base` branch'i mevcut ilgili ekip çalışma dalıdır.

## Kapsamın uygulanma sınırları

- Core yalnızca ortak veri modelleri, enumlar ve gereken modül sözleşmelerini taşır; başka bir kaynak projeye bağımlı olmaz.
- P0, sabit örnekler ve küçük başlangıç kataloglarıyla tamamlanabilir. Kalıcı hasta deposu, profil üreticisi, tam hastane yaşam döngüsü ve SQLite P0 ön koşulu değildir.
- Temel Disease tipi P0 çıkarımına destek verir; eğitim açıklamaları ve genişletilebilir ansiklopedi davranışı P2'de tamamlanır.
- RouteSegment, SearchResult'ın P0 sözleşmesinde temel kesim bilgisiyle yer alabilir; isimlendirilmiş sokak bilgisi P1'de tamamlanır.
- Hasta kimliği kalıcıdır. Her başvurunun ayrı vaka kimliği vardır. Önceki vaka ve sağlık geçmişi korunur.
- Üreticinin bildiği gizli gerçek hastalık, ExpertSystem girdisine verilmez. P0 girdisi ertelenmiş MedicalHistory veya PatientProfile tiplerine zorunlu bağımlılık kurmaz.
- Hastane seçimi, navigasyon ve kaynak tahsisi ayrı karar süreçleridir. Öneri sonucu kendi başına gerçek rezervasyon oluşturmaz.
- Hasta, ölçümler, ağrı ve belirtiler yaşa uygun ve birlikte tutarlı üretim varyantlarından yararlanır; bu üretici P1'de geliştirilir.
- Arama karşılaştırmasında tek sabit graf kopyası; Minimax/Alfa-Beta karşılaştırmasında tek ortak, derinliği sınırlı oyun ağacı kullanılır. Kalıcı harita sürüm zinciri gerekmez.
- Sonuçlar gerçek algoritma süresini, ilgili sayaçları ve açıklama kayıtlarını taşır. Algoritma süresi ile ambulansın tahmini yolculuk süresi ayrıdır.
- A* ve Greedy için Manhattan/kuş uçuşu seçimi ortak veri sözleşmesidir. Koordinat, sezgisel değer ve maliyet birimleri uyumlu olmalıdır.
- Kullanıcı tarafından çizilen risk alanları ile öğrenilmiş alanlar ayrı kaynak etiketi taşır.
- P2 öğrenmesi doğrulanmış vakaların sokak/bölge istatistiklerine dayanır. Onaylanan son genişleme, birbirine bağlı sokaklardaki benzer doğrulanmış vakalar için basit risk kümelerini destekler. İlk benzerlik ölçütü aynı doğrulanmış hastalık kodudur.
- Risk kümeleri için üye sokakları vurgulamak yeterlidir; otomatik yeni çokgen üretme altyapısı gerekmez.
- Kaynak çatışması, acil talepler ile planlı operasyon taleplerini iki oyunculu sıfır toplamlı oyun olarak ele alır; ayrı bir ameliyathane takvim sistemi kurulmaz.
- Simülasyon olayları basit bir günlüktür. Tam olay yeniden oynatma veya bütün sistemi olaylardan yeniden kurma altyapısı kapsamda değildir.

## Eklenmeyecek çalışmalar

Pekiştirmeli öğrenme, ödül/politika yönetimi, genel amaçlı eklenti altyapısı, dağıtık servisler, çevrimiçi çalışma bağımlılığı, kapsam dışı analiz/raporlama özellikleri ve görsel kural editörü bu planın parçası değildir. Önceki tartışmalarda geçen ek performans raporu veya dönemsel trend modelleri, kesinleşmiş kapsamda yer almaz.

Bu dosyalar ekip koordinasyonu içindir. Teslim edilecek kaynak kodunu, algoritmaları, deney yorumlarını ve teknik raporu öğrenciler kendi çalışmalarıyla hazırlamalıdır.
