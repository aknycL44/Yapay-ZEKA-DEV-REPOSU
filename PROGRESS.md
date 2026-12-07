# Smart City Hospital AI — İlerleme kaydı

Kalıcı ekip içi ilerleme referansıdır; teslim edilecek teknik rapor değildir. Tasarımın onaylanması, kaynak kodunun uygulanması veya testlerin geçmesi anlamına gelmez.

Son kayıt tarihi: **27 Kasım 2026 — Europe/Istanbul**.

**Güncel kişisel odak:** Kullanıcı yalnız Rol 1 (Proje Koordinatörü ve Sistem Mimarı) ve Modül 1 (Ajan Mimarisi ve PEAS Tasarımı) sorumlusudur. Navigation/graf uygulamaları Rol 2'ye, Heuristic uygulamaları Rol 4'e aittir. Başlangıç altyapısı yayımlandı ve dokuz ekip branch'i fast-forward eşitlendi; kanıtlar aşağıdaki **Başlangıç kapanışı ve ekip geliştirmesine geçiş** bölümündedir. Bundan sonra yeni ekip PR teslimleri beklenir; ekip adına kod geliştirilmez. Kişisel sözlü hazırlık ve ek modül kişi atamaları aşağıda açık kalan işlerdir. Eski Navigation devam kayıtları tarihsel kanıttır.

## Taslakların hazırlanmasındaki doğrulanmış başlangıç durumu

| Konu | Durum ve kanıt |
|---|---|
| Yerel depo | `Yapay-ZEKA-DEV-REPOSU` |
| Aktif branch | `dev` |
| Başlangıç HEAD | `df68b37b1f6275d45eeb96ed7c4c1748af46be09` |
| Bu belge turu öncesi çalışma ağacı | Temiz |
| Yerel origin/dev kaydı | HEAD ile aynı; bu turda fetch veya senkronizasyon yapılmadı |
| Solution | SmartHospital.sln; dokuz Class Library ve bir WPF projesi |
| Hedefler | Kütüphaneler net10.0; UI net10.0-windows |
| SDK seçimi | global.json: 10.0.203, rollForward=latestFeature |
| Mevcut Core | Standart proje ve Class1.cs; Navigation modelleri henüz yok |
| Testler | tests/.gitkeep var; test projesi veya uygulanmış kabul testi yok |
| Ekip branch'leri | GitHub salt okunur sorgusunda dokuz feat/* branch'i doğrulandı; TASKS.md listeler |

## Tamamlanan çalışmalar

- [x] Modüler Solution ve proje iskeleti oluşturuldu.
- [x] Proje referansları UI → modüller → Core yönünde kuruldu; Core başka projeye referans vermiyor.
- [x] Önceki çalışma turunda dev, origin/dev üzerindeki df68b37 commit'iyle yerel dosyalar korunarak eşitlendi.
- [x] Aynı önceki turda 10 projenin build'i 0 hata, 0 uyarıyla tamamlandı.
- [x] Kullanıcı 21 özelliği, P0/P1/P2 önceliklerini ve teknik standartları kesinleştirdi.
- [x] Revize Core sözleşmeleri, vaka geçişleri, sezgisel sözleşme ve P2 bağlı sokak risk kümesi desteği kullanıcı tarafından onaylandı.

## Önceki taslak hazırlama turu: koordinasyon dosyaları

İstenen altı Markdown taslağı hazırlandı ve belge kontrolleri tamamlandı. Navigation uygulama rehberi ARCHITECTURE.md bölüm 7 içindedir. Bu durum, Navigation kaynaklarının uygulandığı anlamına gelmez.

- [x] AGENTS.md, PROJECT_PLAN.md, ARCHITECTURE.md, TASKS.md, PROGRESS.md ve CONSTRAINTS.md taslaklarının hazırlanması ve tutarlılık kontrolü.
- [x] Yeni dosyaların dışında başlangıçtaki 31 dosyanın içeriklerinin korunmasının doğrulanması.

| Belge doğrulaması | Sonuç |
|---|---|
| Özellik listesi | 1–21 eksiksiz; P0=8, P1=8, P2=5 |
| Dosya biçimi ve yerel bağlantılar | Altı dosya geçerli UTF-8; Markdown kod blokları dengeli; kırık yerel belge bağlantısı yok |
| Tasarım incelemesi | Aşama/konum/sözleşmeler tutarlı; NAV-11 kopya davranışı P0-02 entegrasyonuna açıkça ayrıldı |
| Başlangıç dosyaları | README ve kaynaklar dâhil 31 dosyanın SHA-256 değerleri değişmedi |
| Git değişiklik kapsamı | Yalnız istenen altı yeni Markdown dosyası; izlenen dosya değişikliği ve staging yok |
| Branch ve commit | dev ve df68b37 HEAD değeri değişmedi |

Taslakların ilk hazırlanma turunda kaynak kodu, algoritma, test uygulaması veya teknik rapor yazılmadı. README değiştirilmedi. O turda commit, push, staging veya branch değişikliği yapılmadı; build/test yeniden çalıştırılmadı. Aşağıdaki yeni kontrol kaydı, önceki hazırlık çalışmasından ayrıdır.

## Yayımlama öncesi kontrol — 27 Kasım 2026

Kullanıcı altı yönetim dosyasının kontrol edilmesini, başarılı build sonrasında yalnızca bu dosyaların `docs: add project architecture and development guidelines` mesajıyla commit edilmesini ve yalnız `dev` dalının `origin/dev` üzerine push edilmesini açıkça istedi. Kaynak üretimi yetkilendirilmedi; Navigation aşamasında rehber ve öğrenci kodu incelemesi sürdürülecek.

| Kontrol | Doğrulanmış sonuç |
|---|---|
| Belgeler | Altı dosya okundu; 21 özellik ve P0=8/P1=8/P2=5 ayrımı, aşamalar, dosya yolları, UTF-8 ve yerel bağlantılar kontrol edildi |
| Commit öncesi Git kapsamı | Yalnız altı istenen Markdown dosyası izlenmiyor; kaynak/README farkı ve önceden hazırlanmış staging değişikliği yok |
| Uzak kontrol | `git ls-remote --heads origin` ile uzak dev'in df68b37 başlangıç commit'inde olduğu görüldü; diğer branch kimlikleri kontrol için kaydedildi |
| Build komutu | `dotnet build SmartHospital.sln` |
| Build sonucu | Çıkış kodu 0; 10 proje derlendi; 0 hata, 0 uyarı; MSBuild geçen süre 8,04 saniye |
| Öğrenci Navigation kodu | MapPoint, Node, Edge, Graph, HeuristicKind, HeuristicOptions ve NodeKind henüz yok; Core yalnız şablon Class1.cs içeriyor |
| Kabul testleri | Test projesi yok; NAV testleri çalıştırılmadı ve geçti sayılmadı |
| P0-01 | Rehber hazır; öğrenci uygulaması ve kod doğrulaması bekliyor |

Bu bölüm commit öncesinde tamamlanan kontrolleri kaydeder. Commit/push işleminin nihai sonucu Git geçmişi ve uzak `origin/dev` referansı üzerinden ayrıca doğrulanır. Build başarısı yalnız mevcut iskeleti doğrular; Navigation uygulamasının veya kullanıcı akışlarının tamamlandığı anlamına gelmez.

## Kalıcı referanslara geçiş — 27 Kasım 2026

- [x] Kullanıcı altı yönetim dosyasını kalıcı proje referansı olarak belirledi; AGENTS.md içine her oturumda okuma ve son kanıtlanmış adımdan devam etme akışı kaydedildi.
- [x] Önceki belge yayını doğrulandı: `a775c274f2d23143713ff0d722bbce5a0a0d4699`, `docs: add project architecture and development guidelines`; yalnız altı yönetim dosyasını ekliyor ve uzak dev üzerinde bulunuyor.
- [x] Bu oturumun başlangıcında çalışma ağacı ve staging temizdi; aktif branch dev idi. Yerel dev, origin/dev kaydı ve `git ls-remote --heads origin` sonucu a775c27 üzerinde eşitti; ileri/geri farkı 0/0 idi. Çakışma görülmedi; fetch/merge gerekmedi.
- [x] Altı belge yeniden okundu; 21 özellik, P0=8/P1=8/P2=5, Core bağımsızlığı ve Navigation görev sırası arasında engelleyici çelişki bulunmadı.
- [x] Bu oturumda `dotnet build SmartHospital.sln` yeniden çalıştırıldı: çıkış kodu 0, 10 proje, 0 hata, 0 uyarı; MSBuild geçen süre 14,94 saniye.

Bu kayıt yeni belge commit'i öncesindeki doğrulanmış durumu içerir. Yeni commit için istenen mesaj `docs: establish project architecture and development guidelines` ve hedef yalnız `origin/dev`'dir. Bu commit/push'ın nihai durumu işlem sonrasında Git geçmişi ve uzak dal ile doğrulanır; burada henüz yapılmamış işlem tamamlandı sayılmaz.

**Devam noktası: P0-01 / MapPoint.** `src/Core/Navigation/MapPoint.cs` henüz yok; diğer Navigation modelleri de uygulanmamış. Öğrenci ilk olarak ARCHITECTURE.md bölüm 7.1'e göre MapPoint'i yazacak. NAV-01 normal/sıfır/negatif koordinat kabulünü, NAV-02 her koordinat için NaN ve pozitif/negatif sonsuzun reddini sınar. Öğrenci kodu geldikten sonra inceleme, Core/Solution build ve kabul doğrulaması yapılacak; ardından NodeKind/Node'a geçilecek.

Test projesi hâlâ yok; NAV-01/02 çalıştırılmadı. Başarılı mevcut build, MapPoint uygulaması veya kabulü olarak kaydedilmedi. P0-01 bekliyor.

## P0-01 / MapPoint rehberliği — 27 Kasım 2026

- [x] Altı kalıcı referans yeniden okundu; onaylı Navigation sırası ve MapPoint sözleşmesi esas alındı.
- [x] Oturum başlangıcında aktif branch dev, çalışma ağacı temizdi. Yerel HEAD ve origin/dev kaydı `4386a7b9a160e06b52e9911b07bac8978f7fe874` değerindeydi. Bu oturumda uzak sunucu yeniden sorgulanmadı; bu bilgi canlı uzak durum iddiası değildir.
- [x] Core proje dosyası ve mevcut kaynaklar incelendi: hedef net10.0, mevcut namespace SmartHospital.Core; MapPoint.cs ve test projesi bulunmuyor.
- [x] MapPoint için öğrenci rehberi hazırlandı: `src/Core/Navigation/MapPoint.cs`, `SmartHospital.Core.Navigation` namespace'i, double türünde XMetres/YMetres, constructor'da iki parametrenin ayrı ayrı double.IsFinite ile doğrulanması ve yalnız okunabilir özellikler üzerinden değişmezlik. Hazır sınıf veya test kodu üretilmedi.

| Adım | Gerçek durum |
|---|---|
| Öğrenci MapPoint uygulaması | Bekliyor; dosya henüz yok |
| Kod incelemesi | Öğrenci uygulaması geldikten sonra yapılacak |
| NAV-01 | Sıfır, pozitif, negatif ve kesirli sonlu koordinatları kabul etme ve değerleri koruma; henüz çalıştırılmadı |
| NAV-02 | X ve Y ayrı ayrı NaN, pozitif/negatif sonsuz olduğunda reddetme; henüz çalıştırılmadı |
| Core ve Solution build | Bu rehberlik turunda çalıştırılmadı; öğrenci kodundan sonra yapılacak |
| Sonraki model | MapPoint doğrulanınca NodeKind, ardından Node; daha sonra Edge, Graph, HeuristicKind, HeuristicOptions |

Bu tur yalnız ilerleme kaydı güncellendi; kaynak kodu değiştirilmedi. Staging, commit veya push yapılmadı. Kullanıcı bunlar için ayrıca talimat verecek. P0-01 ve MapPoint tamamlandı olarak işaretlenmedi.

## P0-01 / MapPoint dosya incelemesi — 27 Kasım 2026

- [x] Kullanıcının oluşturduğu `src/Core/Navigation/MapPoint.cs` bulundu ve okundu; dosya 0 bayt. Henüz namespace, model, özellik veya constructor kodu yok.
- [x] Altı referans ve mevcut Git durumu kontrol edildi. Aktif branch dev; önceki PROGRESS.md değişikliği ile kullanıcının izlenmeyen Navigation dosyası korundu.
- [x] `dotnet build src/Core/SmartHospital.Core.csproj`: çıkış kodu 0; 0 hata, 0 uyarı; MSBuild süresi 2,93 saniye.
- [x] `dotnet build SmartHospital.sln`: çıkış kodu 0; 10 proje, 0 hata, 0 uyarı; MSBuild süresi 5,52 saniye.

| Kabul | Sonuç ve gerekçe |
|---|---|
| NAV-01 | Değerlendirilemedi; geçerli koordinatları alıp koruyan MapPoint uygulaması yok |
| NAV-02 | Değerlendirilemedi; NaN ve sonsuz değerleri reddeden doğrulama kodu yok |
| Test yürütme | Test projesi hâlâ yok; NAV testleri çalıştırılmadı |

Boş kaynak dosyası derlemeyi bozmadı; başarılı build MapPoint kabulü sayılmadı. Kullanıcıdan yazdığı kodu belirtilen dosyaya kaydetmesi istendi. **Devam noktası MapPoint kodunun incelenmesi ve NAV-01/02 doğrulamasıdır; NodeKind/Node'a henüz geçilmedi.** P0-01 tamamlanmadı. Kaynak dosyası değiştirilmedi; staging, commit ve push yapılmadı.

## P0-01 / Ayrıntılı C# rehberliği — 27 Kasım 2026

- [x] Kullanıcı MapPoint.cs dosyasının yalnız oluşturulduğunu, henüz kodlanmadığını açıkladı. Yeniden okumada dosyanın 0 bayt olduğu doğrulandı; önceki inceleme kaydı uygulama başarısı sayılmadı.
- [x] Altı kalıcı referans esas alınarak constructor, double.IsFinite, yalnız okunabilir özellikler, değişmezlik ve NAV-01/02 için örnekli öğrenci rehberi hazırlandı. Tam MapPoint sınıfı, teslim kaynak kodu veya test uygulaması üretilmedi.
- [x] Her model için amacı, modüllerle veri ilişkisini, işlem gerekçelerini ve örnek sözlü savunma sorularını ele alan rehberlik sırası belirlendi: MapPoint → NodeKind → Node → Edge → Graph → HeuristicKind → HeuristicOptions. Bu sıra onaylı görevlerin uygulama sırasıdır; yeni tasarım veya özellik eklenmedi.

**Güncel devam noktası:** Öğrenci MapPoint'i uygulayacak. Sonrasında kod incelemesi, Core/Solution derlemesi ve NAV-01/02 kabul kontrolleri değerlendirilecek. Sonuçlar doğrulanmadan NodeKind/Node uygulama aşamasına geçilmeyecek. Sonraki modellerde de amaç ve gerekçe açıklaması, öğrenci uygulaması, inceleme, derleme ve kabul adımları izlenecek.

Bu rehberlik turunda build veya test yeniden çalıştırılmadı. Önceki boş dosya build sonuçları yukarıdaki tarihsel inceleme kaydındadır; NAV-01/02 hâlâ çalıştırılmadı. Test projesi yok. Yalnız bu ilerleme kaydı güncellendi; mevcut kaynaklar ve diğer yerel değişiklikler korundu. Staging, commit ve push yapılmadı.

## P0-01 / Yeniden uygulama kontrolü — 27 Kasım 2026

Kullanıcının uygulamanın hazır olduğu bildirimi üzerine aynı oturumun ilk kontrolünde `src/Core/Navigation/MapPoint.cs` 0 bayttı. O anda çalışma alanında bin/obj/.git dışında başka MapPoint dosyası veya class/record/struct tanımı bulunmadı. Kaynaklara müdahale edilmedi; kullanıcıdan kodu bu dosyaya kaydetmesi veya farklı dosya konumunu belirtmesi istendi. Kullanıcının daha sonra kaydettiği uygulamanın sonuçları aşağıdaki kabul kaydındadır.

- `dotnet build src/Core/SmartHospital.Core.csproj`: çıkış kodu 0; 0 hata, 0 uyarı; MSBuild süresi 0,90 saniye.
- `dotnet build SmartHospital.sln`: çıkış kodu 0; 10 proje, 0 hata, 0 uyarı; MSBuild süresi 1,73 saniye.
- NAV-01 ve NAV-02: uygulama bulunmadığından değerlendirilemedi; kabul testi çalıştırılmadı. Build başarısı MapPoint doğrulaması sayılmadı.

Bu ilk kontrolde MapPoint uygulaması bekleniyordu ve NodeKind/Node aşamasına geçilmemişti. Staging, commit veya push yapılmadı.

## P0-01 / MapPoint kabulü ve NodeKind–Node devam noktası — 27 Kasım 2026

- [x] Kullanıcı MapPoint.cs uygulamasını diske kaydetti. İncelenen dosya 551 bayt; SHA-256: `292A1EE75B35B70C06F3FCB87D94B126FED1FE14596DCEC9F7C9DA61C8E2558B`. Kontrol sonunda aynı içerik doğrulandı.
- [x] Namespace, public erişim, iki get-only double özellik, constructor'da ayrı IsFinite denetimleri, parametre adını belirten ArgumentOutOfRangeException ve doğru X/Y atamaları incelendi; sözleşmeye aykırılık bulunmadı.
- [x] Yeni uygulamayla `dotnet build src/Core/SmartHospital.Core.csproj`: çıkış kodu 0, 0 hata, 0 uyarı; MSBuild 2,73 saniye.
- [x] Yeni uygulamayla `dotnet build SmartHospital.sln`: çıkış kodu 0, 10 proje, 0 hata, 0 uyarı; MSBuild 2,73 saniye.

| Gerçek çalışma zamanı kontrolü | Sonuç |
|---|---|
| NAV-01 | 5/5: (0,0), (12.5,8), (-3,4), (3,-4), (-3,-4) kabul edildi; X/Y değerleri korundu |
| NAV-02 | 7/7: X ve Y için ayrı NaN/+sonsuz/-sonsuz ile iki NaN örneği reddedildi; exception ve parametre adı doğrulandı |
| Yalnız okunabilir özellikler | 2/2: XMetres ve YMetres public double getter taşıyor, setter taşımıyor |

Toplam **14/14 çalışma zamanı kontrolü başarılı**. Kontroller, derlenen Core DLL'ini referanslayan depo dışındaki geçici tanılama programıyla çalıştırıldı; ürün veya öğrenci test projesine kaynak eklenmedi. Geçici konum: `%TEMP%/SmartHospital-MapPointCheck-6584acc7580c44378c0df9052d9faea4/MapPointAcceptanceCheck.csproj`; yürütme `dotnet run --project <bu dosya> --no-restore`, çıkış kodu 0. Kalıcı tests klasöründe hâlâ test projesi yok; bu sonuç dotnet test çıktısı olarak sunulmuyor.

**MapPoint alt görevi doğrulandı. Güncel devam noktası önce NodeKind, sonra Node öğrenci uygulamasıdır.** İki dosya henüz yok. ARCHITECTURE.md bölüm 7.2 esas alınacak; NAV-03 geçersiz kimlik/ad/tür/konum reddini, NAV-04 aynı ad ve farklı kimlik kabulünü doğrulayacak. Bu sonraki kontroller henüz çalıştırılmadı. P0-01'in tamamı bitmedi.

Öğrencinin MapPoint kaynak kodu değiştirilmedi. Yalnız PROGRESS.md güncellendi; staging, commit ve push yapılmadı.

## P0-01 / Toplu çalışma ve boş dosya iskeletleri — 27 Kasım 2026

- [x] Kullanıcının yeni talimatına göre aşama bazında toplu inceleme akışı AGENTS.md ve TASKS.md'ye işlendi. Her model için ayrı teslim/onay beklenmeyecek; onaylı alanlar, mimari ve 21 özellik değişmedi.
- [x] Mevcut Navigation klasörü korundu, `src/Core/Search` klasörü oluşturuldu. Eksik altı dosya var olan dosyaların üzerine yazılmadan oluşturuldu; her biri 0 bayt.
- [x] MapPoint kaynağı korundu; SHA-256 değeri `292A1EE75B35B70C06F3FCB87D94B126FED1FE14596DCEC9F7C9DA61C8E2558B` olarak doğrulandı.
- [x] Dosya bazında alanlar, doğrulama mantığı, modül ilişkileri, kabul kapsamı ve sözlü savunma bilgilerini içeren toplu öğrenci rehberi hazırlandı. TASKS.md içindeki paket, ARCHITECTURE.md bölüm 7'deki kesinleşmiş sözleşmelere bağlıdır.

| Dosya | Gerçek durum |
|---|---|
| `src/Core/Navigation/MapPoint.cs` | Öğrenci uygulaması mevcut; kabulü doğrulanmış ve korunmuş |
| `src/Core/Navigation/NodeKind.cs` | Boş dosya oluşturuldu; öğrenci uygulaması bekliyor |
| `src/Core/Navigation/Node.cs` | Boş dosya oluşturuldu; öğrenci uygulaması bekliyor |
| `src/Core/Navigation/Edge.cs` | Boş dosya oluşturuldu; öğrenci uygulaması bekliyor |
| `src/Core/Navigation/Graph.cs` | Boş dosya oluşturuldu; öğrenci uygulaması bekliyor |
| `src/Core/Search/HeuristicKind.cs` | Boş dosya oluşturuldu; öğrenci uygulaması bekliyor |
| `src/Core/Search/HeuristicOptions.cs` | Boş dosya oluşturuldu; öğrenci uygulaması bekliyor |

| Bu turdaki doğrulama | Sonuç |
|---|---|
| `dotnet build src/Core/SmartHospital.Core.csproj` | Çıkış kodu 0; 0 hata, 0 uyarı; MSBuild 0,86 saniye |
| `dotnet build SmartHospital.sln` | Çıkış kodu 0; 10 proje, 0 hata, 0 uyarı; MSBuild 1,90 saniye |
| Mevcut geçici MapPoint tanılama programı | Güncel Core DLL'i üzerinde yeniden çalıştırıldı; NAV-01 5/5, NAV-02 7/7, yalnız okunabilir özellikler 2/2; toplam 14/14 başarılı |
| Yeni modellerin toplu kod incelemesi | Altı dosya boş; henüz incelenecek öğrenci uygulaması yok |
| NAV-03–10 ve NAV-12–13 | Yeni modeller uygulanmadığı için çalıştırılmadı; başarılı sayılmadı |
| NAV-11 ve NAV-14–16 | Onaylı P0-02/arama entegrasyonu kapsamındadır; bu turda çalıştırılmadı |

**Devam noktası:** Öğrenciler kalan altı modeli toplu uygulayacak; sonraki inceleme bütün paket üzerinden yapılacak. MapPoint tamamdır; P0-01'in tamamı henüz bitmedi. Boş dosyaların derlenmesi model davranışlarının kabulü değildir. Depoya test uygulaması, algoritma, NuGet paketi veya proje referansı eklenmedi. Staging, commit ve push yapılmadı.

## Rol 1 / Modül 1 sorumluluk düzeltmesi — 27 Kasım 2026

- [x] Kullanıcının kişisel kapsamı Rol 1 ve Modül 1 olarak kaydedildi; bütün Core modellerinin uygulaması kullanıcıya yüklenmeyecek.
- [x] TASKS.md'de Navigation/graf uygulaması Rol 2 / feat/environment, Heuristic uygulaması Rol 4 / feat/informed-search olarak ayrıldı; P0-01 dosya/kabul matrisi bu sahiplikle güncellendi.
- [x] Diğer algoritmik modeller için mevcut branch'ler üzerinde dağıtıma hazır uygulama paketleri yazıldı. Bilinmeyen kişi ve rol numaraları atanmış gibi gösterilmedi; ekip üyelerine mesaj gönderilmedi.
- [x] Tamamlanmış MapPoint, altı boş iskelet ve mevcut altyapı korundu; model alanları, mimari ve 21 özellik değiştirilmedi.

### Kullanıcının tamamlanan ve eksik işleri

| Kapsam | İş | Durum | Kanıt veya kalan adım |
|---|---|---|---|
| Rol 1 | 21 özellik ve P0/P1/P2 kapsamının kaydı | Tamamlandı | PROJECT_PLAN.md; 8 P0, 8 P1, 5 P2 |
| Rol 1 | Modüler monolit, Core bağımsızlığı ve modül sözleşmeleri | Tasarım ve başlangıç altyapısı tamamlandı | ARCHITECTURE.md, mevcut Solution/proje referansları ve önceki başarılı build kayıtları |
| Rol 1 | Kalıcı yönetim belgeleri ve kabul yaklaşımı | Hazır; bakım sürüyor | Altı referans, TASKS kabul koşulları, kanıta dayalı PROGRESS kayıtları |
| Rol 1 | Kişisel kapsam ile Rol 2/Rol 4 uygulama ayrımı | Belgelerde tamamlandı | Güncel TASKS rol/branch ve dosya sahipliği tabloları |
| Modül 1 | PEAS ve beş ortam özelliğinin onaylı tasarım notları | Mevcut ve onaylı | ARCHITECTURE.md bölüm 1; bu kayıt kişisel sözlü savunmanın yapıldığı anlamına gelmez |
| Modül 1 | Algı → modül kararı → eylem → sonraki durum akışını kendi örneğiyle açıklama | Henüz doğrulanmadı | Mevcut sözleşmelerden hareketle öğrencinin kendi açıklaması; yeni model veya ajan framework'ü gerekmez |
| Modül 1 | PEAS ve beş ortam kabulünü gerekçeleriyle sözlü savunma | Hazırlık/doğrulama bekliyor | Gözlenen/gizli bilgi, sabit arama/rastgele üretim, ardışıklık, P2 dinamizmi ve ajan kapsamı ayrımları |
| Rol 1 | Diğer branch paketlerinin kişi/rol ve teslim sahiplerini kesinleştirme | Bekliyor | Görev paketleri hazır; paylaşılmayan insan atamaları tamamlanmış sayılmaz |
| Rol 1 | Simulation, Persistence ve Learning uygulama sahipliğini koordine etme | Bekliyor | Mevcut branch'ler üzerinden uygulama sahibi belirlenmeli; kodlama görevi otomatik olarak kullanıcıya verilmez |
| Rol 1 | Ekip teslimlerinin mimari uygunluk ve entegrasyon kabulü | Ekip teslimlerini bekliyor; sürekli sorumluluk | İlgili ekiplerin kodları ve gerçek build/test kanıtları üzerinden inceleme |

MapPoint, tamamlanmış mevcut katkı olarak korunur; bu katkı kullanıcının kalan Navigation modellerini uygulama yükümlülüğü oluşturmaz. Önceki 14/14 kabul sonucu geçerli tarihsel kanıttır. Rol 2 mevcut MapPoint'i kullanarak NodeKind/Node/Edge/Graph paketini, Rol 4 HeuristicKind/HeuristicOptions paketini tamamlayacaktır. Bu paketler hâlâ boş iskelet durumundadır.

**Kullanıcının sonraki çalışma odağı:** Modül 1 kapsamında mevcut ajan karar akışını ve PEAS/ortam gerekçelerini kendi örneğiyle açıklama hazırlığı; Rol 1 kapsamında branch paketlerinin insan sahipliğini ve teslim kanıtlarını koordine etme. Ekip modellerini kullanıcı adına kodlamaya devam edilmeyecek. Teslim edilecek teknik rapor veya kaynak kodu bu güncellemeyle üretilmedi.

Bu tur yalnız TASKS.md ve PROGRESS.md düzenlendi. Kaynak/proje dosyası değişmediğinden build ve kabul testleri yeniden çalıştırılmadı; önceki sonuçlar yeni test sonucu olarak sunulmadı. Mevcut AGENTS.md değişikliği ve diğer yerel dosyalar korundu. Branch değiştirme, staging, commit veya push yapılmadı.

## Ekip başlangıç hazırlığı — 27 Kasım 2026

### Gerçekleştirilen belge ve görev kontrolleri

- [x] Altı kalıcı referans mevcut dosyalardan okundu. AGENTS.md'nin genel devam talimatı, TASKS.md ve önceki PROGRESS kaydındaki kesin Rol 1/Modül 1 ayrımıyla açıkça eşleştirildi. NodeKind, ilk görev listesindeki destek enum'u olarak belirtildi; yeni özellik eklenmedi.
- [x] TASKS.md'ye dokuz ekip branch'i ve dev koordinasyonu için klasör/dosya sahipliği, tüketilen ortak sözleşme, ilk teslim ve kabul kriterleri eklendi. Paylaşılan Search/GameTheory klasörlerinde dosya sahipleri ayrıldı.
- [x] Simulation için feat/minimax, Persistence için feat/uninformed-search, Learning için feat/alpha-beta birincil uygulama sahipliği **önerildi**; destek ekipleri ve P0/P1/P2 sırası yazıldı. Bunlar kesin kişi ataması veya tamamlanmış uygulama değildir.
- [x] Son hazırlıkların dev üzerinde yayımlanmasını ön koşul sayan ekip eşitleme planı hazırlandı. Plan yürütülmedi; hiçbir ekip branch'i değiştirilmedi.
- [x] PROJECT_PLAN.md'deki 21 özellik korundu: 8 P0, 8 P1, 5 P2. ARCHITECTURE.md ve CONSTRAINTS.md değiştirilmedi. Modeller, mimari ve teknik standartlar yeniden tasarlanmadı.

### Git ve dosya durumu

| Kontrol | Gözlenen sonuç |
|---|---|
| Aktif branch / HEAD | `dev` / `4386a7b9a160e06b52e9911b07bac8978f7fe874`; değişmedi |
| Uzak dev | `git ls-remote --heads origin` başarılı; origin/dev aynı commit'te. Bu kontrol fetch değildir |
| Dokuz uzak feat branch'i | Hepsi `b8582181804dc923cb8bdf2c66836a8e6a4a39ee`; dev'in atası, 3 commit geride. Ancestry kontrolü çıkış 0; karşılıklı fark `0 3` |
| Çalışma ağacı | Değişmiş üç izlenen dosya: AGENTS.md, TASKS.md, PROGRESS.md. İzlenmeyen yedi kaynak dosyası: MapPoint ve altı boş Navigation/Heuristic iskeleti; hepsi bu hazırlık öncesinde mevcuttu |
| Staging / çakışma | Staging boş; çözülmemiş Git çakışması yok |
| MapPoint | 551 bayt; SHA-256 `292A1EE75B35B70C06F3FCB87D94B126FED1FE14596DCEC9F7C9DA61C8E2558B`; önceki uygulama korundu |
| Diğer kaynaklar ve altyapı | Başlangıç dosya hash'leriyle karşılaştırıldı; kaynak, XAML, proje, Solution, README, mevcut altı boş iskelet ve diğer referans dosyaları değişmedi |
| Yerel / yayımlanmış hazırlık ayrımı | HEAD ağacında Navigation/Search dosyaları henüz yok. MapPoint, altı iskelet ve son üç belge değişikliği origin/dev'e ulaşmış sayılmaz |

### Bu hazırlıkta çalıştırılan doğrulamalar

| Kontrol | Gerçek sonuç |
|---|---|
| `dotnet build src/Core/SmartHospital.Core.csproj` | Çıkış 0; 0 hata, 0 uyarı; MSBuild 0,78 saniye |
| `dotnet build SmartHospital.sln` | Çıkış 0; 10 proje, 0 hata, 0 uyarı; MSBuild 2,94 saniye |
| Proje hedefleri ve referansları | Dokuz kütüphane net10.0, UI net10.0-windows. Core referanssız; diğer sekiz kütüphane yalnız Core'a, UI dokuz kütüphaneye bağlı. Döngü yok |
| `git diff --check` | Çıkış 0; boşluk/çatışma işareti hatası yok. Git üç Markdown dosyası için LF → CRLF bildirimi verdi; satır sonu dönüştürme işlemi yapılmadı |
| Belge bağlantıları ve kapsam | Altı referans arasındaki yerel Markdown bağlantıları çözümleniyor; kod blokları kapalı; 1–21 özellik numarası ve öncelikleri korunmuş |
| MapPoint kabulü | Önceki NAV-01 5/5, NAV-02 7/7 ve değişmez özellik 2/2 sonucu tarihsel kanıt olarak korundu. Bu tur davranış kontrolleri yeniden çalıştırılmadı; kaynak değişmedi |
| Diğer Navigation/Heuristic kabulü | Altı dosya hâlâ boş. NAV-03–10 ve NAV-12–13 uygulanmış/test edilmiş sayılmadı; NAV-11 ve NAV-14–16 sonraki entegrasyonda bekliyor |
| Otomatik test ve UI | tests altında yalnız .gitkeep var; kalıcı test projesi yok. dotnet test ve WPF elle kullanım testi bu hazırlıkta çalıştırılmadı |

Yardımcı proje referansı listeleme komutunun ilk PowerShell biçiminde pipeline sözdizimi hatası ve bir araç betiğinde parantez hatası oluştu. Salt okunur sorgular düzeltilerek tamamlandı; bunlar Core/Solution derleme hatası değildi ve kaynak dosyaları etkilemedi.

### Kullanıcının güncel tamamlanan ve bekleyen işleri

| Kapsam | İş | Güncel durum |
|---|---|---|
| Rol 1 | Yönetim dosyalarının görev tutarlılığı ve branch başlangıç paketleri | Yerelde hazır; klasör, ortak sözleşme ve kabul kriterleri kayıtlı |
| Rol 1 | Mevcut altyapının derlenmesi ve MapPoint'in korunması | Bu hazırlıkta doğrulandı |
| Rol 1 | Simulation/Persistence/Learning iş yükü dağılımı | Öneri hazır; kişi sahipliği ve ekip içi kesinleştirme bekliyor |
| Rol 1 | Güncel hazırlığın dev'e yayımlanması ve ekiplerin eşitlenmesi | Plan hazır; işlem yapılmadı, ayrı Git talimatı bekleniyor |
| Modül 1 | Kendi örneğiyle ajan akışı ve PEAS/beş ortam gerekçesini açıklama | Öğrencinin kişisel açıklaması ve sözlü savunma doğrulaması bekliyor |
| Rol 1 | Ekiplerin gerçek kod, test ve entegrasyon teslimlerini inceleme | Öğrenci teslimlerini bekliyor; paket hazırlığı uygulama tamamlanması değildir |

Bu hazırlıkta yalnız AGENTS.md, TASKS.md ve PROGRESS.md düzenlendi. Kaynak veya algoritma üretilmedi. Fetch, branch değiştirme, staging, commit, push veya merge yapılmadı; main ve ekip branch'lerine müdahale edilmedi. Sonraki kullanıcı odağı Rol 1/Modül 1'dir; kalan Core modelleri ilgili ekiplerde bekler.

## Başlangıç kapanışı ve ekip geliştirmesine geçiş — 27 Kasım 2026

### Yayın öncesi son denetim

| Alan | Sonuç / kalan hazırlık |
|---|---|
| Kapsam ve mimari | Altı kalıcı referans okundu. 21 özellik, P0/P1/P2 ve mevcut modüler monolit korundu; yeni mimari/model/algoritma üretilmedi |
| PEAS | ARCHITECTURE.md bölüm 1'de performans, ortam, eyleyiciler ve algılar mevcut; ekip başlangıcı için yeterli |
| Beş ortam özelliği | Tam/kısmi gözlem, deterministik/stokastik, epizodik/ardışık, statik/dinamik, tekli/çoklu ajan gerekçeleri mevcut; canlı simülasyon ile sabit karşılaştırma ayrılmış |
| Ajan mimarisi / veri akışı | ARCHITECTURE.md bölüm 1–2 ve 4–5; Simulation koordinasyonu, UI bileşimi ve Core sözleşmeleri yeterli. Gözlem → modül sonucu → kabul edilmiş eylem → sonraki durum izlenebilir; seçim/rota/tahsis ve gizli senaryo sınırları açık |
| Kişisel öğrenci hazırlığı | Kendi vaka örneğiyle akışı açıklama ve PEAS/beş ortam gerekçelerini sözlü savunma henüz doğrulanmadı. Tasarım notlarının yeterliliği kişisel savunmanın tamamlandığı anlamına gelmez |
| Başlangıç görev sahipliği | TASKS.md'de dokuz branch'in dosya sahipliği, ortak sözleşmeleri ve kabul kriterleri branch düzeyinde kesinleştirildi. Kişi isimleri bildirilmedi; uydurulmadı |
| Atanmamış ek modüller | Simulation → feat/minimax, Persistence → feat/uninformed-search, Learning → feat/alpha-beta hâlâ öneri. Kesin kişi/ekip teyidi bekliyor. Simulation koordinasyonu P0-05 öncesinde, diğerleri ilgili P1/P2 başlangıcında kesinleşmeli |
| Mevcut kaynak | MapPoint korundu; diğer altı dosya boş iskelet. Başka ekip üyesi adına kaynak kodu geliştirilmedi |

Git kontrolünde dev ve origin/dev `4386a7b9a160e06b52e9911b07bac8978f7fe874` olarak eşitti. `git fetch origin` çalıştırıldı. Depo yalnız dev'i izleyecek şekilde yapılandırıldığı için dokuz feat branch'i ve main ayrıca açık refspec ile fetch edildi. Dokuz ekip branch'i `b8582181804dc923cb8bdf2c66836a8e6a4a39ee` üzerinde; her biri dev'in atası ve 3 commit gerisinde, bağımsız commit yok. Main aynı eski commit'te; değiştirilmeyecek. Çalışma ağacında çözülmemiş çakışma ve önceden stage edilmiş dosya yok.

| Bu kapanışta çalıştırılan kontrol | Sonuç |
|---|---|
| `dotnet build src/Core/SmartHospital.Core.csproj` | Başarılı; çıkış 0, 0 hata, 0 uyarı; MSBuild 0,80 saniye |
| `dotnet build SmartHospital.sln` | Başarılı; çıkış 0, 10 proje, 0 hata, 0 uyarı; MSBuild 2,41 saniye |
| Proje referansları | Core bağımsız; sekiz diğer kütüphane yalnız Core'a; UI bütün kütüphanelere bağlı. Döngü yok |
| Kalıcı testler | tests/.gitkeep dışında test projesi yok. Boş modeller için kabul başarısı kaydedilmedi |

Yukarıdaki tablo yayın öncesi gözlemleri içerir. İlgili dört yönetim belgesi (AGENTS, TASKS, PROGRESS, CONSTRAINTS), öğrencinin mevcut MapPoint'i ve altı boş iskelet yetkili yayın kapsamındadır. Önceki belge yayınına özgü Git sınırı güncel açık kullanıcı talimatıyla uyumlu hale getirildi.

### Gerçekleşen başlangıç yayını ve regresyon kontrolü

- [x] `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` — `chore: publish team development baseline` commit'i oluşturuldu. Yalnız dört ilgili yönetim belgesi ile mevcut MapPoint ve altı boş iskelet kaydedildi (11 dosya). Öğrenci koduna müdahale edilmedi.
- [x] `git push origin refs/heads/dev:refs/heads/dev` başarılı; dev `4386a7b` üzerinden `03fd598` commit'ine ilerledi.
- [x] Ekip branch'leri fetch ile yeniden okundu; dokuz branch'in her biri için `git merge-base --is-ancestor` başarılıydı. Bağımsız commit bulunmadı.
- [x] Dokuz açık hedef ref'e `git push --atomic origin ...` uygulandı; hiçbir force seçeneği veya zorlayıcı refspec kullanılmadı. Bütün güncellemeler fast-forward oldu; yerel branch değiştirilmedi ve merge commit'i oluşmadı.
- [x] Sonraki `git ls-remote --heads origin` sorgusu aşağıdaki yayın durumunu doğruladı. Main `b8582181804dc923cb8bdf2c66836a8e6a4a39ee` üzerinde korundu.

| Uzak branch | İlk yayından sonra doğrulanan commit |
|---|---|
| `dev` | `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` |
| `feat/environment` | `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` |
| `feat/uninformed-search` | `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` |
| `feat/informed-search` | `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` |
| `feat/minimax` | `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` |
| `feat/alpha-beta` | `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` |
| `feat/knowledge-base` | `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` |
| `feat/inference-engine` | `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` |
| `feat/fuzzy-logic` | `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` |
| `feat/gui-demo` | `03fd5980ba7535f9a3e1fb4a44eb068282fcf30d` |

Bu tablo kapanış belge commit'inden önce gerçekten gözlenen ilk yayının kaydıdır. Sonraki yalnız belge güncellemesinin kendi commit kimliği dosyaya yazılarak kendine referans verilmez; güncel dev/ekip ref'leri Git üzerinden yeniden doğrulanır. Böylece tarihsel yayın kanıtı son commit kimliğiyle karıştırılmaz.

Yayın sonrasında mevcut depo dışı MapPoint tanılama programı güncel Core DLL'iyle çalıştırıldı: `dotnet run --project %TEMP%/SmartHospital-MapPointCheck-6584acc7580c44378c0df9052d9faea4/MapPointAcceptanceCheck.csproj --no-restore`, çıkış 0. NAV-01 **5/5**, NAV-02 **7/7**, yalnız okunabilir özellikler **2/2**; toplam **14/14** başarılı. Bu sonuç kalıcı test projesi veya dotnet test sonucu değildir. Program önceden vardı; yeni test/öğrenci kaynağı üretilmedi. Diğer altı boş modelin kabul kontrolleri hâlâ bekliyor; UI kullanım kabulü yapılmadı.

İlk commit denemesi Git yazar kimliği ayarlı olmadığı için başarısız oldu; staging ve dosyalar korundu. Bağlı GitHub hesabı `aknycL44` olarak doğrulandı. Önceki depo commit'lerindeki aynı ad/e-posta yalnız commit komutuna `git -c user.name=... -c user.email=...` ile verildi; global/depo Git kimlik ayarı değiştirilmedi. Yeniden deneme ve push başarılı oldu.

### Bundan sonraki teslim ve inceleme düzeni

1. Üyeler kendi branch'lerindeki TASKS paketlerini uygular; kaynakları kendileri yazar. Uzak branch'in eşitlenmesi üyelerin bilgisayarlarındaki kaydedilmemiş çalışmaları değiştirmez; kendi kopyalarını bunları koruyarak güncellerler.
2. Tamamlanan paket kendi branch'inden `dev` hedefli PR ile sunulur. İlgili görev, değişen sözleşmeler, gerçek build/test kanıtı ve bilinen eksikler PR'da belirtilir.
3. Rol 1 yeni teslimi mimari, dosya sahipliği, ortak sözleşmeler, bağımlılık döngüleri, Core/Solution derlemesi ve ilgili kabul kriterleri yönünden inceler. İnceleme, kabul ve entegrasyon ayrı kaydedilir.
4. Uygun olmayan teslimin dosyası, hatası, beklenen/gözlenen sonucu ve düzeltme gerekçesi ilgili üyeye PR incelemesinde bildirilir. Öğrencinin yerine teslim kodu yazılmaz; eksik görev tamamlandı gösterilmez.
5. Yetkili entegrasyon sonrasında derlemeler ve etkilenen mevcut regresyon kontrolleri çalıştırılır; gerekli UI davranışı elle değerlendirilir. Başarılı build tek başına kabul testi değildir.
6. PROGRESS yalnız gerçek PR/commit, komut ve sonuçlarla güncellenir. Henüz yeni PR teslimi incelenmedi veya birleştirilmedi. Şimdiki devam noktası **ekip teslimlerini beklemektir**; otomatik model/algoritma geliştirmesi yapılmaz.

### Kapanıştaki kişisel ve ekip durumu

| İş | Durum |
|---|---|
| Rol 1 teknik başlangıç: kapsam, mimari, klasör/sözleşme/kabul koordinasyonu | Tamamlandı; ekip başlangıcı için yeterli ve yayımlanmış |
| Modül 1 tasarım notları: PEAS, beş ortam özelliği, ajan ve veri akışı | Başlangıç düzeyinde yeterli; yeni rapor/kod hazırlanmadı |
| Öğrencinin kendi vaka örneği ve kişisel sözlü savunması | Henüz doğrulanmadı; tamamlandı sayılmıyor |
| Başlangıç P0 branch paketleri | Branch bazında kesin, geliştirmeye hazır; kişi adları bildirilmemişse uydurulmadı |
| Simulation/Persistence/Learning ek sorumluları | Öneriler mevcut; kesin kişi/ekip teyidi bekliyor. Simulation koordinasyonu P0-05 öncesinde çözülmeli |
| Navigation ve diğer ekip modelleri/algoritmaları | Öğrenci geliştirmesi bekleniyor; MapPoint dışında boş iskeletler kabul edilmiş model sayılmıyor |
| Sonraki koordinasyon | Kendi branch'lerinden dev'e gelen ekip PR'larını inceleme ve yetkili entegrasyon sonrası regresyon; yeni teslim bekleniyor |

## Ekip başlangıcı için son yayın kontrolü — 27 Kasım 2026

Kullanıcının `chore: finalize project setup for team development` mesajıyla yayın talebi üzerine kontroller yenilendi. Başlangıçta çalışma ağacı ve staging temizdi; mevcut kaynaklar ve yönetim belgeleri zaten izleniyor ve yayımlanmıştı. Yeni kaynak veya mimari değişikliği yapılmadı; bu yayın için yalnız gerçekleşen kontrol sonuçları bu dosyaya eklendi.

| Yayın öncesi kontrol | Gerçek sonuç |
|---|---|
| Uzak Git kontrolü | Bütün uzak başlar fetch edildi. Yerel dev, origin/dev ve dokuz feat branch'i `8e258eedf6a8f2963103e5a1f8238c3d4574a80d` üzerinde eşitti; bağımsız ekip commit'i veya çakışma yoktu |
| Main | `b8582181804dc923cb8bdf2c66836a8e6a4a39ee`; yayın hedefi değil |
| Core derlemesi | `dotnet build src/Core/SmartHospital.Core.csproj`: çıkış 0; 0 hata, 0 uyarı; MSBuild 2,81 saniye |
| Solution derlemesi | `dotnet build SmartHospital.sln`: çıkış 0; 10 proje, 0 hata, 0 uyarı; MSBuild 3,51 saniye |
| Kaynakların korunması | MapPoint 551 bayt; önceki uygulama korundu. Altı diğer Navigation/Heuristic dosyası izlenen boş iskelet; uygulanmış sayılmıyor |
| Yayın dosyaları | İzlenen 44 dosyada bin/obj, derleme çıktısı veya geçici dosya yok. Mevcut .gitignore kurallarının bin/obj/tmp/log dışlamaları doğrulandı |
| Kabul testleri | Bu tekrarda davranış testleri çalıştırılmadı. Önceki MapPoint 14/14 sonucu tarihsel kayıttır; yeni build sonucu kabul testi yerine geçmez |

Bu kayıt commit öncesinde gerçekleşen kontrolleri belgeler. İstenen mesajlı commit sonrasında dev yayını ve yalnız fast-forward yapılabilen ekip branch'lerinin eşitlemesi uygulanır; bağımsız commit bulunan branch korunur. Nihai commit ve uzak branch eşitliği yayın sonrasında Git üzerinden doğrulanıp işlem sonucunda bildirilir. Main değişmez, force push kullanılmaz. Çalışma odağı yeni ekip PR teslimlerini beklemek olarak kalır.

## Ekipte bekleyen geliştirme

| Görev | Durum | Tamamlanma kanıtı |
|---|---|---|
| P0-01 Navigation veri sözleşmeleri | Rol 2 Navigation/graf, Rol 4 Heuristic uygulaması bekliyor; MapPoint doğrulandı, altı boş iskelet hazır | İlgili ekip teslimleri; Rol 1 sözleşme ve entegrasyon kabulünü koordine eder |
| P0-02 Arama girdileri, sonuçlar, izler ve karşılaştırma | Bekliyor | Ortak sözleşmeler; daha sonra beş algoritma entegrasyon kabulü |
| P0-03 Oyun ortak modelleri | Bekliyor | Ortak ağaç/senaryo ve sayaçlar; Minimax/Alfa-Beta entegrasyon kabulü |
| P0-04 Çıkarım ve bulanık açıklama sözleşmeleri | Bekliyor | Gizli veriden ayrılmış girdi, kural/üyelik izleri ve ilgili kabul testleri |
| P0-05 WPF P0 entegrasyonu | Bekliyor | Sabit örneklerle P0 özelliklerinin çalışır gösterimi |
| P1-01 Hasta/sokak/kalıcılık | Bekliyor | Manuel/rastgele hasta, profil, kalıcı ID/geçmiş ve SQLite kabulü |
| P1-02 Hastane seçimi ve yaşam döngüsü | Bekliyor | Tek araçla Created → Discharged; rezervasyon ve geçmiş doğrulamaları |
| P2-01…P2-05 | Bekliyor | Trafik, risk boyama, istatistik/kümeler, filo ve ansiklopedi kabulü |

Öğrenciler her görev sonunda tarih, branch/commit veya yerel değişiklik bağlamı, çalıştırılan komut, sonuç ve kalan sorunları kaydeder. Planlanan, uygulanmış ve doğrulanmış çalışmalar ayrı işaretlenir. Ayrıntılı sıra [TASKS.md](TASKS.md) içindedir.


## Ekip teslimleri — 1–3 Aralık 2026

| Teslim | Kanıt ve durum |
|---|---|
| Rol 2 / PR #1 | Öğrenci commit'i 8e9f4f1; Windows Actions 46670881097: Core/Solution 0 hata, 0 uyarı; NAV-01–10 bağımsız senaryo grupları 10/10. Merge d5812de. |
| Rol 3 / PR #3 | Öğrenci commit'i f879574; Windows Actions 47025277127: Core/Solution 0 hata, 0 uyarı; bağımsız arama senaryo grupları 9/9. Merge 15f6ad4. |
| Rol 7 / PR #5 | fe7ecb4 üzerinde taslak PR açıldı; model ve veri sözleşmesi düzeltmeleri PR yorumunda belirtildi. Derleme öğrenci tarafından bildirildi; bağımsız kabul yapılmadı, merge yok. |

Rol 3 testleri minimum adım, derin rota, UCS optimum maliyet ve OPEN güncellemesi, paralel kenarlar ve maliyet birimleri, erişilemeyen hedef/başlangıç=hedef, yönlülük, iz kopyaları ve sırası, UCS OPEN sırası, rota ve süre tutarlılığını kapsar. Testler geçici CI doğrulaması olup öğrenci teslim kodu değildir. PR #2 ve #4 birleştirilmeden kapatıldı. Actions Node.js sürüm uyarısı C# derleme uyarısı değildir. Rol 4 HeuristicOptions, NAV-11 ve beş algoritmanın tam karşılaştırma entegrasyonu henüz bekliyor. Merge sonrası ayrı regresyon koşusu henüz yapılmadı. Ekip branch'leri kendiliğinden değiştirilmedi.


## Rol 7 — 3 Aralık 2026 kabul güncellemesi

- PR #5: 2ce3806 düzeltmeleri, dev be79fb2 ile birleşim adayı 39cd459 üzerinde doğrulandı. Actions 47152700053: Core ve Solution 0 hata/0 uyarı; depodaki KnowledgeSmokeTest programının 13 kontrolü PASS. https://github.com/aknycL44/Yapay-ZEKA-DEV-REPOSU/actions/runs/47152700053
- PR #5 merge: c5e0757. Birleştirilen Git ağacı test edilen adayla birebir aynı (6a361a267bbfe0ac9a77109d9603b63160d4bc05). Geçici CI PR #6 birleştirilmeden kapatıldı.
- Rol 7 ilk bilgi tabanı paketi kabul edildi. PatientFacts/InferenceInput tekilleştirme, sayısal koşulların yürütülmesi, çelişkilerin yönetimi ve çok adımlı çıkarımın uçtan uca doğrulanması Rol 7–8 entegrasyonunda bekliyor. Smoke testleri çıkarım motorunun tamamlandığını kanıtlamaz. Rol 2/3 davranış testleri bu koşuda yeniden çalıştırılmadı.
- Main ve ekip branch'leri değiştirilmedi.

## 4 Aralık 2026 — Rol 5 kabulü ve dil düzeni

- PR #7: öğrenci commit'i 19e9538, birleşim adayı 1e6635c. Actions 47412672477 koşusunda Solution 0 hata/0 uyarı, Minimax 28/28 ve bilgi tabanı 13/13. Merge 78eff36; test edilen ve birleştirilen ağaç aynı (67b58fd10df94097cd733708c2dd0f9a8d566939). Geçici PR #8 birleştirilmeden kapatıldı.
- PR #9 (Rol 6) taslak: aynı GameTree ve GameSearchResult ile entegrasyon ve gerçek budanan düğüm sayısı bekleniyor. PR #10 (Rol 9) taslak: üç model geldi; namespace yazımı ve diğer sözleşmeler, üyelik, Mamdani ve durulaştırma bekleniyor. İnceleme yorumları PR'lara yazıldı.
- Bilgi tabanı entegrasyon belgesi, test çalıştırma rehberi ve hasta senaryolarının açıklama metinleri Türkçeye çevrildi. Kaynak kodu, şema değerleri ve ham test kanıtları değiştirilmedi. README ve CONSTRAINTS dil standardı ile güncellendi. Belgeler, mevcut öğrenci metinlerinin çevirisidir; teknik rapor değildir.

## 7 Aralık 2026 — Sistem entegrasyonu ve inceleme

- PR #20: dev e7d448b; test edilen ağaç 5fdca1f. Actions 47837334889: Release 0 hata/0 uyarı, sistem 75/75, çıkarım 25/25, bilgi tabanı 28/28, bulanık mantık 16/16, arama karşılaştırması 6/6, Minimax/Alfa-Beta 45/45.
- PR #21: Rol 8'in yeni öğrenci teslimi 5350b56; GitHub doğrudan birleştirme çakışması nedeniyle ayrı inceleme adayı oluşturuldu. Önceki sürümde eşit olan dosyalar kontrol edilerek yalnızca yeni yedi dosya alındı.
- review/integration-corrections: ChatGPT destekli teknik düzeltme ve regresyon önerileri. Bunlar doğrudan öğrenci teslimi değildir. İnceleme ve test sonuçları ayrı PR/Actions kaydında izlenir. Windows arayüzünün elle kontrolü, uzun süreli gerçek kullanım ve nihai teslim onayı henüz yapılmadı.

## 7 Aralık 2026 — İkinci inceleme paketi

- Derin denetim 47876636303: dev 11512/11527, inceleme 11522/11527; ek denetim 47877386637: 270/276. On bir başarısız kontrol için rezervasyon/vaka kimliği, zaman adımı, trafik atomikliği, geç tanı ve model korumaları önerildi.
- Ek önlemler: arama görüntüsüyle aynı trafik anlık görüntüsü, yoğunluk değişiminde kapanmanın korunması, hasta/vaka/geçmiş tek işlemde saklama ve rezerve edilmiş oyun taleplerini dışlama.
- Uygulama yeniden başlatıldığında yarım kalan simülasyonun aynı noktadan sürdürülmesi henüz kapsam kararı gerektirir; SQLite yalnız son vaka durumunu tutar. Tam simülasyon durumunun (araç konumları, rota, zamanlayıcı, rezervasyon ve gizli senaryo) kalıcı saklanması bu pakete dahil değildir.
- ChatGPT destekli inceleme; nihai öğrenci teslimi değil. Yeni sonuçlar CI ile doğrulanacaktır.
