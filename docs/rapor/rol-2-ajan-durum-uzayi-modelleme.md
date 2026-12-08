## Rol 2 — Ajan & Durum Uzayı Modelleme Uzmanı Teknik Özeti ve P0-01 Kabul Kanıtları

**Geliştirici:** Efe Meriç Güler (`Merox31`)  
**Çalışma Dalı (Branch):** `feat/environment`  
**Hedef Dal (PR #1):** `dev`  
**Sorumluluk Alanı:** Şehir ortamı, durum uzayı graf modeli ($G=(V,E)$), düğüm/kenar veri yapıları ve fiziksel-geometrik tutarlılık doğrulamaları.

---

### 1. Rol ve Mimari Sorumluluk Sınırı
* **Ortam ve Durum Uzayı Tasarımı:** İki boyutlu şehir haritası üzerindeki kavşaklar, hastane girişleri ve ambulans istasyonları UI'dan (piksel/zoom bağımsız) yalıtılmış biçimde metre cinsinden koordinatlarla modellenmiştir.
* **Modül Bağımsızlığı:** `SmartHospital.Core.Navigation` altındaki tüm sınıflar dış kütüphanelere veya UI katmanına bağımlı olmayacak şekilde tasarlanmıştır. Arama algoritmaları (BFS, DFS, UCS, Greedy, $A^*$) bu graf yapısını salt okunur girdi olarak tüketmektedir.

---

### 2. Geliştirilen Bileşenler (`src/Core/Navigation/`)

1. **`NodeKind.cs` (Düğüm Türleri):**
   * Şehir ağındaki noktaları ayırt etmek üzere `Intersection` (Kavşak), `HospitalEntrance` (Hastane Girişi) ve `AmbulanceStation` (Ambulans İstasyonu) sabitleri tanımlanmıştır.

2. **`Node.cs` (Düğüm Modeli):**
   * Her düğüm benzersiz `Guid` (`NodeId`), ad (`Name`), tür (`Kind`) ve `MapPoint` (`Position`) alanlarıyla değişmez (*immutable*) olarak oluşturulmuştur.
   * Boş `Guid`, boş/yalnızca boşluk karakterlerinden oluşan ad, `null` konum ve enum dışı tanımsız sayısal tür değerleri yapıcı metot (*constructor*) aşamasında reddedilir. Aynı isme sahip fakat farklı kimlikli düğümler desteklenir.

3. **`Edge.cs` (Yönlü Yol Kenarı Modeli):**
   * Yollar `FromNodeId` $\rightarrow$ `ToNodeId` yönünde tek yönlü olarak modellenmiştir; $A \rightarrow B$ bağlantısı otomatik olarak $B \rightarrow A$ bağlantısı oluşturmaz.
   * Kendi kendine dönen kenarlar (`FromNodeId == ToNodeId`), boş kimlikler ve sıfır/negatif/`NaN`/sonsuz mesafe (`LengthMetres`) veya hız (`FreeFlowSpeedMetresPerSecond`) değerleri reddedilir.
   * Serbest akış süresi (`FreeFlowDurationSeconds`) ayrı bir değişken yerine `LengthMetres / FreeFlowSpeedMetresPerSecond` formülüyle türetilir ve sonlu olduğu doğrulanır. Farklı `EdgeId` değerleriyle aynı iki düğüm arasında paralel yollar tanımlanabilir.

4. **`Graph.cs` (Graf Bütünü ve Tutarlılık Denetimi):**
   * Düğüm ve kenar koleksiyonları `TryAdd` ile kontrol edilerek yinelenen kimliklerin (ID) mevcut kayıtları sessizce ezmesi önlenmiş, dışarıya `ReadOnlyDictionary` olarak sunulmuştur.
   * Her kenarın başlangıç ve bitiş düğümlerinin graf içinde mevcut olduğu doğrulanır; kopuk graflar ve izole düğümler geçerli kabul edilir.
   * **Geometrik Alt Sınır Kontrolü:** Her yolun fiziksel uzunluğunun, uç noktaları arasındaki Öklid (kuş uçuşu) mesafesinden ($\sqrt{\Delta x^2 + \Delta y^2}$) kısa olamayacağı doğrulanarak $A^*$ sezgisel fonksiyonunun güvenli alt sınır (*admissible*) koşulu garanti altına alınmıştır.

---

### 3. Derleme ve P0-01 (NAV-03 – NAV-10) Kabul Kanıtları

#### Derleme Çıktıları (`dotnet build`)
```text
PS C:\Users\Meriç\source\Yapay-ZEKA-DEV-REPOSU> dotnet build src/Core/SmartHospital.Core.csproj
  SmartHospital.Core net10.0 başarılı(0,8sn) -> src\Core\bin\Debug\net10.0\SmartHospital.Core.dll

PS C:\Users\Meriç\source\Yapay-ZEKA-DEV-REPOSU> dotnet build SmartHospital.sln
  SmartHospital.Core net10.0 başarılı
  SmartHospital.Environment net10.0 başarılı
  SmartHospital.Search net10.0 başarılı
  SmartHospital.Simulation net10.0 başarılı
  SmartHospital.UI net10.0-windows başarılı
  "3,7" sn'de başarılı oluşturun (0 Hata, 0 Uyarı)
