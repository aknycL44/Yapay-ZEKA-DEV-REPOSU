# Akıllı Hastane ve Otonom Acil Müdahale Sistemi

ISE 315 - Yapay Zekaya Giriş Dönem Projesi

## Proje dili

Projenin kullanıcıya gösterilen metinleri, ekran başlıkları, uyarıları, açıklamaları ve ekip içi belgeleri Türkçe olacaktır. Türkçe karakterler UTF-8 biçiminde doğru kullanılacaktır. Ortak C# adları, veri anahtarları, dosya yolları ve standart algoritma kısaltmaları uyumluluk için korunur. Ham test çıktıları tarihsel kanıt olarak değiştirilmez. Ayrıntılar [geliştirme sınırları](CONSTRAINTS.md) belgesindedir.

## Proje belgeleri

- [Proje planı ve kapsam](PROJECT_PLAN.md)
- [Sistem mimarisi ve veri sözleşmeleri](ARCHITECTURE.md)
- [Ekip görevleri ve kabul koşulları](TASKS.md)
- [Geliştirme kuralları](CONSTRAINTS.md)
- [İlerleme ve doğrulama kayıtları](PROGRESS.md)
- [Codex çalışma talimatları](AGENTS.md)

## Katkı ve inceleme

Ekip üyeleri kendi görev branch'lerinde çalışır; teslimler `dev` hedefli pull request ile incelenir. Her teslim ilgili kabul koşullarını, gerçekten çalıştırılan testleri ve açık eksikleri belirtir. Commit ve pull request başlıkları kısa, teknik ve Türkçe olmalıdır. Katkı ve kullanılan yardım kaynakları doğru biçimde belirtilir.

## Yerel çalıştırma

Windows ve global.json ile uyumlu .NET 10 SDK gerekir. Depo kökünde:

```powershell
git switch dev
git pull origin dev
dotnet restore SmartHospital.sln
dotnet build SmartHospital.sln -c Release
dotnet run --project src/UI/SmartHospital.UI.csproj -c Release
```

JSON dosyaları derleme çıktısına kopyalanır. İlk paket geri yükleme için internet gerekebilir; gerekli paketler sağlandıktan sonra uygulama yerel çalışır. SQLite kayıtları Windows LocalApplicationData altındaki SmartHospitalAI klasöründe tutulur. Gerçek hasta bilgisi kullanılmamalıdır.

Sistem entegrasyon testini depo kökünden çalıştır:

```powershell
dotnet run --project tests/SystemIntegrationTest/SystemIntegrationTest.csproj -c Release -- data
```
