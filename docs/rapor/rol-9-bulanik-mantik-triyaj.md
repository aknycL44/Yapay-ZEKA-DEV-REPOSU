# Rol 9 - Bulanık Mantık (Fuzzy Logic) ve Triyaj Sorumlusu

**Öğrenci:** Ömer Faruk Arda - **Öğrenci No:** B241200005
**Çalışma branch'i:** `feat/fuzzy-logic`

## 1. Görev tanımı

Hastanın yaşamsal bulgularına (vücut sıcaklığı, büyük tansiyon, küçük tansiyon ve ağrı puanı) bakarak 0 ile 100 arasında aciliyet puanı hesaplayan bulanık mantık triyaj modülünü (Modül 5) geliştirdim. Modül sadece tek bir puan üretmiyor. Arayüzdeki Vaka Analizi sekmesinde grafik çizilebilmesi için giriş üyelik derecelerini, kuralların kırpılmış çıktılarını ve birleşik Centroid eğrisini de hesaplayıp döndürüyor.

## 2. Kullanılan teknoloji ve genel yapı

Modülü C# ile `net10.0` sınıf kütüphanesi olarak yazdım. Dışarıdan hazır bir bulanık mantık paketi kullanmadık ve üyelik ile ağırlık merkezi hesaplarının hepsini temel matematik işlemleriyle sıfırdan kurduk. Kodun rahat takip edilmesi için karmaşık LINQ ifadeleri yerine düz `for` döngüleri ve `if-else` blokları kullandım.

Dosya yapısı üç kısımdan oluşuyor:
- `src/Core/Fuzzy` klasöründe diğer modüllerin ve arayüzün ortak kullandığı veri modelleri (`TriagePriority`, `FuzzyPoint`, `MembershipEvaluation`, `TriageInput`, `FuzzyRuleTrace`, `TriageResult`) yer alıyor.
- `src/Fuzzy` klasöründe üçgen ve yamuk üyelik fonksiyonları (`MembershipFunctions.cs`), JSON okuma sınıfları (`FuzzyConfig.cs`) ve asıl hesaplama motoru (`FuzzyTriageEngine.cs`) bulunuyor.
- `data/fuzzy-triage.json` dosyasında değişken sınırları, üyelik noktaları ve 13 tane triyaj kuralı tutuluyor. Eşik değerlerini koda sabit gömmediğimiz için kurallar JSON içinden kolayca değiştirilebiliyor.

## 3. Üyelik fonksiyonları ve hesaplama adımları

`FuzzyTriageEngine` içindeki `Evaluate` metodu gelen `TriageInput` verisini üç adımda hesaplıyor:

1. **Bulanıklaştırma:** Hastanın ölçülen değerlerini `BodyTemperature` (32,0 - 42,5 °C), `SystolicBloodPressure` (50 - 240 mmHg), `DiastolicBloodPressure` (30 - 140 mmHg) ve `PainScore` (0 - 10) aralıklarında üçgen (`Triangle`) ve yamuk (`Trapezoid`) fonksiyonlardan geçiriyoruz. Sınırı aşan uç bir değer gelirse grafik dışına düşüp sıfır çıkmasın diye değeri `Min` ve `Max` aralığına çekiyoruz. Ölçülmemiş yani `null` gelen alanları sözlüğe hiç eklemiyoruz.
2. **Mamdani kural çıkarımı ve kırpma:** JSON dosyasındaki 13 kuralı (`F001` - `F013`) sırayla kontrol ediyoruz. Kuralda `AND` varsa ve istenen tüm ölçümler girilmişse koşulların en küçüğünü (`Math.Min`) alıyoruz. Bağlaç `OR` ise eldeki koşulların en büyüğünü (`Math.Max`) ateşlenme gücü olarak seçiyoruz. Sonra çıkış kümesinin (`Low`, `Medium`, `High` veya `Critical`) grafiğini 0'dan 100'e kadar `SampleStep = 1.0` adımla (101 nokta) tarayıp üst kısmını bu ateşlenme gücünden kırpıyoruz.
3. **Birleştirme ve Centroid durulaştırma:** Her noktada tüm kuralların kırpılmış değerlerine bakıp `Math.Max` ile en büyük üyeliği seçiyoruz ve tek bir birleşik çıkış grafiği elde ediyoruz. En son ağırlık merkezi hesabı için her `x` noktasını kendi üyelik değeriyle çarpıp paya ekliyoruz ve üyelik değerlerinin toplamını da paydaya yazıyoruz (`Pay / Payda`).

Çıkan aciliyet puanına göre öncelik sınıfını şu eşiklerle belirledik:
- `78,0` ve üstü `Critical` (Kritik)
- `55,0 - 77,99` arası `High` (Yüksek)
- `28,0 - 54,99` arası `Medium` (Orta)
- `28,0` altı `Low` (Düşük)

Hiçbir kural çalışmazsa payda `0` çıktığı için bölme işlemi yapmıyoruz. Bu durumda puanı `null` ve önceliği `Indeterminate` (Belirsiz) olarak döndürüyoruz. Ekranda gösterilen `StatusMessage` bilgisini de doğrudan Türkçe üretiyoruz.

## 4. Örnek triyaj senaryoları

`data/fuzzy-triage.json` kurallarıyla motorun farklı hasta değerleri için ürettiği sonuçlar aşağıdaki tabloda yer alıyor.

| Senaryo | Tansiyon (mmHg) | Ateş (°C) | Ağrı (0-10) | Tetiklenen Kural | Aciliyet Puanı | Öncelik |
|---|---|---|---|---|---|---|
| Normal bulgular | 115 / 75 | 36,6 | 1 | F010 | 11,41 | Low (Düşük) |
| Hafif ateşli hasta | 115 / 75 | 37,9 | 2 | F007 | 43,33 | Medium (Orta) |
| Yüksek ateşli hasta | 115 / 75 | 39,2 | 2 | F004 | 71,67 | High (Yüksek) |
| Kritik hasta | 190 / 95 | 39,5 | 9 | F001, F002 | 91,89 | Critical (Kritik) |
| Kısmi eksik ölçüm | null / null | 39,5 | 9 | F002 | 91,89 | Critical (Kritik) |
| Tamamen eksik ölçüm | null / null | null | null | Yok (Payda = 0) | null | Indeterminate (Belirsiz) |

Kısmi eksik ölçüm örneğinde hastanın tansiyonu girilmemiş olsa bile motor eldeki ateş ve ağrı değerleriyle `F002` kuralını çalıştırıp kritik durumu bulabiliyor.

## 5. Test

Doğrulama testlerini `tests/FuzzySmokeTest` projesinde topladık. Ana dizinden şu komutla çalıştırılıyor:

```powershell
dotnet run --project tests/FuzzySmokeTest/FuzzySmokeTest.csproj -- data/fuzzy-triage.json
```

Komut çalıştığında `T01` ile `T16` arasındaki **16 testin 16'sı da geçiyor** ve sonuçlar `tests/FuzzySmokeTest/test-results.txt` dosyasına kaydediliyor. Testlerde kontrol ettiğimiz başlıca durumlar şunlar:
- Üçgen ve yamuk fonksiyonların tepe, eğim ve sınır dışı hesapları
- `0` ile `1` dışındaki üyelik değerlerinin hata verip reddedilmesi
- Dört öncelik seviyesinin (`Low`, `Medium`, `High`, `Critical`) ve Türkçe durum mesajlarının üretilmesi
- `AND` kurallarında `min` ve `OR` kurallarında `max` hesabının kontrolü
- Kısmi veya tamamen `null` gelen ölçümlerin sıfır sayılmaması
- Payda sıfır çıktığında `null` puan ve `Indeterminate` öncelik dönülmesi
- Ters `Min-Max` aralığı, tanımsız terim adı ve çok küçük `SampleStep` gibi hatalı ayarların engellenmesi

Arayüz birleştirmesinden sonra yapılan genel sistem testlerinde de 16/16 sonucu sorunsuz geçti.

## 6. Karşılaşılan sorunlar ve çözümler

- **`VitalSigns` alanlarının `nullable` olması:** Rol 7 ile entegrasyon yaparken sıcaklık ve tansiyon alanları boş bırakılabilir (`int?` ve `decimal?`) hale getirildi. Eksik ölçümleri 0 kabul etseydik verisi girilmeyen hasta düşük tansiyon veya düşük ateş kuralına (`F001` ve `F003`) girip yanlışlıkla `Critical` çıkacaktı. Bu yüzden `TriageInput` ve `FuzzyTriageEngine` içinde `.HasValue` kontrolü yaptık ve sadece değeri girilmiş ölçümleri işleme aldık.
- **Kural çalışmayan vakalarda sıfıra bölme:** Tüm ölçümler boş geldiğinde ya da hiçbir kural tetiklenmediğinde Centroid paydası `0` oluyordu. Yanlışlıkla `0` puan üretmemek için bu durumda puanı `null` bıraktık ve önceliği `Indeterminate` (Belirsiz) yapıp Türkçe uyarı mesajı döndürdük.
- **Ayarların sonradan değiştirilmesi ihtimali:** Kurucu metotta `ValidateConfig` ile yanlış aralıkları ve olmayan terimleri engellemiştik. Daha sonra Rol 7 ile kodu incelerken dışarıdan verilen `_config` nesnesindeki `SampleStep` değerinin sonradan `0` yapılması durumunda `Evaluate` içindeki döngünün sonsuz döngüye girebileceğini gördük. Bunu önlemek için `Evaluate` metodunun hemen başına da `ValidateConfig(_config)` kontrolünü ekledik ve en az `0,01` adım ile en fazla `10000` nokta sınırını koruduk.
- **Durum mesajında İngilizce kelimeler kalması:** İlk başta `StatusMessage` içine enum adını direkt yazdırdığım için ekranda `Low` ve `High` gibi İngilizce ifadeler çıkıyordu. `GetPriorityText` adında yardımcı bir metot yazıp mesaj içeriklerini `Düşük`, `Orta`, `Yüksek`, `Kritik` ve `Belirsiz` olarak düzelttim.

## 7. Bilinen sınırlar

- Triyaj kuralları ortak `VitalSigns` modelindeki dört sayısal değer (ateş, büyük tansiyon, küçük tansiyon ve ağrı) üzerinden çalışıyor. Nabız veya oksijen değeri ortak modelde olmadığı için kurallara eklenmedi.
- Bazı kısmi veri girişlerinde hiçbir kural çalışmayabilir. Örneğin ateş ve ağrı girilmeden sadece normal tansiyon girilirse `F010` kuralı ateşi de `AND` ile beklediği için tetiklenmez ve sonuç `Indeterminate` döner.
- JSON içindeki sınır değerleri ve 13 kural ders projesi için hazırlanmış örnek verilerdir ve gerçek tıbbi teşhis için kullanılamaz.