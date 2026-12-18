# NEXUM – Tasarım Tokenları

**Asset:** `Assets/Data/Theme/NexumTheme.asset` · **Sınıf:** `Assets/Scripts/Theme/NexumTheme.cs`
**Kurucular:** `Assets/Editor/UIBuilder/UITokens.cs` tema asset'inden okur.

> Değerler **uydurulmadı**: mevcut iki sahne ve 30 prefab sayılarak çıkarıldı.
> Her token'ın yanında kaç bileşende geçtiği yazıyor.

---

## 1. Envanter — bu tokenlar nereden geldi

### Renk (TMP yazı rengi, bileşen sayısı)

| Renk | Kullanım | Token |
|---|---|---|
| `#FFFFFF` | 30 | **TextPrimary** |
| `#323232` | 19 | **TextOnLight** |
| `#F8F9FA` | 10 | — (beyaza çok yakın, aykırı) |
| `#00B4D8` | 8 | **Primary** |
| `#FFD700` | 8 | **Warning** |
| `#C0C0C0` | 8 | — (aykırı) |
| `#00FF00` | 7 | — (aykırı, saf yeşil) |
| `#515961` | 6 | — (aykırı) |
| `#ADB5BD` | 6 (+7 etiket) | **TextSecondary** |
| `#000000` | 6 | — (gölge/kontur) |
| `#C4FFB9` | 5 | — (aykırı) |
| `#007DD8` | 4 | — (aykırı mavi) |
| `#90E0EF` | 3 | **Secondary** |
| `#2E3240` | 3 | **PanelBackground** |
| `#60E8F5` | 3 | — (aykırı camgöbeği) |
| `#8FD8FF` | 2 | **PrimaryBright** |
| `#E63946` | 1 | **Danger** |
| `#0B2A3D` | 1 | **CardBackground** |

### Zengin metin etiketleri (kod + sözlük)

| Etiket | Kullanım | Not |
|---|---|---|
| `red` | 11 | Adlandırılmış renk — token değil |
| `#ADB5BD` | 7 | TextSecondary ile aynı ✔ |
| `#2ECC71` | 6 | **Success** |
| `#F1C40F` | 4 | Warning'den farklı sarı (aykırı) |
| `#48CAE4` | 2 | Aykırı camgöbeği |
| `green` | 2 | Adlandırılmış renk — token değil |

### Punto (TMP bileşen sayısı)

| Punto | Kullanım | Token | Örnek |
|---|---|---|---|
| 80 | 28 | **Display** | Taş etiketi (`H₂O`, `NaCl`) |
| 36 | 22 | **Body** | Gövde metni, satır etiketi |
| 40 | 19 | **Subtitle** | Giriş alanı, alt başlık |
| 50 | 16 | **Title** | `ÖĞRENME TERCİHLERİ`, `SES AYARLARI` |
| 60 | 10 | **Value** | Bileşik adı, sayısal değer |
| 30 | 8 | **Label** | `NORMAL MOD`, `Kimlik No` |
| 45 | 8 | — | aykırı |
| 42 | 6 | — | aykırı |
| 35 / 64 / 100 / 28 / 24 / 14 / 70 / 55 | 1–4 | — | aykırı |

### Font asset

| Font | Bileşen | Not |
|---|---|---|
| **LiberationSans SDF** | **72** | TMP'nin **varsayılanı** — marka fontu atanmamış |
| Oxanium (Regular/SemiBold/Medium) | 43 | Gövde ailesi |
| Orbitron (Bold/Medium/SemiBold) | 21 | Başlık ailesi |

---

## 2. Tokenlar

### Renk paleti

| Token | Değer | Ne zaman |
|---|---|---|
| `primary` | `#00B4D8` | Marka camgöbeği: birincil butonlar, etkin durum |
| `primaryBright` | `#8FD8FF` | HUD vurgusu, bölüm başlığı, katalizör etiketi |
| `secondary` | `#90E0EF` | İkinci düzey vurgu, pasif ikon |
| `danger` | `#E63946` | Hata, kayıp, geri alınamaz işlem |
| `success` | `#2ECC71` | Başarı, doğru cevap, hazır durum |
| `warning` | `#FFD700` | Bedel, sayaç, dikkat |
| `textPrimary` | `#FFFFFF` | Koyu zeminde ana metin |
| `textSecondary` | `#ADB5BD` | Koyu zeminde açıklama, ipucu |
| `textOnLight` | `#323232` | Beyaz/açık kart üzerinde metin |
| `panelBackground` | `#2E3240` | Panel zemini |
| `cardBackground` | `#0B2A3D` | Kart zemini |

### Tipografi ölçeği

| Rol | Punto | Font | Ne zaman |
|---|---|---|---|
| `display` | 80 | Oxanium-SemiBold | Taş ve bileşik etiketi |
| `title` | 50 | Oxanium-SemiBold | Bölüm başlığı |
| `subtitle` | 40 | Oxanium-SemiBold | Alt başlık, giriş alanı |
| `body` | 36 | Oxanium-Regular | Paragraf, açıklama |
| `label` | 30 | Oxanium-Medium | Buton metni, küçük etiket |
| `value` | 60 | Oxanium-SemiBold | Sayısal değer, bileşik adı |

> **Font sütunu 7 Aralık 2026'da düzeltildi** (2.3 eki). `display`,
> `title` ve `value` Orbitron yazıyordu ve tema asset'i de Orbitron'a
> bağlıydı — §6.3'teki "Orbitron metin rollerinden çekilir" kararına
> rağmen. Ayrıntı ve kalıcı kapı: **14.10**.

> Senin istediğin beş rolün (başlık / alt başlık / gövde / etiket / değer) üstüne
> **display** eklendi: 80 punto tek başına en çok kullanılan boyut (28 bileşen,
> taş etiketleri) ve beş rolün hiçbirine girmiyordu.

### Boşluk ölçeği

`xs 8` · `sm 16` · `md 24` · `lg 40` · `xl 64`

### Çerçeve

| Token | Değer |
|---|---|
| `radiusSmall` | 12 |
| `radiusMedium` | 24 |
| `radiusLarge` | 40 |
| `borderThin` | 2 |
| `borderThick` | 4 |

> Köşeler şu an sprite'ların **içinde çizili**; bu değerler yeni çizilecek
> yüzeyler için referanstır, mevcut görsellere uygulanmıyor.

### Hareket

| Token | Değer | Nerede |
|---|---|---|
| `durationShort` | 0.15 | `DOPunchScale`, dokunma geri bildirimi |
| `durationMedium` | 0.30 | `DOScale`, panel açılışı |
| `durationLong` | 0.50 | Kazanma ekranı, vurgu döngüsü |
| `easeAppear` | `OutBack` | Belirme |
| `easeMove` | `OutQuad` | Kayma |
| `easeDisappear` | `InBack` | Kaybolma |
| `easeFill` | `OutBounce` | Doluluk göstergesi |

---

## 3. Aykırı değerler — **ŞİMDİ DOKUNULMAYACAK**

Faz 6 / Adım 2'de ele alınacak. Hiçbiri bu turda değiştirilmedi.

### Dokunma hedefi (144 birim) ve bilinçli istisnalar

Etkileşimli her elemanın dokunma alanı en az **144 birim** (48dp, 1080 birimlik
tasarım genişliğinde). Kural **görünür boyutla ilgili değil**: grafik olduğu
gibi kalır, alan elemanın altındaki saydam bir `TouchArea` çocuğuyla tamamlanır
(`Assets/Editor/NexumTouchTargets.cs`). uGUI'de tıklama olayı raycast'i
yakalayan `Graphic`'ten en yakın `IPointerClickHandler` atasına kabardığı için
saydam çocuk da aynı butonu tetikler.

**İkinci ve daha önemli kural: iki dokunma alanı KESİŞEMEZ.** uGUI raycast'i
ebeveyn rect'ine kırpılmaz; 92 birimlik tarif satırlarına konan 144 birimlik
alan komşu satırlara taşıyor ve oyuncu yanlış tarifi açıyordu (ölçüm: 20 çift,
6336 birim²). **Komşuyu çalmamak, 144'e ulaşmaktan önce gelir.** Çözüm sırası:
(1) aralığı aç, (2) liste bağlamında satırı gerçekten büyüt, (3) ikisi de
olmuyorsa kuralı bilinçli gevşet ve gerekçeyi buraya yaz.

Her iki kural da `Assets/Tests/PlayMode/TouchTargetTests.cs` içinde dört canvas
boyutunda ölçülüyor.

| İstisna | Gerekçe |
|---|---|
| `ScrollRect` kaydırma çubukları (20 birim) | Çubuk dokunulan değil **sürüklenen** bir denetim; asıl etkileşim ScrollRect'in tam ekran içerik alanıdır. 144'e çıkarmak içeriğin üstünü kapatırdı. |

Kuralı sağlamak için yapılan **gerçek** ölçü değişiklikleri (grafik büyütmesi,
dokunma alanı taşırması değil): tarif defteri satırı 92 → 144 (liste bağlamı),
ayarlar kartı içerik yüksekliği 1505 → 1560 (anahtar hatvesi 146 olsun diye),
mod butonu aralığı 10 → 26 (hatve 144), quiz şıkkı hatvesi 140 → 148,
duraklat kartı defter girişi −265 → −195 ve bilgi metni 480 → 420.

### Renk sapmaları

> **Bu tablo bağlayıcıdır.** `Assets/Tests/PlayMode/DesignTokenConsistencyTests.cs`
> her koşuda bu tabloyu `NexumColorTokens.Tablo` ile karşılaştırır; burada
> yazan bir eşleme uygulama tablosunda yoksa ya da farklı bir role bağlanmışsa
> test düşer. 2d-3a'da taş harf renkleri tam bu boşluktan kaçmıştı: üç eşleme
> belgede vardı, tabloda yoktu ve 26 prefab geçiş öncesinin renkleriyle kaldı.
>
> İlk sürümde "Yakın token" sütunu **en yakın renk** hesabıyla doldurulmuştu;
> bazı satırlar bu yüzden bir METİN rengini zemin rolüne bağlıyordu. Sütun
> artık uygulanan kararı taşıyor.

| Aykırı | Token | Nerede |
|---|---|---|
| `#FFA300` turuncu | yok | **PARÇALA (Joker) butonu** — Game.unity |
| `#4EE145`, `#4EE045`, `#6DE847`, `#44E453`, `#5CFF56`, `#87CF5D`, `#269501` | `success` | **GERİ AL butonu** ve çeşitli yeşiller — 7 ayrı ton |
| `#00FF00` (7), `#C4FFB9` (5), `#C3FFB8` | `success` | Saf/pastel yeşil |
| `#90E0EF`, `#60E8F5`, `#48CAE4`, `#007DD8` | `primary` / `secondary` | Camgöbeği ailesi 4 ayrı tona dağılmış |
| `#F1C40F` | `warning` (`#FFD700`) | İki farklı sarı |
| `#F8F9FA`, `#DADADA`, `#D0D0D3`, `#C0C0C0`, `#E4E1E1` | `textPrimary` | Beyaza yakın aile |
| `#D9D7D7` | `textSecondary` | Gövde değil **açıklama** metni; beyaza yakın ama ikincil |
| `#515961` | `textMuted` | Açık zeminde sönük metin (ayrıntı aşağıda) |
| `#5B5B5B` | `textSecondary` | Gri kimlik metni |
| `#3F3F3F`, `#0D0C0C`, `#2E3240` | `textOnLight` | Koyu **metin** renkleri — zemin rolü değil |
| `#085D73`, `#00B4FF` | `primary` | Prefab içi camgöbeği |
| `red`, `green` (adlandırılmış) | `danger`, `success` | Kodda 13 çağrı |

### Punto sapmaları

| Punto | Bileşen | Yakın token |
|---|---|---|
| 45 | 8 | `subtitle` (40) |
| 42 | 6 | `subtitle` (40) |
| 35 | 4 | `body` (36) |
| 64 | 4 | `value` (60) |
| 100 | 4 | `display` (80) |
| 28 | 2 | `label` (30) |
| 24 | 2 | `label` (30) |
| 70, 55, 14 | 1'er | — |

### Font sapması

**72 TMP bileşeni hâlâ `LiberationSans SDF` (TMP varsayılanı) kullanıyor** —
yani sahnedeki metinlerin yarısından fazlasına marka fontu hiç atanmamış.
Tek kalem en büyük görsel borç.

---

## 4. Kurallar

1. **Kurucular temadan okur.** `UITokens` tek kapı; kurucuların içine renk kodu
   veya punto yazılmaz. Değer değişikliği asset'te yapılır, kod değişmez.
2. **Validator kuralı (WARN):** `managed.json`'da kayıtlı — yani UIBuilder ile
   kurulan — bir objede tema dışı renk veya punto varsa uyarı verilir.
   Elle yapılmış eski objeler **kapsam dışı**: borçları yukarıdaki listede.
   Doğrulandı: tema dışı punto taşıyan bir obje kayda eklendiğinde kural
   `tema disi punto 45` uyarısını üretiyor.
3. **Geometri temaya ait değil.** Cam kartın oranı ve iç kenarları belirli bir
   sprite'ın ölçüleri; `UITokens` içinde sabit kalır.
4. **Yeni renk/punto eklemek** istiyorsan önce bu belgedeki envantere bak:
   zaten yakın bir token varsa onu kullan, yoksa token olarak ekle.

---

# 5. Bileşen dili (Faz 1 / Adım 2d-1)

> Bu bölüm **tasarım dilinin yazılı tanımıdır**. Sayısal değerler
> `Tools/generate_ui_kit.py` içindeki `VARIANTS` sözlüğünden gelir; kanıt
> sayfaları `docs/ui-kit/variant-*.png`. Renkler **yalnızca** yukarıdaki
> paletten çıkar — üreteç paleti `NexumTheme.asset`'ten okur, uydurmaz.

## 5.1 Hedef

Temiz **analitik laboratuvar cihazı arayüzü**. İşlemeli/fantezi değil; ölçülü,
keskin, okunabilir. Çerçeve bilgiyi taşır, bilginin önüne geçmez.

## 5.2 Köşe geometrisi

| Varyant | Köşe | Değer |
|---|---|---|
| A · Çizgi | pah (chamfer) | 10 birim |
| B · Cam | yarıçap (radius) | 20 birim |
| C · Metal | pah (chamfer) | 14 birim |

Kural: **bir varyant içinde tek bir köşe dili** kullanılır; pah ve yarıçap
karıştırılmaz. Yuvarlak kontroller (ikon butonu, anahtar topuzu, halka) bu
kuralın dışındadır — onlar daire.

## 5.3 Çerçeve kalınlığı ve parıltı

| Varyant | Kenarlık | Dış parıltı (yarıçap / güç) | İç parıltı şeridi |
|---|---|---|---|
| A | 2 birim | yok | yok, yerine köşe işaretleri |
| B | 3 birim | 11 / 1.0 | var (üst kenarda, kenarlığın 1.1 katı) |
| C | 8 birim | 4 / 0.18 | yok, yerine açık–koyu bezel |

- **Dış parıltı yalnızca gövdenin DIŞINDA** çizilir. Gövdenin üstüne de
  düşseydi hayalet (ghost) buton dolu görünürdü.
- **İç parıltı şeridi üst kenar şeridinde kalır** — 9-slice'ta üst kenar
  yalnızca yatayda gerilir, böylece şerit her boyda aynı kalınlıkta görünür.
- **Köşe işaretleri (A)** köşe karolarında durur; gerilmezler.

## 5.4 Yükseklik kademeleri

| Kademe | Yükseklik | Kullanım |
|---|---|---|
| Büyük | **96 birim** | birincil eylem (DENEYİ BAŞLAT) |
| Orta | **80 birim** | ikincil menü butonları, sınav şıkkı |
| Küçük | **56 birim** | çip, etiket, satır içi eylem |
| Satır | **92 birim** | liste satırı (tarif defteri) |
| Çubuk | **36 birim** | ilerleme çubuğu |

Kural: bir ekranda **en çok iki kademe** yan yana kullanılır.

## 5.5 Dokunma hedefi

Android erişilebilirlik tavsiyesi **48dp**. NEXUM'un tasarım alanı 1080×1920
ve referans genişlik 1080 birim; tipik bir telefonda 1080 birim ≈ 360dp, yani
**1dp ≈ 3 birim**.

> **48dp ≈ 144 birim.**

- Dokunulabilir her öğenin **dokunma alanı en az 144×144 birim** olmalıdır.
- Görsel öğe daha küçük olabilir (ör. 56 birimlik çip): bu durumda butonun
  `RectTransform`'u 144 birime tamamlanır, görsel ortalanır.
- İkon butonu bu yüzden **96 birim çizilir ama 144 birimlik kutuda** durur.

## 5.6 Durum renkleri

Dört durum zorunludur. Renk **rolden** gelir (primary / secondary / danger …),
durum yalnızca o rolü **değiştirir**:

| Durum | Zemin parlaklığı | Kenarlık | Genel alfa |
|---|---|---|---|
| normal | ×1.00 | rolün rengi | 1.00 |
| pressed | ×0.72 (içe çöker) | rol + PrimaryBright karışımı | 1.00 |
| disabled | ×0.85 | TextSecondary | **0.45** |
| selected | ×1.28 (öne çıkar) | rol + PrimaryBright karışımı | 1.00 |

Rol → kenarlık rengi: `primary→Primary`, `secondary→Secondary`,
`ghost→TextSecondary`, `destructive→Danger`, `success→Success`,
`warning→Warning`.

## 5.7 Panel zemini ve saydamlık

| Yüzey | Zemin rolü | Opaklık |
|---|---|---|
| Buton | CardBackground | A %92 · B %52 · C %100 |
| Panel / modal | PanelBackground | aynı |
| Hayalet buton | yok | %0 (yalnızca kenarlık) |
| Modal arkası karartma | CardBackground | **%62** |

**Bulanıklık (blur) KULLANILMAZ.** Gerekçe: uGUI'de gerçek arka plan bulanıklığı
ek bir kamera/RenderTexture ister; 60 FPS hedefi ve mobil doldurma oranı
maliyeti buna değmez. Derinlik hissi **karartma + kenar parıltısı** ile verilir.

## 5.8 9-slice sözleşmesi

- **Her çerçeve tek sprite'tır.** Buton başına ayrı PNG üretmek yasak; bugünkü
  dağınıklığın sebebi buydu (522×220, 300×64, 236×55 … hepsi ayrı görsel).
- Kenar payı = `köşe + kenarlık + parıltı yarıçapı + 2`, ve sprite'ın
  yarısını geçemez (ince çubuklarda otomatik kısılır). Paylar
  `Tools/ui-kit/manifest.json` içinde sprite başına yazılıdır.
- **Merkez düz olmalı.** Detay (parıltı şeridi, köşe işareti, bezel) kenar ve
  köşe karolarında durur; merkeze konan desen gerilince bozulur.
- Kanıt: her varyant sayfasının **4. bölümü** aynı sprite'tan 220 / 430 / 760
  birimlik üç buton çizer; köşe ve kenarlık üçünde de birebir aynıdır.

## 5.9 Metin kuralı

**Hiçbir görselde metin basılı olmaz.** Bugün `oyna.png`, `nasıloynanır.png`,
`ansiklopedi.png`, `ayarlar.png` metni görselin içinde taşıyor; bu yüzden
İngilizce sürüm imkânsız ve "TARİF DEFTERİ" için aynı dili kullanan bir buton
üretilemedi. Tüm yazılar TMP etiketidir ve `%85 sığma kuralına` tabidir.

---

# 6. Font kararı (ölçümle)

## 6.1 Ölçüm

Üç aile iki ayrı yerde ölçüldü: **TTF'in kendi `cmap` tablosu** (karakter var mı)
ve **TMP SDF atlası** (çalışma zamanında çizilebiliyor mu). Araç:
`Tools/` altındaki envanter betiği, harici kütüphane kullanmadan `cmap`
okuyor.

### TTF kapsamı — `ş Ş ğ Ğ İ ı ç Ç ö Ö ü Ü`

| TTF | Glif | Türkçe | `→` |
|---|---|---|---|
| Orbitron (Bold/Medium/SemiBold) | 207 | **ş Ş ğ Ğ İ EKSİK** | yok |
| Oxanium (Regular/Medium/SemiBold) | 357 | **tam** | yok |
| LiberationSans | 2294 | **tam** | **var** |

### TMP SDF atlası (çalışma zamanında gerçekten çizilebilen)

| Asset | Karakter | Türkçe eksik | Atlas |
|---|---|---|---|
| Orbitron × 3 | 96 | **12 harfin hepsi** | Static |
| Oxanium × 3 | 97 | **12 harfin hepsi** | Static |
| LiberationSans SDF | 250 | ş Ş ğ Ğ İ ı | Static |
| LiberationSans SDF - Fallback | 6 | — (ç Ç ö Ö ü Ü var) | **Dynamic** |

## 6.2 Bulgular

1. **Hiçbir statik atlasta Türkçe harfler yok.** Bugün ekranda görünen
   ş/ğ/İ/ı harfleri **dinamik fallback** üzerinden LiberationSans ile
   çiziliyor; yani her Türkçe kelimede **iki font karışıyor**. Depoda
   `LiberationSans SDF - Fallback.asset` dosyasının sürekli değişmesinin
   sebebi de bu (çalışma zamanında atlasa glif ekleniyor).
2. **Orbitron Türkçe için elenir.** Sorun atlasta değil **TTF'in kendisinde**:
   `ş Ş ğ Ğ İ` karakterleri font dosyasında yok. Atlası yeniden üretmek
   çözmez. Orbitron bugün 22 bileşende kullanılıyor ve "TARİF DEFTERİ"
   gibi bir metinde **İ** harfini kaybeder.
3. **Oxanium yeterli.** TTF'te 12 Türkçe harfin hepsi var; eksik olan tek şey
   **atlasın hangi karakter kümesiyle üretildiği**. Yeni font indirmeye
   gerek yok.
4. `→` (U+2192) üç ailede de yok — bu yüzden ok zaten TMP sprite'ı
   (`Tools/generate_arrow.py`). Ölçüm bu kararı doğruluyor.

## 6.3 Karar

| Rol | Font | Gerekçe |
|---|---|---|
| Başlık / display | **Oxanium SemiBold** | Türkçe tam, teknik-geniş karakter, mevcut dille uyumlu |
| Gövde / etiket | **Oxanium Regular** (gerekirse Medium) | aynı aile, ikinci ağırlık |
| Fallback | LiberationSans | yalnızca beklenmedik glif için; normalde devreye girmemeli |

**Tek aile, iki ağırlık.** Orbitron metin rollerinden çekilir (logo zaten
görsel). **Yeni font indirilmedi** — gerek kalmadı.

### Yapılacak (2d-2)
Oxanium SDF atlasları **Türkçe + İngilizce tam Latin** karakter kümesiyle
yeniden üretilecek (en az: ASCII + `ÇĞİÖŞÜçğıöşü` + `×–—’…`), atlas **Static**
kalacak. Ardından dinamik fallback devreye girmemeli; bu, atlas dosyasının
git'te sürekli değişmesini de bitirir.

> **Sonuç (7 Aralık 2026 / 2.3 eki).** Atlas tarafı 2d-2'de YAPILDI:
> üç Oxanium SDF asset'i bugün 123 karakter taşıyor ve 12 Türkçe harfin
> hepsi içinde (Orbitron'un üçü 96 karakter, Türkçe harflerin HİÇBİRİ
> yok). **Rol tarafı yapılmadı:** tema asset'i Orbitron'a bağlı kaldı,
> `NexumThemeBuilder.Bind` yalnızca boş rolü yazdığı için tablo
> değişse bile asset değişmiyordu. Bu yüzden "dinamik fallback devreye
> girmemeli" hedefi de tutmadı. Düzeltme ve kalıcı kapı: **14.10**.

> **Lisans:** Oxanium ve Orbitron Google Fonts üzerinden **SIL OFL 1.1**,
> Liberation ailesi de OFL ile dağıtılıyor; üçü de ticari kullanıma açık.
> Depoda lisans metni **yok** — yayından önce `Assets/Fonts/OFL.txt` olarak
> eklenmeli (2d-2 iş listesinde).

---

# 7. Metal kiti — derinlik (Faz 1 / Adım 2d-2)

Varyant **C (Metal)** seçildi. Bundan sonra üretilen her görsel bu dildedir;
A ve B tabloda tarih olarak kalır, `ACTIVE_VARIANTS` yalnızca C'yi üretir.

## 7.1 Eklenen efektler (öncesi → sonrası)

| Efekt | Önce | Sonra | Neden |
|---|---|---|---|
| Zemin | düz dolgu | **dikey gradyan, `gradient = 0.34`** (üst ×1.19 açık, alt ×1.15 koyu) | metal plaka hissi; düz dolgu "boyanmış kutu" gibi duruyordu |
| İç kabartma | yok | **`emboss = 0.55`, `emboss_px = 2`** — iç kenarın üstünde beyaz %55, altında siyah %70 şerit | kenar kalınlığı tek başına yüzeyi anlatmıyordu |
| Basılı durum | yalnızca zemin ×0.72 | **ışık yer değiştirir**: gradyan ters döner, kabartma şeritleri yer değiştirir, bezel ters döner | gerçek "içeri çökme"; renk koyulaşması tek başına basılma okutmuyor |
| Kenarlık | 7 birim | **8 birim** | kabartma şeridine yer açmak için |
| Dış parıltı | gövdenin üstüne de düşüyordu | **yalnızca gövdenin dışında** | hayalet buton dolu görünüyordu |

## 7.2 İkinci vurgu rengi

Her şey camgöbeği olmasın; hiyerarşi **renkten de** okunsun:

| Rol | Renk | Kullanım |
|---|---|---|
| `primary` | **Primary** `#00B4D8` | birincil eylem (DENEYİ BAŞLAT, DEVAM ET) |
| `secondary` | **Warning** `#FFD700` (altın) | ikincil eylem (ANSİKLOPEDİ, AYARLAR, PARÇALA) |
| `ghost` | TextSecondary `#ADB5BD` | düşük vurgulu eylem (GERİ AL, VAZGEÇ) |
| `destructive` | Danger `#E63946` | geri alınamaz eylem (İLERLEMEYİ SIFIRLA) |
| `info` | Secondary `#90E0EF` | bilgi yüzeyleri |

Altın seçildi çünkü oyunun mevcut kimliğinde zaten var (katalizör tüpü,
yıldızlar) ve camgöbeğiyle en yüksek ayrımı veren palet rengi.

## 7.3 Panel kuralı — boyalı yuva yasak

**Panel çerçevelerinde boyalı buton yuvası olmaz.** Bugünkü `gamepanel.png`
alt kenarında iki boyalı yuva taşıyor; duraklat kartına üçüncü butonun
eklenememesinin ölçülmüş sebebi buydu. Kit panelleri saf 9-slice çerçevedir,
butonlar üstüne serbest yerleşir.

---

# 8. Taş dili (Faz 1 / Adım 2d-2)

## 8.1 Seviye çerçeveden okunur

| Seviye | Halka | Kenarlık | Köşe braketi | Kenar rengi |
|---|---|---|---|---|
| 1 — saf element | 1 | 6 birim | yok | TextSecondary (çelik) |
| 2 — ara bileşik | 2 | 7 birim | yok | Primary (camgöbeği) |
| 3 — ileri bileşik | 3 | 9 birim | **var** | Warning (altın) |

**Renk tek başına ayırt edici değildir** (renk körlüğü): halka sayısı,
kenarlık kalınlığı ve köşe braketi seviyeyi biçimden de okutur.

## 8.2 Merkez sakin

Zemin yalnızca çok hafif dikey gradyan taşır (üst +%16, alt −%18); desen yok.
Bugünkü parçacıklı küre formülü yutuyordu. Ölçüm: merkez ile beyaz metin
arasındaki kontrast **8,05 – 13,68 : 1** (WCAG hedefi 4,5:1).

## 8.3 Durumlar

| Durum | Kenar | Zemin | Hale | Vurgu halkası |
|---|---|---|---|---|
| normal | ×1.00 | ×1.00 | yok | — |
| selected | ×1.00 | ×1.12 | 0.85 | PrimaryBright |
| merging | ×1.00 | ×1.75 | 1.00 | TextPrimary |
| newborn | ×0.70 | ×0.80 | yok | — |
| discovered | ×1.00 | ×1.06 | 0.60 | Warning |

Animasyon **zamanlamaları değişmez**; bunlar yalnızca sprite durumlarıdır.

## 8.4 Alt simge kuralı — ölçümle

Literal alt simge karakterleri (U+2080–2089) **kullanılamaz**:

| Font | ₀₁₂₃₄ | ₅₆₇₈₉ |
|---|---|---|
| Oxanium (TTF) | var | **yok** |
| Orbitron (TTF) | yok | yok |
| LiberationSans (TTF) | yok | yok |
| **Her statik TMP atlası** | **yok** | **yok** |

Yani `₂` bugün hiçbir atlasta yok, `₅`–`₉` fontun kendisinde de yok.
**Karar: TMP `<sub>` etiketi kullanılmaya devam edilir** — `<sub>` normal
rakam glifini küçültüp alçalttığı için ek glif gerektirmez. ElementData
sembolleri zaten böyle yazılmış (13 bileşikte `<sub>`). Bu karar
`TileTextFitTests` ile her koşuda korunur: literal alt simge görülürse test
düşer.

## 8.5 Boyut

Sabit kare sprite (9-slice **değil**), üç çözünürlük: **128 / 192 / 256**.
Taş çalışma zamanında 200 birimde çiziliyor; 256 kaynak, doku import
kuralındaki 1,5 kat şartını sağlar.

---

# 9. Taş ailesi v2 ve hub mimarisi (Faz 1 / Adım 2d-2b)

## 9.1 İki katmanlı taş

Teşhis: tek katmanlı taş butonlarla aynı malzemedendi; tahta tuş takımı gibi
okunuyordu. Taş, arayüz kromundan **ayrı bir malzeme sınıfı** olmalı.

| Katman | Ne yapar | Nasıl |
|---|---|---|
| **DIŞ** — metal tutucu | taşı arayüze **bağlar** | kitin pahı (%13), kenar vurgusu, bezel (mat/fırçalanmış/parlak) |
| **İÇ** — ışıyan numune | taşı arayüzden **ayırır** | radyal gradyan + iç gölge ("kuyuda duran numune") |

**Işıma KENARDA, merkez koyu.** Ölçüm: merkez parlakken L4 kontrastı **1,31:1**'e
düşüyordu (sınır 4,5:1). Işımayı kenara alınca en kötü değer **11,18:1**.
Fiziksel olarak da doğru — ışık kuyunun kenarında birikir.

## 9.2 Dört seviye, üç sinyal

| Seviye | Derinlik | Taş | Çentik | Kenarlık | Malzeme | Işıma |
|---|---|---|---|---|---|---|
| 1 | 0 | 8 | 0 | 7 | mat | 0,00 |
| 2 | 1 | 10 | 1 | 8 | fırçalanmış | 0,24 |
| 3 | 2 | 4 | 2 | 9 | fırçalanmış | 0,46 |
| 4 | 3+ | 4 | 3 | 11 | parlak | 0,66 |

Eşikler `TileLevels.LevelThresholds = {0, 1, 2, 3}` — **parametre**, beşinci
seviye tek değer eklenerek gelir.

**Renk tek başına asla ayırt edici değildir.** Kanıt: `tiles-sheet-v2.png`
içindeki **gri tonlama ayrım şeridi** — renk kaldırıldığında dört seviye
parlaklık merdiveni ve çentik sayısıyla hâlâ ayırt edilir.

## 9.3 Çözünürlük

Taş çalışma zamanında **200 birim**de çizilir. Üretilen boyutlar
**256 / 384 / 512** → 1080 genişlikte 1:1'in üstünde piksel yoğunluğu
(256/200 = 1,28×; 1440 genişlikte 512 kaynak 1,92×).

## 9.4 Arka plan seçenekleri

| Seçenek | Ortalama parlaklık | Taş çerçevesi | Buton kenarı | Beyaz metin |
|---|---|---|---|---|
| A — foto + güçlü işleme | 36 | 10,31:1 | 6,23:1 | 15,36:1 |
| B — tamamen prosedürel | 55 | 7,93:1 | **4,79:1** | 11,81:1 |
| C — hibrit | 37 | 10,25:1 | 6,20:1 | 15,27:1 |

Üçü de 4,5:1 eşiğini geçiyor; B en dar paya sahip.

## 9.5 Hub mimarisi

Düz liste yerine **ağırlık kademeli hub**:

| Kuşak | Bileşen | Görsel ağırlık |
|---|---|---|
| Üst şerit | profil kartı (avatar, rütbe, XP, seri) | orta |
| **Kahraman** | DENEYİ BAŞLAT + bölüm no + yıldızlar | **en baskın** (300 birim, `selected`) |
| İkili kart | Günlük Bulmaca · Bölüm Seçimi | orta (250 birim) |
| Mod satırı | Sınav · Sonsuz Lab · Haftanın Deneyi | orta-düşük (190 birim, `tab`) |
| Bilgi | Ansiklopedi · Tarif Defteri | düşük (160 birim, altın) |
| İkon şeridi | Ayarlar · Nasıl Oynanır · Mentor · Ses | **en sakin** (134 birim ikon) |

**Gizleme bayrağı:** her girişin `yeni_oyuncuda_gorunur` alanı var. Yeni
oyuncuya kilitli girişler **gösterilmez** (sekiz kilit yerine üç açık giriş);
düzen yine de bugünden oturur, giriş açıldığında yeri hazırdır.

## 9.6 İpucu butonu

`GERİ AL · PARÇALA · İPUCU` üçlüsü, her biri 300×112, aralıklar **eşit 50
birim**, sağ kenar payı 40. Kalan hak rozeti butonun sağ üst köşesinde ayrı
katman — Faz 5'te kademeli ipucu geldiğinde kademe göstergesi aynı yere girer.

Dokunma kutusu **144 birime** tamamlanır (görsel 112): y 294..438.
Ölçüm — hedef çipine 12 birim, tahtaya 36 birim pay, **çakışma yok**.

---

# 10. Atlas kapsamı ve `textMuted` (2d-3a eki)

## 10.1 Ekrandaki her karakter atlasta olmalı

Statik atlasta karşılığı olmayan bir karakter TMP'de sessizce **dinamik
fallback**'e düşer; ekranda kutu ya da başka bir fontun harfi çıkar. Nadir
görülen bir ekranda bu cihaz testinde fark edilmez.

**Tek toplama noktası:** `Assets/Editor/NexumTextSources.cs` — sözlük (iki dil,
tüm değerler), `ElementData` (ad, sembol, tarif, açıklama), `ChemistryFact`,
`ChemistryQuiz` (soru + şıklar), bölüm adları, `scientificHint`, sahnelerde ve
prefab'larda yazılı metinler. Zengin metin etiketleri ayıklanır; kontrol ve
sıfır genişlikli karakterler glif sayılmaz.

Atlas üreteci hedef kümeyi **taban + toplanan** olarak kurar, yani yeni bir
metin eklendiğinde atlas kendiliğinden kapsar.

**Test:** `AtlasCoversAllDisplayedTextTests` kümeyi her koşuda yeniden
hesaplar; atlasta olmayan tek karakter bulursa düşer. Literal alt simge ayrı
mesajla raporlanır — Oxanium'da `₅`–`₉` olmadığı için atlasa eklenerek
çözülemez, metin `<sub>` ile yazılmalıdır.

> Bu kuralın bulduğu ilk hata: beş bilgi kartı literal `₂`/`₃` kullanıyordu.
> Hiçbir atlasta (LiberationSans dahil) yoktu, yani duraklat kartında cihazda
> **kutu** çiziliyordu. Hepsi `<sub>`'a çevrildi.

**Atlas durumu:** 123 karakter, 1024×1024, tek doku, Static.
`′` (U+2032) ve `″` (U+2033) tabandan çıkarıldı — Oxanium TTF'inde yoklar,
bırakılsalardı atlas her koşuda "eklenemeyen glif" raporlar ve idempotans
bozulurdu.

## 10.2 `textMuted` rolü

| Rol | Değer | Kullanım |
|---|---|---|
| `textPrimary` | `#FFFFFF` | koyu zeminde birincil metin |
| `textSecondary` | `#ADB5BD` | koyu zeminde ikincil metin |
| **`textMuted`** | **`#515961`** | **açık zeminde sönük metin, pasif durum** |
| `textOnLight` | `#323232` | açık zeminde birincil metin |

`#515961` bir metin rengiydi ama palette karşılığı yoktu; en yakın token
`panelBackground` (bir **zemin** rengi) olduğu için geçici olarak
`textSecondary`'ye bağlanmıştı. Artık kendi rolü var.

**Ama o altı bileşen `textSecondary`'de bırakıldı** — ölçümle:

| Yüzey | `textMuted` #515961 | `textSecondary` #ADB5BD |
|---|---|---|
| eski `Nasiloyanir_Buton` (#A2E6F6, açık) | **5,15:1** ✓ | 1,50:1 ✗ |
| yeni `btn_secondary_normal` (#213B4A, koyu) | 1,65:1 ✗ | **5,66:1** ✓ |

Sprite geçişi yüzeyi açıktan koyuya çevirdi; `textMuted`'a bağlamak kontrastı
**1,65:1**'e düşürür, yani metni okunmaz yapardı. Kural açık zeminde
`#515961` kullanan yeni bir metin çıkarsa devreye girer.

---

# 11. 3c sapmaları (son görsel tur)

## 11.1 Tek arka plan dokusu 4096'da

Doku import kuralı `maxTextureSize` için **en çok 2048** diyor.
`Assets/Art/Backgrounds/nexum_background.png` bunun dışında tutuldu:

| | değer |
|---|---|
| kaynak | 941×1672 (`Tools/ui-kit/source/nexum_background_source.png`) |
| üretilen | 2161×3840 (LANCZOS, oran sapması 0,000039) |
| en büyük kullanım | 1440×2560 (1440 genişlikte Envelope Parent) |
| kuralın istediği | 2560 × 1,5 = 3840 → **4096** |

Yani sapma kuralın **kendi formülünden** çıkıyor; 2048'e çekilseydi doku
1152×2048'e inerdi ve 1440 genişlikte yine büyütülürdü. Karşılığında
**altı ayrı arka plan dokusu** (`arkaplan`, `Registration_arkaplan`,
`Nasiloyanir_arkaplan1/2`, `level_selection_arkaplan`, `background_c_main`,
`background_c_level`, `background_c_register`) sahneden düştü.

## 11.2 İşleme katmanı görsele pişmez

Karartma, ölçü ızgarası, panel şeridi ve vinyet sahnede ayrı `Image`
katmanlarıdır (`BackgroundBuilder`), görselin içinde değil. Parametreler tek
yerde ve ölçümle belirlenir; alfası 0 olan katman **kapatılır**, boş kare
için draw call harcanmaz.

| Katman | Rol | Alfa |
|---|---|---|
| Darken | `cardBackground` | 0,00 (kapalı — ölçüm 11.3) |
| Grid | `primary` | 0,055 |
| PanelStrip | `panelBackground` | 0,16 |
| Vignette | `cardBackground` | 0,55 |

## 11.3 Ortalama parlaklık bandı

İstenen bant 35–40/255 idi. Kaynak görselin kendi ortalaması **21,5**;
yani bant *karartmayla* tutturulamaz, ancak düz bir açık örtüyle
**yükseltilerek** tutturulabilirdi — o da görselin derinliğini silerdi.
Ölçülen değerler PR'da; karartma alfası bu yüzden 0'da bırakıldı.

---

# 12. İlerleme: XP, rütbe ve rozet (Faz 2 / Adım 2.1)

## 12.1 Rütbe adlarının envanteri ve çelişkiler

Projede rütbe/unvan geçen **her** metin tarandı (kod, sözlük, sahneler,
belgeler). Bulunanlar:

| nerede | metin | ne işe yarıyordu |
|---|---|---|
| `CodeStrings.ProfileDefaultName` / `profile.default_name` | "Baş Kimyager" | **oyuncu adı yoksa gösterilen VARSAYILAN AD** — rütbe değil |
| `hint.exam_mode`, `hint.limit_reached` | "…güvenmelisin **Baş Kimyager**!" | asistanın oyuncuya hitabı — rütbe değil |
| `mainmenu.herocard.profileunvantext` | "Baş Kimyager Adayı" (yeşil renk etiketiyle) | ana menüde SABİT yazılı unvan; hiçbir veriye bağlı değil |
| plan (2.1 brifi) | Çırak → Stajyer Kimyager → Laborant → Araştırmacı → Kimyager → Baş Kimyager → Nobel Adayı | yedi basamaklı rütbe merdiveni |
| mockup'lar | "Stajyer", "Doçent" | tasarım görselleri |

**Üç çelişki ve çözümleri — hepsi ONAYLANDI (25 Kasım 2026):**

1. **"Baş Kimyager" hem varsayılan oyuncu adı hem 6. rütbe.** Oyuncu adını
   boş bırakan biri, daha ilk gün ekranda "Baş Kimyager" yazarken rütbesi
   "Çırak" oluyordu. *Karar:* rütbe merdiveninde **"Baş Kimyager" KALIR**
   (planın sırası); çakışmayı **varsayılan oyuncu adı** çözecek.
   **AÇIK MADDE (2.3):** `CodeStrings.ProfileDefaultName` hâlâ
   "Baş Kimyager" ve cihaz görüntüsünde şeritte rütbenin hemen üstünde
   duruyor (`docs/device-shots/ana-menu_1080x1920.png`). Varsayılan ad
   kayıt ekranının işi; profil paneli 2.3'te yeniden yapılırken
   değişecek. **Rütbe tarafı bu maddeyi beklemiyor.**
2. **"Doçent" yalnızca mockup'ta var.** Akademik bir unvan; merdivenin
   geri kalanı laboratuvar kariyeri (çırak → laborant → araştırmacı →
   kimyager). *Karar:* merdivene **alınmadı**.
3. **"Stajyer Kimyager" mi "Stajyer" mi?** Plan uzun hâli, mockup kısa
   hâli yazıyor. Ölçüm karar verdi: profil şeridindeki rütbe kutusu 300
   birim, 30 punto; "Stajyer Kimyager" %99 dolduruyor (%85 kuralının
   üstü), "Stajyer" %53. *Karar:* **"Stajyer"**.

**Tek tablo artık tek yerde:** `ProgressionTable.Ranks` sırayı ve eşiği,
`CodeStrings.Rank0..Rank6` metni tutuyor. Başka hiçbir yerde rütbe adı
yazılı değil.

## 12.2 Rütbe tablosu — ONAYLANDI (25 Kasım 2026)

Eşikler uydurulmadı: `Tools/sim_xp.py` kazanılan puanı ölçtü,
`RankTableTests` tabloyu o ölçümle doğruluyor.

> **Bu tablo artık bir KARAR, öneri değil.** Bir ad ya da eşik
> değişecekse: `ProgressionTable` / `CodeStrings` düzenlenir,
> `Tools/sim_xp.py` yeniden koşturulur, aşağıdaki tablo güncellenir ve
> `RankTableTests` yeşil kalmalıdır (aralıkların büyümesi ve ilk
> atlamanın ilk oturumda gelmesi testle zorunlu).

| # | rütbe | eşik (XP) | aralık | bugün ulaşılır mı | tahmini ulaşma |
|---|---|---|---|---|---|
| 1 | Çırak | 0 | — | başlangıç | — |
| 2 | Stajyer | 150 | +150 | evet | **ilk oturum** (L1 + L2) |
| 3 | Laborant | 400 | +250 | evet | L1–L3 + ~8 tarif (~15 dk) |
| 4 | Araştırmacı | 800 | +400 | evet | L1–L4 + ~15 tarif + birkaç soru (~30–40 dk) |
| 5 | Kimyager | 1400 | +600 | evet | 7 bölüm + 21 tarif + ~20 soru (birkaç oturum) |
| 6 | Baş Kimyager | 2400 | +1000 | **hayır** | Faz 3 (günlük bulmaca) sonrası |
| 7 | Nobel Adayı | 4000 | +1600 | **hayır** | Faz 3–5 içerikleri sonrası |

**Ölçülen değerler** (`RankTableTests`, bugünkü içerikle;
3 Aralık 2026 denge turundan sonra yeniden ölçüldü):

- ilk oturum: L1 sonu **131 XP** (hâlâ Çırak), L2 sonu **231 XP** → Stajyer
- bugünkü tavan: bölüm 691 + tarif 630 + quiz 432 = **1753 XP** → **5/7**
  (eski ölçümde 1739; bölüm payı 677 → 691 çıktı çünkü kolaylaşan
  L4–L7'de kazanan oyunun puanı arttı)
- bu tavan **yıldız XP'sini SAYMIYOR** (2.2'de eklendi, `RankTableTests`
  tavan hesabına girmedi): 21 yıldız × 20 = +420 ile tavan ~2176 olur,
  **rütbe yine 5/7** (Baş Kimyager eşiği 2400)
- aralıklar: 150 / 250 / 400 / 600 / 1000 / 1600 (oran ≈ 1,6; her aralık
  bir öncekinden büyük — test bunu zorunlu kılıyor)

**Eşikler DEĞİŞMEDİ, süreler kısaldı.** Denge turu L4–L7'yi
kolaylaştırdı (bot ölçümünde kazanma **%3–%37 → %27–%84**), yani aynı
XP daha az denemeyle geliyor. **Tavan bundan etkilenmiyor**: bölüm
XP'si "en iyi sonuç defteri" (`levelXpGranted`), yani bölümü daha sık
bitirmek XP vermiyor — yalnızca daha İYİ bitirmek farkı veriyor.

**Tahmini süreler tahmindir**, ölçüm değil: oyuncu hızına ve L4–L7
kazanma oranına bağlı (bot ölçümünde %27–%84). Kesin olan, XP'nin
nereden geldiği ve tavanın nerede olduğu.

## 12.3 XP miktarları

| kaynak | XP | bugünkü tavan | durum |
|---|---|---|---|
| bölüm ilk tamamlama | 60 | 7 × 60 = 420 | açık |
| kazanılan puan payı | `kazanılan / 5` | ≈ 257 | açık |
| yeni tarif keşfi | 30 | 21 × 30 = 630 | açık |
| quiz ilk doğru cevabı | 12 | 36 × 12 = 432 | açık |
| bölüm yıldızı | 20 | — | **kapalı** (2.2) |
| günlük bulmaca | 40 | — | **kapalı** (Faz 3) |
| ansiklopedi kartı | 10 | — | **kapalı** (Faz 4) |

Kapalı kaynaklar `XpSources` bayrak tablosunda; miktarları TANIMLI ama
`ProgressionService` onlardan XP vermiyor (`ProgressionTests` ölçüyor).

**Quiz XP'si en büyük kaynak değil, bilerek:** quiz yalnızca oyun sonu
ekranındaki ikinci şans akışından açılıyor, yani XP'sini almak için
KAYBETMEK gerekiyor. Tarif keşfi (630) quizden (432) önde tutuldu.

## 12.4 Rozetler — ONAYLANDI (25 Kasım 2026)

Görseller: `docs/ui-kit/badges.png`. Çerçeve kitteki madalya çerçevesi
(`badge_frame_normal`, 9-slice), glif simge ailesinden
(`Tools/generate_icons_family.py`). Yeni görsel dili açılmadı.

| rozet | glif | koşul | durum |
|---|---|---|---|
| İlk Sentez | erlenmayer | ilk birleşme | **açık** |
| Tüm Tepkimeler | defter | 21 / 21 tarif keşfi | **açık** |
| Kazasız Bölüm | kalkan | oyun sonu ekranı görülmeden bitirilen bölüm | **açık** |
| Üç Yıldızlı Bölüm | yıldız | — | kapalı (2.2) |
| 7 / 30 / 100 Gün Seri | alev | — | kapalı (Faz 3) |
| Günlük Bulmaca x10 | takvim | — | kapalı (Faz 3) |
| Ansiklopedi Kurdu | defter | — | kapalı (Faz 4) |

Kapalı rozetler **tanımlı ama kazanılamaz**: `Badges.TryEarn` onları
reddediyor ve hata logluyor (`BadgeTests` ölçüyor). Rozet **XP vermez** —
ikinci bir XP musluğu açılmadı.

**Glifler onaylandı ama `Assets`'e ALINMADI** — bu bir eksik değil,
karar: 2.1'de rozeti gösteren hiçbir ekran yok (rozet duvarı profil
panelinin işi, 2.3), kullanılmayan sprite build'e girmemeli. Onaylanan
görseller `Tools/ui-kit/badges/` altında duruyor (12 dosya: altı glif ×
kazanılmış/kilitli), yani üreteci tekrar koşturmak gerekmeyecek.

**2.3'ün yapacağı iş, hatırlanmaya bırakılmadı:**
1. `NexumKitImport` listesine `Tools/ui-kit/badges/*_384.png` eklenir →
   `Assets/Art/Icons/Badges/`. Import kuralı: rozet 160 birimde çiziliyor,
   1440 genişlikte 213 piksel, ×1,5 = 320 → `maxTextureSize` 512; kaynak
   384 olduğu için ayar kaynağı kısıtlamıyor (validator uyarmaz).
2. Yeni sprite'lar `NexumAtlasBuilder` listesine de girer (rozet duvarı
   aynı anda birden çok rozet gösteriyor; atlas draw call kazandırır).
3. Çerçeve zaten içeride: `badge_frame_normal` 1.x'te alınmıştı.

**Rozetler bugün SESSİZCE kazanılıyor.** Üç açık rozet gerçekten
veriliyor ve `SaveData.badges`'e yazılıyor; oyuncu henüz görmüyor. Bu
bilinçli: veri ilk günden doğru biriktiği için 2.3'teki duvar gerçek
geçmişi gösterecek, geriye dönük uydurma gerekmeyecek. ("Kazasız Bölüm"
geriye dönük verilemiyor — hangi bölümün kazasız bitirildiği 2.1
öncesinde kaydedilmedi.)

## 12.5 Kutlama ölçülü

Oyuncu daha önce katalizörün tam ekran yeşil parlamasından rahatsız
olmuştu. Rütbe kutlamasında:

- zemin **sabit alfalı düz perde** (`palette.scrim`, alfa 0,72) — tam
  ekran parlama, hale ya da nabız YOK,
- tek hareket kartın **bir seferlik** ölçek tween'i, süresi temadan
  (`motion.durationMedium` = 0,30 sn) — döngü yok,
- kendiliğinden kapanma yok: **dokununca** kapanır (perdenin kendisi
  butondur; karttaki hiçbir grafik raycast yakalamaz),
- **oyunun ortasında açılmaz**: yalnızca sonuç kartının ölçek tween'i
  bitince ve ana menüde geriye dönük hesabın ardından
  (`ProgressionWiringTests.OynanisSirasinda_KutlamaAcilmiyor`),
- **bir kez** gösterilir (`rankCelebrated`).

`scrim` palete yeni eklenen roldür (`NexumTheme` + `NexumPalette`,
`PaletteTests` ikisini bağlıyor): perdenin tonu kurucuya hex olarak
yazılmıyor.

## 12.6 Sonuç kartı 1500 → 1600

1.6'da **yalnızca yıldız satırının** yeri ayrılmıştı; XP satırının yeri
ayrılmamıştı ve kartın dikey ritminde 56 birimlik boş bant yoktu
(bantlar arası en büyük açıklık 18 birim). Üç seçenek ölçüldü:

| seçenek | sonuç |
|---|---|
| tepkime kutusunu kısmak | 4 satır 173 birim istiyor; kutu 260 → 206'ya inerdi, %85 sınırına dayanırdı |
| sayı kutularını üçe çıkarmak | "KAZANILAN PUAN" etiketi 260 birimlik kutuya sığmıyor |
| **kartı büyütmek** | **seçildi** — üst yarı hiç değişmiyor, buton satırları 60 birim aşağı kayıyor |

Güvenli alan payı: kart ±800, tasarım yüksekliği en az 1920 (±960) →
her kenarda 160 birim (önceki kartta 210). Dört canvas boyutunda ölçüldü,
taşma yok (`ProgressionFitTests`).

---

# 13. Üç yıldız (Faz 2 / Adım 2.2)

## 13.1 Kurallar

| yıldız | koşul |
|---|---|
| ★1 | bölümü tamamla |
| ★2 | hamle sınırının altında tamamla (sınır DAHİL) |
| ★3 | ipucu kullanmadan VE **ücretli** Joker kullanmadan tamamla |

**Yıldızlar BAĞIMSIZ, sayı değil BİT MASKESİ.** ★2'yi kaçırıp ★3'ü almak
mümkün ve ekranda ortadaki yuva boş, sağdaki dolu görünür. Sayı
tutulsaydı bu durum "2 yıldız" diye kaydedilir, hangi ikisi olduğu
kaybolur ve yanlış yuva dolardı.

Üç karar ve gerekçeleri:

- **Katalizörün BEDAVA Joker hakkı ★3'ü BOZMAZ.** Katalizör bir ödül
  olarak tasarlandı (5 sentezde bir bedava parçalama); ★3'ü bozsaydı
  ödül cezaya dönerdi ve oyuncu kendi kazandığı hakkı kullanmaktan
  kaçınırdı. Yalnızca **ücretli** Joker bozar.
- **Geri alma ★3'ü bozmaz.** Hamle sayısı geri almayla birlikte geri
  gidiyor (`LevelRun.Moves` anlık görüntüye giriyor), yardım bayrakları
  ise geri ALINMIYOR — ipucunu gerçekten gördün (`discoveredRecipes` ve
  `AccidentHappened` ile aynı istisna).
- **Serbest modda yıldız YOK.** Ölçüldü, varsayılmadı: serbest modda
  `GridManager.CheckWinCondition` hemen dönüyor, yani bölüm hedefi de
  kazanma ekranı da yok; üstelik ipucu bedava ve sınırsız, kaybetme
  durumu da yok (`ShowGameOver` matrisi yeniden karıyor). Yıldız orada
  bir başarıyı ölçmezdi. Kural ayrıca çağrıda açıkça duruyor
  (`starsAllowed`), sessiz bir varsayıma bırakılmadı.

## 13.2 Modların bölüm tamamlamayla etkileşimi (ölçüm)

| | Normal (0) | Sınav (1) | Serbest (2) |
|---|---|---|---|
| bölüm hedefi + kazanma ekranı | var | var | **yok** |
| kaybetme (oyun sonu ekranı) | var | var | **yok** (matris yeniden karılır) |
| ipucu | bedelli, en fazla 3 | **engelli** | bedava, sınırsız |
| entropi ceza taşı | var | var | yok |
| sentez puanı | ×1 | **×2** | ×1 |
| **yıldız** | **verilir** | **verilir** | **verilmez** |

Kaynak satırları: `GridManager.CheckWinCondition` (serbest modda erken
dönüş), `RequestHint` (sınav modunda engel), `ActivateHint` (serbest
modda bedel yok), `UIManager.ShowGameOver` (serbest modda yeniden
karma), birleşme puanı (sınav modunda ×2).

> **Sınav modunda ★3 daha KOLAY:** ipucu zaten alınamadığı için ★3'ün
> iki ölçütünden biri bedava geliyor, geriye yalnızca "ücretli Joker
> kullanma" kalıyor. Karşılığında oyuncu ipucu desteğinden tamamen
> vazgeçiyor ve puan ×2 alıyor. **Bu bir gözlem; zorluğa dokunulmadı.**

## 13.3 Hamle sınırları — ONAYLANDI (8 Aralık 2026)

> **Tablo 8 Aralık 2026'da ONAYLANDI:** 8 · 11 · 16 · 37 · 30 · 38 · 43
> (3 Aralık 2026 kalibrasyonu). 25 Kasım 2026'da onaylanan tablo
> (8 · 11 · 15 · 33 · 29 · 28 · 37) **geçersiz kaldı**: denge turu
> L4–L7'yi kolaylaştırdı ve ölçüm hatası düzeltildi (bot artık
> katalizörün bedava Joker hakkını kullanıyor, bkz.
> `docs/BALANCE_ANALYSIS.md` 6.1). İkisi birlikte kazanan oyunların
> hamle dağılımını değiştirdi, yani eski sınırlar başka bir oyunu
> ölçüyordu.
> Bir sınır değişecekse: `StarRules.MoveLimits` düzenlenir,
> `Tools/sim_stars.py` yeniden koşturulur, aşağıdaki iki tablo
> güncellenir ve `StarTests` yeşil kalmalıdır (sınır tablosunun bölüm
> sayısı kadar ve pozitif olması testle zorunlu). Yükseltmeler
> geldiğinde kalibrasyonun bozulmaması `docs/ECONOMY_PROPOSAL.md`
> §3.1'de şart olarak duruyor.

Oyunda rastgele doğma var, yani tek bir "optimal hamle sayısı" yok.
Sınır tek koşudan değil **dağılımdan** türetildi: `Tools/sim_stars.py`,
bölüm başına **2000 tohum**, derinlik-2 **referans bot**, yükseltmesiz
zemin. Yöntem 25 Kasım ölçümüyle aynı; değişen yalnızca bot (bedava
Joker) ve bölüm ağırlıkları.

| bölüm | kazanma | kazanan örneklem | medyan | %75 | %90 | **SINIR** | ★2 oranı (kazananlarda) | ★2 (tüm denemeler) | ★3 oranı |
|---|---|---|---|---|---|---|---|---|---|
| L1 | 100% | 2000 | 5 | 8 | 12 | **8** | 77% | 77% | 100% |
| L2 | 100% | 1997 | 7 | 11 | 16 | **11** | 77% | 77% | 100% |
| L3 | 99% | 1987 | 8 | 16 | 24 | **16** | 77% | 76% | 99% |
| L4 | 84% | 1681 | 28 | 37 | 47 | **37** | 76% | 64% | 84% |
| L5 | 71% | 1426 | 22 | 30 | 36 | **30** | 78% | 56% | 71% |
| L6 | 63% | 1260 | 27 | 38 | 48 | **38** | 75% | 47% | 63% |
| L7 | 27% | 548 | 34 | 43 | 51 | **43** | 76% | 21% | 27% |

**Eskiye göre ne değişti:**

| bölüm | 25 Kasım | **3 Aralık** | fark | neden |
|---|---|---|---|---|
| L1 | 8 | 8 | 0 | — |
| L2 | 11 | 11 | 0 | — |
| L3 | 15 | **16** | +1 | havuzu DEĞİŞMEDİ; fark yalnızca referans bottan (L3'te oyun başına ~0,1 bedava Joker) |
| L4 | 33 | **37** | +4 | f=0,25 ile kazanma %25 → %84; örneklem 507 → 1681, artık yavaş kazanışlar da dağılımda |
| L5 | 29 | **30** | +1 | f=0,35, kazanma %26 → %71 |
| L6 | 28 | **38** | +10 | f=0,50, kazanma %16 → %63; eski örneklem (343) şanslı hızlı oyunlara yatkındı |
| L7 | 37 | **43** | +6 | f=0, kazanma %3 → %27; örneklem 60 → 548 |

En büyük sapma L6 ve nedeni örneklem yanlılığı: %16 kazanma oranında
dağılıma yalnızca **şanslı ve hızlı** oyunlar giriyordu (343 örnek,
medyan 20). %63'te yavaş kazanışlar da sayılıyor (1260 örnek, medyan
27). Yani eski 28 "L6'yı kazananların çoğu" değil "L6'yı şansla
kazananların çoğu" demekti.

**Kabul şartı karşılandı:** her bölümde ★2 ve ★3 oranı sıfırın
üstünde, yani ikisi de ulaşılabilir. Örneklem her bölümde 548+
kazanan oyun (önceki ölçümde en küçüğü 60'tı); küçük örneklem uyarısı
yok.

**Neden %75 ve neden yuvarlanmadı.** %75, "yetkin bir oyuncunun dört
koşusundan üçü" demek: ★2 bir ödül olacak kadar zor, erişilemez olacak
kadar değil. Alternatifler ölçüldü:

| bölüm | medyan | medyan×1,3 | **%75** | %90 |
|---|---|---|---|---|
| L1 | 5 | 6 | **8** | 12 |
| L2 | 7 | 9 | **11** | 16 |
| L3 | 8 | 10 | **16** | 24 |
| L4 | 28 | 36 | **37** | 47 |
| L5 | 22 | 29 | **30** | 36 |
| L6 | 27 | 35 | **38** | 48 |
| L7 | 34 | 44 | **43** | 51 |

Medyan×1,3 artık %75'in biraz altında kalıyor (L4 36 < 37, L6 35 < 38,
L7 44 > 43) — yani iki ölçüt yakınsadı ve seçim L1–L3 dışında pratik
olarak fark etmiyor. %90 ise hâlâ ★2'yi "bitirdiysen aldın"a
çevirirdi (L4'te 47, medyanın 1,7 katı). Beşin katlarına
**yuvarlanmadı**: L2'yi 11'den 15'e çıkarmak sınırı %90'ın üstüne
taşıyıp ikinci yıldızı anlamsızlaştırıyor.

**Botun gücü sınırı neredeyse hiç değiştirmiyor** (500 tohum, aynı
tohum kümesi):

| bölüm | d1 %75 | d2 %75 | fark |
|---|---|---|---|
| L1 | 8 | 8 | 0 |
| L2 | 11 | 11 | 0 |
| L3 | 18 | 16 | −2 |
| L4 | 37 | 37 | 0 |
| L5 | 31 | 30 | −1 |
| L6 | 37 | 39 | +2 |
| L7 | 45 | 44 | −1 |

Fark ±2; sınır çözücü gücüne duyarsız, derinlik-2 yeterli bir temel.

**Kalibrasyon YÜKSELTMESİZ zeminde yapıldı.** Araştırma Puanı
yükseltmeleri (`docs/ECONOMY_PROPOSAL.md`) bölümleri kolaylaştıracak;
sınırlar onlar yokken ölçüldü ve uygulama turunun bunu bozmaması
gerekiyor (aynı belgenin §3'üne şart olarak yazıldı).

**Botun sınırı, gizlenmiyor:** referans bot katalizörün **bedava**
Joker hakkını kullanır (★3'ü bozmaz), ama ipucu, **ücretli** Joker ve
geri alma KULLANMAZ. ★3'ün koşulu zaten "yardımsız bitirme" olduğu
için botun kazandığı her oyun ★3'ü de alır — yani **★3 oranı =
kazanma oranı**. Bu kuralın tanımı, ölçümün kusuru değil. Buna karşılık
gerçek oyuncu ipucu ve geri almayla L4–L7'de bottan daha sık
kazanacak; ★3 ise tam da o yardımları kullanmamayı istediği için zor
kalacak.

**Kazanılmış yıldızlar silinmiyor.** Sınır değişse bile kayıttaki
maske olduğu gibi kalır: `StarService.Record` maskeyi OR ile biriktirir
ve hiçbir yol bit **düşürmez**. Sınırın yükselmesi eski bir ★2'yi
geçersiz kılmaz, düşmesi de geri almaz; yalnızca bundan sonraki
oynanışlar yeni sınıra göre değerlendirilir. Ölçüm:
`StarTests.SinirDegisse_KazanilmisYildizDusmez`.

## 13.4 Kayıt

Bölüm başına iki şey: kazanılmış yıldızların **maskesi**
(`levelStars`, OR ile birikir) ve **en iyi hamle sayısı**
(`levelBestMoves`, MIN ile iyileşir). Kötü bir oynanış iyi sonucun
üstüne yazamaz.

**Çiftlik koruması maskeden bedava geliyor:** XP yalnızca YENİ bitler
için ödenir (`yeni & ~eski`), yani aynı ★2'yi tekrar almak 0 XP. Bölüm
XP'sindeki "en iyi sonuç defteri" ile aynı desen; ikinci bir sayaç
yazılmadı.

**Geriye dönük hesap yalnızca ★1 verir.** "Bölümü tamamla" kaydedilmiş
gerçek veridir (`maxLevelUnlocked`); ★2 hamle sayısı, ★3 yardım
geçmişi ister ve ikisi de 2.2 öncesinde hiç kaydedilmedi. Son bölüm
muhafazakâr sayılmaz — bitirmek de yalnızca açmak da aynı değeri
bırakıyor (XP'nin geriye dönük hesabıyla aynı kural).

## 13.5 L4–L7 denge gözlemi → KAPANDI (3 Aralık 2026)

> **Bu gözlem ele alındı.** Teşhis, seçenekler ve uygulama:
> `docs/BALANCE_ANALYSIS.md` (1–5 analiz, **6 uygulama**). Zincir dışı
> doğma ağırlıkları L4 f=0,25 · L5 f=0,35 · L6 f=0,50 · L7 f=0 ile
> zayıflatıldı; kazanma oranları %25/%26/%16/%3 → **%84/%70/%64/%27**.
> Aşağıdaki dört madde o turun GİRDİSİYDİ; tarih kaydı olarak duruyor.
> Dikkat: aşağıdaki oranlar katalizörün bedava Joker hakkını saymayan
> eski botla ölçüldü (bkz. BALANCE_ANALYSIS 6.1).

Yıldız kalibrasyonu yan ürün olarak zorluk verisi üretti. **O turda
hiçbir denge değeri değiştirilmedi**; aşağısı denge turu için veriydi.

1. **L3 ile L4 arasında uçurum var.** Kazanma oranı %98'den %25'e
   düşüyor — tek adımda 73 puan. Medyan hamle de 8'den 27'ye çıkıyor.
   Oyunun zorluk eğrisi kademeli değil, basamaklı.
2. **L7 diğer zor bölümlerden de ayrışıyor** (%3; L4 %25, L5 %28,
   L6 %17).
3. **L7'de daha iyi oynamak işe yaramıyor.** Derinlik-1'den
   derinlik-2'ye geçince L4 %20→%24, L5 %22→%27, L6 %13→%18
   iyileşiyor ama L7 %2→%2 sabit. Diğer bölümler BECERİ ile açılıyor,
   L7 açılmıyor — bu, L7'nin doğma şansıyla kapalı olduğuna işaret
   ediyor (iki hedefi var: H₂CO₃ + CaCO₃, ve ikisi de derin zincirler).
4. 13. turun ölçümü duruyor ve bu veriyle uyumlu: Na ağırlığını yarıya
   indirmek L4'ü %13→%30, L6'yı %11→%20 çıkarıyordu.

Denge turu bu sırayı izledi: L3→L4 geçişi ve L7 birlikte ele alındı,
L7'nin **hedef sayısına dokunulmadı** (yalnızca spawn havuzu). Ölçüm
araçları: `python Tools/sim_balance.py hepsi` ve
`python Tools/sim_stars.py 2000 2`.

# 14. Profil paneli — ilerleme merkezi (Faz 2 / 2.3)

## 14.1 Rütbe → çerçeve malzemesi — ONAYLANDI (7 Aralık 2026)

Kimlik kartındaki avatarın arkasına rütbeye göre değişen bir metal
çerçeve kondu. Yedi rütbe, dört malzeme:

| Rütbe | Eşik | Malzeme |
|---|---|---|
| Çırak | 0 | bronz |
| Stajyer | 150 | bronz |
| Laborant | 400 | gümüş |
| Araştırmacı | 800 | gümüş |
| Kimyager | 1400 | altın |
| Baş Kimyager | 2400 | altın |
| Nobel Adayı | 4000 | altın+ |

**Neden 2/2/2/1 ve neden 3/3/1 değil.** Bugünkü içeriğin tamamını
bitiren oyuncu 5. rütbede (Kimyager) kalıyor — `RankTableTests`'in
tavan ölçümü. 3/3/1 bölüşümde altın 7. rütbeye düşerdi ve **hiçbir
oyuncu altın çerçeveyi göremezdi**: malzeme merdiveni oyuncuya
göstermediği bir ödülü vaat ederdi. 2/2/2/1 ile tavan tam altına
denk geliyor, Nobel Adayı'nın ayrı vurgusu (altın+) ise Faz 3–5
içeriğinin açacağı yer olarak duruyor.

**Nobel Adayı'nın ayrı vurgusu** aynı altın ailesinin parlak
varyantı (`metal_frame_gold_plus`), yeni bir renk dili değil. Dört
malzeme de kit üretecinden geliyor (`Tools/generate_ui_kit.py` →
`MATERIALS`), 200×200 9-dilim.

**Kanıt sayfası bir hatayı yakaladı.** `gold_plus` kitin `selected`
durumundan geliyordu ve o durum kenarı camgöbeğine %45 karıştırıyor:
altın soluk sarı-yeşile dönüyordu ve **en üst rütbenin çerçevesi bir
altındakinden daha sönük** okunuyordu — ödül cezaya dönüyordu.
Düzeltme kit üretecinde ve yalnızca MALZEME rollerinde (`bronze` /
`silver` / `gold`; bu roller yalnızca `MATERIALS` tarafından
kullanılıyor, başka sprite etkilenmiyor): **üstünlük ton
değiştirerek değil, aynı tonu daha çok ışıklandırarak** anlatılıyor —
kenar %14 beyazlatılır, dış parıltı iki katına çıkar.

Merdiven göz kararı değil, ölçülüyor: `Tools/render_rank_proof.py`
kenar şeridinin luminansını okur ve artmıyorsa **hata verir**.

| Malzeme | Kenar luminansı (0–255) |
|---|---|
| bronz | 153,1 |
| gümüş | 161,4 |
| altın | 170,7 |
| altın+ | 177,8 |

Sayfanın kendisi `docs/ui-kit/rank_frames.png`. Adlar, eşikler ve
malzemeler `ProgressionTable.Ranks` + `tr.json` içinden **okunuyor**;
sayfada elle yazılmış tablo yok, eksik anahtar hata verir. Çerçeve
avatarın ALTINA çizilir — oyundaki katman sırası bu
(`ProfileBuilder.AvatarinArkasina`); ters çizildiğinde sayfa boş
kareler gösterdi.

Ölçüm: `RankTableTests.MalzemeMerdiveni_SiraliVeAltinaUlasilir`
(malzeme adları tanımlı, sıra geri gitmiyor, altın+ yalnızca son
rütbede, bugünkü tavan altına ulaşıyor).

**Değişirse:** eşleme `ProgressionTable.Ranks` içinde tek yerde;
sprite karşılığı `RankDisplay.MalzemeSprite`'ta. Tanınmayan malzeme
adı sessizce geçmez, hata loglanır.

## 14.2 Rütbe TEK KAYNAK: `RankDisplay`

Rütbe üç ekranda görünüyor: ana menü şeridi, kimlik kartı, rütbe
atlama kutlaması. Üçü de `RankDisplay.Apply(Slots)` çağırıyor; hangi
alanları doldurduklarını söylemekten başka bir şey yapmıyorlar.

Kopyalamak en kolay yoldu ve **sessiz ayrışma** üretirdi: üç ekran
aynı anda görünmüyor, yani sapmayı oynarken görmek mümkün değil.

Kesin XP sayısı (`1736 / 2400 XP`) yalnızca kimlik kartında: şeritteki
kutu 190 birim ve orada aynı metin %85 kuralını aşıyor (2.1 ölçümü).
Fark tek bir alanın bağlı olup olmaması; ikinci bir kod yolu yok.

Ölçüm `RankSingleSourceTests`, iki yarım:
- yedi eşiğin her birinde ve eşiklerin bir altında şerit ile kart
  **aynı metni ve aynı doluluğu** gösteriyor;
- `ProgressionService.RankNameKey` / `RankProgress01` / `RankMaterial`
  özelliklerini okuyan dosya sayısı **BİR**. Kaynak taraması, çünkü
  soru çalışma zamanı değeri değil kodun şekli.

## 14.3 Kimlik kartındaki iki yalan satırı

Kart iki sabit metin taşıyordu:

- `ProfileUnvanText` = "Baş Kimyager Adayı" (hiçbir veriye bağlı değil,
  üstelik literal `<color=#2ECC71>` ile),
- `ProfileMentorText` = "Mentor: Marie Curie" (hangi mentor seçilirse
  seçilsin aynı ad).

İkisi de yeni satır açmak yerine **gerçek kayda bağlandı**. Sözlük
bağları kalktı (`UIBuilder.RemoveComponent`): anahtarı boşaltmak
yetmezdi, `NexumValidation` boş anahtarı FAIL sayıyor ve haklı — boş
anahtar "bu etiket çevrilmeyi bekliyor" demek.

Mentor satırının kutusu 441 → **700 birim**: gerçek adların en uzunu
("Mentor: Rosalind Franklin") 36 puntoda 441'e sığmıyordu, iki satıra
kırılıyordu (ölçülen doluluk dikey %162 / yatay %111). 700'de %70.

## 14.4 Renkler ÖLÇÜLDÜ, seçilmedi

Kimlik kartı ve istatistik kartları **açık** yüzeyler; paneller koyu.
Aynı rolü her ikisinde kullanmak okunmaz metin üretiyor:

| Yüzey | Ölçülen | Seçilen rol | Kontrast |
|---|---|---|---|
| Kimlik kartı (rütbe satırı) | açık | `textOnLight` | 11,65 |
| Kimlik kartı (mentor satırı) | açık | `textMuted` | 6,64 |
| Kimlik kartı (XP sayısı) | açık mavi | `textOnLight` | 7,70 |
| İstatistik kartı alt yuvası | açık mavi | `textOnLight` | 8,07 |
| "Mentoru Değiştir" butonu | koyu | `textPrimary` | 11,74 |

Sınır `PixelProbe.MinContrast` = 4,5. Kartta `primaryBright` 1,42,
`textSecondary` 1,31 veriyor — ikisi de okunmaz; şeritte doğru olan rol
kartta yanlış.

Aynı sebeple istatistik halkasının dolu parçası `primaryBright` değil
`cardBackground`: açık mavi yuvada açık mavi halka görünmüyor. Halkanın
arkasına beyaz bir **iz** kondu; izsiz radyal dolgu "yarım çember" gibi
okunuyor, ilerleme gibi değil.

## 14.5 Halka yalnızca PAYDASI OLANA

Dört istatistik kartından ikisinin paydası var: "açılan bölüm" (bölüm
sayısı) ve "quiz başarısı" (denenen soru). "Toplam sentez" ve
"laboratuvar kazası" birer sayaç; uydurulmuş bir hedefe ("100 sentez")
halka takmak oyuncuya var olmayan bir hedef gösterirdi. O iki kart
halkasız.

Payda 0 iken halka boş ve ortada tire duruyor — hiç quiz çözmemiş
oyuncuda "%0" yanıltıcı olurdu.

Halkanın yeri uydurulmadı: kart görselinin altında **boş bir yuva** var
(600 birimlik kartta y = −215…−270). Halka 56 birim, oran metni sağında.

## 14.6 Rozet duvarı: üç görünürlük hâli

```
özelliği HENÜZ OLMAYAN rozet   -> TAMAMEN GİZLİ
kazanılabilir ama kazanılmamış -> SİLUET (dokununca nasıl kazanılacağı)
kazanılmış                     -> tam parlaklıkta
```

Birincisi hub'ın kuralı: kilitli kutu "ne zaman açılacak" sorusunu
doğurur ve cevabı yok. Bugün dört rozet görünüyor (ilk sentez, tüm
tepkimeler, kazasız bölüm, üç yıldızlı bölüm), beşi gizli (üç seri
kademesi, günlük bulmaca, ansiklopedi).

"Kazanılabilir mi" sorusunun cevabı tek yerde: `Badges.Badge.available`.
Faz 3 gün serisini bitirdiğinde o bayrak açılır, rozet kendiliğinden
görünür ve **duvarın boyu kendiliğinden büyür** (bölüm yüksekliği
görünür rozet sayısından hesaplanıyor, sabit yazılmıyor).

**Siluete dokununca "kilitli" yazmıyor, NASIL kazanılacağı yazıyor.**
Kazanılabilir yapılıp metni yazılmayan rozet sessizce geçmez, hata
loglanır.

Glif düzeltmeleri (STATUS 2.3 madde 2):
- "Tüm Tepkimeler" artık kendi tepkime glifini kullanıyor (A + B → C);
  2.1'de Ansiklopedi Kurdu ile aynı kitaptı.
- Seri rozetlerinin alevi damla değil Bunsen alevi (boru + bilezik +
  geniş taban).
- 7 / 30 / 100 gün kademeleri **bronz / gümüş / altın** çerçeveyle
  ayrışıyor; glif bilerek aynı.
- Glif çerçevenin %64'ü (2.1'de ~%15). Glifin kendi içindeki doluluk da
  ölçülerek %78'e çekildi, yani mürekkep madalyanın yarısını kaplıyor.
- Rozet adları sözlükten okunuyor; kanıt sayfası artık `tr.json`'dan
  besleniyor ve Türkçe harfleri doğru çiziyor (önce "Ilk", "Kazasiz",
  "Gunluk" basıyordu).

Ölçüm `BadgeWallTests`: yuva sayısı tabloyla aynı, boş durumda dört
siluet beş gizli, kazanılanda tam parlaklık, dokunma metni, **hiçbir iki
rozet aynı görünmüyor** (glif + çerçeve imzası), glif oranı.

## 14.7 Mentor seçici — kayıt ekranının IZGARASI değil, TABLOSU

"Mentoru Değiştir" artık çalışıyor: mentor ömür boyu sabit değil.

**Sapma ve gerekçe.** Brif "kayıt ekranının mentor seçicisini yeniden
kullan" diyordu. Kayıt ekranının `MentorGrid`'i `RegistrationPanel`'in
çocuğu ve o panelin akışına bağlı (seçim detay butonunu, uyarı satırını
ve kimlik kartı animasyonunu tetikliyor). Onu ana menüden açmak kayıt
akışını yeniden başlatır; paylaşılan bir panele çıkarmak ise ilk açılış
ekranının yeniden tasarımıdır.

Bu yüzden **ızgara ayrı kuruldu ama veri tek kaynak**: adlar ve
portreler `RegistrationManager.mentors` / `avatarSprites` tablosundan
okunuyor, kopyalanmış mentor listesi yok. Yuva sayısı da tablodan
geliyor; tabloya mentor eklenince seçici büyür (`MentorPickerTests`
sayıyı ölçüyor). Onay halkası kayıt ekranındakinin aynı görseli.

Panel `SafeAreaRoot`'un çocuğu (profil panelinin kardeşi): kaydırmanın
içinde olsaydı içerikle birlikte kayardı. Geri tuşu zincirine eklendi —
seçici açıkken geri önce onu kapatıyor, profili değil.

**Perdede buton YOK — ve bu ölçümle verilmiş bir karar.** "Dışarı
dokununca kapansın" doğal istek ama tam ekran bir `Selectable`,
ızgaradaki dokuz mentor yuvasının dokunma alanıyla **kesişiyor**;
"hiçbir iki `TouchArea` kesişemez" kuralı tam da bunun için var
(uGUI raycast'i ebeveyn rect'ine kırpılmaz). `TouchTargetTests` dokuz
kesişim bildirdi. Kuralı gevşetmek yerine buton kaldırıldı: perde
raycast'i yutmaya devam ediyor (arkadaki profile dokunulmuyor),
kapanış **"Vazgeç" ve geri tuşu** olmak üzere iki açık yolda.

**Seçili mentor adı `textPrimary`.** Perde üstündeki panel yüzeyi
#4D505B; `textSecondary` (#ADB5BD) orada **3,87:1** veriyor, sınır 4,5
(`ContrastTests`). Rol değişti, yeni renk açılmadı.

## 14.8 Bugün GİZLİ kurulan iki bölüm

- **Seri takvimi** (son 30 gün, Faz 3): `HubFeatures.Streak`. Boş durumu
  tasarlandı ("Seri henüz başlamadı") — bayrak açıldığı gün ekran "otuz
  gri kutu" değil, ne olduğunu söyleyen bir bölüm olur. Kayıtta gün
  serisi alanı YOK ve uydurulmuş bir geçmiş gösterilmiyor.
- **Laboratuvarım** (2.4): `HubFeatures.Lab`.

İkisi de düzende **yer kaplamıyor** (hub kuralı); ölçüm
`ProfileScrollTests.GizliBolumler_YukseklikEklemiyor`.

## 14.9 Gizli bir ızgara çocuğunun boyutu LAYOUT'A bırakılmaz

`GridLayoutGroup` yalnızca **aktif** çocuğu sürer. Rozet duvarında beş
rozet gizli (özellikleri henüz yok) ve onların rect'i hiç sürülmediği
için serileşmiş **100×100** varsayılanında kalıyordu; dokunma hedefi
ölçümü onları 144'ün altında buldu (`TouchTargetTests`, Badge4–Badge8).

Kural: **ızgara çocuğunun hücre boyutu kurucuda açıkça yazılır.** Aktif
yuvada layout aynı değeri yazdığı için bir şey değişmez; gizli yuvada
değer doğru kalır. Gizli obje dokunulamaz olduğu için bu bir hata
değil, ama ölçümün "100×100 bir dokunma hedefi var" demesi de doğru
değildi — ölçüyü susturmak yerine veriyi doğru yapmak seçildi.

---

## 14.10 Orbitron metin rollerinden çekildi — ve bu artık KAPI

**Karar 2d-1'de verildi** (§6.3: "Orbitron metin rollerinden çekilir"),
**uygulaması 7 Aralık 2026'da bitti.** Arada 94 bileşen Oxanium'a taşındı
(`5628982`), ama **tema asset'i Orbitron'a bağlı kaldı** — çünkü
`NexumThemeBuilder.Bind` yalnızca **boş** rolü yazıyordu. Sonrasındaki
her kurucu commit'i Orbitron'u temadan geri getirdi:

| Commit | Ne kurdu | Geri gelen bileşen |
|---|---|---|
| `b324385` | 1.6b sonuç kartı | `ResultCard/TitleText`, iki `Value` |
| `7059fef` | ansiklopedi kartı oyun sahnesine | `ElementDetailPanel/NameText` |
| `d494453` | tarif defteri erişimi | `RecipeBookPanel/TitleText` (×2) |
| `776bfb8` | 1.7 ana menü hub'ı | `PlayButton/Label` |
| `c0f16b3` | 2.1 rütbe kutlaması | `RankUpPanel/Card/TitleText` (×2), `OrdinalText` (×2) |

**Sapma kapısı bunu yakalamadı ve yakalayamazdı:** kurucu ile sahne
*anlaşıyordu* (ikisi de Orbitron), anlaşmayan taraf **karardı**. Kapı
"kurucu depodaki sahneyi aynen üretiyor mu" diye sorar; "ürettiği şey
doğru mu" diye sormaz.

### Ölçülmüş kanıt — fallback önbelleği

`LiberationSans SDF - Fallback.asset` **dinamik** atlasının önbelleğinde
tam olarak altı karakter duruyordu: **U+011E U+011F U+0130 U+0131
U+015E U+015F** (`Ğ ğ İ ı Ş ş`). Zincir şudur: Orbitron bileşeni →
Orbitron'da harf yok → TMP varsayılanı `LiberationSans SDF` (250
karakter, `Ç Ö Ü` var ama `İ Ğ Ş` yok) → onun dinamik fallback'i. Yani
önbellekteki o altı karakter, Orbitron bileşenlerinin ekranda başka bir
fontla çizildiğinin kanıtıdır. (`Ü` bir basamak önce, LiberationSans'ın
statik atlasında bulunuyordu.) Depoda bu dosyanın sürekli değişmesinin
sebebi de buydu.

Ekranda bugün bozuk olan dört metin: **"TARİF DEFTERİ"** (iki sahne),
**"DENEYİ BAŞLAT"** (ana menü ana butonu), **"TEBRİKLER!"** (bölüm sonu),
**"RÜTBE ATLADIN"** (kutlama). Harf kaybolmuyor — Liberation Sans'ın
harfi geliyor, yani tek kelimede iki farklı genişlik ve x-yüksekliği.

### Eşleme (ağırlık korur)

Oxanium'da **Bold yok**; en kalın ağırlık SemiBold olduğu için Bold ve
SemiBold aynı yere düşer.

| Eski | Yeni | Rol |
|---|---|---|
| Orbitron-Bold | Oxanium-SemiBold | `display`, `value` |
| Orbitron-SemiBold | Oxanium-SemiBold | `title` |

### Kapı

1. **`NexumFontGate`** (`NexumValidation.Run` çağırır, ihlal **FAIL**):
   tema rollerinin fontu **ve** sahnelerdeki + `Assets/Prefabs`
   altındaki her `TMP_Text` bileşeninin fontu Oxanium ailesinden olmak
   zorunda. İkisi ayrı denetlenir — rol doğru olup bileşen elle
   çevrilmiş olabilir.
2. **`NexumThemeBuilder.Bind` artık tabloyu tek kaynak sayıyor:** bağ
   farklıysa üstüne yazar. "Yalnızca boşsa yaz" davranışı bu hatanın
   taşıyıcısıydı.
3. **`AtlasCoversAllDisplayedTextTests` artık bileşenin GERÇEK fontunu
   okuyor.** Atlas listesi elle yazılmıyor; yüklü sahnedeki her
   `TMP_Text`'in fontu + prefab'ların fontları toplanıyor. Eski hâli üç
   Oxanium asset'ini sabit yazdığı için Orbitron'u hiç görmüyordu, yani
   test yanlış güven veriyordu.

Negatif kontrol (temiz ağaçta, ikisi de tek tek):
`RecipeBookPanel/TitleText` Orbitron'a çevrildi → kapı o objeyi adıyla
söyleyerek FAIL verdi, atlas testi 16 eksik karakter saydı. `FontTitle`
sabiti Orbitron yapıldı → kapı "tema rolü 'title'" diye FAIL verdi.
Her ikisi geri alındı, `git status` temiz.

**Yeni bir aile eklenecekse** `NexumFontGate.IzinliAile`'ye yazılmadan
önce ölçülür: `ş Ş ğ Ğ İ ı ç Ç ö Ö ü Ü` **hem TTF'te hem statik SDF
atlasında** olmalı. Orbitron asset'leri depoda KALIYOR (logo ve kanıt
sayfası başlıkları Python tarafında onları çiziyor); oyunda hiçbir
bileşen onlara bağlı değil, yani build'e girmiyorlar.

---

## 14.11 Geliştirici paneli — bilerek kural dışı, ama yayında yok

`Assets/Scripts/Dev/DevPanel.cs` (2.3 eki) oyunun tasarım kurallarının
üçüne uymuyor ve bu **bilinçli**: panel oyuncuya hiç görünmez.

| Kural | Panelde | Neden muaf |
|---|---|---|
| Tüm metinler `Loc` üzerinden (tr + en) | Türkçe literal | Geliştirici metni; çeviri ve sığma kuralı oyuncu metni için var |
| Görseller kit üretecinden, renkler paletten | Unity IMGUI | Sıfır asset: atlasa sprite, build'e dosya girmez |
| Dokunma hedefi 144 birim, `TouchArea` | IMGUI düğmeleri | Panel sahne ağacında değil, testler onu taramıyor |

Karşılığında üç sert kısıt:

1. **Dosyanın tamamı `#if UNITY_EDITOR || DEVELOPMENT_BUILD` içinde** ve
   bu `NexumTestGates` ile ölçülüyor (player derlemesinin tanımlı
   sembolleri + üyelerin hâlâ bir `#if` içinde durduğu). Negatif
   kontrol: koruma kaldırıldı → validator dokuz üyeyi tek tek sayarak
   FAIL verdi; geri alındı.
2. **Sahneye obje koymaz.** `RuntimeInitializeOnLoadMethod` + gizli
   kalıcı obje. Gerekçe teknik: kayıtlı sahnedeki bir obje, scripti
   derlenmeyen yayın sürümünde **missing script** olurdu (validator da
   FAIL verirdi). `DevPanelTests.SahnedeKayitliIzBirakmiyor` ölçüyor.
3. **Çiftlik defterlerini ve ömür boyu sayaçları DELMEZ.** Yalnızca
   `xp`, `unlockedLevel`/`maxLevelUnlocked`, `levelStars[i]` ve `badges`
   yazılır; `levelXpGranted` / `quizXpAwarded` / `quizXpPaid` ve
   `totalSynthesis` / `totalAccidents` / `quizCorrect` / `quizAttempts` /
   `discoveredRecipes` ellenmez. Negatif kontrol: `XpYaz`
   `ProgressionService.AwardLevelComplete`'i çağıracak şekilde
   bozulduğunda **yalnızca** `XpYazmak_CiftlikDefterineDokunmuyor` düştü.

Yazma metotları arayüzden ayrı `public static` duruyor — IMGUI'nin içine
gömülü bir yazma, "deftere dokunmuyor" iddiasını kanıtlanamaz bırakırdı.

---

# 15. Laboratuvarım — koleksiyon vitrini (Faz 2 / 2.4)

## 15.1 Liste ELLE YAZILMAZ: içerik katalogdan türetilir

Vitrinde duran bileşikler `Assets/Scripts/UI/Collection.cs` içinde
**türetilir**, tanımlanmaz: koleksiyon = `RecipeCatalog`'da bir tarifin
ÜRÜNÜ olan her taş. Temel elementler (H, O, C, N, Na, Cl, Fe, Ca)
listede yoktur — üretilmiyorlar, doğuyorlar; "temel mi" sorusunun
cevabı da tahmin edilmez, `TileLevels` tarif grafiğinden söyler.

Bugün 18 bileşik, 4 raf. **Hiçbir yerde 18 yazılı değil**: sayaç da
("18 / 18 bileşik üretildi"), halka da, raf sayısı da katalogdan gelir.
Tarif tablosu bir bileşik eklediğinde vitrin kendiliğinden büyür; sabit
liste olsaydı yeni bileşik SESSİZCE görünmezdi.

Ölçüm: `CollectionTests.Liste_KatalogdanTuretiliyor_TemelElementYok`.
Negatif kontrol: `Collection.Build` son bileşiği düşürdü → test düştü.

## 15.2 "Üretildi" İKİNCİ KEZ KAYDEDİLMEZ

Tek kayıt tarif defterinin keşif kümesidir (`SaveData.discoveredRecipes`).
Bir bileşiği üreten tariflerden **herhangi biri** keşfedilmişse o bileşik
üretilmiş sayılır ("hepsi" yanlış olurdu: CO₂'nin iki üreticisi var).

Ayrı bir `producedCompounds` alanı olsaydı geri alma, göç ve kombo
yollarında vitrin ile defter sessizce ayrışabilirdi; kayıt alanlarını
tarayan bir test bunu **kapı** yapıyor
(`CollectionTests.Kayitta_IkinciBirUretimKaydiYok`). Mevcut oyuncuda
defterin geriye dönük doldurması ne verdiyse vitrin onu gösterir —
**yeni veri uydurulmaz**.

## 15.3 Kararsız ara ürünler: NH · C₂ · Fe₂

Bu üç taş gerçekte şişede saklanamaz. Karar (8 Aralık 2026): vitrinden
**çıkarılmıyorlar** — oyuncu onları gerçekten üretti — ama **mühürlü
ampul** olarak duruyorlar, altlarında "KARARSIZ ARA ÜRÜN" etiketi var ve
ansiklopedi kartlarının açıklamasına tek cümlelik not ekleniyor
(`lab.unstable_note`, tr + en). **Başka taş eklenmez, çıkarılmaz.**

Bayrak **tek yerde**: `RecipeCatalog.TileInfo.unstable`
(`NexumRecipeCatalog.KararsizAraUrunler` yazıyor). Vitrin de ansiklopedi
de aynı alana bakar; ikinci bir liste tutulmaz.

Ayrımın görsel taşıyıcısı **metal kapak**: şişenin gümüş kapağı var,
ampulün yok — camı eriyip kapanmış. Yeni görsel dil açılmadı, kit
üretecinin kendi malzemeleri kullanıldı.

## 15.4 Sıvı rengi = SEVİYE rengi, tek kaynaktan

Şişe ve ampul **düz beyaz** çizilir (`lab_*_liquid.png`), renk çalışma
zamanında `TileLevelPalette.Of(seviye)` ile verilir. Böylece dört
seviye için dört sprite ailesi üretilmedi ve renk taşla aynı yerden
geliyor — seviye paleti değişirse vitrin kendiliğinden takip eder.

`Assets/Scripts/Core/TileLevelPalette.cs` bu turda **tek kaynak** oldu:
tablo Python üretecinden koda taşındı, `generate_ui_kit.py` artık rolleri
o dosyadan okuyor. Taşımanın hiçbir şeyi değiştirmediği 171 kit
sprite'ının **bit birebir aynı** yeniden üretilmesiyle gösterildi.

## 15.5 Üretilmemiş bileşiğin FORMÜLÜ GÖSTERİLMEZ

Üretilmemiş yuva **siluet**tir ve formülü yazılmaz; "kararsız" etiketi de
görünmez. Gerekçe: vitrin "ne üretebilirim" sorusunu cevaplarsa keşfi
bozar — tarif defterindeki `? + ? → ?` ile aynı dil. Dolu yuvaya
dokunmak **ansiklopedi kartını** açar (ikinci bir kart yazılmadı), boş
yuva dokunulamaz.

Ölçüm: `MyLabPanelTests.UretilmemisBilesik_SiluetVeFormulYok`.

## 15.6 Formül görselin İÇİNE basılmaz

Formül bir TMP etiketidir (alt simgeler `<sub>`), plakanın üzerinde
durur ve plakanın ölçüleri `Tools/ui-kit/manifest.json` → `vitrin.plaka`
üzerinden geliyor: çizim ile kurucu **aynı sayıyı** kullanır.

Plaka **opak** ve `TILE_CORE` renginde çizilir; böylece formülün
kontrastı sıvının renginden bağımsızdır (sıvı dört seviye rengine
boyanıyor).

**Satır başına üç yuva.** Dördüncü sütun yuvayı 180 birime indirir,
orada plaka 96 birime düşer ve en uzun formül (H₂CO₃) %85 sığma
sınırını aşar. Üçte plaka 128 birim.

## 15.7 Ölçümle değişen iki sayı

| Ne | Önce | Sonra | Neden |
|---|---|---|---|
| Etiket şeridi (`TagHeight`) | 64 | **88** | "KARARSIZ ARA ÜRÜN" 240 birimlik yuvada iki satıra düşüyor ve 67 birim istiyor; 64'te doluluk %105 (sınır %85). Metni küçültmek yerine şerit yükseltildi → %76 |
| Kart açıklaması + not | — | **%82** | Ansiklopedi kartı kaydırılamaz (539×660, punto 40); notla birlikte en kötü hâl İngilizce C₂ kartında %82 |

Ölçüm: `LabFitTests` (216 vitrin metni + 144 kart metni, dört canvas
boyutu × iki dil). Negatif kontroller: şerit 64'e döndü → fit testi
düştü; not uzun bir metinle değiştirildi → kart testi düştü.

## 15.8 Panel ERİŞİMİ ve geri tuşu

Vitrine **profilden** giriliyor ("VİTRİNİ AÇ"). Panel bugün yalnızca
`MainMenu` sahnesine kurulu ve bu bir **parametre**:
`MyLabBuilder.Scenes`. Oyun içinden bir giriş eklenirse panel Game
sahnesine de kurulur — "paneli aç" **asla sahne yüklemesi olarak
yazılmaz** (`MyLabPanelTests.PanelAcmak_SahneYuklemiyor` bunu kapı
yapıyor; 2d-3c/1'de defter tam bu yüzden oyunu terk ettiriyordu).

Geri tuşu vitrinden **profile** döner, ana menü köküne değil: oyuncuyu
geldiği yerden koparmamak için. Zincir `BackButtonHandler.HandleBackPress`
içinde, ölçümü `BackButtonTests.VitrindenGeri_ProfileDoner`.

## 15.9 Kurucu paneli KURULUŞTAN ÖNCE kapatır

`MyLabBuilder` panel objesini oluşturur oluşturmaz `SetActive(false)`
yapar, içeriği ondan sonra kurar. Gerekçe ölçümle bulundu: panel açık
kalırsa `AspectRatioFitter` ve `LayoutGroup`'lar kurucunun yazdığı
rect'leri kuruluş sırasında ezer ve sahne **sürülen** değerlerle
kaydedilir (`Backdrop` sizeDelta y = 2629; kurucu 0 yazıyor). Sonuç:
ikinci koşu temiz görünse bile **ilk koşu depodaki sahneyi aynen
üretmez** ve `NexumValidation` kurucu sapması olarak FAIL verir.

**Yeni bir panel kurucusu yazılırken aynı sıra geçerlidir.**

## 15.10 Yeni şişe animasyonu ve "görüldü" kaydı

Laboratuvarım açılınca **son ziyaretten beri eklenen** şişeler kısa bir
"yerine oturma" hareketiyle gelir: yuva 36 birim yukarıdan ve 0,82
ölçekten dinlenme konumuna oturur (`DOAnchorPos` + `DOScale`, süre
`motion.durationMedium`, şişe başına gecikme `durationShort`, gecikme
tavanı `durationLong` — 18 şişe birden gelse bile hareket bir saniyeyi
aşmaz). **Tam ekran efekt, parlama, hale yoktur** (rütbe kutlamasıyla
aynı ölçü kuralı, 12.x).

**Her şişe YALNIZCA BİR KEZ oynar.** Kayıt `SaveData.seenCompounds`
(`saveVersion` 6) ve mühür animasyon **başlarken** vurulur, bitişinde
değil: oyuncu paneli hareketin ortasında kapatırsa şişe ikinci kez
oynamamalı.

**Bu kayıt ÜRETİM KAYDI DEĞİL.** Hangi bileşiğin üretildiğini yalnızca
tarif defteri söyler (15.2); mühür listesi silinirse animasyon tekrar
oynar, hiçbir bileşik üretilmemiş olmaz. 15.2'nin alan taraması
(`CollectionTests.Kayitta_IkinciBirUretimKaydiYok`) `seen` geçen alanları
da şüpheli sayar; bu iki alan **ad ad ve gerekçeli** muaf tutuldu ve
muafiyetin bedeli bir ölçüm:
`CollectionTests.GorulduKaydi_UretimKaydiDegil` mühürle üretimi iki yönde
de ayırıyor. Yarın `seenProduced` gibi bir alan eklenirse tarama onu
yakalamaya devam eder.

**Göçte mevcut keşiflerin HEPSİ görüldü sayılır** — yoksa eski oyuncunun
ilk açılışı 18 şişeyi birden oynatırdı (animasyon yağmuru). Göç adımı
yalnızca bayrağı kurar (`seenBackfillDone = 0`); anlık görüntüyü
`Collection.RunSeenBackfillOnce` alır ve `ProgressionBootstrap` onu
**defter doldurmasından sonra** çağırır — tarif defteri, XP ve
yıldızlarla aynı desen (kayıt katmanı hiçbir derlemeye bağlı değil).

Ölçüm: `MyLabPanelTests.YeniSise_BirKezOynuyor` (hareket gerçekten var,
dinlenme konumuna oturuyor, ikinci açılışta oynamıyor),
`MyLabPanelTests.Goc_MevcutKesifler_AnimasyonsuzAciliyor`,
`CollectionTests.Goc_MevcutKesifler_GorulduSayilir`,
`CollectionTests.YeniKesif_BirKezYeniSayilir`.

## 15.11 Hub bilgi satırı: üç eşit kart SIĞMIYOR

2.4'te hub'a üçüncü bir bilgi girişi geldi (Laboratuvarım). İki düzen
vardı ve seçim **ölçümle** yapıldı (`HubInfoRowTests`, 1080 canvas,
etiket kutusu = kart − 2×(çerçeve kenarlığı 28 + tasarım payı 24) = kart
− 104):

| Düzen | Kart | ANSİKLOPEDİ | TARİF DEFTERİ | LABORATUVARIM / MY LAB |
|---|---|---|---|---|
| A — üç eşit kart | 317 | **%120** | **%132** | **%155** tr · %67 en |
| B — iki kart + alt satır | 488 / 1000 | %66 | %73 | %37 tr · %16 en |

Sınır %85. A düzeninde yalnızca yeni kart değil **mevcut ikisi de**
taşıyor (ANSİKLOPEDİ ve TARİF DEFTERİ iki dilde de çevrilmemiş, yani
İngilizcede de Türkçe metin ölçülüyor), yani üç eşit kart ancak puntoyu
küçülterek ya da başlıkları kısaltarak kurulabilirdi. **B uygulandı:**
bugünkü iki kart bilgi satırında kaldı, Laboratuvarım 1000 birimlik
kendi satırında (`LabRow`, 170 birim).

Dikey bütçe (ölçülen satır yığını, kök dolgusu hariç): bugünkü
bayraklarla **1504**, hepsi açıkken **1708** — dolgu dahil 1624 / 1828,
ikisi de 1920'nin altında, **kaydırma yok**. Kapı
`MenuHubTests.GizliGirisBoslukBirakmiyor`.
Kartın alt satırı vitrinin kendi sayısını gösterir
(`hub.lab_status` → "8 / 18 bileşik"); sayı `Collection`'dan gelir, hub
ikinci bir sayma kuralı yazmaz.

Etiket iki dilde de aynı kutuda ölçüldü; sahnedeki hâli
`MenuHubFitTests` dört canvas boyutunda, iki dilde ve **iki bayrak
hâlinde** denetliyor.

## 15.12 Geliştirici paneli: iki vitrin düğmesi

Panelde (yalnız dev build, 2.3 eki) iki düğme var:

- **"tüm bileşikleri keşfet"** — katalogdaki her tarifi
  `RecipeBook.Discover` ile keşfedilmiş yapar. Defteri yazan tek kapı
  yine `RecipeBook`; panel `discoveredRecipes` listesine elle dokunmaz.
  **XP dağıtmaz:** tarif XP'si keşfin kendisinden değil
  `GridManager`'ın ayrı `AwardRecipeDiscovery` çağrısından geliyor.
  Bu, panelin yazdığı **tek ömür boyu kayıt** ve bilerek: vitrini
  cihazda dolu görmek bugün oyunun tamamını oynamak demek.
- **"görüldü bilgisini sıfırla"** — `Collection.ResetSeen`; mühür
  listesini boşaltır, doldurma bayrağını AÇIK bırakır (yoksa doldurma
  tekrar koşup kaydı hemen geri yazar ve düğme hiçbir şey yapmıyor gibi
  görünürdü). Üretim kaydına dokunmaz.

Ölçüm: `DevPanelTests.LabDugmeleri_XpVeCiftlikDefterineDokunmuyor`
(XP, `levelXpGranted`, `quizXpAwarded`, `quizXpPaid`, `totalSynthesis`
sabit; ikinci koşuda yineleme yok; mühür sıfırlama vitrini boşaltmıyor).

---

# 16. Bölüm haritası ve önizleme kartı (Faz 2 / 2.5)

## 16.1 Fasıllar: eşleme TEK yerde

Yedi bölüm üç fasla bölündü (9 Aralık 2026 kararı):

| Fasıl | Bölümler | tr | en |
|---|---|---|---|
| I | 1–3 | İlk Sentezler | First Syntheses |
| II | 4–5 | Oksitler ve Gazlar | Oxides and Gases |
| III | 6–7 | Karbonat Kimyası | Carbonate Chemistry |

Eşleme `Assets/Scripts/UI/LevelChapters.cs` içinde ve **başka hiçbir
yerde yok**: başlıkların sırası, hangi başlığın hangi satırın üstüne
geldiği ve metin anahtarı hep oradan okunuyor. Kurucu bölüm bölüm
ilerlerken "burada fasıl başlıyor mu" diye tabloya soruyor
(`ChapterStartingAt`), yani bir bölüm eklendiğinde başlıklar
kendiliğinden kayıyor.

**Tablo bölümlerin tamamını kapsamazsa kurucu DURUR** (`Covers`:
bitişik, boşluksuz, örtüşmesiz). Bir bölüm başlıksız ya da iki fasılda
kalsaydı harita yanlış anlatır ve bu sahneye kaydedilirdi.

Ölçüm: `LevelMapFitTests` üç başlığı iki dilde ölçüyor;
`LevelMapTests` düğüm sayısının bölüm sayısına eşit olduğunu.

## 16.2 Düğümün üç hâli ve TEK yazıcısı

| Hâl | Kapsül | Ek |
|---|---|---|
| Tamamlandı | `level_node_done` | yıldızlar + "27 / 37 hamle" |
| Açık (sıradaki) | `level_node_open` | üstünde "SIRADAKİ" şeridi |
| Kilitli | `level_node_locked` | kilit simgesi, hedef formülü KALIR |

Kuralı `LevelNodeView` uyguluyor ve kapsülün `Image`'ını **yalnızca o**
yazıyor. `LevelMenuManager.UpdateLevelButtons` eskiden aynı alana
yazıyordu (tamamlanmış yeşil / güncel mavi / kilitli gri); o kod
kaldırıldı, metot artık düğümlere "kendini çiz" diyor. İki kural aynı
alanı sürdüğü sürece hangisinin son yazdığı çağrı sırasına kalırdı.

**Kilitli düğüm KARANLIK DEĞİL.** Siluet kapsül + hedef formülü
gösteriliyor; nereye gittiğini görmek oyuncunun hakkı, keşfi bozan şey
formül değil TARİF (16.5). Dokunmak önizleme açmaz, yalnızca "Önce
Bölüm N tamamlanmalı" der.

## 16.3 Sütunlar ±150, ±250 DEĞİL

Geri tuşu panelin sol üst köşesinde **14..164** birimi tutuyor.
Kaydırma içeriği pencereden taştığı için (içerik 2894, pencere 1660)
bir satır her an o bandın hizasına gelebiliyor. 400 birimlik kapsül
x = −250'de 90..490'ı tutar, yani geri tuşunun dokunma alanını **74
birim keserdi**; uGUI raycast'i ebeveyn rect'ine kırpılmadığı için bu
gerçek bir çakışmadır ve iki dokunma alanı kesişemez
(`TouchTargetTests` 3. kural). Üstelik kesişme kaydırma konumuna bağlı
olacağı için ölçüm de kararsız olurdu.

−150'de kapsül 190'da başlıyor: **26 birim pay**.

## 16.4 Satır yüksekliği 330 ÖLÇÜLDÜ

Satır bir kapsülün ihtiyacı olan her şeyi taşıyor:

```
şerit (44, merkez +105)  ·  kapsül (150)  ·  yıldızlar (−95)  ·  en iyi hamle (−150)
→ 64 (üst pay) + 75 + 172 + 18 (alt pay) = 329 → 330
```

"SIRADAKİ" şeridi kapsülün ÜSTÜNDE duruyor ve ilk hesapta satır dışına
14 birim taşıyordu — komşu satırın en iyi hamle satırına girecekti. Üst
pay 64'e çıkarıldı. Kapı: `LevelMapFitTests.HaritaSatirlari_BirbirineGirmiyor`
(hem satır × satır çakışması, hem düğüm parçalarının satır dışına
taşması; dört canvas boyutunda).

İçerik 2894 > pencere 1660 olduğu için **kaydırma zorunlu**: başlıklar
ve yedi satır tek ekrana sığmıyor.

## 16.5 Önizleme kartı keşfi BOZMAZ

Kart "gereken tepkimeler" listesini **üretim grafiğinden** türetiyor
(`LevelPlan.Steps`: spawn havuzundan erişilebilir kapanış, sonra
hedeflerden geriye BFS). Keşfedilmiş tarif tam yazılır, keşfedilmemiş
olan `? + ? → ?` olarak görünür — tarif defteriyle **aynı dil**, ve
denklemin tek kaynağı yine `ReactionText`.

Ölçüm iki yönlü: keşif kaydı boşken hiçbir ürünün formülü metinde
GEÇMİYOR, her tarif keşfedilmişken de hepsi yazılıyor. Tek yönlü
ölçerken boş bir metin de testi geçerdi.

## 16.6 Hamle sayacı: tek biçim, "kullandığın / sınır"

2.2'de sonuç kartının hamle kutusu `{0}/{1}` ile kullandığın/sınır
yazarken, **aynı kartın** yıldız satırı "Hamle sınırı 33 — sen 37
hamlede bitirdin" diyordu: aynı iki sayı aynı kartta ters sırada
okunuyordu. Kalıp artık tek yerde (`MoveCount`), eski anahtar
(`result.moves_with_limit`) kaldırıldı.

Sıra ile birim **ayrı**: `UsedOfLimit` yalnızca sırayı ve ayırıcıyı
tanımlar (kutuda "HAMLE" etiketi zaten var), birim gereken yerde
`WithUnit` ile sarılır.

Kapı `MoveFormatTests`: sıranın doğruluğu (27 ve 37 — farklı sayılar,
ters sıra metinde görünür), kartın iki yerinde aynı çiftin okunması ve
**dosya taraması** — `CodeStrings.MovesUsedOfLimit` / `MovesUnit`
anahtarlarına `MoveCount.cs` dışında dokunan dosya testi düşürür. İki
kalıp iki dosyada durduğu sürece fark hiçbir ölçüme takılmıyordu; asıl
düzeltme bu taramadır.

## 16.7 Harita açılınca SIRADAKİ bölüme kayar

Hedef `LevelProgress.NextLevelIndex`: **açık ama bitirilmemiş** ilk
bölüm, hepsi bitmişse en az yıldızlı bölüm (eşitlikte en küçük numara).
Kahraman kart da aynı özelliği okuyor — ikisi ayrı hesaplasaydı oyuncu
kartta "Bölüm 4" okur, harita başka bölüme kayardı.

İki teknik not:

- Kayma **iki kare** sonra yazılıyor. İçeriği `ContentSizeFitter`
  sürüyor ve `ForceRebuildLayoutImmediate` yasak (CLAUDE.md), yani
  yüksekliği ilk karede güvenilir değil.
- `MainMenuManager` her panel açılışında ScrollRect'leri "en üste al"
  diye sıfırlıyor. Harita bunun **dışında**: `ScrollKeepsOwnPosition`
  işaretli kaydırmalar atlanıyor. Coroutine sırasına güvenmek kırılgandı
  — iki istek aynı kareleri paylaşıyor.

## 16.8 Kahraman kartın üç hâli

| Kayıt | Durum satırı | Etiket | Dokunuş |
|---|---|---|---|
| oynanacak bölüm var | "Bölüm 4 · kaldığın yerden" | DENEYİ BAŞLAT | bölümü başlatır |
| hepsi bitti, yıldız eksik | "Bölüm 2 · yıldızları tamamla" | DENEYİ BAŞLAT | o bölümü başlatır |
| hepsi ★★★ | "Tüm bölümler üç yıldızlı" | BÖLÜM HARİTASI | **haritayı açar** |

Etiket de değişiyor, çünkü son hâlde kart bölüm başlatmıyor; "DENEYİ
BAŞLAT" yazması yanlış olurdu. Ama metnin tek yazıcısı hâlâ
`LocalizedText` — `MenuHub` yalnızca **anahtarı** seçiyor, böylece dil
değişince etiket de güncelleniyor. Metni koddan yazmak ikinci bir yazıcı
demekti ve dil değişiminde `LocalizedText` onu geri alırdı.

Yıldız karakteri (U+2605) **yazılmıyor**: proje fontlarının hiçbirinde
glif yok ve atlaslar statik (ok sembolünde yaşanan sorun). Kartın kendi
yıldız görselleri zaten dolu görünüyor.

## 16.9 Düğümler TAŞINDI, yeniden yaratılmadı

`Level1..Level7` sahnede duruyordu ve `LevelMenuManager.levelButtons`
onlara referans veriyordu. Kurucu onları `MapBG` altından kaydırma
içeriğine **taşıdı** (`fileID` korunur): dizi, `Stars` alt ağacı ve
yıldız kurucusunun sahipliği yerinde kaldı. Yenisini kurup eskisini
bırakmak iki düğüm kümesi demekti.

İki iş birlikte yapıldı:

- `managed.json`'daki 28 yıldız kaydı yeni yollara **göçürüldü**.
  Kurucu kayıtta olmayan objeyi sahiplenmez, hata verir — göç olmasa
  yıldız kurucusu düğümleri bulamadığını ancak koşarken söylerdi.
- Düğümün yolu **tek kaynak** oldu (`LevelMapBuilder.NodePath`);
  `LevelMapStarsBuilder` onu soruyor, kendi yolunu yazmıyor. Bölüm
  sayısı da elle yazılmıyor.

Kanıt: iki kurucu da **ilk koşuda** depodaki sahneyi aynen üretiyor
(`NEXUM_SWEEP: 18 kurucu, sapan 0`; yıldız kurucusu 0 oluşturulan /
0 güncellenen / 84 dokunulmayan).

## 16.10 Sonsuz Laboratuvar: kurulu, gizli, BUTONSUZ

Faz 5 girişi haritanın sonunda kurulu ama `HubFeatures.EndlessLab`
kapalı olduğu için **satırı** kapalı (düğümü değil: açık satır 330
birimlik boş yer tutardı — hub'daki "uygulanmamış giriş tamamen gizli"
kuralının aynısı).

Düğümde **`Button` YOK.** Mod kurulmadığı için çağıracak hedef de yok;
boş bir buton koymak "bağlı ama hiçbir şey yapmayan buton" demekti —
`WiredButtonTests`'in tam olarak yakaladığı kusur. Mod geldiğinde butonu
eklenir. Ölçüm: `LevelMapTests.SonsuzLaboratuvar_BayrakKapaliykenGorunmez`
(hem bayrakla uyum, hem alt ağaçta buton olmaması).

## 16.11 Kilit mesajı kendi bandında

Kilitli düğüme dokunmak kartı açmaz, haritanın alt bandında bir satır
yazar (900×108, alt kenardan 120). Kombo/sistem bandı kuralının aynısı:
iki bildirim aynı karede doğup birbirinin üstüne yazmasın.

Metinde bölüm numarasına **Türkçe ek getirilmiyor**: "Bölüm 1'i" doğru
ama "Bölüm 2'i" yanlış ve ek sayının son hecesine göre değişiyor, kalıpta
çözülemez. Edilgen çatı her sayıda doğru: **"Önce Bölüm {0} tamamlanmalı"**.

## 16.12 Önizleme kartının yüksekliği ELLE yazılmıyor

İçerik yukarıdan aşağı bir imleçle diziliyor ve çerçeve o imleçten
hesaplanıyor (980 × imleç + çerçeve payı). Bir satırın yüksekliği
değişince kart kendiliğinden büyüyor; sabit bir yükseklik yazmak, metin
uzadığında sessizce taşmak demekti.

Tepkime kutusu **460** birim: en uzun bölüm (L7) on tepkime gerektiriyor
ve 30 puntoda satır ~36 birim, yani %78. Yeni tarif eklenince kutu
büyütülür, **punto küçültülmez** (çalışma zamanı auto-size yok).

Butonlar yan yana ve aralarında 24 birim var: dokunma alanları
kesişemez. BAŞLA / TEKRAR DENE ayrımı kayıttan geliyor (bölüm
tamamlanmış mı).

## 16.13 Geliştirici paneli: harita hazır durumları

Dört düğme — **YENİ · ORTA · BİTMİŞ · ★★★** — haritanın üç farklı
oyuncudaki hâlini tek dokunuşla kuruyor (cihaz render'ları da aynı
kapıyı kullanıyor, yani testin kurduğu durum elle bakılabilen durumla
aynı). Hamle sayıları **sınırdan türetiliyor**, elle yazılmıyor: sınır
değişince hazır durum da birlikte değişir.

Yeni yazıcı `EnIyiHamle` (`levelBestMoves`) `StarService.Record`'un MIN
muhasebesini atlıyor — panelin istediği değeri yazabilmesi gerekiyor,
`YildizMaskesi`'ndeki aynı gerekçe. İkisi de XP defterlerine ve ömür
boyu sayaçlara **dokunmuyor**; iki test bunu kapı yapıyor
(`HicbirYazma_OmurBoyuSayaclariOynatmiyor` +
`HaritaHazirDurumlari_XpDefterineDokunmuyor`).

### 16.14 Tepkime listesi İKİ SÜTUN (ölçümle)

İlk kurulumda liste tek sütundu ve kutu 460 birimdi; tahmin "30 puntoda
satır ~36 birim" idi. Ölçüm (`LevelMapFitTests.OnizlemeKarti_...`) bunu
yıktı: TMP satır yüksekliği **66 birim**, yani L7'nin on tepkimesi
**662 birim** istiyor — kutuda %144 ve **kırpılıyor** (TMP 276×662,
kutu 876×460).

Üç seçenek vardı, biri seçildi:

| Seçenek | Sonuç | Karar |
|---|---|---|
| Puntoyu küçült | Çalışma zamanı auto-size yasak ve `label` (30) en küçük metin rolü | Olmaz |
| Kutuyu 780'e çıkar | Kart 1838 birime çıkıyor, 1920'lik tasarım alanına sığmaz | Olmaz |
| **İki sütun (5+5)** | Sütun 414 birim, en geniş satır 276 (%67); yükseklik 330/460 (%72) | **Seçildi** |

Sütun sayısı **sabit 2**: üçüncü sütun 276 birimlik satırı taşımazdı.
Liste beş satıra sığıyorsa sağ sütun **kapatılır** — açık kalan boş kutu
ölçümde kartın en kötü hâlini yanıltır. Ekrandaki listenin tamamını
`LevelPreviewCard.ReactionsOnScreen` verir; ölçümler ve "keşif sızmıyor"
kontrolü oradan okur, çünkü tek sütuna bakmak listenin yarısını ölçmek
olurdu. **Yeni tarif eklenirse** sütun başına altıncı satır %86 yapar ve
ölçüm düşer; o gün kutu büyütülür, punto küçültülmez.

### 16.15 İki hedefli düğümde punto 40

Düğümün hedef satırı iki hedefte `title` (50) puntoyla kuruluydu; ölçüm
L7'de ("CaCO₃ · CO₂") 360 birimlik kutuda **%97** dedi, sınır %85.
`subtitle` (40) ile %78. **Tek hedefli** bölümde büyük punto (`display`)
kalıyor — orada satır kısa ve düğümün okunurluğu ondan geliyor.

### 16.16 Render'lar geliştirici panelinin hazır durumlarından

`NexumDeviceShot` haritanın üç oyuncu hâlini
(`bolum-haritasi-yeni` / `-orta` / `-bitmis`), önizleme kartını
(`bolum-onizleme`) ve kilitli düğüme dokunulmuş hâli
(`bolum-haritasi-kilitli`) çekiyor. Durumları **`DevPanel.HaritaDurumu`
kuruyor**: render'da görülen hâl, cihazda tek dokunuşla kurulabilen
hâlin ta kendisi — ikinci bir "temsilî kayıt" tablosu yok. Edit mode'da
`OnEnable` koşmadığı için gerçek kod yolu elle çağrılıyor
(`Refresh`, `LevelNodeStars.Apply`, `TapLevel`, `previewCard.Open`) ve
kayma en sonda (`Cek`'in son hazırlık kancası), çünkü içeriğin yüksekliği
ancak canvas güncellendikten sonra biliniyor. Kayıt yedeklenip geri
yükleniyor: görüntü almak oyuncunun kaydını değiştirmez.

### 16.17 Düğüm metninin tek yazıcısı (gerçek hata, 2.5'te bulundu)

Yedi düğümün hedef satırında **eski bir otomatik çeviri bağı** duruyordu:
`LocalizedText` bileşeni, anahtarı `mainmenu.levelN.text_tmp`. Sözlükteki
elle yazılmış eski metni `LevelNodeView.Apply`'ın üstüne yazıyordu ve
hangisinin kazandığı çağrı sırasına kalıyordu — bu yüzden bazı düğümler
doğru, bazıları yanlış görünüyordu. **4. bölüm oyuncuya "F₂CO₃ / NH₃"
diyordu; doğrusu "Fe₂O₃ · NH₃"** (ilk sembol var olmayan bir bileşik).
7. bölümde de hedefler ters sıradaydı.

Bileşenleri `LevelMapBuilder` kaldırıyor (`b.RemoveComponent<LocalizedText>`,
yoksa dokunmuyor), yani sahne yeniden kurulduğunda da geri gelmiyor.
Sözlük anahtarları duruyor ama artık kimse okumuyor — **silinmedi**,
çünkü dosya silmek bu turun yetkisinde değil; bir sonraki sözlük turunda
temizlenecek madde olarak `docs/STATUS.md`'de duruyor.

Kapı `LevelMapTests.DugumMetni_TekYazicidan_Geliyor` ve ölçümü **iki
yönlü**: (1) koddan sürülen metinlerde çeviri bileşeni YOK, (2) ekrandaki
metin katalogdan türetilen satırın ta kendisi. Yalnızca ikincisini
ölçmek yetmezdi: sözlük değeri doğru metne denk gelen düğümlerde test
sessizce geçerdi. Beklenen satır teste **sabit yazılmaz**,
`LevelPlan.Goals` + sözlükteki ayırıcıdan kurulur.

> Aynı tur bir ölçüm tuzağı daha gösterdi: `LevelMapFitTests` düğüm
> metnini sahnede YAZILI duran (bayat) değerle ölçüyordu ve panel
> geçişini sabit süre bekleyen test, geçiş sürerken yok sayılan
> "paneli aç" çağrısından sonra **bir önceki durumun** kayma hedefini
> okuyordu. İkisi de `MainMenuManager.IsSwitching` beklenerek kapatıldı.

### 16.18 İmleçle dizilen parçanın anchor'ı (gerçek hata, cihaz render'ı buldu)

Önizleme kartı içeriği **üstten aşağı bir imleçle** diziliyor: her satır
`-(imlec + yukseklik/2)` konumunu alıyor. Bu hesap yalnızca **ÜST**
anchor'da (0.5, 1) doğrudur; merkez anchor'da (0.5, 0.5) aynı negatif y,
parçayı ebeveynin ORTASINDAN aşağı taşır, yani kart büyüdükçe parça
dışarı kaçar.

İki parça kümesi merkez anchor'da kalmıştı:

| Parça | Nereye düşüyordu |
|---|---|
| `StartButton` + `CloseButton` (ve çocukları) | kartın **695 birim** altına, ekranın dışına |
| Hedef `Symbol` / `Amount` | yuvasının **73 / 115 birim** altına, "GEREKEN TEPKİMELER" başlığının üstüne |

Yani kartta **BAŞLA butonu hiç görünmüyordu** ve hedef formülleri
tepkime başlığıyla çakışıyordu.

**Sığma ölçümü bunu göremez:** `LevelMapFitTests` kutunun İÇİNDEKİ metnin
doluluğuna bakar, kutunun NEREDE olduğuna bakmaz — kaçan kutu da %85
sınırının altında kalıyordu, test yeşildi. Hatayı `NexumDeviceShot`
render'ı gösterdi.

Kapı: `LevelMapFitTests.OnizlemeKarti_ParcalariYerinde` — (1) çerçevenin
her aktif torunu çerçevenin içinde, (2) hedef sembolü/adedi kendi
yuvasının içinde. Düzeltmeden önceki hâlde yukarıdaki dört satırla
düşüyor (negatif kontrol).

Üst anchor artık tek yerde: `LevelMapBuilder.UstOrta`. `Metin()` yardımcısı
varsayılan olarak MERKEZ verir (buton etiketi gibi ortalanan çocuklar için
doğrusu odur) ve imleçle dizilen çağrılar anchor'ı açıkça geçer.

### 16.19 Edit modunda düzen koşmaz (render aracı)

İlk harita render'ları **boş** çıktı: başlık ve geri tuşu vardı, düğümler
yoktu. Sebep sahne değil ölçüm aracı — harita içeriğini
`VerticalLayoutGroup` + `ContentSizeFitter` diziyor ve bu bileşenler
**edit modunda kendiliğinden koşmuyor**; bütün satırlar y=0'da üst üste
duruyordu, kaydırma da onları ekranın dışına taşıyordu.

`NexumDeviceShot.HaritayiKaydir` artık kaydırmadan önce
`LayoutRebuilder.MarkLayoutForRebuild` + `Canvas.ForceUpdateCanvases`
çağırıyor. `ForceRebuildLayoutImmediate` **kullanılmadı**: içeriğin boyutunu
`ContentSizeFitter` sürüyor (proje kuralı).

### 16.20 Maske grafiğinin alfası (gerçek hata: harita HİÇ çizilmiyordu)

Harita kaydırma alanının `Viewport` maskesi **alfa 0** bir `Image` ile
kurulmuştu. `Mask` stencil'i **maske grafiğini çizerek** yazar ve UI
shader'ı alfası ~0 olan pikseli **atar**: stencil boş kalır, stencil
testini hiçbir çocuk geçemez, yani **kaydırma içindeki her şey
görünmez** olur. Rect'ler yerli yerinde, sığma ölçümleri yeşil, ekran
bomboş — haritada tek bir düğüm bile yoktu, oyunda da.

Doğrusu diğer panellerdeki gibi **alfa 1** (grafik zaten çizilmiyor:
`showMaskGraphic = false`, iş yalnızca stencil yazmak).

| Panel | Maske grafiği alfası |
|---|---|
| ProfilePanel · EncyclopediaPanel | 1 · 0,78 |
| RecipeBookPanel · MyLabPanel | 1 · 1 |
| LevelMap (2.5, hatalı) | **0** |

**Yerleşim ölçümü bunu göremez:** rect nerede olduğunu söyler, pikselin
çizilip çizilmediğini söylemez. Kapı bu yüzden **render tabanlı**:
`LevelMapFitTests.HaritaDugumu_EkranaCiziliyor` aynı kareyi düğüm
AÇIKken ve KAPALIyken çekip karşılaştırır — düğümü kapatmak kareyi
değiştirmiyorsa düğüm zaten çizilmiyordu. Ölçüm kendi kendini ayarlar,
beklenen renk teste sabit yazılmaz. Negatif kontrol (düzeltmeden önce):
`açık #142331 / kapalı #142331 fark=0,000`.

> Üç hatanın üçünü de **cihaz render'ı** buldu (16.18 · 16.19 · 16.20);
> 2.5'in sayısal ölçümleri üçüne de yeşil diyordu. Görsel etkisi olan
> adımda render'ın PR'a eklenmesi kuralının bedeli burada ödendi.

---

## 17. Panel standardı (3.6)

Cihazda hemen hemen her panelin geri düğmesinin boyutu ve konumu farklı çıktı (ayrıntı ve envanter:
`docs/UI_CONSISTENCY.md`). Kural: **panel biçimi ve geri düğmesi tek standarda bağlıdır; tek tek
yama yapılmaz.** Sayılar `PanelStandard` içinde tek kaynak.

### 17.1 Geri düğmesi

- Görsel boyut 120 birim (1080 tabanı); sol üst köşe, SafeArea'ya göre sol 50 · üst 40.
- Dokunma alanı 144×144, saydam `TouchArea` çocuğu (grafik büyütülmez); hiçbir iki `TouchArea` kesişmez.
- Sprite kit simgesi (ok + metal düğme); renk palet rolünden, düğme çerçevesi kit görselidir.
- Bileşen `StandardBackButton`; yazan `BackButtonBuilder.Ensure`. Boyut/konum yalnız `PanelStandard`'da değişir.

### 17.2 Üç panel sınıfı

- **Tam ekran:** ebeveyni tamamen kaplar (stretch, ofset 0). Arka plan görseli kökte DEĞİL, `Backdrop` çocuğunda
  (kök `AspectRatioFitter` taşıyamaz; yanlış ekran oranında paneli ekrandan büyütür ve düğmeyi dışarı iterdi).
- **Alt sayfa:** tam genişlik, yüksekliği ekranın bir kısmı.
- **Modal kart:** ortada sabit boyut, genişlik en çok 960 (kenardan en az 60).
- Geri düğmesi yalnız tam ekran ve alt sayfada; modal kartlarda KAPAT/İPTAL eylemdir ve standardın dışındadır.
  Tarih/saat adım düğmeleri (önceki/sonraki) geri sayılmaz.

### 17.3 Güvenli alan bandı

SafeArea dışındaki düğme ve metin, dört canvas boyutunda (1080×1920, 1080×2114, 1080×2300, 1440×1920)
üstten 160 ve alttan 100 birimlik sistem hareket bandına girmez. Tam ekran arka planlar muaf.

### 17.4 Kapılar

`NexumValidation` içinde dört FAIL kapısı (`UI kapısı/…`): geri/panel standardı, güvenli alan, metin taşması
(TMP tercih yüksekliği + gerçek glif sınırlarıyla görsel çakışması), literal `\n`. PlayMode tarafında
`BackButtonStandardTests` (çalışma zamanı, dört boyut) ve `TutorialFitTests`.
