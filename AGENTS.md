# Codex çalışma talimatları

Bu depo **Smart City Hospital AI** üniversite dönem projesidir. Bu dosya ve kökteki diğer koordinasyon notları ekip içi çalışma taslaklarıdır; teslim edilecek teknik rapor değildir.

## Önce okunacak kaynaklar

- [PROJECT_PLAN.md](PROJECT_PLAN.md): kesinleşmiş 21 özellik, P0/P1/P2 ve teknik standartlar.
- [ARCHITECTURE.md](ARCHITECTURE.md): ortak Core modelleri, bağımlılıklar, veri sözleşmeleri ve Navigation uygulama rehberi.
- [TASKS.md](TASKS.md): gerçek ekip branch'leri, görev sırası ve kabul koşulları.
- [PROGRESS.md](PROGRESS.md): tamamlanmış, bekleyen ve doğrulanmış işler.
- [CONSTRAINTS.md](CONSTRAINTS.md): veri, Git, akademik dürüstlük ve test kuralları.

Kullanıcının daha sonraki açık talimatı bu notların önündedir. Onaylanmış kapsamı yeniden tasarlama; yeni özellik veya mimari ekleme. Notlar arasında uyuşmazlık varsa mevcut dosyaları koru, farkı belirt ve son açık kullanıcı kararını esas al.

## Mevcut çalışma modu

- Öğrencilerin uygulayabileceği görev, veri modeli, doğrulama ve kabul testi rehberi hazırla; mevcut öğrenci kodunu ve sonuçlarını inceleyebilirsin.
- Kullanıcı bu sınırı açıkça değiştirmedikçe teslim edilecek kaynak kodunu, algoritma uygulamalarını veya öğrenci teknik raporunu üretme. Test planı ile çalıştırılabilir test kodunu birbirine karıştırma.
- Açıkça istenen belge düzenlemelerini ve gerekli salt okunur kontrolleri kapsam içinde tamamla. Her rutin adım için yeni onay akışı oluşturma.
- Gerçekte çalıştırmadığın build/test/fetch işlemini yapılmış gibi bildirme. Kaynak, deney, çıktı veya başarı kanıtı uydurma.
- Mevcut görevde kaynak, XAML, proje dosyası, paket, veritabanı şeması ve README değişikliği yoktur. Yalnızca istenen koordinasyon dosyaları ve rehber hazırlanır.

## Depo ve dosya güvenliği

- Hedef depo `aknycL44/Yapay-ZEKA-DEV-REPOSU`, entegrasyon branch'i `dev`'dir. İşe çalışma dizini, branch, origin ve `git status` kontrolüyle başla.
- İzlenen/izlenmeyen dosyaları ve staging değişikliklerini koru. Mevcut dosyayı okumadan üzerine yazma; kullanıcının değişikliklerini silme veya geri alma.
- Senkronizasyon yalnızca görev gerektiriyorsa yapılır. Önce uzak/yerel farkı ve çakışma riskini incele; dosya kaybıyla çakışma çözme. Ayrıntılar CONSTRAINTS.md içindedir.
- Kullanıcı açıkça istemedikçe commit, push, otomatik staging veya gizli stash yapma.
- README'yi açık bir düzenleme isteği olmadan değiştirme. Var olmayan branch'i veya atanmadığı bilinmeyen ekip sorumlusunu gerçekmiş gibi yazma.

## Teknik sınırlar

- C#, .NET 10, WPF/XAML, SQLite, statik JSON ve yerel/çevrimdışı modüler monolit korunur. Ortak kütüphaneler `net10.0`, UI `net10.0-windows` hedefler.
- Core başka projeye bağımlı değildir. Ortak veri sözleşmeleri Core'da; algoritmalar ilgili modüllerde; UI tipleri UI'da; SQL ve veri erişimi Persistence'ta kalır.
- Simulation gerekli Core arayüzleriyle koordinasyon yapar; UI uygulamaları bağlar. Yeni proje bağımlılığı, servis katmanı veya gereksiz NuGet paketi ekleme.
- P0 sabit örneklerle çalışabilmelidir. P1 hasta yaşam döngüsü/kalıcılık ve P2 davranışlarını ilk Navigation görevine taşıma.
- Hastane seçimi, navigasyon, oyun önerisi ve gerçek kaynak tahsisini ayrı tut. Gizli hasta senaryosu çıkarım girdisine sızmaz; Learning yalnızca doğrulanmış geçmiş kayıtları alır.
- Kalıcı graf sürüm zinciri, olaylardan tam yeniden oynatma, pekiştirmeli öğrenme ve karmaşık politika yönetimi ekleme.

## İlk uygulama görevi ve doğrulama

- Öğrencilerin ilk P0 görevi TASKS.md içindeki **P0-01**'dir: MapPoint, Node, Edge, Graph, HeuristicKind ve HeuristicOptions veri sözleşmeleri.
- İlk dört model `src/Core/Navigation/`, sezgisel tipler `src/Core/Search/` altında planlanır. Rehber ARCHITECTURE.md içindedir; bu dosya model veya algoritma kodu değildir.
- Öğrenciler kaynakları uyguladıktan sonra Core ve Solution build sonuçları kontrol edilir; test projesi eklendiğinde ilgili kabul testleri çalıştırılır.
- Boş tests klasörü veya sıfır test çalıştıran komut, test başarısı değildir. Planlanan, uygulanan, derlenen ve test edilen işi ayrı raporla.
- İş sonunda değişen dosyaları, doğrulama sonuçlarını ve varsa kalan engeli açıkça belirt. PROGRESS.md'yi yalnızca eldeki kanıt ve yetkilendirilen değişiklik kapsamında güncelle.
