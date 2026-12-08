# Bilgi tabanı — bağımsız kabul testleri

Depo kökünden:

```powershell
dotnet run --project tests/KnowledgeSmokeTest/KnowledgeSmokeTest.csproj -c Release -- data/medical-knowledge.json
```

Testler katalog yükleme, tekrarlanan DiseaseId ve RuleId, geçersiz hastalık başvuruları, kural önceliği ve eşitlik sırası, salt okunur koleksiyonlar, geçerli/geçersiz karşılaştırma işleçleri ve sayısal koşulların doğrulanmasını kapsar.

Başlangıç bilgi tabanı 3 hastalık ve 11 kural içerir. R008 → R001 → R006 → R007 zincirinin yürütülmesi için ayrıca [çıkarım motoru testlerini](../InferenceSmokeTest/README.md) kullanın. Bütün tıbbi veriler sentetiktir ve klinik olarak doğrulanmamıştır.

3 Aralık 2026 tarihli 13/13 kabul kaydı tarihsel sonuçtur. Ham sonuçlar [test-results.txt](test-results.txt) içinde korunur. Güncel test sayısı ve sonuçları komut çıktısından okunmalıdır.

[Proje README](../../README.md)
