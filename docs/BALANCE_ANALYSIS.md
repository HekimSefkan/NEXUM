# NEXUM — Zorluk dengesi analizi (Faz 2 ara adım)

**Durum: ANALİZ. Oyun koduna DOKUNULMADI.** Bu turda yalnızca
`Tools/sim_balance.py` eklendi ve bu belge yazıldı. Hiçbir spawn
ağırlığı, hedef, tarif ya da bedel değişmedi.

Bütün sayılar `Tools/sim_balance.py` çıktısından; elle yazılmadı.
Yeniden üretmek için:

```
python Tools/sim_balance.py teshis 2000
python Tools/sim_balance.py tavan 400
python Tools/sim_balance.py undo 400
python Tools/sim_balance.py secenek 400
python Tools/sim_balance.py kalibre 400
```

**Model sınırları** (her tabloda geçerli):
- Yapay oyuncu sezgiseldir; **bölümler ve senaryolar arası fark**
  anlamlıdır, mutlak oran değil.
- "Tohum" sabit bir bulmaca değil, sabit bir **rastgelelik akışıdır**:
  oyuncu farklı oynarsa doğan taşlar da değişir.
- **1–5. bölümlerin botu katalizörün bedava Joker hakkını
  KULLANMIYOR** — bu bir ölçüm hatasıydı, 6.1'de düzeltildi ve
  seçilen f değerlerini değiştirdi. O bölümlerdeki mutlak oranlar
  olduğundan karamsardır; bölümler/senaryolar arası farklar geçerli.
  **6. bölümden itibaren REFERANS BOT** kullanılır (bedava Joker var,
  ücretli Joker ve ipucu yok). Geri alma yalnızca 1.6'daki özel botta
  var.

---

## 1. Teşhis

### 1.1 Bölümlerin yapısı

| bölüm | hedefler | tarif derinliği | ara ürün | zincir taşı | başlangıç taşı | hedef sayısı |
|---|---|---|---|---|---|---|
| L1 | H₂O | 2 | 2 | 4 | 3 | 1 |
| L2 | NaCl | 1 | 2 | 4 | 3 | 1 |
| L3 | CO₂ | 2 | 4 | 6 | 4 | 1 |
| **L4** | **Fe₂O₃, NH₃** | **3** | **8** | **12** | **7** | **2** |
| L5 | CaO, CO₂ | 2 | 5 | 8 | 8 | 2 |
| L6 | H₂CO₃ | 3 | 7 | 10 | 7 | 1 |
| L7 | H₂CO₃, CaCO₃ | 3 | 9 | 13 | 7 | 2 |

### 1.2 Doğma havuzu ve "zincir dışı" pay

Zincir dışı = bölümün hedefine giden üretim ağacında **hiç kullanılmayan**
element. Bu taşlar tahtaya düşer, birleşecek eşi olmadığı için yer kaplar.

| bölüm | tür sayısı | zincir dışı pay | zincir dışı elementler |
|---|---|---|---|
| L1 | 2 | 0% | — |
| L2 | 4 | 50% | H25, O25 |
| L3 | 5 | 35% | H15, Na10, Cl10 |
| L4 | 7 | 25% | Na10, Cl5, C10 |
| L5 | 8 | 43% | H10, Na8, Cl7, Fe8, N10 |
| L6 | 8 | 42% | Na8, Cl8, Fe8, N8, Ca10 |
| L7 | 8 | 30% | Na7, Cl7, Fe8, N8 |

> L2'nin zincir dışı payı %50 ama bölüm kolay: iki ürün (H₂, O₂) üretip
> tahtadan temizlenebiliyor. Asıl sorun pay değil, **payın kaç farklı
> türe dağıldığı**: L2'de 2 tür, L5–L7'de 5 tür. Çok tür = eşini bekleyen
> çok yalnız taş.

### 1.3 Kaybetme sebebi ve tahta doluluğu (2000 tohum, derinlik-2)

| bölüm | kazanma | tıkandı (tahta dolu DEĞİL) | **tahta doldu** | hamle tavanı | ort. doluluk | 10. hamlede doluluk |
|---|---|---|---|---|---|---|
| L1 | 100% | 0% | 0% | 0% | 3,8 | 5,2 |
| L2 | 100% | 0% | 0% | 0% | 4,8 | 6,0 |
| L3 | 98% | 0% | 2% | 0% | 6,2 | 6,4 |
| L4 | 25% | 0% | **75%** | 0% | 10,1 | 8,2 |
| L5 | 26% | 0% | **74%** | 0% | 10,6 | 9,3 |
| L6 | 16% | 0% | **84%** | 0% | 10,3 | 8,5 |
| L7 | 3% | 0% | **97%** | 0% | 10,4 | 8,7 |

**Kaybetmelerin %100'ü tahta dolması.** Hiçbir oyun hamle tavanına
(400) çarpmadı. Yani sorun "zaman yetmiyor" değil, **"tahta tıkanıyor"**.

### 1.4 L3 → L4: tek cümlelik cevap

> **L4, L3'e göre dört şeyi aynı anda değiştiriyor — başlangıç taşı
> 4 → 7, hedef sayısı 1 → 2, tarif derinliği 2 → 3, zincir taşı
> 6 → 12 — ve dördü de aynı yöne, tahtayı doldurmaya bastığı için
> kazanma oranı tek adımda %98'den %25'e düşüyor.**

Ölçüm bunu doğruluyor: 10. hamlede dolu hücre L3'te 6,4 iken L4'te 8,2;
ortalama doluluk 6,2 → 10,1. 16 hücrelik tahtada 12 taşlık bir zinciri
kurmaya çalışırken yarıdan fazlası sürekli dolu.

### 1.5 L7: beceri mi, doğma mı?

Her tohum **altı strateji × 4 tekrar** ile oynandı (iki derinlik + artan
karar gürültüsü). Oyun akışı her denemede **aynı tohumdan** başlar;
yalnızca oynanış değişir, doğan taşlar da o farklı oynanışın sonucudur.

| bölüm | derinlik-1 | derinlik-2 | **HERHANGİ strateji** | beceri payı (d2−d1) | botun kaçırdığı |
|---|---|---|---|---|---|
| L1 | 100% | 100% | 100% | 0 | 0 |
| L2 | 100% | 100% | 100% | 0 | 0 |
| L3 | 96% | 98% | 100% | +2 | 2 |
| L4 | 21% | 24% | **65%** | +3 | 41 |
| L5 | 25% | 33% | **70%** | +8 | 37 |
| L6 | 11% | 19% | **57%** | +8 | 38 |
| L7 | 2% | 2% | **12%** | 0 | 10 |

**İki ayrı sorun olduğu buradan belli oluyor:**

- **L4–L6 doğmadan değil, BOTTAN dolayı düşük görünüyor.** Tohumların
  %57–70'i kazanılabiliyor; derinlik-2 bot bunların yarısından fazlasını
  kaçırıyor. Bu bölümler zor ama **adil**.
- **L7 gerçekten doğmaya bağlı.** Altı strateji 24 denemeyle bile
  tohumların yalnızca %12'sini kazanabiliyor ve beceri payı **sıfır**.
  İyi oynamak L7'de sonucu değiştirmiyor.

> Sayı bir **alt sınırdır**: denenmemiş bir strateji daha iyisini
> bulabilir. Ama L4 (%65) ile L7 (%12) arasındaki fark aynı yöntemle
> ölçüldüğü için aradaki ayrım gerçektir.

### 1.6 Geri alma hakkı işe yarıyor mu?

Cıkmaza girince geri saran bot (oyundaki hak: 2 + bölümİndeksi/2):

| bölüm | geri almasız | geri almalı | fark | kullanılan ort. hak |
|---|---|---|---|---|
| L4 | 22% | 22% | +1 | 0,1 |
| L5 | 26% | 28% | +2 | 0,1 |
| L6 | 17% | 18% | +0 | 0,0 |
| L7 | 2% | 2% | +0 | 0,5 |

**Son çare olarak geri alma neredeyse hiçbir şey kazandırmıyor** —
çünkü tahta tıkandığında artık geç kalınmıştır; belirleyici hamle
~10 hamle öncesindeydi. Bölüm 1.5'teki "farklı oynanış %65 kazanıyor"
sonucu da aynı şeyi söylüyor: kurtaran şey geri sarmak değil, **baştan
farklı oynamak**.

> Bu, modelin alt sınırıdır: gerçek oyuncu geri almayı cıkmazda değil,
> tehlikeyi görünce kullanır. Yine de **bölüm bazında geri alma hakkı
> artırmak zayıf bir kaldıraç** — ölçüm bu seçeneği eliyor.

---

## 2. Hedef eğri (öneri)

Derinlik-2 bot ölçeğiyle:

| bölüm | bugün | **hedef** | gerekçe |
|---|---|---|---|
| L1 | 100% | 100% | öğretici |
| L2 | 100% | 98% | öğretici |
| L3 | 98% | 95% | ilk gerçek bulmaca |
| L4 | 25% | **80%** | zorluk burada başlamalı, çökmemeli |
| L5 | 26% | **70%** | |
| L6 | 16% | **60%** | |
| L7 | 3% | **45%** | final: en zor, ama şansa bağlı değil |

**İki kural:**

1. **Hiçbir adım ~15 puandan fazla düşmesin.** Bugün L3 → L4 adımı
   **73 puan** düşüyor; eğri kademeli değil basamaklı.
2. **Her bölüm beceriyi ödüllendirsin: beceri payı (d2−d1) ≥ +5,
   L4'ten sonra ≥ +8.** Bugün L4 +3, L7 **0**. L7'de iyi oynamanın
   hiçbir karşılığı yok — bir finalde olabilecek en kötü şey bu.

Mutlak sayılar bot ölçeğindedir; insan oyuncu bölüm 1.5'teki "HERHANGİ"
sütununa daha yakın oynar. Hedef eğri **cihazda doğrulanmalıdır**.

---

## 3. Seçenekler (hepsi ölçüldü, 400 tohum)

`*` ile işaretli seçenek **içerik değişikliğidir** (hedef bileşikler).

| senaryo | | L1 | L2 | L3 | L4 | L5 | L6 | L7 |
|---|---|---|---|---|---|---|---|---|
| **A bugün** | kazanma | 100% | 100% | 98% | 22% | 26% | 17% | 2% |
| | beceri payı | +0 | +0 | +2 | +3 | +2 | +2 | −0 |
| | medyan hamle | 5 | 7 | 8 | 25 | 21 | 20 | 31 |
| **B zincir ağırlığı ×1,5** | kazanma | 100% | 100% | 100% | 38% | 41% | 35% | 5% |
| | beceri payı | +0 | +0 | +0 | +3 | −3 | +8 | +2 |
| | medyan hamle | 5 | 5 | 6 | 26 | 22 | 19 | 30 |
| **C zincir ağırlığı ×2** | kazanma | 100% | 100% | 100% | 44% | 50% | 51% | 7% |
| | beceri payı | +0 | +0 | +0 | +6 | −0 | +8 | +0 |
| | medyan hamle | 5 | 5 | 5 | 24 | 20 | 21 | 30 |
| **D havuzu küçült** | kazanma | 100% | 100% | 100% | **81%** | **88%** | **96%** | **20%** |
| | beceri payı | +0 | +0 | +0 | **+10** | +4 | +4 | **+8** |
| | medyan hamle | 5 | 3 | 4 | 22 | 14 | 14 | 30 |
| **E +1 başlangıç taşı** | kazanma | 100% | 100% | 98% | 27% | 27% | 18% | 2% |
| | beceri payı | +0 | +0 | +0 | +9 | +4 | +0 | +0 |
| | medyan hamle | 4 | 5 | 6 | 23 | 21 | 21 | 30 |
| **F +2 başlangıç taşı** | kazanma | 100% | 100% | 99% | 30% | 26% | 18% | 2% |
| | beceri payı | +0 | +0 | +0 | +13 | −0 | +6 | +0 |
| | medyan hamle | 3 | 3 | 5 | 22 | 21 | 16 | 24 |
| **G tek hedef** `*` | kazanma | 100% | 100% | 98% | 37% | 87% | 17% | 7% |
| | beceri payı | +0 | +0 | +2 | +0 | +1 | +2 | +0 |
| | medyan hamle | 5 | 7 | 8 | 18 | 3 | 20 | 17 |

**Okuma:**

- **D (zincir dışı elementleri havuzdan çıkar) açık ara en güçlü
  kaldıraç** ve **beceri payını da en çok artıran** tek seçenek.
  Doğrudan ölçülen nedene (tahtayı tıkayan yalnız taşlar) dokunuyor.
  Ama bugünkü hâliyle **aşırıya kaçıyor**: L6 %96, L5 %88.
- **B ve C (ağırlığı kayırma) ılımlı ama yetersiz** — L7'yi %5–7'den
  öteye taşımıyor.
- **E / F (başlangıç taşı) kazanma oranını neredeyse hiç değiştirmiyor**,
  buna karşılık **L4'ün beceri payını belirgin artırıyor** (+9 / +13).
  Yani "daha çok malzeme" zorluğu değil, **iyi oynamanın değerini**
  değiştiriyor. Yan kaldıraç olarak akılda tutulmalı.
- **G (tek hedef) içerik değişikliği** ve dengesiz: L5'i %87'ye fırlatıp
  L6'ya hiç dokunmuyor.
- **Geri alma hakkı** (bölüm 1.6) ölçümle elendi.

---

## 4. Kalibrasyon: D'nin kademeli hâli

D'nin sorunu "aç/kapa" olması. Kademeli hâli: zincir dışı elementlerin
doğma ağırlığını **f** ile çarp (f = 1,00 bugün; f = 0,00 tür tamamen
havuzdan çıkar).

| bölüm | f=1,00 | f=0,75 | f=0,50 | f=0,35 | f=0,25 | f=0,15 | f=0,00 |
|---|---|---|---|---|---|---|---|
| L1 | 100% | 100% | 100% | 100% | 100% | 100% | 100% |
| L2 | 100% | 100% | 100% | 100% | 100% | 100% | 100% |
| L3 | 98% | 100% | 99% | 100% | 100% | 100% | 100% |
| L4 | 22% | 32% | 44% | 48% | 64% | 64% | **81%** |
| L5 | 26% | 37% | 50% | 60% | **69%** | 76% | 88% |
| L6 | 17% | 27% | 51% | **55%** | 75% | 80% | 96% |
| L7 | 2% | 6% | 8% | 11% | 12% | 14% | **20%** |

Hedef eğriye en yakın çarpan:

| bölüm | hedef | seçilen f | kazanma | beceri payı | medyan hamle |
|---|---|---|---|---|---|
| L1 | 100% | 1,00 (değişmez) | 100% | +0 | 5 |
| L2 | 98% | 1,00 (değişmez) | 100% | +0 | 7 |
| L3 | 95% | 1,00 (değişmez) | 98% | +2 | 8 |
| L4 | 80% | **0,00** | 81% | **+10** | 22 |
| L5 | 70% | **0,25** | 69% | +6 | 18 |
| L6 | 60% | **0,35** | 55% | +4 | 21 |
| L7 | 45% | **0,00** | 20% | **+8** | 30 |

Ortaya çıkan havuzlar:

```
L4  f=0,00   eski: H20 O25 Na10 Cl5 C10 Fe15 N15
             yeni: H20 O25 Fe15 N15
L5  f=0,25   eski: H10 O25 Na8 Cl7 C20 Fe8 N10 Ca12
             yeni: H2  O25 Na2 Cl2 C20 Fe2 N2  Ca12
L6  f=0,35   eski: H18 O22 Na8 Cl8 C18 Fe8 N8 Ca10
             yeni: H18 O22 Na3 Cl3 C18 Fe3 N3 Ca4
L7  f=0,00   eski: H15 O20 Na7 Cl7 C20 Fe8 N8 Ca15
             yeni: H15 O20 C20 Ca15
```

### 4.1 L7: hedef tutmadı, ama sorun çözüldü

L7 bot ölçeğinde %20'de kalıyor (hedef %45). **Ama asıl ölçüm bu değil.**
L7 için birleşik senaryolar, "HERHANGİ strateji" sütunuyla birlikte:

| senaryo | kazanma (d2) | beceri payı | medyan | **HERHANGİ** |
|---|---|---|---|---|
| bugün | 2% | −0 | 31 | **9%** |
| f=0 (havuzu küçült) | 20% | **+8** | 30 | **55%** |
| f=0 + 2 az başlangıç taşı | 16% | +0 | 33 | 55% |
| f=0 + 3 az başlangıç taşı | 19% | +4 | 34 | 51% |
| f=0 + tek hedef `*` | 35% | +6 | 17 | 79% |
| f=0 + tek hedef + 2 az `*` | 34% | +6 | 22 | 79% |

**Tek başına havuzu küçültmek L7'yi "şansa bağlı"dan çıkarıyor:**
iyi oynayan bir oyuncunun ulaşabildiği oran **%9 → %55**, beceri payı
**0 → +8**. İçerik değişikliğine (tek hedef) gerek kalmıyor.

**Ölçümle elenen hipotez:** "tahta dolduğuna göre daha az taşla
başlasın" mantıklı görünüyordu ama **kötüleştiriyor** (f=0'da %20 → %16).
13 taşlık bir zinciri kurmak için malzeme gerekiyor; başlangıç taşını
azaltmak zinciri kurmayı geciktiriyor.

---

## 5. Öneri

**Tek kaldıraç: zincir dışı doğma ağırlığını bölüm bazında zayıflat
(bölüm 4'teki f değerleri).** L1–L3'e dokunulmaz.

Neden bu:

1. **Ölçülen nedene doğrudan dokunuyor.** Kaybetmelerin %100'ü tahta
   dolması; zincir dışı taşlar birleşecek eş bulamadığı için tahtada
   birikiyor.
2. **Beceri payını artıran tek kaldıraç.** L4 +3 → +10, L7 0 → +8.
   Diğerleri ya payı değiştirmiyor ya düşürüyor.
3. **L7'ye etki eden tek kaldıraç.** Ağırlık kayırma %7'de tıkanıyor.
4. **İçerik değişmiyor:** tarif tablosu, hedef bileşikler, bölüm sırası,
   puanlama ve bedeller aynı kalıyor. Yalnızca `LevelData.spawnPool`
   ağırlıkları.
5. **Bölüm bazında ayarlanabiliyor**, yani eğri şekillendirilebiliyor —
   aç/kapa bir anahtar değil.
6. **Temaya uygun:** her bölüm kendi kimyasına odaklanıyor. L4 demir ve
   amonyak bölümü; karbon, sodyum ve klor orada gürültü.

### Bedelleri ve riskleri

- **L4 ve L7'de f=0, yani üç tür havuzdan tamamen çıkıyor.** Oyuncu o
  bölümde o elementi hiç görmüyor. Daha yumuşak alternatif: **L4 için
  f=0,15 → %64** (tür silinmez, hedefin altında kalır). Bu bir
  **tasarım tercihi**; ölçüm ikisini de veriyor.
- **Tarif keşfi azalır:** o bölümlerde rastlantısal keşif düşer. Bütün
  elementler başka bölümlerde doğmaya devam ediyor (Na/Cl → L2,
  C → L3), yani hiçbir tarif erişilemez olmuyor.
- **Oyun hissi:** bölümler daha "odaklı" ama daha az sürprizli olur.
  Cihazda bakılması gereken asıl şey bu.

### Uygulanırsa yeniden ayarlanması gerekenler

1. **Yıldız hamle sınırları.** Medyan hamle değişiyor (L4 25 → 22,
   L5 21 → 18, L6 20 → 21, L7 31 → 30), yani %75 sınırları da değişir.
   Belgelenmiş yol: `StarRules.MoveLimits` → `python Tools/sim_stars.py
   2000 2` → `docs/DESIGN_TOKENS.md` 13.3 (iki tablo) → `StarTests`
   yeşil kalmalı. Tablo onaylı olduğu için **yeni sınırlar da onaya
   sunulur**.
2. **XP ve rütbe süre tahminleri.** Kazanma oranı arttığı için oyuncu
   bölüm tamamlama XP'sine daha çabuk ulaşır. **Tavan değişmez**
   (bölüm XP'si bölüm başına bir kez), yalnızca
   `docs/DESIGN_TOKENS.md` 12.2'deki "tahmini ulaşma süresi" sütunu
   kısalır.
3. **Araştırma Puanı arzı değişmez** (bütün kaynaklar sonlu ve bir
   kezlik), ama `docs/ECONOMY_PROPOSAL.md` §3.1'deki şart hatırlanmalı:
   yıldız sınırları **yükseltmesiz zeminde** kalibre edilir — bu denge
   turu da yükseltmelerden ÖNCE yapılmalı.
4. **`NexumValidation` bölüm çözülebilirliği** kapısı spawn havuzunu
   okuyor; havuzdan tür çıkarınca o kapının hâlâ OK verdiği
   doğrulanmalı.

### Önerilen sıra

1. L4 ve L7 (en bozuk ikisi; L7'de beceri payı sıfırdan çıkıyor).
2. Cihazda bak: odaklı havuz iyi mi hissettiriyor, yoksa tekdüze mi?
3. İyiyse L5 ve L6; sonra yıldız sınırlarını yeniden kalibre et.

Bu adım bir **uygulama turu** ister: spawn ağırlığı oyunun hissini
değiştirir, yani CLAUDE.md'ye göre analiz + onay akışından geçer. Bu
belge o analizdir; uygulama ayrı bir dalda yapılır.

---

# 6. Uygulama (ayrı tur, `balance-apply`)

Bu bölüm 1–5'in uygulanmasını kaydeder. Analizde önerilen kaldıraç
(**zincir dışı doğma ağırlığını bölüm bazında zayıflat**) kullanıcı
tarafından onaylandı ve uygulandı; ama **ölçüm önce düzeltildi** ve bu
seçilen değerleri değiştirdi.

## 6.1 Ölçüm hatası: bot bedava Joker'i kullanmıyordu

Analiz turunun botu katalizörün **bedava Joker hakkını** hiç
kullanmıyordu. Oyuncunun elindeki bir aracı saymamak zorluğu
olduğundan yüksek gösteriyor — yani 1–5'teki bütün mutlak oranlar
gerçekten daha karamsar.

**Referans bot** (`sim_core_loop.REFERANS_BOT`) bu turda kuruldu:
bugünkü kurallar (melez doğma, duvara kadar kayma, entropi cezası) +
**katalizörün bedava Joker hakkı**. Ücretli Joker ve ipucu YOK — ikisi
de ★3'ü bozar, yani referans bot kazandığı her oyunda ★3'ü de alır.
**Denge ölçümü ve yıldız kalibrasyonu artık aynı botu kullanıyor**
(`sim_balance` ve `sim_stars` ikisi de `play_reference`); yoksa iki araç
aynı oyunu farklı ölçer ve hamle sınırları dengeden kopuk çıkar.

Modelin kaynağı oyunun kendisi:

| oyun | model |
|---|---|
| `AddCatalystCharge(currentCombo)` — şarj o hamledeki birleşme sayısı kadar artar | aynı |
| `CatalystChargeLimit = 5`, artan şarj **taşınır** (while döngüsü) | aynı |
| `TileInteraction`: parçalama hamle saymaz, doğuş tetiklemez, puan harcamaz | aynı |
| `LevelRun.NotePaidJoker()` yalnızca `!free` iken çağrılır | bedava hak ★3'ü bozmaz |

**Hangi taş parçalanır:** zincir dışı (+100) ve tahtada eşi olmayan
(+50) taş; puanı 0 olan aday (zincirde VE eşi tahtada) **harcanmaz**.
Tahta kilitlendiğinde son çare olarak puana bakılmaz. **Ne zaman:**
16 hücrenin 13'ü dolduğunda, ya da hiçbir yön tahtayı değiştirmediğinde.

Etkisi (300 tohum, derinlik-2, bugünkü ağırlıklarla):

| bölüm | katalizörsüz | REFERANS | fark | oyun başına joker |
|---|---|---|---|---|
| L1–L3 | 100 / 100 / 98% | 100 / 100 / 100% | 0 / 0 / +2 | 0,0 / 0,0 / 0,1 |
| L4 | 30% | **41%** | **+12** | 2,3 |
| L5 | 26% | **32%** | +5 | 1,7 |
| L6 | 15% | **22%** | +7 | 2,5 |
| L7 | 1% | **4%** | +3 | 2,2 |

L1–L3 neredeyse etkilenmiyor: hızlı bitiyorlar, şarj dolmuyor ve tahta
sıkışmıyor. Yani **katalizör, zaten zor olan bölümlerde çalışan bir
kaldıraç** — tasarım olarak doğru yerde duruyor.

Yeni temel (2000 tohum, 1.3'teki tabloyla aynı yöntem):

| bölüm | 1.3 (katalizörsüz) | referans bot |
|---|---|---|
| L3 | 98% | 99% |
| L4 | 25% | **42%** |
| L5 | 26% | **39%** |
| L6 | 16% | **25%** |
| L7 | 3% | **6%** |

Uçurum yerinde duruyor (L3 %99 → L4 %42), yani 1.4'teki teşhis
geçerli; yalnızca başlangıç noktası yukarı kaydı.

## 6.2 Seçilen f değerleri: onaylanandan tam bir basamak zayıf

Onaylanan f'ler katalizörsüz ölçümden gelmişti. Referans botla yeniden
ölçünce hepsi hedef eğriyi **6–13 puan aşıyor**. Brifin kuralı
("hedef eğriden belirgin saparsa en yakın f'yi seç ve raporla")
işletildi — 1200 tohum:

| bölüm | hedef | f=0,00 | f=0,15 | f=0,25 | f=0,35 | f=0,50 | onaylanan | **seçilen** |
|---|---|---|---|---|---|---|---|---|
| L4 | 80% | 91% | 85% | **85%** | 73% | 67% | f=0 (+11) | **f=0,25 (+5)** |
| L5 | 70% | 93% | 82% | 80% | **71%** | 61% | f=0,25 (+10) | **f=0,35 (+1)** |
| L6 | 60% | 99% | 94% | 89% | 73% | **64%** | f=0,35 (+13) | **f=0,50 (+4)** |

Üçü de onaylanandan **tam bir basamak zayıf**. Tek bir cümleyle:
**katalizörün bedava Joker hakkı kabaca bir f basamağı değerinde.**

L4'te f=0,15 ile f=0,25 **aynı havuzu** üretiyor (yuvarlama:
Na 10→2, Cl 5→1, C 10→2 ikisinde de), bu yüzden aynı oranı veriyorlar;
yuvarlak olanı yazıldı.

## 6.3 L7: karar kuralı (c) dalına düştü

Brif L7 için ölçüme bağlı bir kural verdi: (a) f=0 ≥ %35 ise uygula,
(b) f=0 + zincir ağırlığı ×1,5 / ×2 ≥ %35 ise uygula, (c) hiçbiri
%35'e ulaşmazsa dur ve sor. 1200 tohum:

| senaryo | kazanma | medyan | eşik |
|---|---|---|---|
| bugün (f=1) | 5,5% | 39 | — |
| **(a) f=0** | **26,9%** | 34 | geçmedi |
| (b) f=0 + zincir ×1,5 | **26,9%** | 33 | geçmedi |
| (b) f=0 + zincir ×2 | **26,9%** | 34 | geçmedi |
| f=0,15 (karşılaştırma) | 21,9% | 34 | — |

**(b) matematiksel olarak etkisizdir** ve bu bir ölçüm gürültüsü
değil: f=0 zincir dışı türleri havuzdan çıkarınca havuzda **yalnızca
zincir taşları** kalır; ağırlıkların hepsini aynı sabitle çarpmak
dağılımı değiştirmez. Üç satırın birebir aynı çıkması bunun kanıtı.
Kural (b) ancak f > 0 ile birlikte anlamlı olurdu.

Yani (c): içerik değişikliği uygulanmadı, ölçümlerle kullanıcıya
soruldu. Sunulan seçenekler:

| seçenek | kazanma | beceri payı | iyi oyuncunun tavanı | bedeli |
|---|---|---|---|---|
| **f=0, %27'yi kabul et** | 26,9% | 0 → **+10** | %16 → **%66** | eşiğin altında |
| f=0 + tek hedef H₂CO₃ | 42,6% | +12 | %84 | CaCO₃ hiçbir bölümün hedefi olmaz |
| L7 dokunulmaz | 5,5% | 0 | %16 | L6 %64 → L7 %5,5 uçurumu |

Hedef miktarını azaltmak **seçenek değil**: L7'nin iki hedefi de zaten
1 adet (`f=0 + her hedef −1` aynı %26,9'u veriyor).

**Kullanıcı kararı: f=0, %27 kabul edildi.** İçeriğe dokunulmadı
(brif 4. bölüm hedef bileşikleri koruyor). L7 artık şansa bağlı
değil: beceri payı 0 → +10, iyi oyuncunun ulaşabildiği oran %16 → %66.
Son bölüm için %27 bilinçli bir tercihtir — hedef eğrideki %45 referans
bot kurulmadan ve L7'nin tavanı bilinmeden yazılmıştı.

## 6.4 Yazılan ağırlıklar

`Assets/Scenes/Game.unity`, yalnızca var olan **17 adet
`spawnWeight` satırının DEĞERİ**. Blok eklenmedi/silinmedi. Değerler
elle yazılmadı: `sim_balance.havuz_zayiflat` üretti, yani ölçülen
senaryo ile birebir aynı.

| bölüm | f | eski havuz | yeni havuz |
|---|---|---|---|
| L1–L3 | — | — | **değişmedi** |
| L4 | 0,25 | H20 O25 Na10 Cl5 C10 Fe15 N15 | H20 O25 **Na2 Cl1 C2** Fe15 N15 |
| L5 | 0,35 | H10 O25 Na8 Cl7 C20 Fe8 N10 Ca12 | **H4** O25 **Na3 Cl2** C20 **Fe3 N4** Ca12 |
| L6 | 0,50 | H18 O22 Na8 Cl8 C18 Fe8 N8 Ca10 | H18 O22 **Na4 Cl4** C18 **Fe4 N4 Ca5** |
| L7 | 0,00 | H15 O20 Na7 Cl7 C20 Fe8 N8 Ca15 | H15 O20 **Na0 Cl0** C20 **Fe0 N0** Ca15 |

**Neden 0 ağırlık, neden girdi silinmedi.** Simülatörde f=0 girdiyi
listeden çıkarıyor; sahnede liste girdisi silmek YAML blok silmek
demek ve yasak (CLAUDE.md). Ağırlığı 0 yazmak aynı davranışı veriyor:
`GetRandomElementForCurrentLevel`'in kümülatif döngüsü
(`cumulativeWeight += w; if (randomValue < cumulativeWeight)`) 0
ağırlıklı girdiyi hiçbir zaman seçemez, `NexumValidation`'ın bölüm
çözülebilirliği kapısı ve `NexumRecipeCatalog` da "ağırlık > 0" ile
süzüyor. Ölçümle doğrulandı: **silinmiş girdi ile 0 ağırlıklı girdi
dört bölümde de aynı kazanma oranını verdi** (600 tohum, fark 0,0).

`LevelManager.SpawnElement.spawnWeight` niteliği `[Range(1, 100)]` →
`[Range(0, 100)]`. Alt sınır 1 kalsaydı Inspector'da o alana dokunan
ilk kişi L7'nin sıfırlarını **sessizce** 1'e çekerdi.

## 6.5 Sonuç eğrisi

Uygulanmış sahne üzerinde yeniden ölçüm (1200 tohum, referans bot):

| bölüm | hedef | önce | **sonra** | tahta doldu | medyan hamle |
|---|---|---|---|---|---|
| L1 | 100% | 100% | 100% | 0% | 5 |
| L2 | 98% | 100% | 100% | 0% | 7 |
| L3 | 95% | 99% | 99% | 1% | 8 |
| L4 | 80% | 42% | **84%** | 16% | 29 |
| L5 | 70% | 39% | **70%** | 30% | 22 |
| L6 | 60% | 25% | **64%** | 36% | 26 |
| L7 | 45% | 6% | **27%** | 73% | 34 |

L4–L6 hedefin ±4 puanı içinde; L7 kullanıcı kararıyla eşiğin altında.
Eğri artık **monoton azalan** ve L3 → L4 uçurumu %99 → %84'e indi
(önce %99 → %42).

## 6.6 Yeniden ayarlananlar

**Yıldız hamle sınırları yeniden kalibre edildi** — bölümler
kolaylaştığı için kazanan oyunların hamle dağılımı değişti. Yeni tablo
`docs/DESIGN_TOKENS.md` 13.3'te ve **8 Aralık 2026'da ONAYLANDI**:
8 · 11 · 16 · 37 · 30 · 38 · 43.

**Rütbe eşikleri değişmedi**, tahmini ulaşma süreleri kısaldı
(12.2'deki sütun güncellendi): aynı XP daha az denemeyle kazanılıyor.
Tavan değişmiyor çünkü bölüm XP'si "en iyi sonuç defteri" — bölümü
daha sık bitirmek daha fazla XP vermiyor.

**`NexumValidation` bölüm çözülebilirliği kapısı** yeni havuzlarla OK
(7 bölüm, 21 etkin tarif, 0 sorun, 0 uyarı).

## 6.7 Dokunulmayanlar

Tarif tablosu, hedef bileşikler, hedef miktarları, bölüm sırası,
başlangıç taşı sayısı, puanlama, ipucu/geri al/Joker bedelleri,
katalizör eşiği, L1–L3 ağırlıkları — hiçbiri değişmedi. Dosya
silinmedi.

**Koruma testleri** (`Assets/Tests/PlayMode/SpawnPoolTests.cs`):
ağırlıklar negatif değil ve bölüm toplamı 0 değil; sahnede en az bir
0 ağırlıklı girdi duruyor (L7 kararının silinmediğinin kanıtı);
0 ağırlıklı taş 4000 çekilişte hiç doğmuyor; her bölümün her hedefi o
bölümün havuzundan üretilebiliyor; hiçbir tarif erişilemez değil.

## 6.8 L4 f=0,25'te KALIYOR (8 Aralık 2026 kararı)

6.2'nin tablosu L4 için iki yakın aday bırakmıştı: f=0 (%91) ve
f=0,25 (%85). Hedef %80 olduğu için ikisi de "±5 puan"a yakın
görünüyor. Karar **f=0,25**, iki gerekçeyle:

**1. Eğrinin adımı.** f=0 ile L4 %91 olur, L5 ise %71'de kalır: aradaki
adım **21 puan**. Bu, teşhiste (1.4) kapatılmaya çalışılan L3 → L4
uçurumunu bir basamak ileri taşımak demek — L4 artık L3'ten
ayrışmıyor (%99 → %91), kopuş L4 → L5'e kayıyor. f=0,25 ile dizi
%99 → %85 → %71 → %64 → %27, yani **monoton ve adımları benzer**.

| senaryo | L3 | L4 | L5 | L3→L4 | L4→L5 |
|---|---|---|---|---|---|
| f=0 | 99% | 91% | 71% | 8 | **21** |
| **f=0,25** | 99% | **85%** | 71% | **14** | **14** |

**2. Zincir dışı taş ölü yük değil.** f=0 bütün zincir dışı türleri
havuzdan çıkarır. Oysa bu taşlar katalizörle kullanılıyor: referans
bot ölçümünde katalizörün **bedava Joker hakkı** tam olarak seyrek
kalan yalnız taşı (zincir dışı +100, tahtada eşi olmayan +50 sezgisi)
temizliyor — 6.1'in bulgusu buydu, bedava Joker tek başına L4'ü
%30 → %41 çıkardı. Havuzu tamamen temizlemek katalizörün kurban
sezgisini de anlamsızlaştırır: parçalanacak bir şey kalmaz.

**L7 bu gerekçenin dışında** ve f=0'da kalıyor: orada mesele adım
değil taban (%5,5 → %27) ve 6.3'ün ölçümü f>0'ın her değerini
eşiğin daha da altına düşürüyordu (f=0,15 ile %21,9).

**Dokunulan dosya yok** — bugünkü sahne zaten f=0,25 ile yazılmıştı
(6.4). Bu bölüm kararı kayda geçirir.
