# Gunluk bulmaca odul simulasyonu (sim_daily.py)

Tablolar: canli XP (Pzt..Paz) [15, 15, 20, 20, 25, 25, 30], arsiv XP = canli / 2, canli RP 3, arsiv RP 0;
kilometre tasi [7, 30, 100] gun -> [10, 25, 50] RP, x10 rozeti 0 RP, numune 30 RP (stok <= 2), liste 560 RP, tohum 300.

Bolum basina yeni zincir tarifi: [2, 3, 5, 7, 1, 1, 1]

## 30 gun

| oyuncu | gun | gunluk XP / RP | bolumlerden XP / RP | toplam XP / RP | rutbe (medyan) | Nobel gunu | liste (560 RP) tamam: gun (oran) | RP>=30 ilk gun (toplam) | RP>=30 ilk gun (yalniz gunluk) | numune harcamasi RP |
|---|---|---|---|---|---|---|---|---|---|---|---|
| her gun | 30 | 630 / 125 | 1783 / 473 | 2413 / 598 | Bas Kimyager | - | 30 (%81) | 1 | 7 | 30 |
| haftada 4 (Pzt Sal Per Cmt) | 30 | 330 / 54 | 1700 / 452 | 2030 / 506 | Kimyager | - | - | 1 | 16 | 0 |
| yalniz hafta sonu | 30 | 220 / 24 | 1504 / 410 | 1724 / 434 | Kimyager | - | - | 6 | - | 0 |
| ara sira atlayan (10 gunde 1) | 30 | 570 / 91 | 1765 / 468 | 2335 / 559 | Kimyager | - | - | 1 | 7 | 60 |

**H1** her gun oynayan, 30 gunde gunluk RP = 125.0; sinir %25 x 560 = 140 -> TUTTU

## 90 gun

| oyuncu | gun | gunluk XP / RP | bolumlerden XP / RP | toplam XP / RP | rutbe (medyan) | Nobel gunu | liste (560 RP) tamam: gun (oran) | RP>=30 ilk gun (toplam) | RP>=30 ilk gun (yalniz gunluk) | numune harcamasi RP |
|---|---|---|---|---|---|---|---|---|---|---|---|
| her gun | 90 | 1920 / 305 | 2033 / 535 | 3953 / 840 | Bas Kimyager | - | 30 (%100) | 1 | 7 | 30 |
| haftada 4 (Pzt Sal Per Cmt) | 90 | 975 / 156 | 1918 / 506 | 2893 / 662 | Bas Kimyager | - | 51 (%100) | 1 | 16 | 0 |
| yalniz hafta sonu | 90 | 685 / 75 | 1752 / 465 | 2437 / 540 | Bas Kimyager | - | - | 6 | 35 | 0 |
| ara sira atlayan (10 gunde 1) | 90 | 1725 / 278 | 2030 / 534 | 3755 / 812 | Bas Kimyager | - | 38 (%100) | 1 | 7 | 180 |

**H2** yalniz bulmaca XP ust siniri (her gun canli, arsiv ayni tarihi ikinci kez odemez) = 1920; Nobel Adayi esigi 4000 -> TUTTU

**H3** hafta sonu oyuncusunun YALNIZ GUNLUK RP'si 35. gunde 30 RP'ye (numune fiyati) ulasir -> TUTTU

