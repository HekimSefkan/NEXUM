# Günlük bulmaca (Faz 3 / 3.1 altyapı · 3.2 oyun ekranları → §11)

3.1 **görsel içermez**: bulmacayı üreten, doğrulayan ve ölçen çekirdek.
Ekran, kayıt, seri (streak), ödül ve RP bağlantısı sonraki adımların işidir.
Oyun mantığına (`GridManager` ve dahası) **dokunulmadı**; günlük bulmaca
oyunun kaydırma kuralını yalnızca **kopyalayıp** kendi benzetiminde kullanır
ve kopyanın gerçek oyunla aynı davrandığı bir testle ölçülür (§9).

Kod: `Assets/Scripts/Daily/` (`Nexum.Daily` derlemesi), köprü:
`Assets/Scripts/Core/DailyService.cs`, araç: `Assets/Editor/NexumDaily.cs`,
testler: `Assets/Tests/PlayMode/DailyTests.cs`, `DailyParityTests.cs`.

## 1. Şema

Bulmaca **kaydedilmez**; her seferinde tarihten üretilir.

| Alan | Anlam |
|---|---|
| `Type` | Hedefli sentez · Eksik tarif · Formül bilmecesi · Kazayı bul · Zincir |
| `Board` | 16 hücrelik sabit başlangıç tahtası (`""` = boş) |
| `Goals` | hedef taş + adet (üretim OLAYI sayılır, bölüm hedefleri gibi) |
| `MoveLimit` | hamle sınırı = en kısa çözüm + zorluğa bağlı pay |
| `ShortestSolution` | çözücünün bulduğu en kısa çözüm (doğrulayıcı yeniden bulur) |
| `Difficulty` | 1–5; **yalnızca haftanın gününe** bağlı |
| `Date` / `Number` / `Weekday` | `yyyy-MM-dd`, bulmaca numarası, 1=Pzt … 7=Paz |
| `GeneratorVersion` | üreteç sürümü (şimdi 1) |
| `HiddenRecipeKey` | Eksik tarif: gizlenen tarif |
| `Clue` | Formül bilmecesi: formülden **sayılan** atom sayıları |
| `Log` + `AccidentIndex` | Kazayı bul: deney kaydı ve hatalı satır |

`DailyPuzzle.Canonical()` bulmacanın tek ve kararlı metin biçimidir;
`Digest()` onun FNV-1a 64 özeti (altın dosyadaki değer).

## 2. Belirlilik (aynı tarih → aynı bulmaca)

- **Tohum:** cihazın **yerel takvim günü** `yyyy-MM-dd` (UTF-8) → **FNV-1a 64**.
  `string.GetHashCode` kullanılmaz (sürece göre değişir).
- **PRNG:** kendi **PCG32** (XSH-RR); akış numarası = üreteç sürümü.
  `System.Random` ve `UnityEngine.Random` yok.
- **Yeniden deneme:** bulmaca çözülemezse ya da bantlara uymazsa **tohum+1**
  (en çok 200 deneme). Deneme numarası bulmacanın içinde saklıdır.
- **Saat:** üreteç saat OKUMAZ. Yerel günü yalnızca `DailyService.Today()` okur;
  üretecin girdisi (`DailyDate`, `DailyCatalog`) dışarıdan gelir.
- **Katalog sırası önemsiz:** taş ve tarif listeleri sıralanır; liste sırası
  değişse bulmaca değişmez (test).
- **Tam sayı aritmetiği:** üreteçte `float/double/decimal` yok; kültür/CPU farkı yok.
- **Takvim:** kendi `DailyDate` (Hinnant günlük-gün algoritmaları). Bulmaca no =
  `UnixDays − Epoch + 1`, **`Epoch = 2027-01-01`** (`DailyCalendar.Epoch`, tek sabit).
  Epoch öncesi günler de üretilir (numara ≤ 0).
- **Kişisel zorluk ayarı YOK:** `Nexum.Daily` derlemesi motora ve hiçbir oyun
  derlemesine (Save, Progression…) bağlı değildir (`noEngineReferences`,
  `references: []`); `Generate(DailyDate, DailyCatalog)` tek giriş noktasıdır.
  Yani kaydı okuyup bulmacayı kişiselleştirmek **derlenemez**.

Yasaklı API'ler hem derleme izolasyonuyla hem **kaynak taramasıyla**
(`DailySourceGuard`, yorum/dizge ayıklayarak) korunur.

## 3. Çözülebilirlik

Sabit tahta, **rastgele doğma ve entropi KAPALI**. `DailyBoard.Shift`
`GridManager.Shift`'in kopyasıdır (duvara kadar kayma, tek hücrelik tarama
tekrarı, aynı hamlede ikinci birleşme yok). `DailySolver` **BFS** ile en kısa
çözümü bulur (durum = 16 hücre + hedef sayaçları; **düğüm sınırı**, saat
değil — cihazdan bağımsız). Hamle sınırı = en kısa + pay:

| Zorluk | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|
| Pay (sınır = en kısa + pay) | 6 | 5 | 4 | 3 | 2 |
| Oyalayıcı taş | 1 | 1 | 2 | 3 | 4 |
| En kısa çözüm üst sınırı | 9 | 10 | 11 | 12 | 14 |
| En kısa çözüm alt sınırı (Hedefli/Formül/Kaza) | 2 | 3 | 5 | 6 | 7 |
| En kısa çözüm alt sınırı (Eksik tarif/Zincir) | 3 | 4 | 5 | 6 | 7 |

Haftanın günü → zorluk: **Pzt 1 · Sal 2 · Çar 2 · Per 3 · Cum 4 · Cmt 4 · Paz 5**.

Her bulmaca **doğrulayıcıdan** (`DailyVerifier`) geçer: şema, çözülebilirlik,
çözümün yeniden oynatılması, pay, zorluk, türe özgü kurallar.

## 4. Kimya doğruluğu

Bilgi türleri (**Formül bilmecesi**, **Kazayı bul**) yalnızca katalogdaki
gerçek maddeleri kullanır; hiçbir bilgi uydurulmaz, her şey katalogdan türer.

- **Kararsız ara ürünler NH · C₂ · Fe₂** (8 Aralık 2026 kararı) ve onları içeren
  tarifler bu türlerde yoktur. Bayrak tek yerde (`RecipeCatalog.TileInfo.unstable`).
  Kararsız taş **hiçbir türde hedef olmaz**.
- Bilgi türlerinde tahtada kararsız taş bulunmaz ve **hamle sınırı içinde hiçbir
  yolda güvensiz tarif tetiklenemez** (tarama `ScanUnsafe`): oyuncu bilgi
  bulmacasında oyuncu bilmeden kararsız tür üretemez.
- **BULGU (kullanıcıya bildirim):** katalogdaki 21 tarifin **4'ü atom sayısını
  korumuyor** (girdilerdeki atomlar ≠ üründeki atomlar):

  | Tarif | Sorun |
  |---|---|
  | `C₂ + O₂ → CO` | girdide 2 C + 2 O, üründe 1 C + 1 O |
  | `Cl₂ + Na → NaCl` | girdide 2 Cl + 1 Na, üründe 1 Cl + 1 Na |
  | `H₂ + N₂ → NH₃` | Haber-Bosch: 2 H + 2 N → 3 H + 1 N (denklem dengelenmemiş) |
  | `NH₃ + O₂ → NO` | girdide 3 H + 1 N + 2 O, üründe 1 N + 1 O |

  Bunlar oyunda oyun sadeliği için böyle (oyun mantığı kapsam dışı, **değiştirilmedi**).
  Ama atom sayımına dayalı bilgi bulmacalarında (formül bilmecesi: "kaç atom içerir";
  kazayı bul: "elementler yoktan var olmaz") yanlış bilgi öğretirler; bu yüzden
  bu iki türden **dışlanırlar** (`DailyRecipe.KnowledgeSafe = kararsız değil ∧ atom
  korunuyor`). Bilgi türleri kalan **12 güvenli tarifle** kurulur. Diğer üç tür
  (Hedefli sentez, Eksik tarif, Zincir) oyun kuralını kullanır, bilgi iddiası taşımaz.
  Tarifleri düzeltmek **oyunun hissini ve dengeyi değiştirir** — ayrı onay turu ister.
- **Formül bilmecesi:** ipucu formülden **sayılan** atom sayısıdır (ör. "2 H · 1 O");
  ipucu hedefi **benzersiz** belirtmelidir (aynı sayıma sahip başka taş varsa üretilmez).
- **Kazayı bul:** deney kaydı gerçek tarifleri gösterir, **bir satırın ürünü
  yanlıştır** ve yanlış ürün girdilerde BULUNMAYAN bir element içerir (korunum
  ihlali). Oyuncu hatalı satırı bulur ve o adımın **doğru** ürününü üretir.

20 örnek bilgi bulmacası: `docs/DAILY_SAMPLES.md` (üreteçten yazılır, elle düzenlenmez).

## 5. Beş tür

| Tür | Oyuncu ne görür | Ne yapar |
|---|---|---|
| **Hedefli sentez** | tahta + 1–2 hedef (formül, adet) | hedefleri sınır içinde üretir |
| **Eksik tarif** | tahta + hedef + gizlenmiş bir tarif | gizli tarifi tahmin ederek hedefi üretir |
| **Formül bilmecesi** | tahta + atom sayımı ipucu (hedef adı verilmez) | ipucuyla hedefi bulur ve üretir |
| **Kazayı bul** | deney kaydı (bir satır yanlış) | yanlış satırı bulur, doğru ürünü üretir |
| **Zincir** | tahta + tek hedef (3 basamaklı tarif zinciri) | zinciri sırayla kurar |

Eksik tarifte gizli tarif **gerekli olmak zorundadır**: tarif hariç tutularak
çözücü koşturulur, sınır içinde çözülememelidir (doğrulayıcı kapısı).

Tür takvimi: numaralar **5'li bloklara** bölünür, her blok beş türün **karılmış bir
permütasyonudur** (blok no'sunun FNV karması); ardışık blokta aynı tür arka arkaya
gelirse ilk ikisi değiştirilir. Sonuç: art arda aynı tür yok, her 10 günlük pencerede
beş tür de var.

## 6. 730 günlük rapor (2027-01-01 …, katalog `645d930db75a185b`, üreteç 1)

Unity Editör, Mono (`NexumDaily.Report`; aynı sonuç dışarıdaki `dotnet` ölçümüyle de çıktı):

- **Çözülebilirlik: 730 / 730 (%100)**, doğrulama hatası 0, çözülemeyen 0,
  **benzersiz içerik 730/730**.
- **Süre:** toplam 184 ms, gün başına ort. **0,25 ms**, en kötü gün **15 ms**
  (en çok 134 tohum denendi; 287 371 düğüm). Cihazda anında.
- **Tür dağılımı:** Hedefli sentez 145 · Eksik tarif 146 · Formül bilmecesi 147 ·
  Kazayı bul 146 · Zincir 146.
- **Zorluk dağılımı (gün):** d1 104 · d2 208 · d3 104 · d4 210 · d5 104
  (haftanın günlerinden: Sal+Çar ve Cum+Cmt ikişer gün).
- **En kısa çözüm uzunluğu (ort. [aralık]):** d1 3,12 [2–9] · d2 3,86 [3–9] ·
  d3 5,98 [5–9] · d4 7,49 [6–12] · d5 8,83 [7–14]; yani zorluk arttıkça artıyor.
  Türe göre ort.: Hedefli 5,74 · Eksik tarif 6,36 · Formül 5,39 · Kaza 4,85 · Zincir 6,71.

Bu sayılar testte de basılır (`NEXUM_DAILY_730*` etiketleri) ve altı eşik olarak
korunur (çözülebilirlik, tür dengesi ≤3 fark, zorluk 2×, içerik ≥%98 benzersiz,
zorluk ortalamaları artan).

## 7. Sürüm politikası ve altın dosya

`docs/daily_golden.txt`: 60 tarih (epoch'tan 45 ardışık gün + 15 özel gün: yıl
sonları, 2028-02-28/29, 2028-03-01, 2100-02-28/03-01, 2400-02-29, epoch öncesi
günler) için **özet (hash)** ve kısa metin. Dosya başlığı: `generator`, `catalog`
(katalog parmak izi), `epoch`. **Yalnızca elle yazılır** (`NEXUM → Günlük Bulmaca →
Altın Dosyayı Yaz`); test hiçbir koşulda dosyayı kendisi güncellemez.

Bir özet kayarsa test düşer. Gerekçe iki kaynaktan biridir:

1. **Katalog değişti** (tarif/taş/formül): test ilk satırda söyler ("KATALOG
   DEĞİŞTİ"). Geçmiş bulmacaları korumak için **üreteç sürümü artırılır** ve eski
   sürümün katalog kopyası dondurulur.
2. **Üreteç/tablo değişti:** sürüm artırılır; eski sürümün kodu ve tabloları
   sürüm numarasıyla depoda kalır.

**Verilen karar / açık madde:** sürüm 1, **canlı katalogdan** türer (`RecipeCatalog`);
bunun yerine katalog **parmak izi** altın dosyada tutulur ve değişiklik gürültüyle
yakalanır. Dondurulmuş (gömülü) katalog kopyası sürüm 2 geldiğinde yazılır — şimdi
yazmak, hiç değişmemiş bir kopyayı ikinci bir doğruluk kaynağı yapardı.

## 8. Geliştirici paneli

`DevPanel` → "GÜNLÜK BULMACA": tarih kutusu, **bugün / −1 / +1**, **ÜRET**.
Rapor: özet (digest), tahta, hedefler, çözüm (yön dizisi), gizli tarif / ipucu /
kayıt (kaza satırı işaretli) ve doğrulayıcı sonucu ("SAĞLIKLI"). Yalnızca
Editör ve development build (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`); yayın
paketine girmez.

## 9. Kapılar

| Kapı | Nerede | Ne yakalar |
|---|---|---|
| Doğrulayıcı | `NexumValidation.Run` → `CheckDailyPuzzles` | altın dosya tutarsızlığı, önümüzdeki **60 günün** üretilememesi/çözülememesi, kaynak taraması, asmdef izolasyonu → **FAIL** |
| Testler | `DailyTests` | FNV/PCG vektörleri, takvim, aynı tarih→aynı bulmaca (iki bağımsız katalog, ters sıra, üç kültür), altın dosya, 730 gün, tür/zorluk, kimya kuralları, IDDFS çapraz sınama, dev panel, süre |
| Eşlik testi | `DailyParityTests` | benzetim = gerçek oyun: 120 rastgele tahta × 4 hamle hücre hücre, 24 gerçek bulmacanın çözümü gerçek oyunda adım adım + `totalSynthesis` eşitliği |

Her kapının **negatif kontrolü** vardır (testin içinde kasıtlı bozuk girdiyle
ya da temiz ağaçta kapıyı kıran bir değişiklikle): bkz. PR açıklaması.

## 10. Verilen kararlar (brifte sorulmadan karara bağlananlar)

1. **Epoch = 2027-01-01** (`DailyCalendar.Epoch`; ilk bulmaca no 1). Öncesi no ≤ 0.
2. **Tür takvimi:** 5'li karılmış bloklar (§5). Art arda aynı tür yok.
3. **Zorluk tablosu** `{1,2,2,3,4,4,5}` (Pzt…Paz) ve **pay tablosu** 6/5/4/3/2.
4. **Min/Maks en kısa çözüm** türe ve zorluğa göre (§3). İlk deneme tek tablo ile
   Zincir/Eksik tarifi fazla kolaylaştırıyordu, Hedefli sentez d1'de üretilemiyordu;
   sonuç türe göre tablodur.
5. **Tür tanımları** (§5), özellikle: Formül bilmecesi = atom sayımı ipucu;
   Kazayı bul = girdilerde olmayan element içeren yanlış ürün, hedef = doğru ürün;
   Eksik tarif = çözümde gerçekten **gerekli** gizli tarif; Zincir = plan yüksekliği 3.
6. **Bilgi güvenli tarif = kararsız değil ve atom korunuyor** → 12 tarif; 4 korunumsuz
   tarif dışlandı ve **bulgu olarak bildirildi** (§4); oyun tarif tablosuna dokunulmadı.
7. **Kararsız taş hiçbir türde hedef olmaz;** bilgi türlerinde sınır içinde
   güvensiz birleşme **ulaşılamaz** (tarama ile kanıtlanır).
8. **Canlı katalog + parmak izi**, dondurulmuş kopya sürüm 2'ye bırakıldı (§7).
9. **Düğüm sınırı** (saat değil) çözücüde; çözüm "kesin değil" ise bulmaca reddedilir.
10. **Yerel günü yalnızca `DailyService.Today()` okur;** üreteç saat okumaz.
11. **Hedef sayımı üretim olayıdır** (bölüm hedefleri gibi), adet 1–7.
12. **Altın dosya:** 60 tarih = 45 ardışık + 15 özel gün; yalnızca editör menüsüyle yazılır.
13. **RP kaynağı olarak bayrak KAPALI kalır** (`ResearchSources` değişmedi):
    günlük bulmaca RP arzı ve yeni harcama yerleri bir sonraki adımın işi
    (`docs/ECONOMY_PROPOSAL.md`, 2.6 "Faz 3 şartı"). Bu adım ekonomiye dokunmaz.

## 11. Bulmaca oyun ekranları (Faz 3 / 3.2)

Hub kartı 3.3'te AÇILDI (§13). Izgarasız türlere artık hub OYNA'dan da girilir.

### Nasıl çalışır

| Tür | Nerede | Nasıl |
|---|---|---|
| Hedefli sentez · Eksik tarif · Zincir | **Game sahnesi, bulmaca modunda** (yeni sahne yok) | `PuzzleMode` açılır, `Game` yüklenir; tahta üreteçten gelen SABİT tahta, hedefler bulmacanın hedefleri |
| Formül bilmecesi · Kazayı bul | **MainMenu**'de `PuzzlePanel` | seçenekli panel; seçenekler `DailyChoices`'ten (deterministik, katalogdan) |

**Bulmaca modu** (`Assets/Scripts/Puzzle/PuzzleMode.cs`) yalnızca Game sahnesinde yaşar;
başka sahne yüklenince `AppBootstrap` kapatır. Açıkken: doğma ve melez doğma yok,
katalizör şarjı yok, geri al / ipucu / Joker yok, oyun modu ayardan bağımsız Normal.
Hamle sayacı "kullandığın / sınır" (`MoveCount`, tek biçim) ve **kazandıran hamle de sayılır**
(kazanma kontrolü `Shift`'in ortasında çalışır; karar `PuzzleMode.Evaluate`'te, hamle
sayıldıktan sonra verilir). Hamle sınırı dolunca ya da tahta kilitlenince (dolu + birleşme
yok; kilit ölçütü yok edilen taşlar yüzünden bir kare sonra bakılır) başarısız.

**Oyun koduna dokunuşlar (hepsi `PuzzleMode.Active` koruyucusu arkasında; normal bölümde
davranış birebir aynı):** `GridManager` (Start'ta sabit tahta, Shift'te doğma/katalizör/
keşif/`totalSynthesis`/kombo yazısı kapalı, kazanmada `NoteSolved`, undo/ipucu çağrıları
yok sayılır), `LevelManager.Awake` (hedefler yalnızca BELLEKTE değişir; sahne yeniden
yüklenince asıl hedefler döner), `UIManager` (deney föyü açılmaz, hedef kutuları
serbest-mod ayarı yüzünden gizlenmez), `BackButtonHandler` (sonuç kartı / panel).

**İzolasyon (en kritik kural):** bulmaca modu kayda HİÇBİR ŞEY yazmaz: ömür boyu sayaçlar,
tarif keşfi, XP, RP, yıldız, rozet, kaza sayacı, açılan bölüm. Ölçüm:
`PuzzleModeTests.Izolasyon_BesTur_Cozulunce_KayitBirebirAyniKalir` — beş türün hepsi
çözülür (ızgara türleri gerçek sahnede çözümle, ızgarasızlar panelde yanlış + doğru
cevapla), bir başarısızlık + tekrar dene yapılır; bellekteki kayıt JSON'u ve diskteki ham
metin birebir aynı kalır. Ödüller 3.4'te tasarlanacak.

### Ekranlar

- **Üst bant** (`PuzzleHud`, Game'de `Canvas/SafeAreaRoot/PuzzleHud`): tür adı, "No N tarih",
  "HAMLE" + "kullandığın / sınır". ScoreButton'ın satırında durur; skor, geri al, ipucu,
  Joker ve basınç göstergesi bulmacada gizlenir. Eksik tarif türünde tahtanın altında tarif
  defterindeki dille "Eksik tarif: ? + ? → ?" (`ReactionText`).
- **Sonuç kartı** (`PuzzleResultPanel`, Canvas'ın son çocuğu): ÇÖZÜLDÜ / HAMLE BİTTİ /
  TAHTA KİLİTLENDİ; tür, hamle/sınır; TEKRAR DENE ve ANA MENÜ. **Ölçülü kutlama:** sabit
  alfalı düz perde, tek seferlik kart ölçek tween'i (süre temadan), parlama yok.
- **TEKRAR DENE:** aynı sahne yeniden yüklenir, tahta baştan kurulur, sayaç sıfırlanır;
  sınırsız, ceza yok, kayda yazılmaz.
- **Izgarasız panel** (`PuzzlePanel`): Formül bilmecesi = atom sayıları ipucu + 4 seçenek
  (1 doğru + 3 kararlı çeldirici; çeldiricinin atom sayımı ipucundan FARKLI → ipucu doğru
  okununca tek seçenek uyar). Kazayı bul = deney kaydı satırları denklem olarak; hatalı
  satıra dokunulur. Yanlış cevap: sınırsız tekrar, ceza yok. Doğru cevap: sonuç kartı
  (tür, deneme sayısı, doğru cevap — hata satırında hangi elementin girdilerde olmadığı).
  **Bilgi yalnızca katalogdan:** formüller taş sembolleri (`<sub>`), denklemler
  `ReactionText`, açıklamalar katalogdaki tariften; hiçbir kimya metni uydurulmadı.

### Geliştirici panelinden açma

Logoya 5 kez dokun (3 sn içinde) → **GÜNLÜK BULMACA** bölümü: tarih kutusu, **Hedefli /
Eksik / Zincir / Formül / Kaza** (seçili günden sonraki ilk o türün gününe atlar),
**BUGÜNÜN BULMACASINI AÇ**, **SEÇİLİ GÜNÜ AÇ**. Izgara türleri Game'i bulmaca modunda yükler;
ızgarasız türler MainMenu'deki paneli açar (Game'deyken önce menüye gidilir).

### Verilen kararlar

1. **Sahne yok, mod var:** ızgara türleri aynı Game sahnesinde; `PuzzleMode` statik durum,
   sahne yeniden yükleme = tekrar dene. Gerekçe: ikinci bir sahne tahta/giriş/animasyon
   kodunu ikiye bölerdi ve "benzetim = gerçek oyun" (§9) eşliğini zayıflatırdı.
2. **Izgarasız türler MainMenu'de, brifteki gibi** (3.1'de bunları Game'de kurmayı
   düşünmüştüm; brif MainMenu dedi). Panel erişim kararı: yalnızca MainMenu (Game'de işi
   yok), bugün yalnızca geliştirici panelinden; hub girişi 3.3'te. Oyun içinden giriş
   eklenirse `PuzzlePanelBuilder.Scenes`'e Game eklenir.
3. **Hedefler bellekte değişir:** `levels[i].levelGoals` bulmaca hedefleriyle değiştirilir
   (sahne dosyası değişmez), böylece hedef kutuları ve kazanma kontrolü hiç dokunulmadan
   çalışır.
4. **Kazanma kararı hamle sayıldıktan sonra** (`solvedPending`); son izinli hamlede hedef
   tamamlanırsa bulmaca ÇÖZÜLMÜŞTÜR.
5. **Kombo yazısı bulmacada kapalı** (üst bant aynı şeridi kullanıyor); kombo sesi/titreşim kalır.
6. **Başarısızlık ölçütleri:** hamle sınırı dolu VEYA tahta dolu + birleşme yok. Boş
   hücreli ama hiçbir hamlenin değişiklik yapmadığı nadir durum ayrı yakalanmaz (oyuncu
   TEKRAR DENE'yi duraklat menüsünden de bulur).
7. **Izgarasız türlerde hamle sınırı ve üretilen tahta kullanılmaz** (üreteç çıktısı aynı
   kaldı); sonuç kartı hamle yerine deneme sayısını gösterir.
8. **Çeldirici seçimi** `DailyChoices` içinde, üreteç özetine/altın dosyaya dokunmaz;
   tohum = bulmaca özeti + üreteç sürümü.
9. **Yeni metinler** `CodeStrings` + `tr.json/en.json` (İngilizce şimdilik Türkçe tohum,
   Faz 6). "imkânsız" → "yanlış": `â` glifi font atlasında yok (atlas kapsam testi yakaladı).

### Kapılar (3.2)

`PuzzleModeTests` (gerçek sahnede 3 tür × 3 çözüm, izolasyon, başarısızlık + tekrar dene,
normal bölüme dönüş, 730 günde seçenek/kayıt kontrolleri), `PuzzleFitTests` (4 canvas ×
tr+en %85 doluluk + genişlik, güvenli alan, çakışma, dokunma alanı ≥144 ve kesişmeme),
mevcut `ContrastTests` / `AtlasCoversAllDisplayedTextTests` / `WiredButtonTests` /
`TouchTargetTests`, doğrulayıcı, kurucu sapma taraması.

## 12. Sonraki adımlar (bu PR'ın dışı)

- Ödüller (RP, rozet), RP arzı + yeni harcama yerleri BİRLİKTE (3.4).
- Dört korunumsuz tarifin düzeltilmesi (oyun dengesi kararı; ayrı onay).
- Sürüm 2'de dondurulmuş katalog kopyası.
- İngilizce: `puzzle.*` ve çoğu `hub.*` anahtarı hâlâ Türkçe (Faz 6 çeviri turu).

## 13. Seri, takvim, Donmuş Numune, hub kartı (Faz 3 / 3.3)

**Kayıt (v8).** `dailySolvedDays`, `streakCurrent`, `streakLongest`, `streakLastDay`,
`freezeUsedMonths`, `latestUtcSeconds`, `freezeNoticePending`. Geriye dönük doldurma yok.
Seri ve takvim TEK kayıttan okunur.

**Seri kuralı (`Daily/DailyStreak`, SAF C#).** Yalnızca BUGÜNÜN bulmacası BUGÜN çözülünce
ilerler; arşiv çözümü takvimi doldurur, seriyi ilerletmez. Bir gün atlandıysa ve atlanan
günün ayının Donmuş Numune hakkı varsa Numune otomatik devreye girer (ayda bir, birikmez,
bilgi hub'da bir kez); ≥2 gün atlama ya da hak yok = seri 0, en uzun seri kalır; seri
yokken Numune yakılmaz.

**Saat.** `IDailyClock` tek kapı; cihaz saatini yalnızca `SystemDailyClock` okur. Saat görülen
en ileri UTC'nin 1 saatten fazla gerisindeyse seri ilerlemez ve Numune kullanılmaz (takvim
yine dolar). Geliştirici panelindeki sahte saat bu korumayı DELMEZ.

**Takvim (`UI/CalendarPanel`, yalnız MainMenu).** Beş durum: çözüldü / kaçırıldı / bugün /
bugün çözüldü / kilitli. Pzt başlangıçlı 7×6 ızgara. Epoch (2027-01-01) öncesinde yalnızca
bugünün ayı görünür, geçmiş günler kilitli, gezinme kapalı. Dokununca `DailyLauncher.Open`;
kilitli günde neden yazar.

**Hub.** Günlük kart KENDİ tam genişlik satırında (OYNA + TAKVİM). Yükseklikler: günlük 210,
ikili 170, mod 160, bilgi 170, aralık 20, üst pay 50; hepsi açıkken toplam ≤ 1920. Üstteki
şeritte kısa "Seri N" rozeti. Numune bildirimi tür/durum satırlarının yerine bir kez geçer.

**Profil.** `HubFeatures.Streak` AÇIK. "SON 30 GÜN" ızgarası (son hücre = bugün) + özet satırı;
hiç çözüm yoksa "Seri henüz başlamadı".

**Geri tuşu.** `MainMenuManager.GoBack()` açan ekrana döner (`openedFrom`). Önceki hata:
hub'dan açılan Laboratuvarım'ın ekrandaki geri butonu `BackToMainMenu` çağırıyordu.

**Font kapısı.** Sözlükteki her karakter üç Oxanium atlasında olmalı (`NexumFontGate`).
`â î û Â Î Û` atlasa eklendi; "imkânsız" yazımı geri getirildi.

**Ölçüm.** Tam süit grafikli, doğrulayıcı OK 0 uyarı, kurucu taraması 0 sapma. Negatif
kontroller (temiz ağaçta, her biri geri alındı): Numune korumasını kaldırmak 8 test düşürdü;
saat geri alma kontrolünü kaldırmak 5; geri tuşu düzeltmesini geri almak 3; atlas dışı karakter
(U+2603) hem doğrulayıcıyı (FAIL) hem `AtlasCoversAllDisplayedTextTests`'i düşürdü.
Render'lar: `docs/device-shots/takvim-*`, `ana-menu-gunluk-*`, `ana-menu-numune-*`,
`profil-seri-*` (tr + en, dört canvas boyutu).

## 14. Ödüller, RP harcaması, Donmuş Numune alımı (Faz 3 / 3.4)

**Tek kaynak:** `Progression/DailyRewardTable` (XP, RP, kilometre taşı, numune fiyatı/tavanı);
`Core/DailyRewards` çözüm yollarını (`PuzzleMode.Evaluate`, `PuzzlePanel.Choose`) takvim +
ödül + rozet + ay işaretine tek çağrıda bağlar. **Çağrı sırası zorunlu:** önce
`DailyProgress.RecordSolved`, sonra `Claim` (`DailyRewards.Solved` ikisini sırayla yapar).

| | canlı (bugünün bulmacası) | arşiv (geçmiş gün) |
|---|---|---|
| XP | Pzt–Sal 15 · Çar–Per 20 · Cum–Cmt 25 · Paz 30 | canlının yarısı |
| RP | +3 | 0 |

Haftanın günü bulmacanın KENDİ gününün haftanın günüdür (arşivde de o günün zorluğu).
**Her tarih bir kez ödenir** (`dailyRewardDays`); tekrar dene / yeniden çözüm / önce arşiv sonra
"bugün" ikinci ödeme değildir. **Saati geri alınmış oturumda ödül, rozet ve ay işareti YOK ve
defter tüketilmez** (saat düzelince aynı gün hâlâ ödenebilir; dürüst oyuncu cezalanmaz). Gelecek
gün ödenmez.

**RP'nin ikinci defteri yok.** Canlı ödenen günler `dailyRewardLiveDays` listesidir; RP
`liste × 3` olarak TÜRETİLİR (`ResearchService.Derive`). Değişmez aynen geçerli:
`bakiye + harcanan = türeyen` (`DailyRewardTests.RpDegismezi_…`); harcanan artık numune alımını da içerir
(`freezePurchased × 30`).

**Rozetler.** 7 / 30 / 100 gün seri rozetleri açıldı; RP'leri genel 20 değil **10 / 25 / 50**
(`ResearchTable.BadgeRpFor`). "Günlük Bulmaca ×10" rozeti (çözülen gün sayısı ≥ 10, arşiv dâhil)
**0 RP** verir. Rozet XP vermez. Koşul `Badges.EvaluateDaily(enUzunSeri, çözülenGün)` — kayıttaki
kesinleşmiş değerler parametre olarak gelir; açılışta (`ProgressionBootstrap`) da çalışır.
**Günlük rozetler SONLU arz tavanına (576 RP) sayılmaz** (`Badges.FiniteAvailableCount`): onlar
günlük oynamaya bağlı akıştır; liste 560 RP / tavan 576 RP (%97,2) aynen geçerli.

**Ay tamamlama.** Bir takvim ayının oynanabilir (epoch ≥ 2027-01-01) bütün günleri çözülünce
(arşiv dâhil) `completedMonths`'a "yyyy-MM" yazılır, takvim ay başlığında "TAMAMLANDI" işareti
görünür; XP/RP vermez (özel ansiklopedi kartı Faz 4).

**Donmuş Numune alımı.** Laboratuvarım → Laboratuvar Donanımı'nda yükseltmelerle aynı kurallarla
satır: 30 RP, en fazla 2 stok (dolu = "DOLU", RP harcanmaz), onay kartından geçer, İADE YOK.
Kullanım sırası: **önce ayın bedava hakkı, sonra stok** (`DailyStreak.Reconcile`). Numune
`UpgradeTable`'ın DIŞINDADIR (tüketim malzemesi; basamak/ölçüm tablosuna girmez) — liste hesabı
(560 RP) değişmedi. Takvim özetinde stok >0 ise "Yedek: N".

**Kayıt v9.** `dailyRewardDays`, `dailyRewardLiveDays`, `completedMonths`, `freezeStock`,
`freezePurchased`. Geriye dönük doldurma YOK (v8 oyuncularının eski çözümleri ödenmez; ödül
bugünden itibaren). Bulmaca modu izolasyonu: modun kayda yazabildiği ALANLAR artık günlük alanlar
(3.3) + yalnızca ödül alanları (XP, RP, rozet, ödenen günler, tamamlanan aylar, numune stoğu);
keşif, `totalSynthesis`, yıldız, bölüm verisi, quiz, ömür boyu sayaçlar AYNEN dokunulmaz
(`PuzzleModeTests.Izolasyon_…` maskeyi buna göre günceller).

**Benzetim (`Tools/sim_daily.py`, 300 tohum; tam tablo `docs/daily_rewards_sim.md`).** Dört oyuncu,
30 ve 90 gün. Hedefler:
- **H1** her gün oynayanın 30 günlük günlük RP'si ≤ listenin %25'i (140): **125 → TUTTU** (×10 rozeti 0 RP
  olduğu için; 5 RP verseydi 145 çıkıp tutmayacaktı);
- **H2** yalnız bulmacayla 90 günde Nobel Adayı (4000 XP) mümkün değil: üst sınır **1920 → TUTTU**;
- **H3** hafta sonu oyuncusu numune alabilir: yalnız günlük RP'si **35. günde 30'a ulaşır → TUTTU**
  (bölüm RP'si dâhil 6. gün).
Değer ayarı gerekmedi. **Gözlem:** her gün oynayan 30. günde 560 RP'lik listeyi tamamlıyor (günlük + bölüm);
sonrasında günlük RP'nin tek harcama yeri numune (≤ 2 stok) — **RP sessizleşir; Faz 4 yeni harcama
yerleri getirmek zorunda.**

### Verilen kararlar (3.4)
- Seri rozet RP'si genel 20'nin ÜSTÜNE eklenmez, onun YERİNE geçer (10/25/50).
- ×10 rozeti 0 RP (H1 için; aksi hâlde 145 RP).
- Saati geri alınmış oturumda ödül yok ve defter tüketilmez; rozet ve ay işareti de bu oturumda
  değerlendirilmez (takvim yine dolar).
- Ay tamamlama işareti bir METİN etiketi ("TAMAMLANDI", palet rolü `success`), yeni sprite değil
  (görsel yalnız kit üretecinden gelir).
- Numune `UpgradeTable` dışı ayrı satır; `upgradeTiers` listesine dokunulmaz.
- Epoch öncesi günler ay tamamlamaya sayılmaz.
- Ödül metni sonuç kartında TEK blok (ödül satırı + yeni rozet + ay), yoksa satır gizli.
- Saat ileri alınırsa (çevrimdışı) tespit edilemez — seri kuralıyla aynı sınır.

### Kapılar (3.4)
`DailyRewardTests` (bir kez ödeme, arşiv yarım XP + 0 RP, geri alınmış saat, 7/30/100 + ×10, ay
tamamlama, numune alımı / tavan / kullanım sırası, RP değişmezi, v8→v9 göçü); izolasyon testi;
`ResearchTests`/`BadgeTests`/`LabEquipmentTests` güncellemeleri. Negatif kontroller (temiz ağaçta,
her biri geri alındı): tek seferlik koruması kaldırılınca 3 test, arşiv RP=0 kuralı kaldırılınca
6 test, stok tavanı kaldırılınca 1 test düştü.
Render'lar: `docs/device-shots/bulmaca-cozuldu-*`, `bulmaca-cozuldu-ay-rozet-*`,
`bulmaca-formul-cozuldu-*`, `bulmaca-kaza-cozuldu-*`, `takvim-ay-tamam-*`, `donanim-*`,
`donanim-numune-*`, `profil-rozetler-*` (tr + en, dört canvas boyutu).

## 15. Hatırlatma ve paylaşım (Faz 3 / 3.5)

**Çekirdek (`Nexum.Notify` asmdef, motor tipi YOK):** `INotifier` (gerçek: `AndroidNotifier` = paket
`com.unity.mobile.notifications` **2.4.3** — 2.5.0 Unity 6 ister; test: sahte), `ReminderTable`
(07:00–23:00, 30 dk, varsayılan 20:00, ufuk 7 gün), `ReminderPlanner` (SAF), `ReminderService`
(açık/kapalı, izin, oturum sayacı, gerekçe kartı kuralı, `Replan`). `ReminderBootstrap` açılışta, odak
dönüşünde, çözüm olayında ve saat/gün/dilim değişince `Replan` çağırır: ÖNCE hepsini iptal eder, sonra planlar.

**Kurallar:** günde en fazla 1 bildirim; bugün çözüldüyse ya da bugünün saati geçtiyse bugünkü yok; kapalıyken ve
izin yokken 0; reddedilmişte 0 ve kendiliğinden yeniden SORULMAZ (yalnız Ayarlar'da anahtar açılınca). İzin
gerekçe kartı ilk oturumda YOK, ikinci oturumda bir kez (açılırken "gösterildi" işaretlenir; ŞİMDİ DEĞİL ve geri
tuşu = bir daha kendiliğinden çıkmaz). Android 13 altında izin istenmez. Kesin alarm YOK
(`exact_scheduling = 0`, `SCHEDULE_EXACT_ALARM`/`USE_EXACT_ALARM` yok); bildirim hassas olmayan zamanlamayla gelir.
`RECEIVE_BOOT_COMPLETED` korundu (yeniden başlatmada paket planı geri yükler).

**Metin:** başlık "NEXUM · Günlük deney" / "NEXUM · Daily experiment"; gövde seri 0'da nötr ("Bugünün deneyi seni
bekliyor."), seri canlıyken ve yalnızca ilk girişte "Serin {0} gün — …"; bulmacanın içeriği (element, formül,
cevap) ASLA; ateş emojisi yok.

**Paylaşım (`Daily/DailyShare.Compose`, SAF):** satır 1 `NEXUM #N · <tür adı>` (N = epoch'tan beri gün + 1);
satır 2 ızgara türlerinde 🟦 kullanılan / ⬜ kullanılmayan + "✅ 4/6 hamle", ızgarasız türlerde ❌ yanlış denemeler
sonra ✅; satır 3 tarih (ISO), seri ≥ 2 ise "⚗️ Seri N". Element/formül/ürün/tarif adı ASLA yazılmaz; mağaza
bağlantısı yok (Faz 7). Emoji YALNIZCA bu sınıfta (oyun içinde gösterilmez). Eylem (`DailyShareActions`): panoya kopyala +
Android paylaşım menüsü (mevcut NativeShare eklentisi) + "Kopyalandı" bildirimi. PAYLAŞ yalnızca çözülünce görünür;
arşiv bulmacaları da paylaşılabilir.

**Kayıt v10:** `sessionCount`, `reminderEnabled` (0), `reminderMinutes` (1200), `notifPermission` (0/1/2),
`reminderPromptShown`; geriye dönük doldurma yok. Bulmaca izolasyon maskesi bu alanları kapsamaz (bulmaca modu yazmaz).

**Ekranlar:** Ayarlar'a tek satır "HATIRLATMA ›" (değer yazısı Kapalı / 20:00); aç/kapa + ‹ saat › ayrı
`ReminderPanel`'de (Ayarlar kartına ikinci satır sığmadığı için; kart içerik yüksekliği 1706); gerekçe kartı
`ReminderPrompt` modal. **Panel erişimi:** yalnızca MainMenu (`ReminderBuilder.Scenes`), oyun içinden açma yolu yok;
geri tuşu/butonu Ayarlar'a döner (`GoBack`). Sonuç kartları 760×1040'a büyüdü; PAYLAŞ, TEKRAR DENE/ANA MENÜ'nün
üstünde, "Kopyalandı" bandı kartın dışında (altında).

**Manifest kapısı (iki katman):** (1) `NexumValidation` içinde kaynak taraması — proje, paket önbelleği,
`.aar` manifestleri, bildirim paketi ayarlarından türeyen izinler, `forceInternetPermission`; beyaz liste dışı izin
FAIL; (2) `NexumBuild` APK üretince `aapt2 dump permissions` karşılaştırması. Kanıt: `docs/manifest_3_5.md`
(Gradle birleşmiş manifesti, birebir). Unity'nin eklediği `VIBRATE` hiçbir tarama kaynağında yok; yalnız APK/birleşmiş
manifest katmanı görür.

**Ölçüm:** tam PlayMode (grafikli) 493/493 (29 yeni: `ReminderTests`, `DailyShareTests`); doğrulayıcı OK 0 uyarı;
kurucu taraması 0 sapma; dört kurucu ikinci koşuda boş diff. **Negatif kontroller (temiz ağaç, her biri geri alındı):**
(a) planlayıcıda "bugün çözüldü" koşulu çıkarıldı → 5 test düştü; çözüm olayı kancası boşaltıldı → 1 düştü;
(b) paylaşım metnine ürün adı eklendi → 4 düştü (sızıntı testi dâhil); (c) `POST_NOTIFICATIONS` beyaz listeden
çıkarıldı → `NEXUM_VALIDATION: FAIL Manifest izni beyaz listede değil`. (c)'nin dürüst notu: "dosya ekleyip izin
sızdırma" yerine beyaz listeden çıkarma kullanıldı (dosya silmek yasak; eklenen dosyayı geri almak silmedir) —
aynı FAIL yolunu çalıştırır. **Android derlemesi:** imzalı paket batch modda alınamadı (keystore şifreleri depoda yok,
beklenen); imzasız Gradle dışa aktarımı IL2CPP ile başarılı (0 hata) ve birleşmiş manifest okundu.

**Cihazda bakılacaklar** — bkz. `docs/RELEASE_CHECKLIST.md` 1.7. Bilinen kozmetik: ana menüdeki sonuç kartında
"Kopyalandı" bandı kısa süre hub ikonunun üstüne biner (geçici, dokunma alanı değil).
