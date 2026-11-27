# Smart City Hospital AI — İlerleme kaydı

Kalıcı ekip içi ilerleme referansıdır; teslim edilecek teknik rapor değildir. Tasarımın onaylanması, kaynak kodunun uygulanması veya testlerin geçmesi anlamına gelmez.

Son kayıt tarihi: **27 Kasım 2026 — Europe/Istanbul**.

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

## Bekleyen geliştirme

| Görev | Durum | Tamamlanma kanıtı |
|---|---|---|
| P0-01 Navigation veri sözleşmeleri | Bekliyor; ilk öğrenci görevi | Altı ana tip ve NodeKind; Core/Solution build; model düzeyi NAV kabul kontrolleri |
| P0-02 Arama girdileri, sonuçlar, izler ve karşılaştırma | Bekliyor | Ortak sözleşmeler; daha sonra beş algoritma entegrasyon kabulü |
| P0-03 Oyun ortak modelleri | Bekliyor | Ortak ağaç/senaryo ve sayaçlar; Minimax/Alfa-Beta entegrasyon kabulü |
| P0-04 Çıkarım ve bulanık açıklama sözleşmeleri | Bekliyor | Gizli veriden ayrılmış girdi, kural/üyelik izleri ve ilgili kabul testleri |
| P0-05 WPF P0 entegrasyonu | Bekliyor | Sabit örneklerle P0 özelliklerinin çalışır gösterimi |
| P1-01 Hasta/sokak/kalıcılık | Bekliyor | Manuel/rastgele hasta, profil, kalıcı ID/geçmiş ve SQLite kabulü |
| P1-02 Hastane seçimi ve yaşam döngüsü | Bekliyor | Tek araçla Created → Discharged; rezervasyon ve geçmiş doğrulamaları |
| P2-01…P2-05 | Bekliyor | Trafik, risk boyama, istatistik/kümeler, filo ve ansiklopedi kabulü |

Öğrenciler her görev sonunda tarih, branch/commit veya yerel değişiklik bağlamı, çalıştırılan komut, sonuç ve kalan sorunları kaydeder. Planlanan, uygulanmış ve doğrulanmış çalışmalar ayrı işaretlenir. Ayrıntılı sıra [TASKS.md](TASKS.md) içindedir.
