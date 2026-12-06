# Çıkarım motoru — Bağımsız kabul testleri

## Amaç

Rol 8'in ileri zincirleme çıkarım motoru (`ConditionMatcher`, `WorkingMemory`, `MedicalKnowledgeLoader`, `ForwardChainingEngine`, `InferenceExplainer`) ve Core çıkarım sözleşmeleri için bağımsız kabul testleri.

Bütün tıbbi örnekler sentetik ve eğitim amaçlıdır. Klinik olarak doğrulanmamıştır.

## Çalıştırma

`branches/feat-inference-engine` (veya depo kök) dizininden:

```sh
dotnet run --project tests/InferenceSmokeTest/InferenceSmokeTest.csproj -- data/medical-knowledge.json
```

## Kapsanan doğrulamalar

1. `ConditionMatcher` belirti durumu (`Present`/`Absent`/`Unknown` yokluğu), sayısal karşılaştırma işleçleri (`>=`, `>`, `==`, ölçüm yokluğu), çoklu koşul (`R010`) ve `tr-TR` kültüründe noktalı ondalık ayrıştırması.
2. `WorkingMemory` tek değerli olgu çelişkisi (ilk türetilen veya girdi korunur, `BlockingFact` döner) ve `Disease.PossibleDiagnosis` çok değerli olgu politikası.
3. `MedicalKnowledgeLoader` katalog yükleme ve geçersiz JSON (`Comparison` sonucu, tekrarlanan `RuleId`) reddi.
4. `ForwardChainingEngine` Senaryo 1 (`R001 → R006 → R007` ve `RuleId` eşitlik çözümü), Senaryo 2 (6 adımlı kesin sıra + `R007` `BlockingFact` kaydı + 7. turda durma), Senaryo 3 (sayısal eşikler ve `Unknown` belirti), `R008 → R001 → R006 → R007` sıcaklık zinciri ve `R011` glikoz kuralı.
5. `InferenceExplainer` geriye dönük "Neden?" izi ve Türkçe raporlama.
6. `Fact` kurucusunun `Comparison` önermesini reddetmesi.

## Kanıt

Çalıştırılan son test çıktısı için `test-results.txt` dosyasına bakılabilir.
