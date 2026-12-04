# Smart City Hospital AI — Geliştirme sınırları

Durum: kalıcı geliştirme kuralları referansı. Bu dosya teslim edilecek teknik rapor değildir; uygulama veya testlerin tamamlandığını göstermez.

Kapsam ve öncelikler [PROJECT_PLAN.md](PROJECT_PLAN.md), model sözleşmeleri [ARCHITECTURE.md](ARCHITECTURE.md), çalışma sırası [TASKS.md](TASKS.md), kanıtlanmış ilerleme [PROGRESS.md](PROGRESS.md) içindedir. Onaylanan 21 özellik korunur. Kullanıcının daha sonraki açık talimatı bu çalışma notlarının önündedir.

## 1. Çalışma ve mimari sınırı

- Proje C#, .NET 10, WPF/XAML, SQLite ve statik JSON verileriyle yerel ve çevrimdışı çalışır. Mevcut modüler monolit ve proje adları korunur.
- Core başka proje veya modüle bağımlı olmaz. Ortak modeller, enumlar, küçük girdi/çıktı kayıtları ve gereken modül arayüzleri Core'da yer alır.
- WPF kontrolleri, ViewModel'ler, `ObservableCollection`, SQLite bağlantıları, SQL ve veri erişimine özgü öznitelikler Core'a taşınmaz.
- Algoritma uygulamaları kendi modüllerinde kalır. Simulation, Core arayüzleriyle koordinasyon yapar; UI uygulamaları oluşturup bağlar. Modüller arası veri akışı yeni proje referansı gerektirmez.
- Hastane seçimi, navigasyon, oyun önerisi ve gerçek kaynak tahsisi ayrı işlemlerdir. Sonuç modelleri kendiliğinden durum veya kapasite değiştirmez.
- Yeni servis projesi, dağıtık yapı, genel amaçlı eklenti sistemi veya ihtiyaç doğmadan NuGet paketi eklenmez.
- Başlangıç ölçeği 40–60 graf düğümü, 25–35 isimlendirilmiş sokak, 3 hastane, 1–3 ambulans ve 6–8 hasta profilidir.
- P0 ortak sözleşmeleri sabit örneklerle geliştirilebilir. P1 hasta yaşam döngüsü, kalıcılık ve üretim modelleri; P2 trafik, risk, istatistiksel öğrenme, filo ve ansiklopedi davranışları gereksiz yere P0'a taşınmaz.
- P0 girdisi henüz geliştirilmeyen P1/P2 sınıflarına zorunlu bağımlılık taşımaz. Örneğin bilinen geçmiş, ilk InferenceInput içinde olgu listesi olabilir.

## 2. Kimlik, zaman ve gözlem tutarlılığı

- Hasta kimliği kalıcı `PatientId`, her başvuru ayrı `CaseId` kullanır. Eski hastayı çağırmak eski vakayı yeniden açmaz.
- Kimlikler boş olamaz. Referans verilen düğüm, vaka, araç, hastane veya kaynak ilgili bağlamda mevcut olmalıdır.
- Vaka gözlemleri vakaya; sağlık geçmişi hastaya bağlanır. Kaynak vaka belirtilen geçmiş girdisi aynı hastaya ait olmalıdır.
- Yaş, vaka tarihine göre değerlendirilir; üretim profili yaş aralığıyla uyuşmalıdır. P1 profillerindeki birlikte bulunan belirtiler ve ölçüm aralıkları tutarlı olmalıdır.
- Bilinmeyen veya ölçülmemiş değer `null`/`Unknown` ile gösterilir. Sıfır veya `Absent` bilinmeyenin yerine geçmez.
- Ağrı puanı varsa 0–10 aralığındadır. Aynı gözlemde belirti kodu tekrarlanmaz. Sayısal ölçümler sonlu olmalıdır.
- Simülasyon zamanı ile gerçek kayıt/işlem zamanı ayırt edilir. Tarih/saat alanlarının anlamı ve birimi sözleşmede belirtilir; kapanış başlangıçtan önce olamaz.
- Klinik karar eşikleri veya eğitim senaryosunun kuralları, veri modelinin genel doğrulamasıyla karıştırılmaz.

## 3. Harita, sezgisel ve karşılaştırma tutarlılığı

- Core koordinatları metre cinsindedir. WPF piksel koordinatı, yakınlaştırma ve pencere boyutu rota maliyetini veya sezgisel değeri değiştirmez.
- Kenar uçları graf içinde bulunur; uzunluk ve temel hız pozitiftir. Sayısal maliyetler ve sezgisel değerler sonlu ve negatif olmayan değerlerdir.
- `SearchRequest.CostMetric` maliyet biriminin tek doğruluk kaynağıdır. A* için `g` ve `h` aynı birimdedir; Greedy aynı sezgisel sözleşmesini tüketir.
- Süre sezgiseli için kullanılan hız üst sınırı pozitiftir ve ilgili yolların izin verilen hızlarını kapsar. Metre ile saniye veya açıklanmamış puan birbiriyle toplanmaz.
- Manhattan seçimi haritanın yol yapısıyla uyumlu olmalıdır. Çapraz kısa yollar nedeniyle fazla tahmin yapan bir yapılandırma güvenli alt sınır olarak sunulmaz. Kuş uçuşu seçimi de geometrik uzaklıkla tutarlı kenar uzunlukları gerektirir. Ayrıntılı koşullar Navigation rehberindedir.
- Karşılaştırmadaki algoritmalar aynı sabit graf kopyasını, başlangıç/hedefi, maliyet tanımını ve belirlenmiş sıralama kurallarını kullanır. Canlı graf değişikliği bu kopyayı değiştirmez.
- Salt okunur koleksiyon görünümü tek başına derin değişmezlik sağlamaz; karşılaştırma girdisi canlı nesneler üzerinden değiştirilememelidir.
- `ElapsedMilliseconds` gerçek geçen algoritma süresidir; `EstimatedTravelSeconds` yolculuk tahminidir. Harita/ağaç hazırlama, UI çizimi ve kalıcı kayıt işlemleri algoritma ölçümünden ayrılır; iz toplama ayarı karşılaştırılan yöntemlerde eşittir.
- OPEN gerçek seçim sırasını, rota ise yol kesimlerinin sırasını korur. Kullanılmayan `h/f` değerleri boş olabilir. Başarısız arama, başlangıç ve hedefin aynı olduğu başarılı sıfır maliyetli rotayla karıştırılmaz.
- Minimax ve Alfa-Beta aynı sınırlı ağacı, kök durumu, derinlik sınırını, değerlendirme ve eşitlik kurallarını kullanır. Budanan düğüm sayısı kesme sayısı değildir; derinlik sınırının ötesi budanmış sayılmaz.
- Sayaçların tanımı açıkça belirtilir. Ziyaret edilen düğüm tasarrufu süre kazancı diye sunulmaz; sıfır paydada oran boş olur. Yarıda kalan arama tamamlanan aramayla eşdeğer gösterilmez.
- Her trafik değişikliğini saklayan kalıcı harita sürüm zinciri veya bütün uygulamayı olaylardan yeniden kuran altyapı oluşturulmaz. Karşılaştırma girdisi ve basit olay günlüğü yeterlidir.

## 4. Çıkarım, bulanık değerlendirme ve gizli senaryo

- Hasta üreticisinin bildiği gerçek hastalık ve üretim varyantı Simulation'a özel kalır. ExpertSystem'e yalnızca gözlemler, yaş ve bilinen geçmişi içeren InferenceInput verilir.
- Gerçek hastalık, üretim profili/varyantı ve üretim tohumu çıkarım girdisine veya açıklama üzerinden çıkarımın okuyabileceği verilere sızmaz. Çıkarım motoru gizli senaryoyu okuyabilen veri erişimi almaz.
- Manuel oluşturulan vaka için gizli gerçek kaydı zorunlu değildir.
- Kural tetiklenme sırası, aday kurallar, yeni olgular ve çatışma çözme gerekçesi izlenebilir olmalıdır. Birden fazla hastalık hipotezi tek başına mantıksal çelişki sayılmaz; çelişen olgular sessizce üzerine yazılmaz.
- Destek puanı kendiliğinden hastalık olasılığı anlamına gelmez.
- Üyelik dereceleri 0–1 aralığındadır. Mamdani izi üyelikleri, min–max işlemlerini ve ortak çıktı noktalarını korur. Centroid paydası sıfırsa sonuç boş ve durum açıklayıcıdır; sıfır aciliyet puanı uydurulmaz.
- Sonuçların açıklaması ilgili modül tarafından üretilir. UI hesapları tekrarlayarak farklı bir karar oluşturmaz.

## 5. Kaynak ve yaşam döngüsü tutarlılığı

- ResourceRequest hem acil hem planlı operasyon talebini temsil eder. Planlı talepte CaseId zorunlu değildir; ResourceAllocation, RequestId üzerinden bağlanır.
- Kullanılabilir kapasite, toplam kapasiteden hizmet dışı ve etkin rezervasyon/kullanım miktarları çıkarılarak değerlendirilir. Bağımsız ikinci bir kullanılabilir kapasite sayacı tutarsızlığa yol açmamalıdır.
- Bir talebin bütün ihtiyaçları birlikte doğrulanır. Kapasite kontrolü ve tahsis atomik yapılır; başarısız talep kısmi rezervasyon bırakmaz. Tekrarlanan işlem kapasiteyi iki kez düşürmez.
- Hastane veya oyun önerisi rezervasyon değildir. Kabul edilen öneri uygulanırken güncel kapasite, araç uygunluğu ve gerekli rota durumu tekrar doğrulanır.
- CaseStatus geçişleri ARCHITECTURE.md içindeki yaşam döngüsüne uyar. Ön triyaj, hastanede yapılan tıbbi değerlendirme aşaması değildir.
- Başarısız/geçersiz işlem vaka durumunu veya kaynak miktarını değiştirmez; gerekçesi kaydedilebilir.
- Ambulans hastaneye ulaşıp taşıma görevini tamamladığında serbest kalabilir; hastanın bütün müdahale süresi boyunca gereksiz yere meşgul tutulmaz.
- Taburcu aşamasında gerekli kayıtlar tamamlanır ve ilgili kaynaklar bırakılır. Hasta kimliği ve geçmiş korunur. Taburcu, tanıyı otomatik olarak doğrulanmış yapmaz.

## 6. P2 öğrenme, risk ve ansiklopedi sınırı

- Learning yalnızca açıkça doğrulanmış geçmiş vakaları kullanır. Çıkarım tahmini veya üreticinin henüz açıklanmamış gerçek etiketi doğrulanmış tanı sayılmaz.
- Senaryo etiketi sonradan doğrulanmış kayda dönüşürse doğrulamanın kaynağı belirtilir. Olay konumundaki sokak/bölge kullanılır; belirsiz konum keyfî bir alana atanmaz.
- Aynı vaka aynı alan veya küme hesabında bir kez sayılır. Tarih aralığı ve örnek sayısı görünürdür; yetersiz veri düşük risk veya güvenlik kanıtı değildir.
- Vaka sıklığı, nüfustaki hastalık olasılığı gibi sunulmaz. Sokak ve bölge toplamları tekrar toplanarak tek vaka toplamı üretilmez.
- Basit risk kümesi, aynı doğrulanmış hastalık ölçütünü karşılayan ve fiziksel olarak bağlı sokakları kapsar. Geçici yol kapanması coğrafi komşuluğu değiştirmez. Kümenin dayanak vaka kimlikleri korunur.
- Kullanıcının oluşturduğu RiskZone ile öğrenilmiş alan/küme ayrıdır. Öğrenme kullanıcı alanını değiştirmez. Yeni çokgen veya karmaşık benzerlik modeli zorunlu değildir.
- Pekiştirmeli öğrenme, ödül, episode ve politika yönetimi bu kapsamda kullanılmaz.
- Disease eğitim kategorileri ve kaynakçayı destekler. İlaç/doz veya gerçek klinik müdahale protokolü üretilmez. Kaynak URL'si bibliyografik bilgidir; çevrimdışı çalışma bu bağlantının açılmasına bağlı değildir.

## 7. JSON ve SQLite

- Statik harita, başlangıç katalogları, profiller, kurallar ve üyelik tanımları JSON olarak tutulabilir. Hasta/vaka/geçmiş ve saklanan çalışma sonuçları P1'de SQLite'a yazılır.
- Aynı canlı verinin JSON ve SQLite'ta bağımsız iki güncel kopyası yönetilmez. Veri sahipliği model sözleşmesinde açıklanır.
- Kimlikler, tarihler, enumlar ve birimler için tek biçimli eşleme kullanılır. Sorgulanacak ilişkiler yalnızca serbest JSON içine gömülmez; sıralı izlerde sıra korunur.
- SQLite uygulandığında yabancı anahtar denetimi, benzersizlik, uygun alan kontrolleri ve kapasite işlemleri doğrulanır. SQL veya migration bu notlarla birlikte üretilmez.

## 8. Git ve dosya koruma

- Çalışmadan önce dizin, aktif branch, origin ve çalışma ağacı kontrol edilir. İzlenen, izlenmeyen ve staging değişiklikleri ayrı değerlendirilir.
- Mevcut veya kaydedilmemiş dosyalar silinmez ve üzerine yazılmaz. Mevcut README, kullanıcı açıkça istemedikçe değiştirilmez.
- Senkronizasyon istendiğinde fetch sonrası commit farkı ve dosya çakışmaları incelenir. Uygun durumda fast-forward tercih edilir. Çakışma dosya kaybıyla çözülmez; durum açıkça bildirilir.
- İstisnai bir Git baş/indeks eşitlemesi gerekiyorsa içerik eşitliği, yerel commit kaybı olmaması ve staging değişikliklerinin korunması önce doğrulanır. Çalışma dosyalarının korunduğu hash/diff kontrolüyle gösterilir.
- Yerel değişiklikleri ortadan kaldırmak için hard reset, clean, zorla checkout veya kontrolsüz taşıma/silme kullanılmaz. Gizli stash ya da otomatik staging yapılmaz.
- Kullanıcı açıkça istemedikçe commit veya push yapılmaz; yalnız o görevde yetkilendirilmiş ilgili dosyalar staging alanına alınır. Önceki yalnız altı Markdown dosyasını ve dev push'unu kapsayan izin tarihsel belge yayınına aittir. Güncel başlangıç kapanışı talimatı, ilgili yönetim belgeleriyle mevcut MapPoint/boş iskeletlerin dev'e yayınını ve dokuz ekip branch'inin yalnız fast-forward eşitlenmesini açıkça kapsar. Bağımsız commit veya çakışma varsa ilgili branch'e müdahale edilmez; durum bildirilir. Main değişmez, force push yapılmaz. Bu tek seferlik eşitleme, gelecekteki ekip teslimlerini incelemeden birleştirme yetkisi değildir.
- Var olmayan ekip branch'leri mevcutmuş gibi yazılmaz. Branch adları gerçek olabilir; kişi sahipliği ayrıca doğrulanmadıkça atanmış kabul edilmez.

## 9. Akademik dürüstlük ve kanıt

- Öğrenciler teslim edecekleri kaynak kodu ve algoritmaları kendileri uygulamalı ve açıklayabilmelidir. Mevcut Codex çalışma modu; rehber, veri sözleşmesi, inceleme ve doğrulama desteğidir.
- Ekip içi koordinasyon notları, öğrencilerin teslim edeceği teknik rapor yerine kullanılacak hazır bir rapor olarak üretilmez.
- Yardım ve kaynak kullanımı gerçek biçimiyle kaydedilir. Başkasının katkısı özgün öğrenci çalışması gibi gösterilmez; görülmemiş ders/AI kullanım yönergesi adına izin veya yasak uydurulmaz. Ekip dersin mevcut yönergesini uygular.
- Kaynaklar, atıflar, vaka verileri, deneyler ve test sonuçları uydurulmaz. Sentetik senaryo verisi gerçek hasta verisi diye sunulmaz.
- Bir işin tasarlanmış, dosyası oluşturulmuş, uygulanmış, derlenmiş veya test edilmiş olması ayrı durumlardır. PROGRESS.md yalnızca kanıtlanan durumu kaydeder.

## 10. Derleme ve kabul testleri

- TASKS.md ve ARCHITECTURE.md içindeki testler, öğrencilerin uygulayacağı kabul koşullarıdır. Bir test tanımı yazılmış olması testin çalıştırıldığı anlamına gelmez.
- P0 sözleşmelerinin testleri ile algoritma doğruluğu testleri ayrılır. Alan doğrulaması/iz aktarımı Core aşamasında; gerçek algoritma davranışı ilgili modül bağlandığında sınanır.
- Her uygulama aşamasında önce Core, ardından Solution derlenir. Komut, hedef, sonuç ve varsa hata/uyarı açıkça kaydedilir.
- Ayrı test projeleri eklendikten sonra ilgili testler çalıştırılır. Boş tests klasörü veya sıfır test çalıştıran başarılı komut kabul kanıtı değildir; test sayısı ve senaryolar kontrol edilir.
- UI kabul kontrolleri elle yapılabilir; otomatik test sonucu gibi sunulmaz. Performans ölçümünde girdi, ölçüm sınırı ve sayaç tanımları belirtilir.
- Belge değişikliği, kaynak kodunun yeniden derlendiği iddiasına dayanak değildir. Çalıştırılmayan komutlar plan olarak işaretlenir; önceki başarılı build güncel doğrulama gibi gösterilmez.
- Yeni değişiklik, hata veya açık risk gerektirmedikçe aynı testler tekrar tekrar çalıştırılmaz. P2 davranışları eklendiğinde ilgili P0/P1 kabul koşulları da korunmalıdır.

## 11. Dil ve yerelleştirme

- Arayüzde görülen başlıklar, düğmeler, hata ve uyarı mesajları, karar açıklamaları ve testlerin açıklama metinleri Türkçe olmalıdır. Türkçe karakterler doğru kullanılmalıdır.
- Ekip içi belgelerin açıklama metinleri ve kaynak yorumları Türkçe olmalıdır. BFS, DFS, UCS, A*, Minimax, Alfa-Beta, WPF, JSON, .NET gibi standart teknik adlar korunabilir.
- Ortak C# sınıf, yöntem, özellik, enum, namespace, dosya yolu ve JSON şema anahtarları bir çeviri gerekçesiyle tek taraflı değiştirilmez. Kullanıcıya sunulan karşılıklar ayrı gösterim metinleriyle sağlanır.
- Kaynak kodundaki yerelleştirmeyi ilgili rol sahibi yapar ve test eder; öğrencilerin algoritmalarına koordinasyon sırasında müdahale edilmez. Ham test kayıtları ve geçmiş commitler korunur.
- Yeni PR incelemelerinde kullanıcıya görünen metinlerin Türkçeliği ve ortak sözleşme uyumluluğu kontrol edilir.
- Yeni teslimlerde bu dil standardı başlangıçtan itibaren uygulanır; ayrı bir çeviri aşaması beklenmez. Grafik eksenleri, tablo sütunları, menüler ve durum göstergeleri de Türkçedir.
- C# sınıf, yöntem ve özellik adları İngilizce ve mevcut .NET adlandırma biçimine uygun kalır. Kaynak dosyaları UTF-8 kullanır; ortak sözleşmeler korunur.
- Commit ve pull request başlıkları kısa, teknik ve Türkçe; görev açıklamaları somut gereksinim, hata veya kabul koşulu odaklı olmalıdır. Geçmiş kayıtların doğruluğu ve katkı bilgileri korunur.
