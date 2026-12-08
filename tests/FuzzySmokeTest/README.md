# Bulanık mantık kabul testleri

Depo kökünden:

```powershell
dotnet run --project tests/FuzzySmokeTest/FuzzySmokeTest.csproj -c Release -- data/fuzzy-triage.json
```

Üyelik fonksiyonları, Mamdani kural değerlendirmesi, Centroid, eksik ölçümler ve geçersiz yapılandırma senaryoları kontrol edilir. [test-results.txt](test-results.txt) geçmiş çalıştırma kaydıdır; yeni sonuç için testi yeniden çalıştırın.

[Proje README](../../README.md)
