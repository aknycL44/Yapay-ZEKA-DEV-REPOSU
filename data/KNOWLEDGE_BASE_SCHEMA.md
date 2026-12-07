
# Bilgi tabanı — Entegrasyon sözleşmesi

## Rol 7 / Rol 8

Rol 7 tıbbi olguları, kural tanımlarını, katalog doğrulamasını ve çakışma çözümünü sağlar.

Rol 8 kural değerlendirmesini, ileri/geri zincirlemeyi ve açıklama izlerini uygular.

## Katalog konumu

`data/medical-knowledge.json`

Katalog şu anda 3 hastalık ve 11 kural içerir.

## MedicalFact yapısı

- `Subject`: metin
- `Predicate`: metin
- `Value`: metin
- `Operator`: isteğe bağlı metin

## Desteklenen koşullar

### Belirti durumu

```json
{
  "Subject": "CHEST_PAIN",
  "Predicate": "Status",
  "Value": "Present"
}
```

Olası belirti durumları:

- `Unknown`: Bilinmiyor
- `Present`: Var
- `Absent`: Yok

Bilinmeyen durum, belirtinin yokluğu olarak değerlendirilmemelidir.

### Sayısal karşılaştırma

```json
{
  "Subject": "BodyTemperature",
  "Predicate": "Comparison",
  "Operator": ">=",
  "Value": "38.0"
}
```

Desteklenen işleçler: `>`, `>=`, `<`, `<=`, `==`, `!=`.

Sayısal değerler kültürden bağımsız ondalık biçiminde yazılır. Karşılaştırmaları Rol 8'in çıkarım motoru değerlendirir.

`Comparison` yalnızca kural koşullarında kullanılabilir. Kural sonuçlarında kullanılması geçersizdir.

## Sayısal girdi adları

- `Age`: Yaş
- `BodyTemperature`: Vücut sıcaklığı
- `SystolicBloodPressure`: Sistolik kan basıncı
- `DiastolicBloodPressure`: Diyastolik kan basıncı
- `Lab.GlucoseMgDl`: Laboratuvar glikoz değeri (mg/dL)

Laboratuvar sonuçları `LabResult` modeliyle temsil edilir.

`LabResult` şu alanları içerir:

- `LabCode`: Laboratuvar testi kodu
- `Value`: Sayısal sonuç
- `Unit`: Ölçüm birimi

Rol 8'in çıkarım motoru, laboratuvar girdisinin `Subject` alanını `"Lab." + LabCode` biçiminde oluşturacaktır.

Örnek: `GlucoseMgDl` kodu, `Lab.GlucoseMgDl` olarak kullanılır.

## Sayısal ölçümlerin çalışma belleğinde gösterimi

Hasta ölçümleri `Measurement` olgusu olarak temsil edilir.

Örnek:

```json
{
  "Subject": "BodyTemperature",
  "Predicate": "Measurement",
  "Value": "38.5"
}
```

Bu yapı yaş, vücut sıcaklığı, sistolik kan basıncı, diyastolik kan basıncı ve laboratuvar sonuçları için geçerlidir.

Sayısal değerler kültürden bağımsız biçimde yazılır. Ondalık ayırıcı olarak nokta kullanılır.

Bir kuraldaki `Comparison` koşulu, aynı `Subject` değerine sahip `Measurement` olgusuyla karşılaştırılır.

Örnek:

- Çalışma belleği: `BodyTemperature = 38.5`
- Kural koşulu: `BodyTemperature >= 38.0`
- Sonuç: Koşul sağlanır.

Ölçüm bulunmuyorsa karşılaştırma koşulu sağlanmamış kabul edilir.

Eksik ölçümler sıfır olarak değerlendirilmez.

Ölçülmemiş değerler için `null` kullanılabilir. Bu değerler çalışma belleğine sayısal ölçüm olarak eklenmez.

## Kural değerlendirmesi

Bir kuralın sonucu çıkarılmadan önce bütün koşulları sağlanmalıdır.

Türetilen bir sonuç, başka bir kuralın koşulu olarak kullanılabilir.

Örnek zincir:

`R008 → R001 → R006 → R007`

- `BodyTemperature >= 38.0`: Vücut sıcaklığı en az 38,0
- `FEVER Present`: Ateş var
- `PossibleDiagnosis D001`: Olası tanı D001
- `NeedsClinicalReview`: Klinik değerlendirme gerekli
- `ClinicalReview`: Klinik değerlendirmeye yönlendirme

Bu, eğitim amaçlı bir örnektir; klinik olarak doğrulanmış bir tanı yolu değildir.

## Çakışma çözümü

`MedicalRule.ResolveConflict` kullanılır.

1. Önceliği (`Priority`) yüksek olan kural seçilir.
2. Öncelikler eşitse, `string.CompareOrdinal` kullanılarak sözlüksel sıralamada küçük olan `RuleId` seçilir.
3. `RuleId` değerleri sabit genişlikli kimliklerdir: R001, R002 vb.

Rol 8 aday kuralları ve seçim gerekçesini açıklama izine kaydeder.

### Tek değerli ve çok değerli olgular

`Disease.PossibleDiagnosis` çok değerli bir olgudur.

Bir hasta için birden fazla olası tanı bulunabilir. Bu durum çakışma olarak değerlendirilmez.

`Disease.PossibleDiagnosis` dışındaki bütün `Subject + Predicate` çiftleri tek değerlidir.

Aynı `Subject + Predicate` için farklı `Value` değerleri türetilirse çakışma oluşur.

Örnek:

- `R004`: `Patient.Referral = UrgentEvaluation`
- `R007`: `Patient.Referral = ClinicalReview`

Her iki kural da tetiklendiğinde farklı sevk sonuçları ortaya çıkar.

Çıkarım motoru bu çakışmayı kaydetmeli ve sonuçlardan birini diğerinin üzerine sessizce yazmamalıdır.

Çakışmanın değerlendirilmesinde tanımlanmış kural önceliği ve eşitlik durumunda `RuleId` sıralaması kullanılır.

Bu bölüm bilgi tabanının çakışma politikasını tanımlar. Çalışma belleğinde çakışmanın uygulanması ve kaydedilmesi Rol 8'in sorumluluğundadır.

## Katalog doğrulaması

`MedicalKnowledgeCatalogValidator.Validate(json)` kullanılır.

Doğrulama şu durumları reddeder:

- Tekrarlanan `DiseaseId`
- Tekrarlanan `RuleId`
- Bilinmeyen `DiseaseId` değerlerine başvuran hastalık sonuçları
- Kural sonuçlarında `Comparison` kullanılması

JSON yükleme bileşeni doğrulamayı çağırmalıdır.

Dosya yükleme ve veriyi model nesnelerine dönüştürme bu doğrulayıcıda uygulanmamıştır.

## Test

Depo kök dizininden çalıştırılır:

```sh
dotnet run --project tests/KnowledgeSmokeTest/KnowledgeSmokeTest.csproj -- data/medical-knowledge.json
```

3 Aralık 2026 tarihinde 13 bağımsız temel kontrolün geçtiği kaydedilmiştir.

`tests/KnowledgeSmokeTest/test-results.txt` dosyasına bakılabilir.

Uçtan uca çıkarım entegrasyonu henüz test edilmemiştir.

## Önemli

Bütün tıbbi kurallar ve eşikler sentetik eğitim örnekleridir; klinik öneri değildir.
