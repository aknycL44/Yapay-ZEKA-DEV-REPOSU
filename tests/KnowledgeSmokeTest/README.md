# Bilgi tabanı — Bağımsız kabul testleri

## Amaç

Rol 7'nin tıbbi bilgi tabanı için bağımsız testler.

Bütün tıbbi örnekler sentetik ve eğitim amaçlıdır. Klinik olarak doğrulanmamıştır.

## Çalıştırma

Depo kök dizininden:

```sh
dotnet run --project tests/KnowledgeSmokeTest/KnowledgeSmokeTest.csproj -- data/medical-knowledge.json
```

## Test sonuçları

3 Aralık 2026 tarihinde 13/13 test geçti.

### Katalog doğrulaması

1. Geçerli katalog
2. Tekrarlanan `DiseaseId` değerinin saptanması
3. Tekrarlanan `RuleId` değerinin saptanması
4. Geçersiz hastalık başvurusunun saptanması

### Çakışma çözümü

5. Önceliği yüksek kuralın seçilmesi
6. Eşitlikte `RuleId` ile belirlenimci seçim

### Salt okunur koleksiyonlar

7. `Conditions` koleksiyonunun korunması
8. `Symptoms` koleksiyonunun korunması

### Karşılaştırma doğrulaması

9. Geçerli sayısal karşılaştırma
10. Geçersiz işlecin reddedilmesi
11. Sayısal olmayan değerin reddedilmesi
12. Belirti durumunda işleç kullanımının reddedilmesi
13. Katalogdaki beş karşılaştırma koşulunun doğrulanması

## Bilgi tabanı

Katalog şu anda:

- 3 hastalık
- 11 kural
- 5 sayısal karşılaştırma koşulu

içerir.

Kural zinciri: `R008 → R001 → R006 → R007`.

Kural zincirinin yapısı katalogda tanımlıdır. Uçtan uca çıkarım yürütümü henüz test edilmemiştir.

## Kanıt

Kaydedilen test çıktısı için `test-results.txt` dosyasına; sentetik hasta senaryoları için `patient-scenarios.md` dosyasına bakılabilir.

## Sorumluluk

Rol 7 bilgi tabanını, kural tanımlarını, katalog doğrulamasını ve çakışma çözümünü sağlar.

Rol 8 çıkarım yürütümünü ve açıklamaları uygular.

Sayısal karşılaştırmaların yürütülmesi ve entegrasyon henüz tamamlanmamıştır.
