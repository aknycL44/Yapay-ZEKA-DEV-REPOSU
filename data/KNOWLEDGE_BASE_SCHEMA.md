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

## Sayısal girdi adları

- `Age`: Yaş
- `BodyTemperature`: Vücut sıcaklığı
- `SystolicBloodPressure`: Sistolik kan basıncı
- `DiastolicBloodPressure`: Diyastolik kan basıncı
- `Lab.GlucoseMgDl`: Laboratuvar glikoz değeri (mg/dL)

Laboratuvar girdi verilerinin `Lab.GlucoseMgDl` ile eşleştirilmesi henüz entegrasyon gerektirir.

## Kural değerlendirmesi

Bir kuralın sonucu çıkarılmadan önce bütün koşulları sağlanmalıdır. Türetilen bir sonuç, başka bir kuralın koşulu olarak kullanılabilir.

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

## Katalog doğrulaması

`MedicalKnowledgeCatalogValidator.Validate(json)` kullanılır.

Doğrulama şu durumları reddeder:

- Tekrarlanan `DiseaseId`
- Tekrarlanan `RuleId`
- Bilinmeyen `DiseaseId` değerlerine başvuran hastalık sonuçları

JSON yükleme bileşeni doğrulamayı çağırmalıdır. Dosya yükleme ve veriyi model nesnelerine dönüştürme bu doğrulayıcıda uygulanmamıştır.

## Test

Depo kök dizininden çalıştırılır:

```sh
dotnet run --project tests/KnowledgeSmokeTest/KnowledgeSmokeTest.csproj -- data/medical-knowledge.json
```

3 Aralık 2026 tarihinde 13 bağımsız temel kontrolün geçtiği kaydedilmiştir.

`tests/KnowledgeSmokeTest/test-results.txt` dosyasına bakılabilir. Uçtan uca çıkarım entegrasyonu henüz test edilmemiştir.

## Önemli

Bütün tıbbi kurallar ve eşikler sentetik eğitim örnekleridir; klinik öneri değildir.
