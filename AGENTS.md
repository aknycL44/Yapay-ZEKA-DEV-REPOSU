# Codex çalışma talimatları

Bu depo **Smart City Hospital AI** üniversite dönem projesidir. Bu dosya ve kökteki diğer beş yönetim dosyası kalıcı proje referanslarıdır; teslim edilecek teknik rapor değildir.

## Önce okunacak kaynaklar

- [PROJECT_PLAN.md](PROJECT_PLAN.md): kesinleşmiş 21 özellik, P0/P1/P2 ve teknik standartlar.
- [ARCHITECTURE.md](ARCHITECTURE.md): ortak Core modelleri, bağımlılıklar, veri sözleşmeleri ve Navigation uygulama rehberi.
- [TASKS.md](TASKS.md): gerçek ekip branch'leri, görev sırası ve kabul koşulları.
- [PROGRESS.md](PROGRESS.md): tamamlanmış, bekleyen ve doğrulanmış işler.
- [CONSTRAINTS.md](CONSTRAINTS.md): veri, Git, akademik dürüstlük ve test kuralları.

Kullanıcının daha sonraki açık talimatı bu notların önündedir. Onaylanmış kapsamı yeniden tasarlama; yeni özellik veya mimari ekleme. Notlar arasında uyuşmazlık varsa mevcut dosyaları koru, farkı belirt ve son açık kullanıcı kararını esas al.

## Her oturumda devam etme

- Önce bu altı yönetim dosyasını oku; yalnız sohbet geçmişine dayanarak aşama belirleme.
- Git durumunu, aktif branch'i ve gerektiğinde uzak dev durumunu doğrula. Git çakışması varsa işlemi durdur, dosyaları koru ve bildir.
- PROGRESS.md içindeki son kanıtlanmış durumu TASKS.md ve mevcut öğrenci dosyalarıyla karşılaştır; kullanıcının sorumluluğu içindeki tamamlanmamış ilk adımdan devam et. Belge tarihinden sonraki commit/push durumunu Git üzerinden doğrula. Tarihli eski devam notlarını güncel görev dağılımı yerine kullanma.
- Geliştirmeyi aşama bazında toplu yönet. İlgili öğrenci modellerini birlikte incele; Core/Solution derlemelerini ve mevcut kabul kontrollerini aşama için çalıştır. Yetkilendirilmiş her küçük işlem veya model için ayrı onay isteme. Kod veya test yoksa bunu açıkça kaydet; tamamlandı sayma.
- PROGRESS.md'ye yalnız gerçekten tamamlanan işlem ve gözlenen sonuçları yaz; planı, uygulamayı, derlemeyi ve kabul testini ayrı tut.

## Mevcut çalışma modu

- Kullanıcı yalnız **Rol 1 — Proje Koordinatörü ve Sistem Mimarı** ve **Modül 1 — Ajan Mimarisi ve PEAS Tasarımı** sorumlusudur. Bütün Core modellerini kullanıcıya yükleme. Navigation/graf uygulaması Rol 2 / `feat/environment`, Heuristic uygulaması Rol 4 / `feat/informed-search` kapsamındadır; tamamlanmış MapPoint korunur.
- Diğer branch paketlerinin dosya sahipliği ve Simulation/Persistence/Learning dağılım önerisi TASKS.md'dedir. Öneriyi kesin kişi ataması sayma. Kullanıcının önceliği PEAS/ajan açıklaması, sözleşme incelemesi ve ekip koordinasyonudur; diğer rollerin teslim kaynaklarını geliştirme.
- Öğrencilerin uygulayabileceği görev, veri modeli, doğrulama ve kabul testi rehberi hazırla; mevcut öğrenci kodunu ve sonuçlarını inceleyebilirsin.
- Kullanıcı bu sınırı açıkça değiştirmedikçe teslim edilecek kaynak kodunu, algoritma uygulamalarını veya öğrenci teknik raporunu üretme. Test planı ile çalıştırılabilir test kodunu birbirine karıştırma.
- Açıkça istenen belge düzenlemelerini ve gerekli salt okunur kontrolleri kapsam içinde tamamla. Her rutin adım için yeni onay akışı oluşturma.
- Gerçekte çalıştırmadığın build/test/fetch işlemini yapılmış gibi bildirme. Kaynak, deney, çıktı veya başarı kanıtı uydurma.
- Geçerli rehberlik modunda mevcut öğrenci kaynakları, XAML, proje dosyası, paket, veritabanı şeması ve README korunur. Açıkça istenen boş klasör/dosya iskeletleri oluşturulabilir; bu izin model veya algoritma uygulaması üretme yetkisi değildir. Öğrenci uygulamaları incelenir; istenen koordinasyon notları ve rehber güncellenir.

## Depo ve dosya güvenliği

- Hedef depo `aknycL44/Yapay-ZEKA-DEV-REPOSU`, entegrasyon branch'i `dev`'dir. İşe çalışma dizini, branch, origin ve `git status` kontrolüyle başla.
- İzlenen/izlenmeyen dosyaları ve staging değişikliklerini koru. Mevcut dosyayı okumadan üzerine yazma; kullanıcının değişikliklerini silme veya geri alma.
- Senkronizasyon yalnızca görev gerektiriyorsa yapılır. Önce uzak/yerel farkı ve çakışma riskini incele; dosya kaybıyla çakışma çözme. Ayrıntılar CONSTRAINTS.md içindedir.
- Kullanıcı açıkça istemedikçe commit, push, otomatik staging veya gizli stash yapma.
- Yerelde hazır dosyalar ile origin/dev üzerinde yayımlanmış dosyaları ayır. TASKS.md'deki ekip eşitleme adımları plandır; bu plan tek başına fetch, branch değiştirme, birleştirme veya push yetkisi değildir. Ekip branch'leri ve main üzerinde kendiliğinden işlem yapma.
- README'yi açık bir düzenleme isteği olmadan değiştirme. Var olmayan branch'i veya atanmadığı bilinmeyen ekip sorumlusunu gerçekmiş gibi yazma.

## Teknik sınırlar

- C#, .NET 10, WPF/XAML, SQLite, statik JSON ve yerel/çevrimdışı modüler monolit korunur. Ortak kütüphaneler `net10.0`, UI `net10.0-windows` hedefler.
- Core başka projeye bağımlı değildir. Ortak veri sözleşmeleri Core'da; algoritmalar ilgili modüllerde; UI tipleri UI'da; SQL ve veri erişimi Persistence'ta kalır.
- Simulation gerekli Core arayüzleriyle koordinasyon yapar; UI uygulamaları bağlar. Yeni proje bağımlılığı, servis katmanı veya gereksiz NuGet paketi ekleme.
- P0 sabit örneklerle çalışabilmelidir. P1 hasta yaşam döngüsü/kalıcılık ve P2 davranışlarını ilk Navigation görevine taşıma.
- Hastane seçimi, navigasyon, oyun önerisi ve gerçek kaynak tahsisini ayrı tut. Gizli hasta senaryosu çıkarım girdisine sızmaz; Learning yalnızca doğrulanmış geçmiş kayıtları alır.
- Kalıcı graf sürüm zinciri, olaylardan tam yeniden oynatma, pekiştirmeli öğrenme ve karmaşık politika yönetimi ekleme.

## İlk uygulama görevi ve doğrulama

- Öğrencilerin ilk P0 görevi TASKS.md içindeki **P0-01**'dir: MapPoint, NodeKind, Node, Edge, Graph, HeuristicKind ve HeuristicOptions veri sözleşmeleri. MapPoint kabul edilmiştir; kalan modellerin uygulaması Rol 2 ve Rol 4'ündür.
- Navigation tipleri `src/Core/Navigation/`, sezgisel tipler `src/Core/Search/` altındadır. Rehber ARCHITECTURE.md içindedir; bu dosya model veya algoritma kodu değildir.
- Öğrenciler kaynakları uyguladıktan sonra Core ve Solution build sonuçları kontrol edilir; test projesi eklendiğinde ilgili kabul testleri çalıştırılır.
- Boş tests klasörü veya sıfır test çalıştıran komut, test başarısı değildir. Planlanan, uygulanan, derlenen ve test edilen işi ayrı raporla.
- İş sonunda değişen dosyaları, doğrulama sonuçlarını ve varsa kalan engeli açıkça belirt. PROGRESS.md'yi yalnızca eldeki kanıt ve yetkilendirilen değişiklik kapsamında güncelle.

## Başlangıç sonrası çalışma düzeni: ekip teslimlerini bekle

- Başlangıç altyapısı ve MapPoint yayımlanmıştır. Güncel çalışma modu yeni ekip teslimlerini beklemek, geldiğinde Rol 1 kapsamında incelemektir. Ekip adına kaynak kodu/algoritma geliştirmeye veya tamamlanmamış Core modellerini kullanıcıya yüklemeye devam etme.
- Ekip üyeleri TASKS.md'deki kendi branch'lerinde ve kendilerine ayrılan dosyalarda çalışır. Tamamlanan paketler kendi branch'lerinden hedefi `dev` olan pull request ile sunulur; `main` hedeflenmez. Her PR kapsamı, ilgili görev/kabul koşullarını, çalıştırılan komutları, gerçek test sayılarını ve kalan eksikleri belirtir.
- Yeni teslimde PR'ın güncel commit'ini, dosya sahipliğini, onaylı 21 özellik/P0–P1–P2 sınırını, ortak model/birim uyumunu ve proje bağımlılıklarını incele. Core bağımsız kalır; veri akışı yeni modül referansı gerektirmez. Core ve Solution build'lerini, teslimle ilgili gerçekten uygulanmış kabul kontrollerini doğrula.
- Uygun olmayan teslimde somut dosya, beklenen/gözlenen davranış, yeniden üretim adımı ve düzeltme gerekçesini ilgili ekip üyesine PR incelemesinde bildir. Çalışmayan testi başarılı gösterme, eksik modülü tamamlandı sayma ve öğrencinin yerine teslim kodu yazma.
- İnceleme kabulü tek başına otomatik merge yetkisi değildir. Birleştirme, ilgili görevde verilen yetkiyle ve kabul kanıtları üzerinden yapılır. Çakışma veya bağımsız çalışma kaybı riski varsa durumu bildir; zorla push/reset veya dosya silerek çözme.
- Yetkili entegrasyondan sonra Core/Solution derlemelerini ve değişiklikten etkilenen mevcut regresyon kontrollerini çalıştır. İlgili P0/P1 davranışlarının korunmasını incele; UI kabulünü gerektiğinde elle doğrula. Test projesi yoksa bunu açıkça yaz; sıfır test başarı kanıtı değildir.
- PROGRESS.md'ye yalnız gerçekleşen işlem, tarih, ilgili PR/commit, komut, sonuç, test kapsamı ve kalan işi yaz. PR açılması, incelenmesi, kabulü ve dev'e entegrasyonu ayrı durumlardır. Yeni teslim yokken yapılmamış çalışma veya varsayılan başarı kaydı oluşturma.
- Başlangıçtaki dokuz branch eşitlemesi tek seferlik açık kullanıcı talimatıdır. Sonraki bağımsız ekip çalışmalarının üzerine dev yazma; güncelleme gereğinde önce commit farkını incele. Yalnız fast-forward yetkisinde bağımsız commit içeren branch'i değiştirme.
