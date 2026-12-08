# Rol 7 - Tıbbi Bilgi Tabanı ve Doğrulama Sorumlusu



**Öğrenci:** [Ateık ahmed mubarak HESN]

**Öğrenci No:** [B231200569]

**Rol:** 7 - Tıbbi Bilgi Tabanı

**Çalışma branch'i:** `feat/knowledge-base`



## 1. Görev tanımı



Akıllı Hastane projesinde Rol 7 kapsamında tıbbi bilgi tabanının geliştirilmesi ve doğrulanmasından sorumluydum.



Temel görevim, hastalara ait tıbbi bilgilerin, laboratuvar sonuçlarının ve karar kurallarının düzenli ve güvenilir bir yapıda tutulmasını sağlamaktı. Ayrıca hatalı verilerin ve geçersiz kuralların sistemde kullanılmasını önlemek için doğrulama mekanizmaları geliştirdim.



## 2. Kullanılan teknoloji ve genel yapı



Çalışmalar C# ve .NET 10 kullanılarak gerçekleştirildi.



Geliştirme sırasında aşağıdaki dosyalar üzerinde çalıştım:



- `src/Core/Knowledge/MedicalFact.cs`: Tıbbi bilgilerin ve karşılaştırma değerlerinin doğrulanması.

- `src/Core/Knowledge/MedicalRule.cs`: Tıbbi kuralların ve sonuçlarının doğrulanması.

- `tests/KnowledgeSmokeTest/Program.cs`: Bilgi tabanı doğrulama testleri.



Ayrıca hasta ölçümleri ve laboratuvar sonuçları için ortak veri modellerinin kullanılması sağlandı.



## 3. Gerçekleştirilen çalışmalar



### MedicalFact sınıfı



Tıbbi bilgilerin doğrulanması için aşağıdaki kontroller geliştirildi:



- Subject, Predicate ve Value alanlarının boş bırakılmaması.

- Geçerli karşılaştırma işleçlerinin kullanılması.

- Ondalık sayılarda yalnızca nokta (`.`) kullanılması.

- `38.5` gibi ondalık ve `38` gibi tam sayı değerlerinin kabul edilmesi.

- `38,5` gibi virgüllü ve `-38.5` gibi negatif değerlerin reddedilmesi.



### MedicalRule sınıfı



Tıbbi kuralların yapısal doğruluğunu artırmak için:



- `Comparison` türünün kural sonucu olarak kullanılması engellendi.

- `Comparison` türünün kural koşullarında kullanılmasına izin verildi.

- Kural koşullarının salt okunur olması sağlandı.



### Hasta ölçümleri ve laboratuvar sonuçları



Ortak `VitalSigns` modelinde yaşamsal ölçümlerin eksik olabilmesi desteklendi. Ölçülmeyen değerlerin sıfır kabul edilmesi önlendi.



Ayrıca `LabResult` modeli oluşturuldu. Bu model aşağıdaki özellikleri içerir:



- `LabCode`: Laboratuvar testinin kodu.

- `Value`: Ölçülen sayısal değer.

- `Unit`: Ölçüm birimi.



## 4. Diğer modüllerle entegrasyon



Rol 9 kapsamında geliştirilen Bulanık Mantık (Fuzzy Logic) modülüyle ortak hasta ölçüm modeli üzerinden entegrasyon gerçekleştirildi.



Bu entegrasyonda:



- Eksik yaşamsal ölçümlerin `null` olarak temsil edilmesi sağlandı.

- Eksik ölçümlerin sıfır olarak değerlendirilmesi önlendi.

- Fuzzy Triage Engine'in mevcut ölçümler üzerinden değerlendirme yapabilmesi desteklendi.



Böylece bilgi tabanı ile triyaj modülü arasında veri uyumluluğu sağlandı.



## 5. Test ve doğrulama sonuçları



Doğrulama testleri `tests/KnowledgeSmokeTest` projesinde gerçekleştirildi.



Testlerde aşağıdaki durumlar kontrol edildi:



- Geçerli ve geçersiz tıbbi bilgi kayıtları.

- Tekrarlanan DiseaseId ve RuleId değerleri.

- Comparison koşullarının ve sonuçlarının doğrulanması.

- Ondalık ve tam sayı karşılaştırmaları.

- Negatif ve virgüllü değerlerin reddedilmesi.

- Sıfır değerinin kabul edilmesi.

- Eksik yaşamsal ölçümlerin doğru işlenmesi.

- Laboratuvar sonuçlarının doğrulanması.

- Salt okunur koleksiyonların korunması.

- Türkçe karakter ve kültür uyumluluğu.



**Test sonucu: 28/28 başarılı.**



Ayrıca proje derleme işlemi başarıyla tamamlandı.



## 6. GitHub ve proje entegrasyonu



Geliştirme çalışmaları `feat/knowledge-base` branch'i üzerinde gerçekleştirildi.



Yapılan kod değişiklikleri GitHub üzerinden paylaşıldı, ekip tarafından incelendi ve başarılı testlerin ardından `dev` branch'ine entegre edildi.



Böylece Rol 7 kapsamında geliştirilen tıbbi bilgi tabanı ve doğrulama mekanizmaları projenin ortak geliştirme yapısına dahil edildi.



## 7. Sonuç



Rol 7 kapsamında tıbbi bilgi tabanının temel veri modelleri ve doğrulama mekanizmaları geliştirildi.



MedicalFact ve MedicalRule sınıflarındaki kontroller güçlendirildi, laboratuvar sonuçları için veri modeli oluşturuldu ve hasta ölçümlerinin eksik olabilmesi desteklendi.



Yapılan değişiklikler 28/28 başarılı test ile doğrulandı. Proje derlemesi başarıyla tamamlandı ve geliştirilen kodlar GitHub üzerinden `dev` branch'ine entegre edildi.



Bu çalışmalar sonucunda Akıllı Hastane sisteminin tıbbi bilgi tabanının güvenilirliği, veri tutarlılığı ve diğer modüllerle uyumluluğu geliştirildi.
