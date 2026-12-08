# Rol 8 — Mantıksal Çıkarım Motoru ve Açıklama Modülü

**Öğrenci:** Necati Uğur Şirin · **Öğrenci No:** B241200013  
**Çalışma branch'i:** `feat/inference-engine`

## 1. Görev tanımı

Rol matrisinde Rol 8'in sorumluluğu "ileri/geri zincirleme işletimi ve neden-sonuç açıklama mekanizması" olarak tanımlanmıştır. Modül 4 kapsamında hastadan alınan yaş, tansiyon, vücut sıcaklığı, belirti gözlemleri (ör. ateş, öksürük, göğüs ağrısı), laboratuvar sonuçları ve doğrulanmış geçmiş bilgilerini başlangıç olguları olarak kabul eden; Rol 7'nin hazırladığı `IF–THEN` kural tabanını Modus Ponens mantığıyla çalıştırarak olası ön tanıları, risk durumlarını ve sevk kararlarını çıkaran; ayrıca "Bu hastanın sevk veya teşhis kararı neden verildi?" sorusunu adım adım kurallarla açıklayan çıkarım motorunu geliştirdim.

## 2. Kullanılan teknoloji ve dosya yapısı

Modül C# ve `.NET 10` (`net10.0`) sınıf kütüphanesi olarak geliştirilmiştir. Dışarıdan hazır bir kural motoru veya çıkarım kütüphanesi kullanılmamış; koşul eşleştirme, çalışma belleği, çatışma çözümü, ileri zincirleme döngüsü ve geriye dönük neden izi tamamen temel veri yapıları (`List`, `Dictionary`, `HashSet`) ve düz `for`/`foreach` döngüleriyle sıfırdan yazılmıştır.

Modüler monolit mimarisi gereği ortak veri sözleşmeleri `SmartHospital.Core` projesinde, algoritma ve açıklama sınıfları ise yalnızca `Core` projesine referans veren `SmartHospital.ExpertSystem` projesinde tutulmuştur. Hasta üreticisinin bildiği gizli gerçek hastalık etiketi (`CaseGroundTruth`), üretim profili veya rastgelelik tohumu çıkarım girdisine taşınmaz; motor yalnızca gözlenen bulguları ve doğrulanmış geçmiş olgularını görür.

| Konum / Dosya | Görevi |
|---|---|
| `src/Core/Inference/FactSource.cs` | Olgunun kaynağını belirtir (`Input`, `History`, `Derived`) |
| `src/Core/Inference/InferenceMethod.cs` | Çıkarım yöntemini belirtir (`Forward`, `Backward`) |
| `src/Core/Inference/Fact.cs` | Çalışma belleğindeki olgu kaydı; türetilmişse üreten `RuleId` ve `StepNumber` bilgisini taşır |
| `src/Core/Inference/RuleCandidateInfo.cs` | Çatışma kümesindeki aday kuralın kimlik, ad ve öncelik özeti |
| `src/Core/Inference/DiseaseHypothesis.cs` | Türetilen olası hastalık tanısı, üreten kural ve adım numarası |
| `src/Core/Inference/InferenceStep.cs` | Bir çıkarım adımının kaydı: aday kurallar, seçilen kural, seçim gerekçesi, kullanılan olgular, üretilen olgu ve varsa engelleyen olgu (`BlockingFact`) |
| `src/Core/Inference/InferenceResult.cs` | Başlangıç ve son olgular, sıralı çıkarım adımları ve olası tanıları taşıyan değişmez sonuç nesnesi |
| `src/Core/Inference/InferenceInput.cs` | Vaka kimliği, yaş, `VitalSigns`, `LabResult` listesi ve bilinen geçmiş olgularını taşıyan girdi sözleşmesi |
| `src/ExpertSystem/ConditionMatcher.cs` | Belirti durumu ve sayısal karşılaştırma koşullarını çalışma belleğine karşı değerlendirir |
| `src/ExpertSystem/WorkingMemory.cs` | Tek değerli ve çok değerli olgu ayrımını yönetir, çelişkilerde mevcut olguyu korur |
| `src/ExpertSystem/MedicalKnowledgeCatalog.cs` | Yüklenen hastalık ve kural listelerini benzersiz kimlik kontrolüyle tutar |
| `src/ExpertSystem/MedicalKnowledgeLoader.cs` | `data/medical-knowledge.json` dosyasını doğrular ve model nesnelerine dönüştürür |
| `src/ExpertSystem/InferenceInputConverter.cs` | Gözlem ve tahlil verilerini birim doğrulamasıyla çalışma belleği olgularına çevirir |
| `src/ExpertSystem/ForwardChainingEngine.cs` | İleri zincirleme (Modus Ponens) döngüsünü ve çatışma çözümünü çalıştırır |
| `src/ExpertSystem/InferenceExplainer.cs` | Yalnızca `InferenceResult` üzerinden adım adım çıkarım raporunu ve geriye dönük "Neden?" ağacını üretir |

## 3. Çalışma belleği, koşul eşleştirme ve ileri zincirleme

### 3.1. Girdi dönüşümü ve eksik veri güvenliği

Hasta gözlemleri çalışma belleğine alınırken sayısal ölçümler (`Age`, `BodyTemperature`, `SystolicBloodPressure`, `DiastolicBloodPressure` ve `"Lab." + LabCode` biçimindeki laboratuvar sonuçları, örneğin `Lab.GlucoseMgDl`) `Measurement` yüklemiyle, belirti gözlemleri ise `Status` yüklemiyle (`Present` veya `Absent`) eklenir. Bilinen geçmiş kayıtları `FactSource.History` etiketiyle ayrılır.

Ölçülmemiş (`null`) sayısal değerler ile durumu `Unknown` (bilinmiyor) olan belirtiler çalışma belleğine eklenmez. Böylece ölçülmemiş bir ateş veya tansiyon yanlışlıkla `0` kabul edilmez, bilinmeyen göğüs ağrısı da "yok" (`Absent`) sayılmaz. Ayrıca `GlucoseMgDl` laboratuvar girdisi kural eşiğiyle (`>= 180`) aynı birimde karşılaştırılabilmesi için `mg/dL` birim kontrolünden geçirilir; farklı birimle gelen değer sessizce yanlış karşılaştırılmak yerine reddedilir.

### 3.2. Sayısal ve sembolik koşul eşleştirme (`ConditionMatcher`)

Bir kuralın çalışabilmesi için `Conditions` listesindeki bütün koşulların çalışma belleğindeki mevcut olgularla sağlanması gerekir:

1. **Durum ve önerme koşulları:** `Comparison` dışındaki koşullarda çalışma belleğinde aynı `Subject`, `Predicate` ve `Value` değerine (`StringComparison.Ordinal`) sahip bir olgu aranır.
2. **Sayısal karşılaştırma koşulları (`Comparison`):** Kural koşulunun `Subject` alanı ile aynı özneye sahip `Measurement` olgusu bulunur. Değerler metin sıralamasıyla değil, `decimal.TryParse` ve `CultureInfo.InvariantCulture` (`NumberStyles.AllowDecimalPoint`) kullanılarak gerçek sayısal değer olarak karşılaştırılır (`>`, `>=`, `<`, `<=`, `==`, `!=`). Bu sayede Türkçe işletim sistemi yerel ayarında (`tr-TR`) noktalı `"38.5"` değerinin `"385"` olarak okunması veya virgüllü değerlerin binlik ayırıcı sanılması engellenir. İlgili ölçüm çalışma belleğinde yoksa koşul `false` döner.

### 3.3. İleri zincirleme ve çakışma çözümü (önceliklendirme stratejisi)

`ForwardChainingEngine.Run` metodu veri yönelimli ileri zincirleme (Forward Chaining) uygular. Her turda kural tabanı taranarak üç şartı sağlayan kurallar **çatışma kümesine** (`candidateRules`) toplanır:
- Kural daha önceki bir turda ateşlenmemiş olmalıdır (`firedRuleIds`),
- Kuralın üreteceği `Conclusion` önermesi aynı özne, yüklem ve değerle çalışma belleğinde zaten bulunuyor olmamalıdır (sonsuz döngü ve gereksiz tekrar önlemi),
- Kuralın tüm koşulları `ConditionMatcher.TryMatchRule` tarafından mevcut çalışma belleğiyle doğrulanmış olmalıdır.

Çatışma kümesi boşsa yeni bilgi üretilemeyeceği için döngü sonlanır. Aynı anda birden fazla kural tetiklendiğinde seçim `MedicalRule.ResolveConflict` stratejisiyle yapılır:
1. **Öncelik (`Priority`):** Öncelik puanı daha yüksek olan kural seçilir (örneğin acil göğüs ağrısı sevk kuralı `R004` öncelik `5` olduğu için öncelik `3` olan `R001` kuralından önce çalışır).
2. **Eşitlik bozma (`RuleId`):** En yüksek önceliği paylaşan birden fazla aday varsa `string.CompareOrdinal` ile sözlüksel olarak küçük kimlikli kural seçilir (örneğin aynı anda tetiklenen öncelik `3` kurallarından `R001`, `R005`'ten önce seçilir).

Her turda çatışma kümesindeki tüm adaylar (`Candidates`) ve seçilen kuralın neden kazandığı (`SelectionReason`: tek aday, en yüksek öncelik veya eşit öncelikte `RuleId` sırası) `InferenceStep` içine kaydedilir. Seçilen kuralın sonucu Modus Ponens gereği yeni bir `Fact` (`FactSource.Derived`, `RuleId`, `StepNumber`) olarak üretilir ve sonraki turlarda başka kuralların koşulunu tetikleyebilir (örneğin `R008 → R001 → R006 → R007` zinciri).

### 3.4. Tek değerli ve çok değerli olgu çelişkileri (`WorkingMemory`)

Bir hastada aynı anda birden fazla olası hastalık ön tanısı bulunabileceği için `Disease.PossibleDiagnosis` çok değerli kabul edilir; farklı hastalık kodları (`D001`, `D002` vb.) birbiriyle çelişmeden çalışma belleğine ve `Hypotheses` listesine eklenir. Kural tabanlı çıkarım olasılık hesabı yapmadığından tanılara yapay yüzde veya olasılık puanı atanmaz.

`Disease.PossibleDiagnosis` dışındaki tüm `Subject + Predicate` çiftleri (örneğin `Patient.Referral`) tek değerlidir. Çalışma belleğinde aynı özne ve yüklem için farklı bir değer zaten varsa mevcut (ilk türetilen veya girdi kaynaklı) olgu **sessizce ezilmez, korunur**. Sonradan çalışan kuralın ürettiği çelişen olgu ve onu engelleyen mevcut olgu (`BlockingFact`, `HasConflict = true`) ilgili `InferenceStep` kaydında açıkça gösterilir.

## 4. Açıklama mekanizması ("Sevk / Teşhis kararı neden verildi?")

`InferenceExplainer` sınıfı yeniden kural çalıştırmaz; yalnızca motorun ürettiği `InferenceResult` nesnesini okuyarak iki düzeyde Türkçe açıklama sunar:

1. **Adım adım çıkarım izi (`ExplainResult`):** Başlangıçtaki `[Girdi]` ve `[Geçmiş]` olgularını, her adımda çatışma kümesine giren aday kuralları, hangi kuralın hangi öncelik gerekçesiyle seçildiğini, kuralın hangi olguları kullandığını, ürettiği yeni olguyu ve varsa çelişki (`BlockingFact`) kaydını sırasıyla raporlar.
2. **Geriye dönük "Neden?" açıklaması (`ExplainWhy`):** Sorgulanan herhangi bir **sevk kararı** (ör. `Patient Referral = UrgentEvaluation` veya `ClinicalReview`) ya da **teşhis kararı** (ör. `Disease PossibleDiagnosis = D001`) için o olguyu üreten `StepNumber` ve `SelectedRuleId` kaydını bulur; ardından o kuralın dayandığı `UsedFacts` olgularını özyinelemeli olarak geriye doğru takip eder. Bir dalda `[Girdi]` veya `[Geçmiş]` kaynaklı başlangıç olgusuna ulaşıldığında o dal tamamlanır. Çelişki nedeniyle belleğe alınmayan bir karar sorgulanırsa, hangi adımda üretildiği ve hangi mevcut olgu tarafından engellendiği de açıklanır.

Canlı WPF arayüzündeki **Vaka Analizi** sekmesi (`CaseView`), `InferenceResult.Steps` listesini adım tablosuna bağlar ve türetilen her sevk/teşhis kararını **"Neden?"** açılır kutusunda sunarak `InferenceExplainer.ExplainWhy` çıktısını doğrudan ekranda gösterir.

## 5. Örnek çıkarım senaryoları

`data/medical-knowledge.json` içindeki 3 hastalık ve 11 kuralla doğrulanan temel senaryolar ve motorun ürettiği adım sıraları aşağıdadır:

| Senaryo | Başlıca Girdiler | Çalışan Kural Sırası | Çıkarım ve Açıklama Özeti |
|---|---|---|---|
| **Senaryo 1** (Eşit öncelik ve zincir) | Yaş 42, Ateş 38,2 °C, `FEVER=Present`, `COUGH=Present`, `CHEST_PAIN=Absent` | `R001 → R005 → R006 → R007` | İlk turda eşit öncelikli (`3`) `R001` ve `R005` arasından `RuleId` sırasıyla `R001` seçilir; `D001` (Influenza) tanısı `R006` üzerinden `R007` (`ClinicalReview` sevki) kuralını tetikler. |
| **Senaryo 2** (Farklı öncelik ve sevk çelişkisi) | Yaş 59, Tansiyon 145/90, Ateş 38,3 °C, `CHEST_PAIN=Present`, `FEVER=Present`, `COUGH=Present` | `R004 → R001 → R005 → R006 → R007 (çelişki) → R010` | `R004` en yüksek öncelikle (`5`) ilk adımda `UrgentEvaluation` acil sevkini üretir. 5. adımda `R007` (`ClinicalReview`) çalışır ancak mevcut acil sevk ezilmez, `BlockingFact` olarak kaydedilir; 7. turda aday kalmadığı için motor durur. |
| **Senaryo 3** (Sayısal eşikler ve `Unknown`) | Yaş 70, Tansiyon 158/96, Ateş 37,2 °C, `CHEST_PAIN=Unknown`, Glikoz 175 mg/dL | `R010 → R009` | Tansiyon (`>= 140/90`) ile `ElevatedReading` ve yaş (`>= 65`) ile `OlderAdult` türetilir; bilinmeyen göğüs ağrısı `R004`'ü, eşik altı ateş ve glikoz `R008` ile `R011`'i tetiklemez. |
| **Sıcaklık ve Tahlil Zinciri** | Ateş 38,5 °C (başlangıçta `FEVER` yok), geçmişten `COUGH=Present`, Glikoz 195 mg/dL | `R008 → R001 → R005 → R006 → R007 → R011` | `R008` sayısal sıcaklıktan `FEVER=Present` üretir; bu türetilmiş olgu geçmişteki öksürükle birleşip `D001` tanısını ve `ClinicalReview` sevkini zincirler; `R011` glikoz inceleme kararını üretir. |

Örneğin son senaryoda *"Sevk kararı (`Patient Referral = ClinicalReview`) neden verildi?"* sorulduğunda `ExplainWhy` çıktısı kararı `R007 ← R006 ← R001 ← R008` üzerinden başlangıçtaki `[Girdi] BodyTemperature = 38.5` ve `[Geçmiş] COUGH = Present` olgularına kadar adım adım indirger.

## 6. Test ve doğrulama

Çıkarım motoru için `tests/InferenceSmokeTest` altında bağımsız doğrulama programı hazırlanmıştır:

```powershell
dotnet build SmartHospital.sln -c Release
dotnet run --project tests/InferenceSmokeTest/InferenceSmokeTest.csproj -- data/medical-knowledge.json
```

- Çözüm genelindeki 10 projenin tamamı (`Release` ve `Debug`) **0 hata, 0 uyarı** ile derlenmektedir.
- Ana entegrasyon (`main`) sürümündeki ilk motor paketinde **25/25** kabul kontrolü ve tüm modülleri birlikte sınayan `SystemIntegrationTest` içinde **75/75** kontrol başarıyla geçmiştir.
- `feat/inference-engine` dalındaki genişletilmiş pakette (`InferenceInput`, `InferenceInputConverter`, `NumberStyles.AllowDecimalPoint` virgüllü/negatif ölçüm koruması ve `mg/dL` birim doğrulaması dahil) **38/38** testin tamamı geçmektedir (`tests/InferenceSmokeTest/test-results.txt`).

## 7. Bilinen sınırlar

- Proje gereksinimi ileri veya geri zincirlemeden birinin tam uygulanmasını istediği için P0 kapsamında ileri zincirleme eksiksiz gerçeklenmiş; geri zincirleme için sonuç sözleşmesinde (`InferenceMethod.Backward` ve `Goal` alanı) genişleme noktası ayrılmıştır.
- Kural tabanındaki eşikler ve hastalık kuralları eğitim amaçlı sentetik verilerdir; motorun ürettiği `PossibleDiagnosis` kayıtları klinik olarak doğrulanmış tanı anlamına gelmez.
Kertenkele ve Sürü cülere selamlar hocam.