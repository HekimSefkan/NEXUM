# NEXUM — Araştırma Puanı (Faz 2 / 2.1 eki)

**Durum: UYGULANDI (2.6, 14 Aralık 2026).** Tasarım 25 Kasım 2026'da
onaylandı; 2.6'da koda döküldü ve **sayılar yeniden ölçüldü**. Bu belgede
"ölçülen" denen her sayı `Tools/sim_xp.py` / `Tools/sim_upgrades.py`
çıktısıdır (`docs/upgrade_measurements.json`). 2.6'nın kararlarından
tasarımdan **sapanlar** bölüm 4.4'te açıkça yazılı.

Bu belge dört şeyi yapar:
1. Bugünkü ekonomiyi **ölçer** (ne, neyle, kaça ödeniyor).
2. Araştırma Puanı'nın kazanım ve harcama yerlerini tanımlar.
3. Arz/talep dengesini ve öncesi/sonrası tabloyu verir.
4. Verilen kararları ve gerekçelerini kaydeder (bölüm 4).

---

## 1. Bugünkü ekonomi (ölçüm)

### 1.1 Tek para birimi var: **bölüm skoru**

`GameManager.currentScore` hem ekranda gösterilen skor hem de yardımların
ödendiği cüzdan. Bölüm başına sıfırlanır (sahne örneğinde durur), yani
bölümler arası taşınmaz.

`SaveData.totalScore` **ölü kayıt**: `GridManager` bölüm kazanılınca
*kalan* skoru ekliyor, hiçbir ekran göstermiyor, hiçbir şey harcamıyor
(bkz. `docs/STATS_INVENTORY.md`).

### 1.2 Kazanç tarafı

Puan yalnızca **sentezden** gelir: `MergeRecipe.scoreReward`.
Sınav modunda **×2**.

| tarif katmanı | örnek | puan |
|---|---|---|
| iki temel element | `H + H → H₂`, `N + N → N₂` | 10 |
| ara bileşik | `H₂ + O → H₂O`, `Cl₂ + Na → NaCl` | 30 |
| hedef bileşik | `CaO + CO₂ → CaCO₃`, `NH₃ + O₂ → NO` | 50 |

Bölüm başına **kazanılan** puan (ölçüm: `Tools/sim_xp.py`, 400 oyun,
referans bot, kazanan oyunların ortalaması; 3 Aralık 2026 denge turundan
SONRA):

| | L1 | L2 | L3 | L4 | L5 | L6 | L7 | toplam |
|---|---|---|---|---|---|---|---|---|
| kazanılan puan | 57 | 56 | 82 | 281 | 209 | 298 | 389 | **1372** |
| ortalama hamle | 6 | 8 | 12 | 27 | 21 | 29 | 34 | |
| kazanma oranı | %100 | %100 | %99 | %85 | %74 | %61 | %29 | |

(Denge turundan ÖNCEKİ tablo — 58/57/81/251/215/204/430 puan, L4–L7
kazanma %13/%37/%15/%3 — bu belgenin ilk taslağındaydı; RP arzı "bölümü
bitirmek" üzerinden hesaplandığı için o sayılarla türetilen 491/470 dengesi
2.6'da YENİDEN türetildi, bkz. 2.2 ve 2.4.)

> Bot sezgiseldir; mutlak değer değil **büyüklük sırası** anlamlıdır.
> Bütün ölçüm araçları aynı referans botu kullanır (`sim_core_loop.REFERANS_BOT`).

### 1.3 Harcama tarafı

| yardım | bedel | sınır | kaynak |
|---|---|---|---|
| **İpucu** | `(kullanılan + 1) × 25` → **25 / 50 / 75** | bölüm başına 3 | `GridManager.baseHintCost`, `maxHints` |
| **Geri al** | **50** (sabit) | `2 + bölümIndeksi / 2` → L1–2: 2, L3–4: 3, L5–6: 4, L7: 5 | `GridManager.undoCost`, `currentUndoLimit` |
| **Joker (parçala)** | taşın `jokerCost` değeri | yok (bütçe kadar) | `ElementData.jokerCost` |

Joker bedeli her taşta **sentez puanının iki katı**:

| taş | sentez puanı | joker bedeli |
|---|---|---|
| temel element (H, O, C, N, Na, Cl, Fe, Ca) | 0 | **30** |
| H₂, O₂, CO, NH, N₂, Cl₂, C₂, Fe₂, H₂O, NaCl | 30 | **60** |
| CO₂, O₃ | 40 | **80** |
| CaO, Fe₂O₃, NH₃ | 50 | **100** |
| CaCO₃, H₂CO₃, NO | 75 | **150** |

**Katalizör** tek indirim kanalı: her **5 sentezde** bir bedava Joker hakkı
(`GridManager.CatalystChargeLimit = 5`). Bedava hak bütçeden düşmez.

Mod farkları: Sınav modunda ipucu **kapalı** (bütçe yetse de verilmiyor),
puan ×2. Serbest modda ipucu **bedava ve sınırsız**, entropi cezası yok.

### 1.4 Ölçümün söylediği: yardım, en çok gerektiği yerde en pahalı

> Bu bölümün tablosu denge turundan ÖNCEKİ ölçümdür ve **tarihsel**
> kayıt olarak durur; çıkarım (bütçe L1–L3'te, hak sayısı L4–L7'de
> bağlayıcı) denge turundan sonra da geçerli.

| | L1 | L2 | L3 | L4 | L5 | L6 | L7 |
|---|---|---|---|---|---|---|---|
| kazanılan puan | 58 | 57 | 81 | 251 | 215 | 204 | 430 |
| 3 ipucunun tamamı (150) | **%259** | **%263** | **%185** | %60 | %70 | %74 | %35 |
| izin verilen tüm geri almalar | 100 (%172) | 100 (%175) | 150 (%185) | 150 (%60) | 200 (%93) | 200 (%98) | 250 (%58) |
| bot kazanma oranı | %100 | %100 | %100 | %13 | %37 | %15 | %3 |

Satırlar bölüm bütçesinin yüzdesi. İki şey görünüyor:

- **L1–L3'te yardım ödenemez.** Bir geri alma bölümün tüm kazancına eşit
  ya da üstünde. Oysa oyuncu kuralları orada öğreniyor.
- **L4–L7'de yardım ucuz ama yetmiyor.** Bütçe rahat (%35–%98), buna
  karşılık bölümler zor (bot %3–%37). Hak sayısı bütçeden önce bitiyor:
  L7'de 250 puanlık geri alma hakkı 430 puanlık bütçenin içinde kalıyor.

Yani bugün **bedeller değil SINIRLAR bağlayıcı** (L4–L7'de), erken
bölümlerde ise **bütçe** bağlayıcı. Tek para biriminin iki işi birden
yapması bunun nedeni: aynı sayı hem "ne kadar iyi oynadın" hem "ne kadar
yardım alabilirsin" demek.

---

## 2. Araştırma Puanı

### 2.1 Temel karar: iç döngüye DOKUNMA, meta katman ekle

İki yol var:

**(A) Araştırma Puanı yardımların yeni cüzdanı olsun.**
İpucu/geri al/Joker bölüm skoru yerine RP ile ödenir.
→ *Reddediliyor.* Bu, iç döngünün dengesini değiştirir: yardımın bedeli
kalıcı bir cüzdandan çıkınca "biriktir, zor bölümde harca" stratejisi
doğar ve L4–L7'nin zorluğu ölçülemez hâle gelir. Üstelik kullanıcının
bu tur için koyduğu sınır açık: **ipucu/Joker bedelleri değişmeyecek.**

**(B) Bölüm skoru bölüm içi cüzdan olarak KALSIN; Araştırma Puanı
KALICI yükseltmelerin para birimi olsun.** ← **önerilen**

- Bölüm skoru: bölüm içinde kazanılır, bölüm içinde harcanır, bölüm
  sonunda biter. Yenilenebilir, enflasyon riski yok, oyun hissi aynı.
- Araştırma Puanı: kalıcı başarılardan kazanılır, **kalıcı
  yükseltmelere** harcanır. Bölüm içinde harcanmaz, yani bir hamlenin
  sonucunu değiştirmez.

Bu ayrım 1.4'teki iki sorunu da doğru yerden çözer: erken bölümlerdeki
"yardım ödenemez" sorunu **ipucu taban bedelini kalıcı olarak indiren**
bir yükseltmeyle, geç bölümlerdeki "hak yetmiyor" sorunu **hak sayısını
artıran** bir yükseltmeyle çözülür. İkisi de oyuncunun KARARI olur,
tasarımcının bölüm bölüm ayarladığı bir sabit değil.

### 2.2 Kazanım kaynakları (UYGULANDI)

XP ile **aynı olayları** sayar, aynı çiftlik korumalarını kullanır ve
**ikinci bir defter tutmaz**: RP, XP'nin defterlerinden TÜRETİLİR
(`ResearchService.Derive`) ve bakiye + harcanan her zaman bu türetilene
eşittir (`ResearchTests.Degismez_BakiyePlusHarcanan_DefterlerdenTureyenEsit`).

| kaynak | RP | tavan | not |
|---|---|---|---|
| bölüm ilk tamamlama | 15 | 7 × 15 = **105** | tekrar yalnızca YENİ en iyi sonuçta öder |
| kazanılan puan payı | `(XP − 60) / 5`, bölüm tavanlı | **52** | tavanlar `{2,2,3,11,8,11,15}` = ölçülen kazanılan puan / 25; tavan aşılırsa RP durur, XP durmaz |
| yeni tarif keşfi | 8 | 21 × 8 = **168** | |
| quiz ilk doğru cevabı | 3 | 36 × 3 = **108** | banka boyu tavanı, soru başına bir kez |
| yıldız (★ başına) | 3 | 21 × 3 = **63** | yalnızca YENİ bitler (`yeni & ~eski`) |
| rozet | 20 | bugün 4 × 20 = **80** | yalnızca "kazanılabilir" rozetler; rozet XP vermez ama RP verir |
| günlük bulmaca (Faz 3) | 10/gün | **bayrak KAPALI** | tek YENİLENEBİLİR kaynak |
| ansiklopedi okuma (Faz 4) | 2 | **bayrak KAPALI** | |

**Yeni arz tavanı: 576 RP** (105 + 52 + 168 + 108 + 63 + 80).
Eski taslak 491 RP diyordu: fark yıldızların (+63) ve dördüncü rozetin
(+20) eklenmesinden, puan payının 50 → 52'ye oturmasından gelir.
Tavan `ResearchTable.SupplyCeiling(bölüm, tarif, quiz, rozet)` ile
HESAPLANIR (elle yazılmaz) ve `ResearchTests.ListeArzinYuzde90ileYuzde100Arasinda`
listenin bu sayıyla ilişkisini korur.

Bölüm puan payı tavanı bilerek var: "en iyi sonuç" defteri tek başına RP
arzını tanımsız bırakırdı (olağanüstü bir oyun sınırsız fark yazardı).
Tavan, L1–L7'de **ölçülen ortalamanın** RP karşılığıdır, yani ortalama
oyuncu tam payı alır, ortalamanın üstü RP getirmez (XP getirir).

Geriye dönük RP (göç): yalnızca **kayıtlı veriden** türetilir
(`levelXpGranted`, `discoveredRecipes`, `quizXpPaid`, yıldız maskeleri,
rozetler). Mutlak yeniden kurulumdur (`Reconcile`), toplamalı değildir:
ikinci çalıştırma bakiyeyi değiştirmez (`rpBackfillDone`).

### 2.3 Harcama yerleri (UYGULANDI — ÖLÇÜLMÜŞ tablo)

Kurallar: **etkisi ölçülemeyen yükseltme SATILMAZ**; tüm yükseltmeler
açıkken hiçbir bölümde ★2 oranı %90'ı geçmez; liste, arz tavanının
%90–%100'ü. Her basamak `Tools/sim_upgrades.py` ile **tek tek ölçüldü**
(iki bot: referans ve "yardımlı", 400 / 1500 oyun).

| yükseltme | basamak | bedel | etki | ölçülen etki |
|---|---|---|---|---|
| **Asistan ödeneği** | 2 | **40** / 80 | ipucu taban bedeli: 25 → 20 → 15 (bedel = (kullanılan + 1) × taban) | **bütçe oranıyla ölçülür** (aşağıdaki tablo): L7'de 3 ipucunun payı %38,6 → %30,8 → %23,1 |
| **Katalizör verimi** | 2 | 80 / 180 | bedava Joker için sentez: 5 → 4 → 3 | C1 kazanma **+7,2 pp**, C2 **+16,2 pp** (L6: %61,5 → %77,8) |
| **Fazladan reaktif** | 1 | 130 | bölüm +1 taşla başlar | kazanma +3,0 pp, kazanan oyunda ortalama hamle **−3,6** (L1: 6,4 → 5,0) |
| **Defter imzası** (kozmetik) | 1 | 50 | tarif defterinin altında ad + rütbe | oynanışa etkisi yok (kozmetik) |
| | | **toplam** | | **560 RP = arzın %97,2'si** (≥519 RP = %90 gerekliydi) |

**İlk basamak listenin en ucuz maddesidir** (asistan 40 RP; sonra imza 50,
katalizör 80, reaktif 130): iade yok ve ilk seçim bilgisiz yapılıyor, yanlış
ilk seçim pahalı olmamalı (4.2). Kapı: `UpgradeTests.AsistanIlkBasamagi_ListeninEnUcuzMaddesi`.

#### Asistan ödeneğinin ÖLÇÜTÜ: bütçe oranı (kazanma oranı değil)

Referans bot ipucu KULLANMAZ; ipucu bedelini düşüren bir yükseltme bu botta
tanım gereği etkisiz çıkar. İlk ölçüm yükseltmeyi bu yüzden yanlışlıkla
"ölçülemez" saymıştı — **ölçüt yanlıştı**, yükseltme değil. Doğru ölçüt, yardımın
bölüm bütçesine oranıdır (§1.4 ile aynı satırlar, bugünkü ölçülen kazanılan
puanla; `ResearchTable.MeasuredLevelScores`):

| | L1 | L2 | L3 | L4 | L5 | L6 | L7 |
|---|---|---|---|---|---|---|---|
| ölçülen kazanılan puan | 57 | 56 | 82 | 281 | 209 | 298 | 389 |
| **TABAN (25)** ilk ipucu | %43,9 | %44,6 | %30,5 | %8,9 | %12,0 | %8,4 | %6,4 |
| TABAN 3 ipucunun toplamı (150) | %263,2 | %267,9 | %182,9 | %53,4 | %71,8 | %50,3 | %38,6 |
| **A1 (20)** ilk ipucu | %35,1 | %35,7 | %24,4 | %7,1 | %9,6 | %6,7 | %5,1 |
| A1 3 ipucunun toplamı (120) | %210,5 | %214,3 | %146,3 | %42,7 | %57,4 | %40,3 | %30,8 |
| **A2 (15)** ilk ipucu | %26,3 | %26,8 | %18,3 | %5,3 | %7,2 | %5,0 | %3,9 |
| A2 3 ipucunun toplamı (90) | %157,9 | %160,7 | %109,8 | %32,0 | %43,1 | %30,2 | %23,1 |

Okuma: **L4–L7'de** üç ipucunun bölüm bütçesindeki payı A1'de ≈ −11/−14/−10/−8
puan, A2'de ≈ −21/−29/−20/−15 puan düşüyor; en çok L5'te. **L1–L3'te** ise
oran A2'de bile %110–%161: yani erken bölümlerde üç ipucunun tamamı
ödenemeyecek kadar pahalı KALIYOR, asistan orada yalnızca TEK ipucunu
karşılanabilir yapıyor (L1: %43,9 → %26,3). Bu, §1.4'ün çıkarımıyla (erken
bölümlerde bütçe bağlayıcı) uyumlu ve yükseltmenin sınırıdır; abartılmaz.
Karar eşiği: bir basamak en az bir bölümde 3 ipucunun payını **≥5 puan**
düşürmeli (A1 −53,6; A2 −107,2 puan, L1–L2'de) — `UpgradeTests.AsistanOdenegi_ButceOraniylaOlculur_HerBasamakPayiDusuruyor`
ölçüm dosyasındaki tabloyu canlı tablo ve ölçülen puanla karşılaştırır.

Bilgi amaçlı (karar ölçütü DEĞİL): yardımlı botta (oyun başına L4–L7'de ≈1,9–2,7
ipucu) kazanma oranı A2'de TABAN'a göre L4 +0,1 · L5 +2,4 · L6 +0,8 · L7 +0,7 pp;
yani ipucu bedeli oyunun zorluk sınıfını DEĞİŞTİRMİYOR, yalnızca cüzdanda yer
açıyor. ★2 üstüne etkisi yok (tüm açıkken en yüksek %86,2).

**Elenenler (ölçümle):**

| aday | neden elendi |
|---|---|
| Yedek numune (+1 geri alma hakkı) | geri alma hakkı sınırı bağlayıcı olmuyor (kullanılan geri alma ≈0): **ölçülebilir etki yok** (denge analizi de zayıf buldu) |
| Katalizör 3. basamak (→ 2 sentez) | **tek satın alma oyunun zorluk sınıfını değiştiriyor** (L7 kazanma %29 → %47) |
| Fazladan reaktif +2 / +3 | L1'de ★2 oranı %90'ı geçiyor (sınır ihlali) |

Aday tabloların hepsi `Tools/upgrade_candidates/` altında, aynı araçla
(`NEXUM_UPGRADES=<dosya>`) yeniden üretilebilir.

> Asistan ödeneği ilk turda "elenenler" listesindeydi; ölçüt yanlış olduğu için
> (yukarıda) PR #38 ekinde geri alındı.

**Tüm yükseltmeler açıkken** (asistan 2 + katalizör 2 + reaktif 1): ★2 oranı en
yüksek **%86,2** (L1; sınır %90 ✓). Kazanma oranları (referans bot, TABAN → tüm açık):
L4 %85,2 → %92,8 · L5 %73,8 → %80,2 · L6 %61,5 → %76,5 · L7 %29,0 → %37,8.

### 2.4 Arz / talep dengesi (yeniden türetildi)

| | RP |
|---|---|
| arz tavanı (%100 tamamlama, bugünkü içerik) | **576** |
| yükseltme listesinin toplamı | **560** |
| **fark** | **+16** (liste arzın %97,2'si) |

Eski bulgular geçerli: ekranda görünen her madde ULAŞILABİLİR; yolun
tamamını bitiren oyuncuda para birimi SUSAR (16 RP artar) ve bu **Faz 3'e
şart** koyar: günlük bulmaca turu **arzı ve yeni harcama yerlerini BİRLİKTE
getirmek zorunda** (bkz. `docs/STATUS.md`, Faz 3 kabul kriteri). İki kaçınılan hata da aynen duruyor
(sentez başına RP vermemek, tekrar tamamlamaya tam RP vermemek).

### 2.5 Öncesi / sonrası

| | 2.6'dan önce | 2.6'dan sonra |
|---|---|---|
| bölüm içi cüzdan | bölüm skoru | **değişmedi** |
| ipucu bedeli, geri alma bedeli ve hakkı, Joker bedeli | — | **değişmedi** |
| katalizör eşiği | 5 sentez | 5; yükseltmeyle 4 → 3 (sınav modunda 5) |
| başlangıç taşı sayısı | taban | taban; yükseltmeyle +1 (sınav modunda +0) |
| kalıcı para birimi | yok (`totalScore` ölü kayıt) | **Araştırma Puanı** |
| `totalScore` | ölü kayıt | **KALDIRILDI** (`saveVersion` 7) |
| ipucu taban bedeli | 25 | 25; yükseltmeyle 20 → 15 (sınav modunda 25) |
| kalıcı harcama yeri | yok | 4 yükseltme (3 oynanış + 1 kozmetik), 560 RP |

---

## 3. Uygulama (2.6)

1. **Kayıt:** `researchPoints`, `rpBackfillDone`, `upgradeTiers`;
   `saveVersion` 7; `totalScore` ve `AddLevelScore` kaldırıldı. Onarım
   negatif RP'yi 0'a, basamakları tablonun içine kırpar.
2. **Servisler** (`Nexum.Progression`): `ResearchTable` (miktarlar, tavanlar,
   `ResearchSources` bayrak tablosu), `ResearchService` (kazanç, `Derive`,
   `Reconcile`, geriye dönük doldurma), `UpgradeTable` (TEK değer
   kaynağı), `UpgradeService` (satın alma, değer okuma, sınav modu kapısı).
3. **Oyun tarafı:** `GridManager` katalizör sınırını ve başlangıç taşını
   `UpgradeService`'ten okur; `baseHintCost`/`currentUndoLimit` de oradan
   (satılan yükseltme olmadığı için taban değerler). Dağıtık sabit yok.
4. **Ekran:** Laboratuvarım içinde "LABORATUVAR DONANIMI" bölümü; fiyat
   butonu SATIN ALMAZ, **onay kartı** açar ("Bedel / Bakiye: a → b",
   "Satın alınan donanım iade edilmez."). Panel yalnızca `MainMenu`'de
   (oyun içinden açılmaz; satın alma oyun içi karar değil). Bakiye
   profil şeridinde RP çipi olarak görünür. Geri tuşu zincirinde kart
   panelden önce kapanır.
5. **Geliştirici paneli:** RP yaz, defterden yeniden kur, yükseltmeleri
   sıfırla (geliştirme derlemesi).

### 3.1 Yıldızlardan gelen şartlar — SONUÇ

- **Şart 1 (★2 ≤ %90):** tüm yükseltmeler açıkken (asistan dahil) en yüksek %86,2.
  Ölçüm dosyada, test: `UpgradeTests.TumYukseltmelerAcik_HicBolumdeYildiz2Yuzde90uGecmiyor`.
  Asistan ödeneği ipucunu ucuzlatır; ★3'ü bozan şey ipucunun KULLANILMASIDIR
  ve bu değişmedi (ucuz ipucu da ★3'ü bozar), yani ★3 koşulları aynen duruyor.
- **Şart 2 (sınav modunda kapalı):** `UpgradeService.ActiveFor`, tek kapı.
  Testler: `UpgradeTests.SinavModundaYukseltmelerKapali` (asistan dahil),
  oyun sahnesinde `SinavModu_OyundaDaYukseltmeKapali` ve
  `Asistan_OyundaUygulanir_SinavdaKapali` (`GridManager.baseHintCost`).
- **Şart 3 (sıra):** 2.2'den sonra uygulandı.

**Yıldız hamle sınırları** yükseltmeler açıkken de değişmedi
(8·11·16·37·30·38·43); onay bekleyen tablo aynen duruyor.

---

## 4. Kararlar (25 Kasım 2026)

### 4.1 Kozmetik yükseltmeler kapsamda — ama yalnızca kitten üretilebilenler

*Soru:* RP yalnızca oynanışa mı harcanmalı?

*Karar:* **Kozmetik kapsamda, ama yeni çizim gerektirenler değil.**

*Gerekçe:* kozmetik olmadan oyuncu oynanış listesini bitirdiği an RP
**ölü para birimi** olur — her yeni tarif keşfi, her doğru quiz cevabı
hiçbir şeye yaramayan bir sayıyı artırır. Kozmetik, para biriminin
ömrünü uzatan tek sink. Ama maliyetleri eşit değil: defter imzası
mevcut çerçeve + TMP etiketi, mentor portre seti dokuz yeni avatar.
İkincisi listeden düştü.

### 4.2 İade YOK

*Soru:* satın alınan yükseltme geri alınabilsin mi (RP iadesi)?

*Karar:* **Hayır.**

*Gerekçe:* iade varsa oyuncu her bölümde yükseltme takas edebilir ve
"şu yükseltmeyle L4–L7 nasıl hissettiriyor" sorusunun kararlı bir
cevabı kalmaz — denge turu ölçemez hâle gelir.

*Bedeli ve karşılığı:* oyuncu ilk satın almasını L4–L7 duvarını hiç
görmeden, yani bilgisizce yapıyor. Bu iadeyle değil **bilgiyle**
çözülür: (a) her yükseltmenin etkisi ekranda somut yazılır
("ipucu 25 → 20 puan"), (b) her yükseltmenin ilk basamağı ucuz tutulur
(taslak: 40–80 RP, arzın %8–16'sı; uygulanan: ilk basamak listenin EN UCUZ
maddesi, asistan 40 RP; sapma için bkz. 4.4), böylece yanlış ilk seçim pahalı olmaz.

### 4.3 Liste bugünkü arza sığar

*Soru:* arz talebin altında kalsın mı? (taslakta 491 RP; 2.6'da yeniden türetildi: **576 RP**, bkz. 2.2)

*Karar:* **Hayır — liste arza sığar** (taslakta 470 / 491 RP; uygulanan: **560 / 576 RP, %97,2**).

*Gerekçe:* önceki taslak "arz talebin %77'si, bu kasten" diyordu ve bu,
**projenin kendi kuralıyla çelişiyordu**: hub'da "uygulanmamış giriş
tamamen gizli, 'yakında' rozeti yok" kararı var. Yükseltme ekranında
149 RP'lik erişilemez madde göstermek tam olarak o kuralın yasakladığı
şey; üstelik oyuncuya neden erişemediğini söyleyemiyorduk, çünkü Faz 3
henüz yok.

*Bedeli:* %100 tamamlayan oyuncuda para birimi susar (bkz. 2.4,
madde 3). Karşılığında Faz 3 arzı ve maddeleri birlikte getirmek
zorunda — bu, günlük bulmaca turunun kabul kriterine yazıldı.

*Elenen seçenek:* "bugünden yenilenebilir bir kaynak ekle" (ör. günde
bir kez bölüm tekrarına küçük RP). Yeni bir musluk, yeni bir çiftlik
yüzeyi ve Faz 3'ün günlük bulmacasıyla çakışan bir mekanik demekti.

### 4.4 2.6'da tasarımdan SAPILAN yerler (kayıt)

1. **İlk basamaklar KISMEN "ucuz" (40–80 RP):** asistan 40, katalizör 80
   (ikisi taslak aralığında); imza 50 ve reaktif 130. *Neden:* liste "arzın
   %90–100'ü" şartını (≥519 RP) sağlamak zorundaydı; yedek numune elendiği
   için dört madde toplamı ancak bu fiyatlarla 560'a varıyor (ilk turda
   asistan da elenmişti: 100 / 170 / 50 → 550; PR #38 ekinde asistan geri
   geldi, fiyatlar yeniden dağıtıldı). *Karşılığı:* iade yok kararı AYNEN
   duruyor; ilk basamak listenin en ucuzu (40 RP = arzın %6,9'u) ve ekranda
   somut etki + onay kartı var.
2. **Liste 5 → 4 yükseltme:** yalnızca yedek numune ölçümle elendi (2.3);
   asistan ölçütü düzeltilince geri geldi.
3. **Arz 491 → 576 RP:** yıldız ve dördüncü rozet eklendi (2.2).
4. **Katalizör iki basamak, hedef 4 → 3** (taslak: tek basamak, 5 → 4):
   iki basamak ölçülebilir ve ★2 sınırının içinde; üçüncü basamak (→ 2)
   zorluk sınıfını değiştirdiği için reddedildi.
