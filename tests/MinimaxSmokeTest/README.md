# Minimax (Rol 5) - Kabul Testleri

## Çalıştırma

Repo kök klasöründen:

```
dotnet run --project tests/MinimaxSmokeTest/MinimaxSmokeTest.csproj
```

## Oyun kuralları (kısaca)

- MAX = acil talepler, MIN = planlı operasyon talepleri. MAX önce oynar.
- Sırası gelen oyuncu, kendi tarafındaki kabul edilmemiş ve kalan kapasiteye sığan bir talebi kabul ettirir.
- Sığan talebi yoksa ama rakibinin varsa pas geçer. İki tarafın da sığan talebi yoksa oyun biter.
- Fayda (MAX açısından) = acil net puan − planlı net puan.
  Net puan = kabul edilenlerin yararı − kabul edilmeyenlerin erteleme cezası.
- Derinlik sınırında kalan talepler o an için ertelenmiş sayılır.
- Eşitlikte ilk sıradaki hamle seçilir.

## Örnek ve elle hesap

| Talep | Taraf | İhtiyaç | Yarar | Ceza |
|---|---|---|---|---|
| Acil-1 | MAX | 1 ameliyathane | 10 | 8 |
| Acil-2 | MAX | 1 yoğun bakım | 6 | 4 |
| Planlı-1 | MIN | 1 ameliyathane | 7 | 2 |
| Planlı-2 | MIN | 1 yoğun bakım | 5 | 3 |

Kapasite: 1 ameliyathane + 1 yoğun bakım.

```
                 KÖK (MAX)  = max(3, -6) = 3  -> en iyi hamle Acil-1
                /                         \
        Acil-1 (MIN)                  Acil-2 (MIN)
            |                              |
        Planlı-2                       Planlı-1
   acil: 10-4=6, planlı: 5-2=3     acil: 6-8=-2, planlı: 7-3=4
   fayda = 6-3 = 3                 fayda = -2-4 = -6
```

- Ziyaret edilen düğüm 5, genişletilen 3, yaprak 2.
- Derinlik sınırı 1 olursa ikinci hamle ağaca girmez:
  Acil-1 dalı: acil 10−4 = 6, planlı −2−3 = −5, fayda 11. Acil-2 dalı: −2 − (−5) = 3. Kök = 11.

Alfa-Beta (Rol 6) aynı ağaçta aynı kök faydayı (3) ve aynı en iyi hamleyi (Acil-1) vermelidir.

## Sonuç

28/28 test geçti (4 Aralık 2026).
