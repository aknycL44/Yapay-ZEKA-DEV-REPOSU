# Bilgi tabanı — Hasta test senaryoları

Bu senaryolar sentetik eğitim verileri içerir. Klinik olarak doğrulanmış tanı vakaları değildir.

## Senaryo 1 — Kural zincirleme

- Yaş: 42
- Sistolik kan basıncı: 120
- Diyastolik kan basıncı: 80
- Vücut sıcaklığı: 38,2
- Göğüs ağrısı: Yok (`Absent`)
- Laboratuvar sonuçları: Glikoz = 95 mg/dL
- Ateş (`FEVER`): Var (`Present`)
- Öksürük (`COUGH`): Var (`Present`)

Beklenen kural yapısı: `R001 → R006 → R007`.

Çakışma örneği: R001 ve R005 aynı önceliğe sahiptir. R001, `RuleId` sıralamasıyla seçilir.

## Senaryo 2 — Farklı öncelikler

- Yaş: 59
- Sistolik kan basıncı: 145
- Diyastolik kan basıncı: 90
- Vücut sıcaklığı: 38,3
- Göğüs ağrısı: Var (`Present`)
- Laboratuvar sonuçları: Glikoz = 110 mg/dL
- Ateş (`FEVER`): Var (`Present`)
- Öksürük (`COUGH`): Var (`Present`)

Çakışma örneği:

- R001 önceliği = 3
- R004 önceliği = 5

Beklenen kural seçimi: R004.

## Senaryo 3 — Sayısal karşılaştırmalar

- Yaş: 70
- Sistolik kan basıncı: 158
- Diyastolik kan basıncı: 96
- Vücut sıcaklığı: 37,2
- Göğüs ağrısı: Bilinmiyor (`Unknown`)
- Laboratuvar sonuçları: Glikoz = 175 mg/dL
- Öksürük (`COUGH`): Yok (`Absent`)

Amaç: yaş, kan basıncı, sıcaklık ve laboratuvar sonuçlarına ilişkin sayısal karşılaştırma koşullarını test etmek.

Beklenen klinik sonuç: Kural şeması ve eğitim amaçlı eşikler üzerinde anlaşılana kadar tanımlanmamıştır.
