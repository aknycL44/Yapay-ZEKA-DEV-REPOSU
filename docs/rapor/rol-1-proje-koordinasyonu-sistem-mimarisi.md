# Rol 1 – Proje Koordinatörü ve Sistem Mimarı

**Öğrenci:** Akın Yücel  
**Öğrenci Numarası:** B241200034  
**Çalışma Branch'i:** `dev` ve `main`  
**Sorumlu Olduğu Modül:** Modül 1 – Ajan Mimarisi ve PEAS Tasarımı

> ChatGPT destekli çalışma taslağıdır; öğrenci tarafından kişisel katkılar doğrulanıp kendi ifadeleriyle tamamlanmalıdır. Nihai akademik teslim değildir.

## 1. Görev ve Sorumluluklar

- Proje kapsamının belirlenmesi ve ekip içi görev dağılımının yapılması.
- Sistem mimarisinin oluşturulması.
- GitHub deposunun ve çalışma dallarının yönetilmesi.
- Modüller arasındaki veri akışının düzenlenmesi.
- PEAS analizi ve ortam karakterizasyonunun hazırlanması.
- Modüllerin uyumluluğunun ve sistem testlerinin kontrol edilmesi.
- Ekip üyelerinin çalışmalarının toplanması, birleştirilmesi ve son proje sürümünün hazırlanması.

## 2. Sistem Mimarisi

Projede C# ve .NET 10 kullanılarak modüler monolit mimari tercih edilmiştir. Her modül ayrı bir proje olarak geliştirilmiş, ortak veri modelleri Core içerisinde toplanmıştır. Modüller WPF arayüzü üzerinden bir araya getirilmiştir.

Bu yapı sayesinde ekip üyeleri birbirlerinden bağımsız çalışabilmiş ve geliştirdikleri modüller ortak sistem içerisinde birleştirilebilmiştir.

## 3. PEAS Analizi

| Bileşen | Açıklama |
|---|---|
| Performans (P) | Ulaşım süresi, rota maliyeti ve kaynakların verimli kullanılması |
| Ortam (E) | Şehir haritası, hastaneler, ambulanslar, hastalar ve trafik |
| Eyleyiciler (A) | Ambulans atama, rota belirleme, hastane seçme ve kaynak tahsisi |
| Algılayıcılar (S) | Hasta bilgileri, sağlık ölçümleri, trafik ve hastane kapasitesi |

## 4. Ortam Özellikleri

| Özellik | Açıklama |
|---|---|
| Kısmen gözlemlenebilir | Hastanın gerçek hastalığı başlangıçta bilinmez. |
| Stokastik | Hasta ve trafik koşulları değişebilir. |
| Ardışık | Alınan kararlar sonraki kararları etkiler. |
| Dinamik | Ortam koşulları simülasyon sırasında değişebilir. |
| Çoklu ajan | Birden fazla ambulans merkezi koordinatör tarafından yönetilir. |

## 5. GitHub ve Entegrasyon

Ekip üyelerinin kendi branch'lerinde geliştirdiği modüller `dev` branch'inde toplanmıştır. Modüllerin birbiriyle uyumluluğu, derleme durumları ve sistem içerisindeki çalışmaları kontrol edilmiştir.

Projenin son aşamasında ekip üyelerinin çalışmaları yeniden toplanarak nihai kaynak kod paketi hazırlanmış ve `main` branch'inde yayımlanmıştır. Proje dosyaları, README ve rapor klasörleri düzenlenmiştir.

## 6. Sonuç

Rol 1 kapsamında proje planlaması, ekip koordinasyonu, sistem mimarisi, PEAS tasarımı, GitHub yönetimi ve son entegrasyon çalışmaları yürütülmüştür.
