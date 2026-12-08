**Numara** B241200051  
**Ad** Kerem Mert Yıldızbayrak  
**Rol** 6 – Alfa-Beta

# Akıllı Hastanede Kritik Kaynak Dağıtımı ve Alfa-Beta Budaması

**ISE 315 – Yapay Zekâya Giriş | Modül 3**

## 1. Amaç ve problem tanımı

Bu modül, acil vakalar ile planlı operasyonlar aynı anda sınırlı hastane kaynaklarına ihtiyaç duyduğunda hangi talebin önceliklendirileceğini inceler. Örnek senaryoda ameliyathane ve yoğun bakım yatağı kapasitesi sınırlıdır. Her talep, ihtiyaç duyduğu kaynak miktarı, kabul edilmesi durumunda sağladığı fayda ve ertelenmesi durumunda doğurduğu ceza ile tanımlanır.

Problem iki oyunculu, sıfır toplamlı bir oyun olarak modellenmiştir. **MAX** acil vakaları, **MIN** planlı operasyonları temsil eder. MAX ortak değerlendirme puanını yükseltmeye, MIN ise düşürmeye çalışır. Bir talep ancak kalan kapasite ihtiyacı karşılıyorsa kabul edilebilir.

## 2. Alfa-Beta budamasının uygulanması

Minimax, MAX düğümünde çocukların en yüksek puanını, MIN düğümünde en düşük puanını seçer. Alfa-Beta araması, bu sonucu daha az düğüm ziyaret ederek elde etmek için iki sınır taşır.

- **Alfa (α)**, MAX’ın daha önce incelenen seçeneklerden elde edebildiği en iyi alt sınırdır.
- **Beta (β)**, MIN’in daha önce incelenen seçeneklerden elde edebildiği en iyi üst sınırdır.

Arama kökte α = −∞ ve β = +∞ ile başlar. Bir çocuk düğümün puanı hesaplandığında MAX düğümünde alfa, MIN düğümünde beta güncellenir. **α ≥ β** koşulu gerçekleştiğinde kalan kardeş dallar kökteki seçimi iyileştiremeyeceği için atlanır. Eşit puanda ilk sıradaki hamle korunur.

Örneğin MAX’ın ilk seçeneği **5** puan getirmiş olsun. İkinci seçeneğin altındaki MIN düğümü ilk çocuğunda **3** bulduğunda, o dalın değeri en fazla 3 olabilir. MAX zaten 5 değerinde bir seçeneğe sahip olduğu için MIN düğümünün kalan çocuklarını incelemeye gerek kalmaz.

## 3. Deney ve sonuçlar

İki algoritma, aynı kaynak dağıtımı ağacında çalıştırılmıştır. Doğrulanan örnekte ağacın toplam düğüm sayısı **15**, ulaşılan maksimum derinlik **4** olmuştur.

| Ölçüm | Minimax | Alfa-Beta |
|---|---:|---:|
| Ziyaret edilen düğüm | 15 | 12 |
| Budanan düğüm | 0 | 3 |
| Kök değerlendirme puanı | Ortak sonuç | Ortak sonuç |
| Seçilen hamle | Ortak hamle | Ortak hamle |

Düğüm ziyareti tasarrufu **(15 − 12) / 15 × 100 = %20** olarak hesaplanmıştır.

Çalışma süresi `Stopwatch` ile ayrı olarak ölçülür. Budanan düğüm sayısı ise derinlik sınırı içinde oluşturulan ağaçtaki toplam düğüm sayısından ziyaret edilenlerin çıkarılmasıyla hesaplanır. Böylece bir kesme sonucunda atlanan alt ağaçtaki bütün düğümler sayılır.

`AlphaBetaSmokeTest` kapsamında **45 kontrolün tamamı geçti**. Altı karşılaştırma senaryosunda iki algoritmanın kök puanı ve seçtiği hamle eşleşti. Ayrıca örnek ağaçta Alfa-Beta’nın **9 düğümü genişlettiği**, **3 yaprağı değerlendirdiği** ve **3 düğümü budadığı** doğrulandı.

## 4. Sonuç

Alfa-Beta budaması, incelenen kaynak dağıtımı senaryosunda Minimax ile aynı kararı üretirken düğüm ziyaretini **15’ten 12’ye** düşürmüştür. Budama kazancı hamlelerin incelenme sırasına ve ağacın yapısına bağlı olduğundan **%20’lik sonuç bu senaryoya aittir**. Canlı gösterimde iki algoritmanın aynı ağaç üzerinde çalıştırılıp kök puanı, seçilen hamle ve düğüm sayaçlarının yan yana sunulması, bu farkı doğrudan gösterir.
