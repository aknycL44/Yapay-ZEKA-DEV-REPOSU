# SystemIntegrationTest

Bütün modüllerin (Environment, Search, ExpertSystem, Fuzzy, GameTheory, Simulation, Persistence, Learning) birlikte çalışmasını sınayan uçtan uca kabul testleri.

## Çalıştırma

Depo kökünden:

```powershell
dotnet run --project tests/SystemIntegrationTest/SystemIntegrationTest.csproj -c Release -- data
```

Program her kontrol için `BAŞARILI` / `BAŞARISIZ` yazar ve sonunda toplamı verir. Hata varsa çıkış kodu 1 olur.

## Kapsanan başlıklar

1. Şehir haritası ve statik veri: 40–60 düğüm, 25–35 isimli sokak, 3 hastane, kararlı kimlikler, 6–8 profil, ansiklopedi kapsamı.
2. Beş arama algoritması gerçek şehir haritasında (süre/mesafe × Manhattan/Öklid): A* = UCS maliyeti, UCS en ucuz, BFS en az parça.
3. Dinamik trafik ve yol kapanması: yeni canlı graf, eski karşılaştırma görüntüsünün değişmemesi (NAV-11), kapalı sokağın rotada kullanılmaması.
4. Hasta üretimi: yaşa uygun ve tutarlı ölçümler, olay yerinin sokakla uyumu, gizli senaryonun çıkarım girdisine sızmaması, bilinmeyen belirtinin "yok" sayılmaması.
5. Kaynak tahsisi ve yaşam döngüsü: kısmi rezervasyon yok, aynı talep kapasiteyi iki kez düşürmez, izinsiz geçiş reddi, hastane seçimi.
6. Simülasyon: tek araçla vakaların 11 durumdan sırayla geçmesi, kaynakların bırakılması, geçmiş kaydı.
7. Çoklu ambulans: çelişkili atama olmaması, araçların paralel çalışması.
8. Taşıma sırasında kapanma: konum sıçramaması, rota yenileme, yol açılınca devam.
9. SQLite: yeniden açılışta kayıtların korunması, eski hastaya yeni vaka, geçmiş kuralları, kullanıcı risk alanı.
10. Öğrenen ajan: tekil sayım, zaman penceresi, bağlı sokak kümeleri, ara sokak atlanmaması, bölge sayımı.
11. Kaynak oyunu: Minimax ve Alfa-Beta aynı kök fayda, budama ve kapasite sınırı.
12. Simülasyondan öğrenmeye veri akışı.

Tüm tıbbi değerler eğitim amaçlı ve sentetiktir; klinik olarak doğrulanmamıştır.

## Ek regresyon ve stres seçeneği

Main'deki ZIP kaynak sürümü rezervasyon kimliği, vaka kimliği, trafik güncellemesi, geç tanı doğrulaması, doğum tarihi, ambulans kimliği ve zaman adımı için ek kontroller içerir. İsteğe bağlı 5.000 koşulu stres testi:

```powershell
dotnet run --project tests/SystemIntegrationTest/SystemIntegrationTest.csproj -c Release -- data --stress
```

Bu seçenek koşuların kapanış, tanı, geçmiş ve kaynak iadesini denetler. Gerçek başarı sayısı çalıştırma çıktısından okunmalıdır; önceden başarılı ilan edilmez.

[Proje README](../../README.md)
