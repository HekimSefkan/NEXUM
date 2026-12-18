# NEXUM – Claude Çalışma Notları

## Proje
- **Motor:** Unity 2022.3.62f3 (`ProjectSettings/ProjectVersion.txt`)
- **Tür:** 2D mobil (Android, dikey) kimya temalı bulmaca oyunu
- **Özet:** 4x4 grid üzerinde temel elementler (H, O, C, N, Na, Cl, Fe, Ca) kaydırılarak tarif tablosuna göre bileşiklere dönüştürülür. 7 level var; her levelin kendi spawn ağırlıkları ve hedef bileşikleri bulunur. Normal / Sınav / Serbest modları, undo, ipucu asistanı, entropi cezası ve quiz ile canlanma sistemi vardır. Ana menüde kayıt, profil, ansiklopedi, nasıl oynanır ve ayarlar panelleri bulunur.
- **Bağımlılıklar:** DOTween (`Assets/Plugins/Demigiant`), TextMeshPro (`Assets/TextMesh Pro`), uGUI. Girdi: eski Input Manager.
- **Sahneler:** `MainMenu.unity` (build 0), `Game.unity` (build 1). Her ikisinde Canvas → `Background` + `SafeAreaRoot` (+ Game'de tam ekran paneller) yapısı var.

## Klasör yapısı
```
Assets/
  Art/
    Atlases/         Sprite Atlas V2 asset'leri (NexumAtlasBuilder üretir)
    Avatars/         Mentor portreleri
    Figures/         UI görselleri
    Icons/           Uygulama ikonu görselleri (Tools/generate_icons.py üretir)
  Audio/
    Voice/           Müzik ve efekt sesleri
  Data/
    Facts/           ChemistryFact asset'leri
    Quizzes/         ChemistryQuiz asset'leri
  Editor/            AutoAnchorTools.cs, FontReplacerWindow.cs, NexumValidation.cs (editör araçları)
  Fonts/             Orbitron / Oxanium TTF + TMP SDF asset'leri
  Plugins/Demigiant/ DOTween
  Prefabs/           Tile_*.prefab (elementler/bileşikler), BeakerGoalPrefab, ComboTextPrefab, ElementCard, MergeParticle
  Resources/         SADECE kodla yüklenenler
    Elements/        ElementData asset'leri (Resources.LoadAll<ElementData>("Elements"))
    DOTweenSettings.asset  (DOTween kendi yükler)
  Scenes/            MainMenu, Game, SampleScene
  Scripts/           Oyun scriptleri (aşağıda)
    Progression/     Nexum.Progression asmdef: XP, rütbe, rozet kuralları
  TextMesh Pro/      TMP Essentials
Tools/               Unity dışı araçlar
  generate_icons.py  Uygulama ikonu + mağaza görselleri üreteci (Python + Pillow)
  store/             Mağaza görselleri; build'e girmez (önizlemeler git'te yok sayılır)
docs/                Belgeler (privacy-policy GitHub Pages ile yayınlanır)
  STATUS.md            Projenin güncel durumu ve açık maddeler — yeni oturumda ilk okunacak
  privacy-policy.html  Gizlilik politikası (TR + EN)
  RELEASE_CHECKLIST.md Yayın kontrol listesi
NEXUM stuff/         Ham kaynaklar, APK, PDF'ler (git'te ignore edilir, Unity dışı)
```

## Scriptler
| Script | Görevi |
|---|---|
| `GridManager` | Grid, kaydırma, birleşme tarifleri, spawn, undo, ipucu, entropi, game over / kazanma kontrolü |
| `GameManager` | Klavye + swipe girdisi, skor, Joker modu |
| `LevelManager` | Level verileri, ağırlıklı rastgele spawn, hedef sayaçlarını sıfırlama |
| `UIManager` | Oyun içi paneller: hedef beherleri, quiz/revive, pause, tutorial, basınç göstergesi, kombo yazısı |
| `TileInteraction` | Joker modunda dokunulan taşı puan karşılığında siler |
| `AudioManager` | DontDestroyOnLoad müzik/efekt yöneticisi (MainMenu sahnesinde) |
| `MainMenuManager` | Ana menü panelleri arasında DOTween geçişleri |
| `LevelMenuManager` | Level kilitleri ve buton görselleri |
| `RegistrationManager` | İlk kayıt: isim, e-posta doğrulama, mentor seçimi, kimlik kartı animasyonu |
| `ProfileManager` | Profil kartı, istatistikler, e-posta ekleme |
| `SettingsManager` | Oyun modu, ses toggle'ları, ilerleme sıfırlama |
| `EncyclopediaManager` | ElementData'lardan ansiklopedi kartları üretir |
| `HowToPlayManager` | Nasıl oynanır pop-up'ları |
| `ElementData` / `ChemistryFact` / `ChemistryQuiz` | ScriptableObject veri sınıfları |
| `Editor/AutoAnchorTools` | Editör aracı: seçili RectTransform'ların anchor'larını köşelerine taşır |
| `Editor/FontReplacerWindow` | Editör aracı: sahnedeki TMP fontlarını isim kurallarına göre değiştirir |
| `Editor/NexumValidation` | Editör aracı: batch mode sahne/prefab doğrulaması (kaydetmez) |
| `Editor/NexumAtlasBuilder` | Editör aracı: Sprite Atlas V2 asset'lerini üretir (tekrar çalıştırılabilir) |
| `Editor/NexumBuild` | Editör aracı: batch mode Android APK + AAB build'i ve BuildReport ölçümü |
| `Editor/NexumIconSetup` | Editör aracı: Android ikon slotlarını PlayerSettings API'siyle doldurur |
| `Editor/NexumSplashSetup` | Editör aracı: açılış ekranına NEXUM logosunu ekler |
| `Editor/NexumScreenshot` | Editör aracı: Play modunda Game view'ı PNG'ye kaydeder (mağaza görüntüleri) |
| `Core/AppBootstrap` | Sahneye eklenmeden çalışır: 60 FPS, sahne yüklenince timeScale=1, arka planda PlayerPrefs.Save |
| `Core/SafeArea` | RectTransform'u Screen.safeArea'ya göre anchor'lar (sahneye Editor'de eklenir) |
| `Core/BackButtonHandler` | Sahneye eklenmez: Android geri tuşunu (Escape) tüm ekranlarda yönetir |
| `Core/ProgressionBootstrap` | Sahneye eklenmez: XP kurallarını oyun içeriğine bağlar (defter doldurması → XP hesabı → rozetler) |
| `Progression/ProgressionTable` | XP miktarları, yedi rütbe ve eşikleri; `XpSources` bayrak tablosu |
| `Progression/ProgressionService` | XP muhasebesi: kazanç, çiftlik koruması, kutlama bayrağı, geriye dönük hesap |
| `Progression/BadgeTable` | Dokuz rozet, koşulları ve "kazanılabilir mi" bayrağı |
| `Progression/ResearchTable` | RP miktarları, bölüm puan payı tavanları, arz tavanı hesabı; `ResearchSources` bayrak tablosu |
| `Progression/ResearchService` | RP muhasebesi: XP defterlerinden TÜRETİLİR (ikinci defter yok), `Derive` / `Reconcile`, geriye dönük doldurma |
| `Progression/UpgradeTable` | Yükseltmeler: fiyat ve değer tabloları — TEK kaynak (oyun ve ekran buradan okur) |
| `Progression/UpgradeService` | Satın alma, basamak ve değer okuma, sınav modu kapısı (`ActiveFor`) |
| `UI/LabEquipmentSection` | Laboratuvarım içindeki "Laboratuvar Donanımı" bölümü + satın alma onay kartı |
| `UI/UpgradeText` | Yükseltme ad ve etki cümlesi ("5 → 4" kalıbı `ReactionText`'ten) |
| `Editor/UIBuilder/LabEquipmentBuilder` | Donanım bölümünü ve onay kartını kurar (yalnızca MainMenu) |
| `Progression/StarRules` | Üç yıldızın koşulları ve bölüm başına hamle sınırları |
| `Progression/StarService` | Yıldız muhasebesi: en iyi sonuç, yıldız XP'si, geriye dönük hesap |
| `UI/LevelNodeStars` | Bölüm haritası düğümündeki üç yıldız (kayıttan doldurur) |
| `Editor/UIBuilder/LevelMapStarsBuilder` | Harita düğümlerine yıldız satırı kurar |
| `UI/RankUpPanel` | Rütbe atlama kutlaması (iki sahnede kurulu, dokununca kapanır, bir kez) |
| `Editor/UIBuilder/RankUpPanelBuilder` | Kutlama panelini MainMenu ve Game sahnelerine kurar |
| `UI/LevelChapters` | Fasıl → bölüm eşlemesi (tek kaynak; boşluk/örtüşme kontrollü) |
| `UI/LevelPlan` | Bölümün hedefleri ve gereken tepkimeleri (üretim grafiğinden türetir) |
| `UI/LevelProgress` | Bölümün hâli (kilitli/açık/tamamlandı), sıradaki bölüm, en az yıldızlı bölüm |
| `UI/MoveCount` | Hamle sayacının tek biçimi ("kullandığın / sınır") |
| `UI/LevelMapPanel` | Bölüm haritası: düğümleri çizdirir, sıradaki bölüme kaydırır, kilit mesajı |
| `UI/LevelNodeView` | Harita düğümünün üç hâli (tamamlandı / sıradaki / kilitli) |
| `UI/LevelPreviewCard` | Bölüm önizleme kartı: hedefler, gereken tepkimeler, yıldızlar, en iyi sonuç |
| `UI/ScrollKeepsOwnPosition` | İşaret: bu ScrollRect kendi konumunu yönetir (panel açılışında sıfırlanmaz) |
| `Editor/UIBuilder/LevelMapBuilder` | Bölüm haritasını kurar (fasıllar, satırlar, önizleme kartı) |
| `Daily/*` (`Nexum.Daily` asmdef) | Günlük bulmaca çekirdeği, SAF C# (motor/oyun derlemesine bağlı değil): `DailyDate` takvim, `DailyHash` FNV-1a, `DailyRng` PCG32, `DailyCatalog` tarif/taş görünümü, `DailyBoard` kaydırma benzetimi, `DailySolver` BFS, `DailyGenerator`, `DailyVerifier`, `DailyTables` (tek tablo kaynağı), `DailyGolden`, `DailySourceGuard` |
| `Core/DailyService` | Günlük bulmaca köprüsü: yerel günü OKUYAN tek yer (`Today`), `RecipeCatalog` → `DailyCatalog` |
| `Editor/NexumDaily` | Altın dosya / örnek yazımı, 730 gün raporu, doğrulayıcı kapısı (`NexumValidation.CheckDailyPuzzles`) |
| `Daily/DailyChoices` | Izgarasız türlerin seçenekleri (Formül bilmecesi çeldiricileri, Kazayı bul açıklaması); deterministik, katalogdan, üreteç çıktısına dokunmaz |
| `Puzzle/PuzzleMode` | Bulmaca modu (statik): Game sahnesinde sabit tahta, hamle sayacı, çözüldü/başarısız kararı; kayda HİÇBİR ŞEY yazmaz; Game dışı sahnede `AppBootstrap` kapatır |
| `Puzzle/PuzzleHud` · `Puzzle/PuzzleResultPanel` | Game'de üst bant (tür, no/tarih, hamle, eksik tarif satırı) ve sonuç kartı (TEKRAR DENE / ANA MENÜ) |
| `Puzzle/PuzzlePanel` | MainMenu'de Formül bilmecesi + Kazayı bul paneli (yalnızca geliştirici panelinden açılır) |
| `Editor/UIBuilder/PuzzleHudBuilder` · `PuzzlePanelBuilder` | Game'e üst bant + sonuç kartı; MainMenu'ye ızgarasız panel (kurucu sahneleri parametre alır) |
| `Daily/DailyStreak` | Seri çekirdeği, SAF C#: ilerleme (yalnız bugünün bulmacası bugün), tek gün atlama + Donmuş Numune, ≥2 gün atlama = seri biter, saat geri alma koruması (`RollbackToleranceSeconds`); takvimi doldurur ama seriyi ilerletmez |
| `Core/DailyClock` | Saat arayüzü (`IDailyClock`): yerel gün + UTC saniyesi TEK kapıdan; `SystemDailyClock` cihaz saatini okuyan TEK sınıf; `ShiftedDailyClock` (geliştirici paneli), `FixedDailyClock` (testler) |
| `Core/DailyProgress` | Kayıt köprüsü: seri/takvim/Numune durumu (`StateOf`, `CurrentStreak`, `RecordSolved`, `Refresh`, `ConsumeFreezeNotice`); `Changed` olayı; çözülen günler `SaveData.dailySolvedDays`'tan okunur, ikinci kayıt yok |
| `Puzzle/DailyLauncher` | Bir günün bulmacasını açar: ızgara türü → `PuzzleMode.Launch` (Game), ızgarasız → `PuzzlePanel` (MainMenu); hub OYNA ve takvim hücresi aynı yoldan |
| `UI/CalendarModel` | Takvim aritmetiği, SAF: ay ızgarası (Pzt başlangıçlı 7×6), ay gezinme sınırları (alt: epoch ayı, üst: bugünün ayı) |
| `UI/CalendarPanel` | Takvim paneli (yalnız MainMenu): beş gün durumu, ay gezinmesi, özet satırları; dokununca `DailyLauncher.Open`, kilitli günde neden yazar |
| `Editor/UIBuilder/CalendarBuilder` | Takvim panelini kurar (yalnızca MainMenu; `Scenes` parametre) |
| `Progression/DailyRewardTable` | Günlük ödül tabloları, TEK kaynak: XP (haftanın gününe göre), RP, kilometre taşı, ×10 rozeti, numune fiyatı/tavanı |
| `Core/DailyRewards` | Günlük çözüm köprüsü: `Solved` = takvim (`RecordSolved`) + ödül (`ProgressionService.AwardDaily`) + rozet + ay işareti; sonuç kartı metni (`RewardText`) |
| `Notify/*` (`Nexum.Notify` asmdef) | Günlük hatırlatma çekirdeği, motor tipi YOK: `INotifier` (gerçek: paket; test: sahte), `ReminderTable` (07:00–23:00, 30 dk, varsayılan 20:00, 7 gün ufku), `ReminderPlanner` (SAF: hangi gün/saat/metin), `ReminderService` (statik durum: açık/kapalı, izin, oturum sayacı, gerekçe kartı kuralı, yeniden planlama) |
| `Core/AndroidNotifier` · `Core/ReminderBootstrap` | `AndroidNotifier` paketi (`com.unity.mobile.notifications` 2.4.3) saran TEK sınıf (`#if UNITY_ANDROID && !UNITY_EDITOR`; başka yerde `LogNotifier`); `ReminderBootstrap` gizli kalıcı obje: açılışta, odak dönüşünde, çözüm olayında ve saat/gün/dilim değişince `Replan` |
| `UI/ReminderPanel` · `UI/ReminderEntryRow` · `UI/ReminderPrompt` | Hatırlatma paneli (aç/kapa + ‹ saat ›), Ayarlar'daki "HATIRLATMA ›" satırının değer yazısı, ikinci oturumdaki izin gerekçe kartı (yalnız MainMenu) |
| `Editor/UIBuilder/ReminderBuilder` | Hatırlatma panelini ve gerekçe kartını kurar (yalnızca MainMenu; `Scenes` parametre) |
| `Daily/DailyShare` · `Core/DailyShareActions` | Paylaşım metni SAF fonksiyon (`Compose`); eylem: panoya kopyala + Android paylaşım menüsü + "Kopyalandı" bildirimi |
| `Editor/NexumManifestGate` · `Editor/NexumNotificationSetup` | Manifest izin beyaz listesi (kaynak taraması + üretilen APK'da `aapt2`); bildirim paketi ayarlarını (küçük ikon, yeniden planlama, kesin alarm KAPALI) idempotent yazar |
| `Tools/generate_notification_icon.py` | Bildirim küçük ikonu (beyaz, tek renk, erlenmeyer siluet) üreteci |
| `Tools/sim_daily.py` | Günlük ödül benzetimi (30/90 gün, dört oyuncu); tabloları C# kaynağından okur, çıktı `docs/daily_rewards_sim.md` |
| `UI/PanelStandard` · `UI/StandardBackButton` | Panel standardı (3.6), TEK kaynak: geri düğmesi 120 / sol 50 · üst 40 / TouchArea 144, üç panel sınıfı (tam ekran, alt sayfa, modal kart), güvenli alan bandı (üst 160, alt 100); `StandardBackButton` düğmenin standarda bağlı olduğunu işaretler ve geometri kontrolü sunar |
| `Editor/UIBuilder/BackButtonBuilder` · `PanelBackdropBuilder` | Geri düğmesini standart değerlerle yazar; panelin tam ekran arka planını kökten `Backdrop` çocuğuna taşır (kökte `AspectRatioFitter` yok) |
| `Editor/UIBuilder/TutorialPanelBuilder` · `ProfilePolishBuilder` · `AssistantPanelBuilder` | Deney Föyü yerleşimi (kit çerçeve, tek imleçli bantlar), Profil cilası ("Ekle" düğmesi, kaydırma çubukları, alt dolgu), Game'de `AssistantPanel`'i `SafeAreaRoot` altına alır |
| `Editor/NexumUiGate` · `Editor/NexumUiInventory` | `NexumValidation` UI kapıları (4 FAIL: geri/panel, güvenli alan, taşma, literal `\n`) ve salt okunur envanter (`docs/UI_CONSISTENCY.md`) |
| `Tests/PlayMode/TestSaveIsolation` (`NexumTestBase`) | Her fixture'ın türediği taban: her testten önce geçici temiz kayıt, süit sonunda gerçek editör kaydı geri yazılır |

## Durum notu
Projenin bugünkü hâli, tamamlananlar ve açık maddeler (teknik / kapsam dışı oyun mantığı / yayın) **`docs/STATUS.md`** içindedir. Yeni bir oturuma bu dosyayla başlanır; ara verilip dönüldüğünde önce orası okunur ve tur sonunda güncellenir.

## Kesin kurallar
- **Oyun hissini değiştiren değişiklikler önce onaylanır.** GridManager, LevelManager ve diğer oyun mantığı artık **kapsam içindedir**; ama spawn kuralı, kayma davranışı, denge, tarif tabloları ve puanlama gibi oyunun hissini değiştiren her şey için önce **analiz + seçenekler** sunulur, kullanıcı seçer, sonra uygulanır. Hata düzeltmesi (sayaç şişmesi, çift tetikleme gibi) bu onaydan muaf değildir ama seçenek listesi kısa tutulabilir.
- **Sahne yapısı değişiklikleri UIBuilder ile yapılır.** Obje/bileşen ekleme, `Assets/Editor/UIBuilder` altındaki kuruculara yazılır; batch mode'da çalışır ve **idempotent**tir (ikinci çalıştırmada `git diff` boş). **Elle YAML'a obje veya bileşen bloğu eklemek yasaktır**; mevcut alanların değerini değiştirmek serbesttir. Kurucu yazarken: (1) obje **adla bulunur, yoksa oluşturulur**; (2) kurucunun yönettiği her yol `Assets/Editor/UIBuilder/managed.json` kaydına yazılır — kayıtta olmayan bir objeyi kurucu **sahiplenmez, hata verir** (elle yapılmış işi ezmesin); (3) renk/punto/boşluk gibi değerler doğrudan yazılmaz, `UITokens` üzerinden gelir; (4) her kurucu çalışınca **oluşturulan / güncellenen / dokunulmayan** dökümünü basar; (5) `-dryRun` ile hiçbir şey değiştirmeden ne yapacağını raporlar.
- **Sahne tek kaynaklı olmalı.** Bir kurucunun ürettiği objeyi başka bir araç (simge bağlayıcı, arka plan kurucusu, rol kurucusu…) sonradan değiştiriyorsa, o değişiklik **kurucuya geri taşınır** — kurucu değeri ilgili aracın tablosundan okur (`NexumIconBinder.SimgeYuva/SimgeEski`, `BackgroundBuilder.ArkaPlanSprite/ArkaPlanOrani`, `MenuRoleBuilder.CerceveYolu`). İki araç aynı alanı farklı değerlerle yazarsa sahne her koşuda ileri geri gider ve sapmanın bedeli onu bulan tura kalır. **Kurucu listesi elle tutulmaz, taramayla bulunur** (`NexumBuilderSweep`): her kurucu **İLK** koşuda depodaki sahneyi aynen üretmeli; "ikinci koşu boş diff" yetmez, o yalnızca kurucunun kendi çıktısıyla tutarlılığını ölçer. Kapı `NexumValidation.Run` içinde, sapma **FAIL**.
  > 1.5'te `RecipeBookBuilder` tek koşuda 25 ilgisiz objeyi değiştirdi (zemin, 21 kilit simgesi, geri tuşu) çünkü sahne 3c'de kit simgelerine ve tek arka plana geçerken elle güncellenmiş, kurucu ise eski değerleri taşıyordu. 1.6a'da dört ayrı sapma bulundu ve kapatıldı.

- **Dal kuralı:** Her adım **`main`'den yeni dal açar ve PR'ı `main`'e gider**. Zincirleme dal (bir dalın üstüne başka dal) YOK — birleşmemiş bir dalın üstüne çalışmak gerekiyorsa önce o dal `main`'e alınır. Bitmiş dallar birleştikten sonra silinir.
- **Her adım kabul kriterini ölçümle gösterir.** "Muhtemelen düzeldi" kabul edilmez: düzeltmenin çalıştığı PlayMode ölçümü, validator çıktısı veya test sonucuyla kanıtlanır. Kanıtlanamıyorsa nedeni açıkça yazılır.
- `.unity`, `.prefab` ve `.asset` dosyalarını (ProjectSettings dahil) düzenlemeden önce **Unity Editor'ün kapalı olduğunu kullanıcıya sorarak teyit et**.
- **Hiçbir dosyayı silme**; silinmesi gerekenleri listele.
- Dosya taşırken `.meta` dosyasını da birlikte taşı (GUID korunmalı).
- Her adımı **ayrı commit** olarak kaydet.

### Adım şablonu (her iş için standart)
1. `main`'den dal aç (`git switch -c <konu>`).
2. **Başlangıç durumu:** validator + PlayMode testleri.
3. Uygula (her alt adım ayrı commit).
4. **4 canvas boyutunda kontrol:** 1080×1920, ~1080×2114, ~1080×2300, 1440×1920 — taşma ve çakışma.
5. Validator + PlayMode testleri yeniden; ikisi de temiz olmalı.
6. Push + PR. **Görsel etkisi olmayan adımlar** (belge, ayar, ölçüm aracı) kurallara uyuyorsa kendin birleştirilir; **ekranı veya oyun hissini etkileyen adımlarda** kullanıcı cihazda test edip karar verir.

## Çalışma anlaşması (2d-3b'den itibaren her adımda geçerli)

Bunlar istisna değil, **varsayılan**. Bir maddeden sapmak gerekiyorsa gerekçe
`docs/DESIGN_TOKENS.md`'ye yazılır.

### Görsel
- **Tüm görseller kit üretecinden gelir** (`Tools/generate_ui_kit.py` →
  `NexumKitImport`). Tek seferlik görsel üretilmez.
- **Hiçbir görselin içine metin basılmaz.** Metin TMP etiketi olarak gelir
  (çeviri ve sığma kuralı için).
- **Tüm renkler palet rollerinden gelir**; sahneye veya koda literal hex
  yazılmaz. Gereken rol yoksa **role eklenir** (`NexumTheme` + `NexumPalette`,
  ikisi `PaletteTests` ile bağlı).
- **Panel çerçeveleri 9-slice'tır**, boyalı buton yuvası içermez, içeriğe
  **açık iç pay** verilir (`UITokens.PanelFrameInset` + `PanelPadding`).

### Yerleşim
- **Sliced bir `Image`'in preferred değerini hiçbir `LayoutGroup` okumaz.**
  `Image.Type.Sliced` olduğunda `preferredWidth` dokunun genişliği değil
  **kenarlık toplamıdır**; gereken yerde açık `LayoutElement` verilir ya da
  satır anchor'la kurulur. Dedektör: `SlicedCollapseTests`.
- **`ContentSizeFitter` süren rect'te `ForceRebuildLayoutImmediate` yasağı
  sürüyor.**
- **Dokunma hedefi (144 birim): grafik BÜYÜTÜLMEZ**, altına saydam
  `TouchArea` çocuğu konur (`NexumTouchTargets`). **Hiçbir iki `TouchArea`
  kesişemez** — uGUI raycast'i ebeveyn rect'ine kırpılmaz. Listelerde alan
  taşırmak yerine **satır yüksekliği artırılır**.

### Panel erişimi
- **Birden fazla sahneden erişilebilen bir panel, erişilebildiği TÜM
  sahnelere kurulur.** "Paneli aç" eylemi **asla sahne yüklemesi olarak
  yazılmaz** — sahne yüklemek oyun durumunu yok eder.
- **Kurucu, paneli kurduğu sahneleri parametre olarak alır.**
- **Yeni bir panel eklenirken hangi sahnelerden erişileceği baştan
  kararlaştırılır.**

- **Bir `OnClick`, serileştirilmiş veya çalışma zamanında bulunan bir
  referansa bağlıysa, o referans null iken buton SESSİZCE GEÇMEZ:**
  editörde uyarı verir (`NexumValidation`). Bağlı tüm butonların
  bağımlılıklarının dolu olduğunu doğrulayan bir test bulunur
  (`WiredButtonTests`). Bilerek boş bırakılan alan
  `NexumValidation.AllowedNullFields` listesine gerekçesiyle yazılır.

> Tarif defteri bu hatayı yaşadı: yalnızca `MainMenu`'ye kurulduğu için
> duraklat menüsünden açmak `SceneManager.LoadScene("MainMenu")` demekti ve
> oyunu terk ettiriyordu (2d-3c/1). Ansiklopedi, profil, koleksiyon ve
> günlük bulmaca aynı riski taşıyor. Aynı turda defter satırları oyunda
> SESSİZCE çalışmadı: `RecipeBookPanel.encyclopedia` null'dı ve hiçbir
> kontrol bunu söylemiyordu — validator yalnızca null **GameObject**
> referansına bakıyor, bileşen referansına bakmıyordu.

### Metin
- **Tüm metinler `Loc` üzerinden** (tr + en). Sabit string yok.
- **Alt simge TMP `<sub>` ile**; literal alt simge karakteri (U+2080–2089)
  yasak — fontlarda glif yok.
- **Atlas kapsam testi geçmeden metin eklenmez**
  (`AtlasCoversAllDisplayedTextTests`).
- **Punto ölçülüp pişirilir**; çalışma zamanı auto-size yok.
- **%85 doluluk kuralı ve genişlik sığma kuralı birlikte geçerli**
  (`LayoutCheck.FillRatio` + `FillRatioWidth`, kırma **kapalı** ölçülür).

### Ölçüm
- **Süit ASLA `-nographics` ile koşulmaz.** Render tabanlı araçlar grafik
  bağlamı olmadan boş kare ölçer ve **sessizce yanlış sonuç üretir**.
  (`PixelProbe.IsBlank` ve taramanın boş kare muhafızı bunu yakalar.)
- **Kontrast iddiaları token tablosundan değil, render edilmiş pikselden**
  hesaplanır.
- **Testler elle yazılmış nesne listesi kullanmaz**, alt ağacı gezer.
  **Sprite ölçüsü teste sabit yazılmaz**, canlı `Image.sprite`'tan okunur.
- **Yeni her test, düzeltmeden önceki hâlde DÜŞTÜĞÜ gösterilerek**
  (negatif kontrol) doğrulanır.
- **`docs/DESIGN_TOKENS.md`'de yazılı her karar uygulama tablosunda da
  bulunmak zorundadır** (`DesignTokenConsistencyTests`).

### Negatif kontrol
- **Negatif kontrol yalnızca TEMİZ çalışma ağacında yapılır.**
- Kontrol değişikliği geri alındıktan sonra, commit'ten ÖNCE `git status`
  ile ağacın temiz olduğu **doğrulanır**.
- **Kontrol değişikliği staged iken ASLA commit atılmaz.**

> 1.3'te negatif kontrol betiği `GridManager.cs`'i `git checkout main --`
> ile geri aldı; bu komut dosyayı **staged** bırakır. Araya giren test
> commit'i o geri almayı da içine aldı ve geri bildirimin tetikleme kancası
> depodan düştü. Testler "kanca yokken düşüyor" diye yeşil görünseydi
> eksik kod birleşecekti.

### Ömür boyu istatistikler
- **Ömür boyu sayaçlar yalnızca KESİNLEŞMİŞ eylemleri sayar.** Geri alınan
  bir hamle, ömür boyu sayaçları artırmış olarak KALAMAZ.
- Uygulama yöntemi: hamle öncesi anlık görüntü (`SaveCurrentState`) sayaç
  değerlerini de saklar, `ExecuteUndo` onları geri yazar. Bölüm sonunda
  toplu yazmak yerine bu yöntem seçildi; oyuncu oyunu bölüm bitmeden
  kapatırsa da sayaç doğru kalıyor.
- **Yeni bir ömür boyu sayaç eklenirse** anlık görüntüye ve geri alma
  geri yüklemesine de eklenir; aksi hâlde birleştir → geri al → birleştir
  döngüsüyle şişirilebilir.
- **İstisna: tarif keşfi.** `discoveredRecipes` geri alınmaz — keşfedilen
  bilgi geri alınamaz; oyuncu o tepkimeyi gerçekten gördü. Defter
  "öğrenilen"i sayar, "kesinleşen hamle"yi değil.
- **İlerleme alanları var olmayan bölümü gösteremez:** `unlockedLevel` ve
  `maxLevelUnlocked` bölüm sayısına kırpılır (yazarken `ShowWinScreen`,
  eski kayıtlarda açılışta `StatsIntegrity`).

### Teslim
- **Görsel etkisi olan her adım, `NexumDeviceShot` ile alınmış gerçek
  render'ları PR'a ekler.**
- **Küçük commit'ler**; oturum kesilirse en fazla bir commit kaybolur.
- **Görünür değişiklik içeren PR merge edilmez**, kullanıcı cihazda test eder.

## Alınan kararlar
- **CanvasScaler:** İki sahnede de Scale With Screen Size, 1080×1920, **Screen Match Mode = Expand** (`m_ScreenMatchMode: 1`). 1080×1920 tasarım alanı her ekranda tamamen görünür; fazla alan uzun eksene eklenir. Yeni UI bu varsayıma göre kurulmalı: canvas genişliği hiçbir zaman 1080'in, yüksekliği 1920'nin altına düşmez.
- **Ekran yönü:** Sadece Portrait (`defaultScreenOrientation: 0`, diğer autorotate yönleri 0). Enum değerleri Unity 2022.3.62f3 DLL'inden doğrulandı: Portrait=0 … AutoRotation=4.
- **Android en-boy oranı:** Custom (`androidSupportedAspectRatio: 2`) + `androidMaxAspectRatio: 2.4`. `2` = Custom, AndroidPlayerBuildProgram IL'inden doğrulandı (mode==2 iken max değer kullanılır).
- **Kare hızı:** 60 FPS, vSync kapalı. `Assets/Scripts/Core/AppBootstrap.cs` `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` ile ayarlar; sahneye eklenmez. Başka yerde `targetFrameRate` / `vSyncCount` yazılmamalı.
- **Uygulama yaşam döngüsü (AppBootstrap):** `SceneManager.sceneLoaded` her sahne yüklemesinde `Time.timeScale = 1f` yapar (pause'dan menüye dönünce donma). Bu yüzden hiçbir script `Awake` / `OnEnable` içinde timeScale'i 0'a çekmemeli (sceneLoaded bunlardan sonra çalışır). Gizli `AppLifecycle` objesi (HideAndDontSave + DontDestroyOnLoad) `OnApplicationPause(true)` ve `OnApplicationQuit`'te `PlayerPrefs.Save()` çağırır; Editor'de Play modundan çıkınca kendini yok eder.
- **Swipe girdisi (GameManager):** Eşik = dpi > 0 ise `max(swipeThreshold, dpi × 0.25)`, değilse `max(swipeThreshold, Screen.width × 0.05)`. Dokunuş başladığında `EventSystem.RaycastAll` ile en üstteki hedef bir `Selectable` içindeyse o dokunuş swipe sayılmaz. `IsPointerOverGameObject` kullanılmaz (grid hücreleri ve taşlar da UI Image). Grid üzerinde raycast yakalayan bir Selectable veya tam ekran obje eklenirse swipe bozulur.
- **Game HUD anchor kuralı (şu anki durum):** Üst HUD (Hint, Undo, Joker, Score, Pause, logo, GoalsContainer) yatay konumuna göre (0,1) / (0.5,1) / (1,1). Grid'le görsel grup oluşturan objeler (PressureMeter) GridBoard ile aynı anchor (0.5, 0.41666666). Alt panel (AssistantPanel) (0.5,0). Popup'lar (Hypothesis, Pause, Undo) (0.5,0.5) sabit boyut; tam ekran karartma katmanları stretch kalır. Yüzdelik (her iki eksende stretch) anchor yeni HUD objelerinde kullanılmaz. Sonuç: uzun telefonlarda grid ile üst HUD arasındaki boşluk büyür (1080×2400'de ScoreButton–grid 403 birim).
- **HUD kümesinin grid anchor'ı (UYGULANDI, alternatif A):** GoalsContainer, ScoreButton, JokerButton, UndoButton ve HintButton GridBoard ile aynı anchor'da (0.5, 0.41666666); logo ve PauseButton üst kenarda. GoalsContainer 21,2 ve ScoreButton 2 birim aşağı alınarak GoalsContainer × logo örtüşmesi giderildi. Dört safe area boyutunda (1080×1920 / 1080×2114 / 1080×2300 / 1440×1920) taşma ve çakışma yok; HUD–grid boşluğu her ekranda sabit (58 / Score 121).
- ~~**HUD kümesinin grid anchor'ı (hedef karar, UYGULANMADI):**~~ GoalsContainer, ScoreButton, JokerButton, UndoButton ve HintButton'ın GridBoard ile aynı anchor'a (0.5, 0.41666666) alınması kararlaştırıldı; logo ve PauseButton üst kenarda kalır. Uygulanmadı çünkü referansta var olan GoalsContainer × logo 21,2 birimlik örtüşme, GoalsContainer tek başına aşağı alınınca ScoreButton ile 1,9 birim çakışmaya dönüşüyor. Kullanıcının seçmesi bekleniyor: (A) Goals 21,2 aşağı + ScoreButton 2 aşağı, (B) Goals 11 aşağı + logo 10,2 yukarı. İkisi de 1080×1920 / 1080×2114 / 1080×2300 / 1440×1920 safe area boyutlarında çakışmasız.
- **MainMenu menü butonları:** PlayButton, HowToPlayButton, EncyclopediaButton, SettingButton merkez anchor (0.5, 0.5); y = 395 / 121 / -137 / -402. ProfileButton sol üstte (0,1). Uzun ekranlarda grup ortada kalır.
- **LevelMap:** `LevelSelectionPanel/LevelMap` (merkez, 1080×1920) → `MapBG` (stretch, level_selection_arkaplan). Level1–7 butonları `MapBG`'nin çocuğu (LevelMap değil); MapBG LevelMap'i tamamen kapladığı için görsel/işlevsel fark yok — **kabul edildi, düzeltilmeyecek**.
- **Arka planlar:** `Canvas/Background` ve panel `BG` çocuklarında AspectRatioFitter Envelope Parent; oran = sprite genişlik/yükseklik (arkaplan ve Registration_arkaplan: 941×1672 → 0.56279904). ARF anchor/pozisyon/boyutu çalışma zamanında sürdüğü için YAML'daki rect değerleri (özellikle kapalı panellerde) bayat görünebilir; bu normaldir. Panelin kendi Image'ı: enabled, sprite None, alpha 0, raycast açık (tıklamayı arkaya geçirmemek için).
- **GridManager.mergeParticlePrefab:** None. Overlay canvas'ta particle görünmediği için efekt kapalı; `GridManager.cs:403` null kontrolü var.
- **AudioManager proxy:** Sahne yeniden yüklenince oluşan kopya yok edilmez, `IsProxy` olur: AudioSource'larını durdurup susturur, müzik başlatmaz, DontDestroyOnLoad'a girmez, Instance'ı değiştirmez; `UpdateMusicState` / `PlaySFX` / `PlayButtonSound` çağrılarını gerçek Instance'a iletir. MainMenu butonları (32 çağrı) sahnedeki kopyayı hedeflemeye devam eder. AudioManager'a yeni public metot eklenirse proxy iletimi de eklenmeli.
- **Renk uzayı Linear:** Görsellerdeki çok düşük alfalı (ör. 2/255) katmanlar Linear uzayda koyu arka plan üzerinde gri kutu olarak görünür. Yeni UI görsellerinde şeffaf alanların alfası tam 0 olmalı.
- **Değer yuvarlama:** Anchor dönüşümlerinde tam sayıya 0,01 birimden yakın değerler tam sayıya yuvarlanır (referans görünüm hatası ≤ 0,004 birim).
- **SafeArea:** `Assets/Scripts/Core/SafeArea.cs`, Canvas altındaki tam ekran bir kök objeye eklenir ve HUD onun çocuğu olur; Background ve tam ekran karartma katmanları dışarıda kalır. Güvenli alan, ekran boyutu ve yön değişmedikçe RectTransform'a yazmaz.
- **Doğrulama:** `Assets/Editor/NexumValidation.cs`. Build Settings sahneleri + `Assets/Prefabs` için missing script, kopuk (Missing) referans, proje scriptlerinde null GameObject referansı ve RectTransform NaN/Infinity kontrolü; hiçbir şeyi kaydetmez. Sahne/prefab değişikliklerinden sonra çalıştır:
  `"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -nographics -quit -projectPath C:\Projects\NEXUM -executeMethod NexumValidation.Run -logFile <log>`
  Log'da `NEXUM_VALIDATION: OK|FAIL`, `NEXUM_VALIDATION_WARN`, `error CS` aranır. Beklenen: OK, 0 uyarı.
  - **İstisnalar:** dosya başındaki `AllowedNullFields` (bilerek boş alanlar, `Tip.alan`; şu an `GridManager.mergeParticlePrefab`) ve `SceneLoadMethods` (sahne yükleyen metotlar, `Tip.Metot`). Yeni bilerek-boş alan veya sahne yükleyen metot eklenirse bu listeler güncellenmeli.
  - **UnityEvent FAIL:** hedef null/Missing; metot hedef tipte dinleyici moduna uygun parametreyle yok.
  - **UnityEvent WARN (sonucu FAIL yapmaz):** aynı olayda birden fazla sahne yükleme; ScrollRect.onValueChanged'e bağlı ses; script'inde `DontDestroyOnLoad` geçen, kendi tipinden static `Instance` taşıyan ve `IsProxy` üyesi olmayan singleton'ı hedefleme.
  - **Bölüm çözülebilirliği (FAIL):** Game sahnesindeki `GridManager.recipes` ve `LevelManager.levels` okunur; her bölüm için spawn havuzundan (ağırlık > 0) başlayıp tarifler kapanana kadar uygulanır. Bir bölümün hedefi üretilemiyorsa FAIL. Aynı anahtardan ikinci tarif WARN (GridManager'da ilk tanım geçerli).
  - **Doku / yayın WARN'ları (EH):** atlasa giren bir dokunun importer sıkıştırması açıksa (çift sıkıştırma); Android Target API Level "Automatic" ise; bir dokunun `maxTextureSize` değeri ekrandaki en büyük kullanımının 1,5 katının altındaysa. Sonuncusu yalnızca **ayarın** sınırladığı durumu bildirir (kaynak görselin kendisi küçükse uyarmaz) ve 13 deney föyü görselini muaf tutar. Çalışma zamanında atanan sprite'lar ile prefab köklerinin (taş, beher, ansiklopedi kartı) kullanım boyutları `RuntimeSpriteUsage` tablosunda elle tanımlıdır; yeni böyle bir kullanım eklenirse tabloya da eklenmeli.
  - **Yayın WARN'ları:** `versionName` boş ya da Unity varsayılanı ("0.1") ise; `versionCode` 1'den küçükse; `docs/privacy-policy.html` yoksa.
  - **İkon WARN'ı:** Android Adaptive / Round / Legacy ikon türlerinden birinde boş slot varsa.
  - **Diğer WARN'lar:** ElementData'da boş/çok kısa metin alanları (temel elementlerde boş recipe hariç); ses import kuralına uymayan dosyalar; sahnede kaydırılmış kaydedilmiş ScrollRect içeriği.
  - **FAIL:** ProjectSettings'te çözülemeyen asset referansı (silinen ikon gibi).
- **GridBoard (Game.unity):** Sabit **900×900**, nokta anchor (0.5, 0.41666666), pivot (0.5, 0.5), AspectRatioFitter kapalı (`m_Enabled: 0`). GridLayoutGroup: hücre 200, boşluk 20, dolgu 20 → 4×200 + 3×20 + 2×20 = 900. Bu toplam değişirse tahta boyutu da güncellenmeli.
- **Anchor dönüşümleri:** Kenara anchor'lanıp büyük offset'le konumlanan objeler, referans (1080×1920) görünümü koruyan hesapla merkez / üst-orta anchor'a çevrilir (`yeni_pos = eski_anchor × ebeveyn_boyutu + eski_pos − yeni_anchor × ebeveyn_boyutu`).
- **DOTween göreli tween'ler:** `DOShakePosition` / `DOPunchScale` gibi başlangıç değerini yakalayan tween'lerden önce hedefte `DOKill(true)` çağrılır (üst üste binince kalıcı kayma olmasın).
- **Uygulama ikonu:** Projede 512×512 kare logo olmadığı için ikon `Tools/generate_icons.py` ile **vektör olarak çizilir** (hiçbir görsel büyütülmez; içeride 4× süperörnekleme + LANCZOS). Tasarım HUD'daki azot karosunu temel alır: yuvarlatılmış koyu mavi karo (#0E3B63 → #0A2949), camgöbeği kenarlık (#35D0F0) ve dış parlama, ortada Orbitron-Bold "N", sol üstte "7", altta "14.007". Renk/metin değişikliği için scriptin başındaki `PARAMS` sözlüğü düzenlenip script yeniden çalıştırılır. Çıktılar `Assets/Art/Icons` altındadır; mağaza görseli `Tools/store/icon_store_512.png` (Assets dışında, build'e girmez). Adaptive ön planın içeriği ortadaki 288×288 güvenli alana sığar (Android maskeleri kenarları kırpar). Slotlar `NexumIconSetup.Apply` ile doldurulur — **ProjectSettings.asset elle düzenlenmez**. Not: `AndroidPlatformIconKind` `UnityEditor.Android.Extensions.dll` içinde olduğu ve Assembly-CSharp-Editor onu referans almadığı için tür `GetSupportedIconKinds` içinden ada göre bulunur; adlar API sürümü taşır ("Adaptive (API 26)", "Round (API 25)", "Legacy").
- **Mağaza görselleri:** `Tools/generate_icons.py` ikonların yanında Play Console görsellerini de üretir. Mağaza ikonu (`Tools/store/icon_store_512.png`) tamamen opak ama **32-bit RGBA** yazılır (Play alfa kanallı PNG istiyor). Öne çıkan görsel (`Tools/store/feature_graphic_1024x500.png`) ikonla aynı dili kullanır; alt başlık `FEATURE` sözlüğünden değiştirilir, içerik kenarlardan en az %6 içeride durur. Bu dosyalar `Assets` dışında olduğu için build'e girmez.
- **Gizlilik ve veri:** Uygulama **hiçbir veriyi dışarı göndermez**: scriptlerde ağ çağrısı yok, `UnityConnectSettings` içinde analytics/ads/crash reporting/purchasing/performance reporting kapalı, üretilen manifestte tek izin `VIBRATE` (INTERNET izni yok). Tüm veriler `PlayerPrefs` ile cihazda kalır. Politika metni `docs/privacy-policy.html` (TR + EN); **veri toplayan bir özellik eklenirse önce bu dosya güncellenmeli**. Yayın adımları `docs/RELEASE_CHECKLIST.md` içinde.
- **Açılış ekranı:** Unity Personal lisansında Unity logosu kaldırılamaz; yanına NEXUM logosu (master ikon, 2 sn) `PlayerSettings.SplashScreen` API'siyle eklendi. Süre ve stil varsayılan.
- **İmzalama:** `androidUseCustomKeystore: 1`, keystore yolu ve alias ProjectSettings'te kayıtlı; **yol bu makineye özeldir**. Keystore dosyası depo dışında, **şifreler ProjectSettings'e yazılmaz** (`keystorePass`/`keyaliasPass` alanları dosyada yok) ve Unity her açılışta yeniden istenir. Bu yüzden **yayın paketi batch mode'da alınmaz**: imzalı AAB Unity Editor'de, `docs/RELEASE_CHECKLIST.md` 1.6'daki adımlarla üretilir. `NexumBuild` ile alınan paketler yalnızca ölçüm içindir.
- **Ekran görüntüleri:** *NEXUM → Ekran Görüntüsü Al (1080×1920)* (`Ctrl+Shift+S`) Play modunda Game view'ı `Tools/store/screenshots/` altına yazar (klasör git'te yok sayılır). Game view farklı çözünürlükteyse konsola uyarı düşer.
- **Android yayın ayarları:** IL2CPP, **sadece ARM64** (`AndroidTargetArchitectures: 2`), **Target API 36** (`AndroidTargetSdkVersion: 36`, artık Automatic değil), Minimum API 22, paket adı `com.hekimsefkan.nexum`. Enum değerleri build sırasında çalışma anında doğrulandı (`mimari=ARM64 (2)`, `targetSdk=AndroidApiLevel36 (36)`). ARMv7 kaldırıldığı için APK'dan 13,37 MiB düştü. Keystore ve imza kullanıcıya ait; YAML ile dokunulmaz.

- **Spawn ağırlıkları / zorluk dengesi (3 Aralık 2026, uygulandı):**
  Zincir dışı (hedefe giden ağaçta kullanılmayan) elementlerin doğma
  ağırlığı bölüm bazında zayıflatıldı: **L4 f=0,25 · L5 f=0,35 ·
  L6 f=0,50 · L7 f=0,00**; L1–L3 değişmedi. Kazanma oranı (referans bot,
  1200 tohum) %42/%39/%25/%6 → **%84/%70/%64/%27**. Analiz, seçenekler ve
  ölçümler: `docs/BALANCE_ANALYSIS.md` (6. bölüm = uygulama).
  - **Ağırlık 0 = havuzda DURUR ama doğmaz.** L7'nin Na/Cl/Fe/N girdileri
    silinmedi (YAML blok silmek yasak), ağırlıkları 0 yazıldı:
    `GetRandomElementForCurrentLevel`'in kümülatif döngüsü 0 ağırlıklı
    girdiyi seçemez; `NexumValidation` ve `NexumRecipeCatalog` da
    "ağırlık > 0" ile süzüyor. Bu yüzden `SpawnElement.spawnWeight`
    niteliği `[Range(0, 100)]` — alt sınır 1 olsaydı Inspector sıfırları
    sessizce 1'e çekerdi.
  - **Ağırlık değişirse** `Tools/sim_balance.py` yeniden koşturulur,
    `docs/BALANCE_ANALYSIS.md` 6. bölüm güncellenir, **yıldız hamle
    sınırları yeniden kalibre edilir** (hamle dağılımı değişir) ve
    `SpawnPoolTests` yeşil kalmalıdır.
  - Ölçüm: `SpawnPoolTests` (negatif ağırlık yok, bölüm toplamı 0 değil,
    0 ağırlıklı taş 4000 çekilişte doğmuyor, her hedef üretilebilir,
    hiçbir tarif erişilemez değil).
- **Çekirdek döngü (13. turda karara bağlandı ve uygulandı):**
  - **Kayma:** Taşlar duvara / önlerindeki engele kadar kayar. `Shift()` tek hücrelik taramayı hiçbir taş ilerlemeyene kadar tekrarlar (en fazla 24 tur güvenlik sınırı). **Aynı hamlede üretilen bileşik o hamlede ikinci kez birleşmez** (2048 kuralı; `mergedThisShift` kümesi). Kayan taşın animasyonu tek `DOLocalMove` ile oynatılır (hücre başına ayrı tween yok).
  - **Spawn (melez):** Birleşme olunca her zaman bir taş gelir. Birleşme olmayan hamlelerde `MergelessMovesPerSpawn = 2` — yani **2 boş hamlede bir taş**. Bu kural **her modda** çalışır. Entropi ceza taşı (5 boş hamle) bundan **bağımsızdır** ve yalnızca Normal + Sınav modunda; **serbest modda (`currentGameMode == 2`) ceza taşı gelmez ve basınç sayacı işlemez**.
  - **Kazanma:** `GridManager.hasWon` bayrağı. `CheckWinCondition` her birleşmede çalıştığı için kombo sırasında kazanma ekranı tekrar tetikleniyordu. Bayrak sahne örneğinde durur, sahne yeniden yüklenince sıfırlanır.
  - **Geri alma:** Snapshot artık hedef sayaçlarını, entropiyi (`emptyShiftCount`), melez spawn sayacını (`movesSinceSpawn`) ve `TotalSynthesis`'i de tutar. `ExecuteUndo` önce snapshot skoruna döner, **sonra** `undoCost` düşer (bedel skoru eksiye düşürmez). Hiçbir şeyi değiştirmeyen kaydırmada alınan snapshot geri alınır (yığın şişmesi).
  - **`Shift()` yapısı:** Dört yön için kopya blok yok; `ScanUp/ScanDown/ScanLeft/ScanRight` tabloları + `GetScanOrder` / `GetStepOffset`. Yeni yön veya farklı grid boyutu gelirse yalnızca bu tablolar değişir.
- **Tarif tablosu 21 satır (13. tur):** `N+N→N₂`, `Cl+Cl→Cl₂`, `C+C→C₂` (10 puan) ve tüketicileri `N₂+H₂→NH₃` (Haber-Bosch), `Cl₂+Na→NaCl`, `C₂+O₂→CO` (30 puan). **Na₂ ve Ca₂ bilerek eklenmedi.** Kural: **her yeni bileşiğin en az bir tüketici tarifi olmalı** (çıkmaz sokak yok). Yeni bileşik taşları, ElementData asset'leri ve tarif kayıtları elle YAML ile değil `Assets/Editor/NexumNewCompounds.cs` (idempotent) ile kurulur; metinleri `Assets/Editor/NexumCompoundTexts.cs` yazar.
- **Tepkime metni tek kaynaktan (`Assets/Scripts/UI/ReactionText.cs`):** "A + B → C" üç yerde gösteriliyor (birleşme denklemi, tarif defteri, ansiklopedi "Sentez:" satırı) ve üçü de bu sınıftan geçer. Ok "→" (U+2192) proje fontlarının **hiçbirinde yok** ve atlaslar statik; bu yüzden ok bir TMP sprite'ı: görsel `Tools/generate_arrow.py` ile çizilir, asset `NexumSymbolSprites` ile kurulur (`Assets/Resources/Sprite Assets/NexumSymbols.asset`). Sprite yüklenemezse sessizce değil, **bir kez hata loglanarak** `->` kalıbına düşülür. Kalıplar sözlükte: `reaction.inputs` ("{0} + {1}") ve `reaction.equation` ("{0} [ok] {1}"). Okun boyu/hizası `GlyphRect` + `scale` + `bearingY` ile elle ayarlıdır ve **ölçümle korunur**: `ArrowCalibrationTests` dört canvas boyutunda ve iki dilde boy = punto'nun %40'ı (±%5) ve merkez sapması ≤ %3 ister. Model: `yükseklik% = 22.6 × scale`, `merkez% = (-36.0 - 9.0×scale) + (0.68×scale) × bearingY`. **Yeni bir denklem gösterimi eklenirse kendi string kalıbını kurmaz, ReactionText'i çağırır.**
- **Tarif defteri:** Keşif `RecipeBook.Discover(key)` ile kaydedilir (ilk birleşmede; ikinci kez keşif sayılmaz). Tarifler yalnızca Game sahnesinde (`GridManager.recipes`) olduğu, defter ise ana menüde de açıldığı için tablo `Assets/Resources/RecipeCatalog.asset` içine kopyalanır (`NexumRecipeCatalog`, idempotent). **Tarif tablosu değişirse bu kataloğu yeniden üret.** Mevcut oyuncular için **geriye dönük doldurma** üretim grafiğinden türetilir: açılan bölümlerin hedefleri "gerekli" olur; bir bileşiği **tek** bir tarif üretiyorsa o tarif zorunludur ve girdileri de gerekli olur, **birden fazla üretici varsa hiçbiri sayılmaz** (muhafazakâr: oyuncunun yapmamış olabileceği tarif verilmez). Bir kez çalışır (`SaveData.recipeBackfillDone`).
- **Sistem bildirimi bandı:** `UIManager.ShowSystemMessage` kombo bandını (merkez 328) **kullanamaz** — yeni tarif keşfi ile kombo yazısı aynı karede doğuyor. Bildirim tahtanın altındaki kendi bandındadır (grid alt kenarı −610 ile katalizör göstergesi üstü −718 arası, 108 birim) ve konumu **tahtaya göre** hesaplanır, ekran merkezine göre değil (ikisi de 0.41666666 anchor'ında olduğu için uzun ekranlarda birlikte kayar). Yeni bir kayan bildirim eklenirse bu üç bandın (denklem ≤270, kombo 290–411, sistem tahta altı) hangisine girdiği ölçülmeli.
- **`SaveService` ham erişim:** `PlayerPrefs` yalnızca `SaveService.cs` içinde kullanılabilir (validator FAIL verir). Testlerin eski sürüm kaydı yazması ve kendi yedeğini alması için **`ExportRaw` / `ImportRaw`** kapısı vardır; oyun kodu bunları çağırmaz. Yeni test yazarken `PlayerPrefs`'e doğrudan dokunma.
- **UIBuilder nokta anchor'ı:** `SetFixed(anchor, size)` + `SetRectPosition(pos)` ikilisini KULLANMA — ilk çağrı konumu sıfırlar, ikincisi geri yazar; dosya değişmese bile kurucu her koşuda "güncellendi" raporlar ve idempotans kanıtı okunamaz hâle gelir. Tek çağrı: `SetFixed(anchor, size, anchoredPosition)`.
- **Test derlemesi ve yansıma:** `Assets/Tests/PlayMode` kendi asmdef'inde; önceden derlenen `Assembly-CSharp` asmdef'leri referans alır, **tersi olmaz**. Bu yüzden oyun tiplerine (GridManager, ReactionText, RecipeBook, RecipeCatalog, panel scriptleri) `Assets/Tests/PlayMode/Reflect.cs` üzerinden erişilir. `SaveService` ve `Loc` kendi asmdef'lerinde olduğu için doğrudan kullanılır.
- **TotalScore KALDIRILDI (2.6):** `SaveData.totalScore` ve `SaveService.AddLevelScore` silindi (`saveVersion` 7; eski kayıttaki alan göçte atılır). Hiçbir ekran göstermiyordu ve hiçbir şey harcamıyordu. Kalıcı para birimi artık **Araştırma Puanı** (aşağıdaki "Araştırma Puanı ve laboratuvar donanımı (2.6)" maddesi). Yeni bir kalıcı toplam skor alanı eklenmez.
- **Çekirdek döngü regresyon testi:** `Assets/Tests/PlayMode/CoreLoopTests.cs` (kazanma bir kez, geri alma sayaçları, duvara kadar kayma, aynı hamlede tekrar birleşmeme, melez spawn sıklığı, serbest modda ceza yok, bölüm ödülünün bir kez yazılması). `Assets/Tests/PlayMode/ShiftBehaviorTests.cs` kaydırma davranışının parmak izini loglar: **`Shift()` refactor'lerinde önce/sonra imza birebir aynı kalmalı** (davranış bilerek değişiyorsa commit mesajına yeni imza yazılır).
- **Ölçüm aracı:** `Tools/sim_core_loop.py` tarifleri, spawn havuzlarını ve hedefleri `Game.unity`'den okur. `python Tools/sim_core_loop.py [oyun_sayisi] [derinlik]`; `NEXUM_SCENE` ortam değişkeniyle başka bir sahne dosyası (ör. depodan çıkarılmış eski sürüm) okunabilir. Derin bot ileriye bakarken spawn'i yok sayar; **mutlak kazanma oranı değil, senaryolar arası fark anlamlıdır**.
- **Terminal komutları:** Kullanıcıya verilen tüm komutlar **Windows PowerShell** uyumlu olmalı (`&` çağrı operatörü, Windows yolları, `$env:` değişkenleri). Bash/POSIX sözdizimi kullanma. Batch mode Unity komutlarının sonuna `| Out-Null` eklenir.
- **Satır sonları (.gitattributes):** Depo kökündeki `.gitattributes` `* text=auto eol=lf` ile hem depoyu hem çalışma kopyasını LF'e sabitler; `core.autocrlf` ayarı artık sonucu değiştirmez. Unity YAML ve kod uzantıları metin, görsel/font/ses/dll/apk ikili olarak işaretlidir. (Sahne birleştirme için UnityYAMLMerge ayrıca kurulabilir; şu an yapılandırılmadı.)
- **Ses import kuralı:** 10 sn üstü → Streaming + Vorbis + quality ~0.7 + loadInBackground; 3 sn altı → Decompress On Load + ADPCM + forceToMono; arası → Compressed In Memory + Vorbis. Süre MP3 başlığından tahmin edilmez, Unity'nin `AudioClip.length` değeri esas alınır (validator bunu kontrol eder). Yalnızca mevcut alanların değeri değiştirilir; yeni platform bloğu Editor işidir.
- **İkinci şans (quiz):** Hak, quiz paneli açıldığı anda tüketilir (`UIManager.ShowQuizPanel` içinde `GridManager.Instance.hasUsedRevive = true`). Yanlış cevapta oyun sonu ekranına dönülür ve buton bir daha görünmez; doğru cevapta oyun devam eder. Bayrak GridManager örneğinde tutulur, sahne yeniden yüklenince (Yeniden Başlat / Sonraki Bölüm / menüden bölüme giriş) sıfırlanır.
- **Geri tuşu (Android):** `Assets/Scripts/Core/BackButtonHandler.cs` sahneye eklenmez, `RuntimeInitializeOnLoadMethod` ile gizli kalıcı obje olarak kurulur. Ana menüde açık panel kapanır (iç içe panelde önce en üstteki: profil e-posta pop-up → ansiklopedi detayı → nasıl oynanır pop-up), kökte 2 saniyelik "çıkmak için tekrar bas" (Android Toast + titreşim). Kayıt ekranında kaydı iptal etmez, yalnızca mentor kartını kapatır. Oyunda: quiz → oyun sonu ekranı, oyun sonu/bölüm tamamlandı/deney föyü → ana menü, undo/hipotez/ipucu → kapanır, modal yoksa duraklat açılır/kapanır. Karar mantığı `HandleBackPress()` içinde toplanır; PlayMode testi bunu çağırarak doğrular. **Yeni panel eklenirse bu zincire de eklenmeli.** `MainMenuManager.IsSwitching` panel geçişi sürerken hem geri tuşunu hem yeni geçişi bloklar (panel ölçek 0'da kalmasın).
- **Buton sesi:** `UIManager.PlayButtonSound` kare koruması taşır (aynı karede ikinci çağrı yok sayılır). Bu sayede sahne OnClick listesinde sesi olan ve olmayan butonlar birlikte çalışır: `TogglePause`, `GoToMainMenu`, `RestartGame` ve `NextLevel` sesi koddan çalar, çift ses olmaz. Quiz şıkları bilerek sessiz (doğru/yanlış sesi var). `AudioManager.PlaySFX` "SfxOn" ayarına baktığı için ses kapalıyken hiçbiri çalmaz.
- **Kayıt doğrulaması:** İsim `Trim` edilir, 2–20 karakter; hata durumunda uyarı metni kırmızıya döner, kutu `DOKill(true)` sonrası sarsılır, `errorClip` çalar. Mentor seçilmemişse "Önce bir mentor seç". **İki ayrı uyarı alanı var:** isim ve mentor hataları `nameWarningText` (isim kutusunun altında, 11. turda eklendi), e-posta hataları `emailWarningText`. E-posta **isteğe bağlıdır** (tasarım kararı).
- **Kombo yazısı:** `UIManager.ShowComboText` yazıyı birleşmenin olduğu yerde değil, grid üstü (290) ile ScoreButton altı (411) arasındaki banda sabitler (merkez 328, yükselme 45 birim); yatayda birleşmenin sütununu korur ama ekran dışına taşmaz.
- **Panel arka planları (PreserveAspect):** `HowToPlayPanel` ve `SettingsPanel/GlassBackground` arka plan görselini tam ekran stretch kökte taşıyor ve AspectRatioFitter'ları yok; uzun ekranlarda görsel dikeyde %21'e kadar geriliyordu. Çözüm: `Image.PreserveAspect` açık (gerilme yerine içe sığdırma). **AspectRatioFitter (Envelope Parent) bilerek kullanılmadı:** bu iki görsel çerçeve tipi olduğu için Envelope Parent kenarlarındaki çerçeveyi kırpardı. Yeni panel arka planı eklenirken aynı ayrım geçerli: dolgu/doku görselleri ARF Envelope ile, çerçeveli görseller PreserveAspect ile kullanılır.
- **Girdi kilidi (modal paneller):** `GameManager.Update` ilk satırda `IsInputBlocked()` çağırır; true ise swipe ve klavye girdisi hiç işlenmez. Kilit iki koşuldan biriyle açılır: `GridManager.Instance == null` ya da `GridManager.Instance.enabled == false` (tutorial), veya `UIManager.Instance.IsModalPanelOpen`. Modal panel listesi `UIManager.IsModalPanelOpen` içinde: tutorial, pause, quiz, gameOver, win, hypothesis, undo. `assistantPanel` ve `focusPanel` bilerek dışarıda (ipucu oyunu durdurmuyor). **Yeni tam ekran panel eklenirse bu listeye de eklenmeli.** Özellik her karede çalıştığı için arama yapmaz, yalnızca `activeInHierarchy` okur. Regresyon testi: `Assets/Tests/PlayMode/InputLockTests.cs`.
- **Sprite Atlas (V2):** `EditorSettings.spritePackerMode = SpriteAtlasV2` (5; değer çalışma anında enum adıyla doğrulanır). Atlas'lar `Assets/Art/Atlases` altında, `Assets/Editor/NexumAtlasBuilder.cs` ile üretilir (menüden ya da `-executeMethod NexumAtlasBuilder.Run`). İki atlas: `NexumMenuUI` (menü/profil/ayarlar/kayıt UI'ı) ve `NexumGameUI` (oyun HUD'u + taş görselleri). Ayarlar V2'de asset'te değil `.meta` içindeki `SpriteAtlasImporter`'da tutulur: padding 4, rotation kapalı, tight packing kapalı, mipmap kapalı, max 2048, Include in Build açık. Atlas'a alınmayanlar: tam ekran arka planlar, büyük paneller, 9 avatar ve tutorial molekül görselleri (aynı anda tek görünüyorlar; draw call kazancı yok, bellek/boyut maliyeti var). **Yeni sprite eklenince listeye eklenip script yeniden çalıştırılmalı.** Ölçüm (7. turda tam veri build'iyle): atlas'lı 49.480.340 bayt, atlas'sız 49.490.235 bayt → **boyut etkisi ~0**; kazanç draw call tarafında. Atlas'a giren dokuların importer formatı **Uncompressed** olmalı (çift sıkıştırma olmasın); validator bunu kontrol eder.
- **Build ölçümü:** `Assets/Editor/NexumBuild.cs` (`-executeMethod NexumBuild.BuildAndroidApk`) hem `Builds/NEXUM_polish8.apk` hem `Builds/NEXUM_polish8.aab` üretir (yayın paketi AAB'dir). Player ayarlarını **değiştirmez**, yalnızca okur ve loglar. `Builds/` git'te yok sayılır. Kategori dağılımı ve en büyük asset'ler için Unity'nin kendi "Build Report" bölümü (editor log) okunur; `BuildReport.packedAssets` artımlı build'de boş gelir.
- **CaCO₃ tarifi:** `CaO + CO₂ → CaCO₃` (7. turda düzeltildi; önceki `CaO + O₂` kimyasal olarak yanlıştı). Yinelenen `CO + O → CO₂` tarifi kaldırıldı, tablo 15 satır. `CaCO3_Data.recipe` metni de eşlendi. Tarif tablosunun geri kalanı hâlâ kapsam dışı.
- **LevelCompletePanel:** başlık ve iki buton dikeyde ortalı (y = 199 / 49 / −159). Üçü de merkez anchor'lı, grup yarı yüksekliği 224.
- **Profil istatistik kartları:** "TOPLAM SENTEZ" = `TotalSynthesis` (GridManager yazıyor). "AÇILAN BÖLÜM" = `MaxLevelUnlocked` (etiket 8. turda veriye uyduruldu). "QUİZ BAŞARISI" = `QuizCorrect / QuizAttempts`; hiç quiz çözülmediyse "—" yazılır. "LABORATUVAR KAZASI" = `TotalAccidents`; `UIManager.ShowGameOver` oyun başına **bir kez** artırır (`accidentCounted` bayrağı), böylece ikinci şans quizi yanlış cevaplanıp oyun sonu ekranı tekrar açıldığında aynı oyun iki kez sayılmaz. Bayrak sahne yüklenince sıfırlanır.
- **Metin uzunluğu kuralı (%85):** Oyun içi metinler kutusunun **%85'ini geçmez**. Gerekçe: Faz 6'da İngilizce çeviri ve büyük yazı boyutu seçeneği gelecek, ikisi de metni uzatır; bugün tam dolan kutu o zaman taşar. Yeni metin eklenirken ya da değiştirilirken ilgili sığma testi çalıştırılır.
- **Tarif ipuçları:** 21 tarifin `scientificHint` alanı dolu. Tek kaynak `Assets/Editor/NexumCompoundTexts.cs` (idempotent; menü: *NEXUM → Kimya Metinlerini Yaz*, batch: `-executeMethod NexumCompoundTexts.Run`); script sahnede karşılığı olmayan anahtarı ve tabloda karşılığı olmayan tarifi hata olarak bildirir. Metin `GridManager.ActivateHint` içinde alt bilgi satırıyla birleştirilip `HintMessageText` (807×350, font 35) kutusunda gösterilir. **Sınır ölçümle korunuyor:** `Assets/Tests/PlayMode/HintFitTests.cs` her tarifin metnini gerçek kutuda TMP'ye hesaplatır; **%85'i aşan metin testi düşürür** (sığıyor olsa bile). Yükseklik satır sayısına göre basamaklı: ana metin 2 satır = 268 birim (%77), 3 satır = 309 birim (%88). Yani kural pratikte **ana metin en fazla 2 satır** demek; 13. turda 21 metnin hepsi %77'ye indirildi. Karakter sınırı sabit değil (satır kırılmasına bağlı), ama ~80 karakter güvenli.
- **Ansiklopedi detay satırı:** "Formül:" değil **"Sentez:"**; tarifi boş olan temel elementlerde "Sentez: Temel element" yazılır (`EncyclopediaManager.OpenDetailPanel`). ElementData'daki `recipe` alanı tarif metnidir, formül değil.
- **ContentSizeFitter kuralı:** Boyutu `ContentSizeFitter` tarafından sürülen RectTransform'larda **`LayoutRebuilder.ForceRebuildLayoutImmediate` kullanma**. Gerekiyorsa `LayoutRebuilder.MarkLayoutForRebuild` ya da bir kare bekleyip (coroutine, `yield return null`) doğrudan değer yazma tercih edilir.
- **Panel kaydırması:** `MainMenuManager.SwitchPanel`, açılan panel için `ResetScrollPositionsNextFrame` coroutine'ini başlatır: iki kare boyunca `StopMovement()` + `content.anchoredPosition = (0,0)`. `normalizedPosition` ataması KULLANILMAZ — panel aktif edildiği karede ScrollRect'in viewport/content sınırları güncel olmadığı için içerik dibe kayıyordu (5. turda ölçüldü: profil 897, ansiklopedi 1170 birim). İçerik pivotu üstte olduğu için `anchoredPosition.y = 0` her ekranda en üst demektir ve içerik boyutundan bağımsızdır. Sahnede içerik kaydırılmış kaydedilmişse validator uyarır.
- **Panel regresyon testi:** `Assets/Tests/PlayMode/PanelScrollTests.cs` panelleri 5'er kez açıp kapatır; içerik yüksekliği, kart sayısı ve kaydırma konumu sabit kalmalı. Panel / ScrollRect / layout değişikliklerinden sonra çalıştırılır (`-batchmode -runTests -testPlatform PlayMode`). Not: PlayMode testi `ProjectSettings.asset` içindeki `runInBackground` değerini 1 yapar; bu istem dışı değişiklik commit edilmeden `git restore` ile geri alınır.
- **Profil paneli yerleşimi:** Content (VerticalLayoutGroup, spacing 40, UpperCenter) → HeroCard 1063×1536 + StatsSection 884×1400; toplam 2976. StatsSection içinde: `SectionFrame` (stretch, Registration_cartblue, beyaz alfa 0.6, raycast kapalı), `StatsHeaderText` (860×110 @ y −24, Orbitron SemiBold 36, #8FD8FF), `StatsGrid` (884×1224 @ y −154; hücre 430×600, boşluk 24, 2 sütun). Kart başlıkları 380×85 font 36, değerler 400×70 font 64. İçerik viewport'tan ~1056 birim uzun olduğu için kaydırma gereklidir.
- **Quiz paneli yerleşimi:** QuizPanel tam ekran karartma (stretch) kalır; içindeki çerçeve 900×1100 merkezde, soru 800×300 @ y=330 (TMP otomatik boyut 34-50), şıklar y = 60 / -80 / -220 / -360. Geri bildirim sırasında soru metni koda göre ortaya alınır (800×700 @ y=0) ve quiz tekrar açılınca eski yerine döner.
- **Doku import kuralı:** Kullanım boyutu hesaplanırken **çalışma zamanında atanan sprite'lar da** dikkate alınır (ör. avatarlar kayıt ekranında 663×724 gösteriliyor; yalnızca sahnedeki Image boyutuna bakmak yanıltır). `maxTextureSize` = dokunun en büyük kullanım boyutunun 1,5 katından büyük en küçük 2'nin kuvveti (en az 256, en çok 2048, kaynak boyutu aşmadan). UI dokularında mipmap kapalı, Read/Write kapalı. Değişiklik yalnızca `TextureImporter.maxTextureSize` ve `DefaultTexturePlatform` bloğunda yapılır; Android blokları `overridden: 0` olduğu için Default değeri geçerlidir. Yeni platform bloğu eklemek Editor işidir. **Tekil istisna:** 13 deney föyü molekül/formül görseli 512'de tutulur (kural 1024 derdi); 400 birimde çiziliyorlar, 1440 genişlikte bile 533 piksel, yani hâlâ küçültme. APK'da ~3,9 MiB kazandırdı. Bulanık görünürlerse tek değer değişikliğiyle 1024'e dönülür; validator'daki bulanıklık kontrolünde bu 13 dosya muaftır.
- **Görsel kuralı (Linear renk uzayı):** Şeffaf alanların alfası tam 0 olmalı. Alfası 1–9 olan geniş katmanlar koyu arka planda gri kutu olarak görünür. Tarama aracı: `scratchpad/AlphaScan.ps1`; temizleme + Lanczos küçültme: `scratchpad/CleanSprite.ps1` (spriteMode Single ve border yoksa boyut değiştirilebilir).
- **Resources kuralı:** `Assets/Resources` altında yalnızca kodla yüklenenler durur (şu an Elements ve DOTweenSettings). Yeni bir şey eklenirse `NexumValidation.AllowedResources` listesi de güncellenmeli; aksi hâlde validator uyarı verir. Görseller `Assets/Art`, sesler `Assets/Audio`, ScriptableObject verileri `Assets/Data` altına konur.
- **TMP font önbelleği:** `Assets/TextMesh Pro` altındaki font asset'lerinde (özellikle `LiberationSans SDF - Fallback.asset`) yalnızca dinamik atlas / glif önbelleği değişmişse bu sorun sayılmaz; sorulmadan `git restore` ile geri alınır ve raporda tek satırla belirtilir. Bu dosyalarda başka türden bir değişiklik olursa durulup kullanıcıya sorulur.
- **Boyut tahminleri:** Build boyutu tahminleri yalnızca gerçekten referanssız asset'ler ve doku import ayarları üzerinden yapılır. Sahnede kullanılan bir asset klasörü değişse de build'e girmeye devam eder.

- **Quiz soru seçimi (`Assets/Scripts/QuizSelector.cs`):** `UIManager.ShowQuizPanel` artık `Random.Range` kullanmaz. Kural: yanlış cevaplanan soru `SaveData.quizWrongPool`'a girer, doğru cevaplanınca çıkar (küme; aynı soru iki kez durmaz). Havuz boş değilse soru **1/3 olasılıkla havuzdan**, kalan 2/3'te **havuzun DIŞINDAN** gelir — iki küme bilerek ayrık, yoksa pay havuz büyüdükçe şişer (12/36 havuzda %56) ve tavan ölçülemez. En son sorulan soru (`quizLastAsked`) hiçbir turda seçilemez. Havuz **yalnızca `RecordAnswer` ile, yani kesinleşmiş cevapla** değişir; panelin açılması havuza dokunmaz. Bankada olmayan ad ilk seçimde ayıklanır. Ölçüm: `QuizPoolTests` (3000 çekilişte pay %32,3). Oran değişecekse `PoolShare` tek yerde.
- **Quiz açıklaması:** 36 sorunun tamamında açıklama var; metin asset'te DEĞİL sözlükte (`QuizStrings.cs` tohumlar, `NexumLocalize` derler) ve anahtar `ChemistryQuiz.ExplanationKey` ile **asset adından türetilir** (`quiz.soru_7.explain`), yani ikisi ayrışamaz. Doğru cevap panelinde başlık + açıklama + "dokun" ipucu `quiz.correct_explained` kalıbıyla dizilir. Bekleme: **en az 2 sn, sonra YALNIZCA dokununca kapanır** — kendiliğinden kapanma YOK. (Önce 10 sn'lik üst sınır vardı; metni yavaş okuyanın açıklaması ortasından kesiliyordu ve "okumaya yeten süre" diye evrensel bir değer yok. Panel açıkken oyun zaten duruyor.) Kapandıktan sonra akış aynı: `ApplyReviveBonus`. Sınırın geri gelmesini `QuizAnswerFlowTests` yakalar (30 sn dokunulmadan açık kalma + sabit adı taraması). Yeni soru eklenirse açıklaması da `QuizStrings`e yazılır — eksikse `QuizBankTests` düşer.
- **Quiz soru puntosu pişirildi:** Game sahnesindeki `QuizPanel` soru metninde auto-size KAPALI, punto **46**. Auto-size açıkken TMP metni kutuya sığdırdığı için doluluk her metinde %100 çıkıyor, yani %85 kuralı ölçülemez hâle geliyordu. 46, dört canvas boyutunda ve iki dilde %85 sınırını geçen en büyük punto (en kötü soru %73, en kötü cevap %70). Merdiven ölçümü: `QuizFitTests.PuntoMerdiveniOlculuyor`.
- **Bilgi Kartları ayarı (`flashcardsOn`):** duraklat kartındaki "BİLİYOR MUYDUN?" alt başlığı ile bilgi metnini yönetir; kapalıyken ikisi gizlenir, kartın kendisi/başlığı/üç butonu yerinde kalır. Parçalar `UIManager.flashcardObjects` dizisinde, sahneye `Assets/Editor/NexumFlashcardBind.cs` ile bağlı (yalnızca alan DEĞERİ yazılır; `RecipeBookBuilder` bugün sahnenin kayıtlı hâlini üretmediği için oradan bağlanmadı — bkz. `docs/NEXT_3B.md`). Ölçüm: `FlashcardSettingTests`.
- **Soru bankası (`Assets/Data/Quizzes`):** 36 soru, tek kurucu `Assets/Editor/NexumQuizBank.cs` (idempotent; menü *NEXUM → Quiz Bankasını Kur*, batch `-executeMethod NexumQuizBank.Run`). Kurucu soruları, etiketleri (konu · zorluk 1-3 · ilgili bileşik) ve `UIManager.allQuizzes` listesini yazar. Mevcut soruların şık ve gövde düzeltmeleri de kurucudadır (`YazimDuzeltmeleri` / `GovdeDuzeltmeleri`): eski metin birebir eşleşmezse hiçbir şey yazılmaz, hata raporlanır. **`relatedCompound` boş olabilir** (kavram sorusu); `topic` her soruda zorunlu. Etiketler Faz 5'in "KAYNAMA NOKTASI" modu için; o mod KURULMADI. Kimya doğruluğu `docs/QUIZ_REVIEW.md` tablosunda satır satır onaylanır — yeni soru eklenirse tabloya da eklenir.

- **XP, rütbe ve rozet (2.1):** kurallar `Assets/Scripts/Progression`
  (`Nexum.Progression` asmdef) içinde ve **hiçbir oyun tipine bağlı
  değil** — bölüm, tarif ve quiz sayıları `ProgressionBootstrap`
  üzerinden parametre olarak gelir. Dört kesin kural:
  1. **XP KAZANILAN puandan beslenir** (`LevelRun.EarnedScore`), kalan
     skordan (`GameManager.currentScore`) değil.
  2. **Geri alınan hamle XP bırakmaz** — anlık görüntüyle değil YAPIYLA:
     XP'nin hiçbir yazıcısı geri alınabilir bir ana bağlı değildir
     (bölüm XP'si kazanma ekranında, tarif XP'si kesinleşmiş keşifte,
     quiz XP'si değerlendirilmiş cevapta ödenir). **Yeni bir XP kaynağı
     eklenirken önce bu sorulur**; cevabı "evet, geri alınabilir" ise
     kaynak oraya bağlanmaz.
  3. **Çiftlik yok:** bölüm XP'si `levelXpGranted[i]` defteriyle "en iyi
     sonuç" muhasebesidir; aynı bölümü tekrar bitirmek 0 XP verir, daha
     iyi bitirmek yalnızca farkı verir. Quiz bir soruya ömründe bir kez
     öder (`quizXpAwarded`) ve toplam ödül banka boyunu aşamaz
     (`quizXpPaid`).
  4. **Yeni bir XP kaynağı `XpSources` bayrak tablosuna yazılır**;
     miktarı `ProgressionTable`'da tanımlı olsa bile bayrak kapalıyken
     XP verilmez. Rozetler için aynısı `Badges.Badge.available`.
  Rütbe/rozet metinleri yalnızca `CodeStrings`'te; tablo yalnızca
  `ProgressionTable.Ranks` / `Badges.All` içinde. **Rozet XP vermez.**
  **Rütbe adları ve eşikleri 25 Kasım 2026'da ONAYLANDI** (Çırak 0 · Stajyer 150 ·
  Laborant 400 · Araştırmacı 800 · Kimyager 1400 · Baş Kimyager 2400 ·
  Nobel Adayı 4000); değiştirilecekse `Tools/sim_xp.py` yeniden
  koşturulup `docs/DESIGN_TOKENS.md` 12.2 güncellenir. **Açık madde:**
  `ProfileDefaultName` de "Baş Kimyager" — adsız oyuncuda ad ve rütbe
  şeritte alt alta çakışıyor, varsayılan ad 2.3'te değişecek.
  **Rozet listesi ve görselleri de 25 Kasım 2026'da ONAYLANDI**
  (`docs/ui-kit/badges.png`). Glifler `Tools/ui-kit/badges/` altında ve
  **bilerek `Assets` dışında**: 2.1'de rozeti gösteren ekran yok,
  kullanılmayan sprite build'e girmez. Rozet duvarı 2.3'te kurulurken
  glifler `NexumKitImport` ve `NexumAtlasBuilder` listelerine eklenir
  (adımlar `docs/DESIGN_TOKENS.md` 12.4 sonunda). Rozetler bugünden
  kazanılıp kayda yazılıyor.
  Ölçüm: `ProgressionTests`, `RankTableTests`, `BadgeTests`,
  `ProgressionMigrationTests`, `ProgressionWiringTests`,
  `ProgressionFitTests`.
- **Kutlama ölçülü olmalı:** rütbe atlama paneli tam ekran parlama,
  hale ya da yanıp sönme KULLANMAZ; zemin sabit alfalı düz bir perde
  (`palette.scrim`), tek hareket bir seferlik ölçek tween'i, süresi
  temadan. Kendiliğinden kapanmaz, dokununca kapanır ve bir kez
  gösterilir (`rankCelebrated`). Oyunun ortasında açılmaz: yalnızca
  sonuç kartından sonra ve ana menüde.
- **Bölüm haritası (2.5):** fasıl eşlemesi TEK yerde
  (`UI/LevelChapters`) ve tablo bölümlerin tamamını kapsamazsa kurucu
  DURUR. Beş kesin kural:
  1. **Düğümün görselini TEK kural yazar** (`LevelNodeView`).
     `LevelMenuManager`'ın eski çizim kodu kaldırıldı; aynı `Image`'ı iki
     kural sürdüğü sürece hangisinin son yazdığı çağrı sırasına kalır.
  2. **Kilitli düğüm KARANLIK DEĞİL:** siluet kapsül + hedef formülü +
     kilit simgesi; dokunmak önizleme AÇMAZ, "Önce Bölüm N tamamlanmalı"
     der. Keşfi bozan şey formül değil TARİF'tir.
  3. **Önizleme kartı keşfi bozmaz:** tepkimeler üretim grafiğinden
     türetilir (`LevelPlan.Steps`), keşfedilmemiş olan `? + ? → ?` ve
     denklem yine `ReactionText`'ten geçer. Ölçüm İKİ YÖNLÜ (boş kayıtta
     sızmıyor + her şey keşfedilmişken yazılıyor); tek yönlü ölçerken boş
     bir metin de geçerdi.
  4. **"Sıradaki bölüm" tek kaynak** (`LevelProgress.NextLevelIndex`):
     açık ama bitirilmemiş ilk bölüm, hepsi bitmişse en az yıldızlı
     bölüm. Kahraman kart ile haritanın kayma hedefi aynı özelliği okur.
  5. **Harita düğümleri TAŞINDI, yeniden yaratılmadı** (`fileID`
     korundu) ve düğümün yolu tek kaynak oldu
     (`LevelMapBuilder.NodePath`; `LevelMapStarsBuilder` onu sorar).
     Düğüm sütunları **±150** — ±250'de kapsül geri tuşunun dokunma
     alanını 74 birim keserdi.
  6. **Önizleme kartının tepkime listesi İKİ SÜTUN** ve bu ölçümün
     kararı: on tepkime tek sütunda 662 birim istiyor (30 puntoda satır
     66), kutu 460 — punto küçültmek yasak, kutuyu 780 yapmak kartı
     1838'e taşıyor. Ekrandaki listenin tamamını
     `LevelPreviewCard.ReactionsOnScreen` verir; **ölçüm ve "keşif
     sızmıyor" kontrolü oradan okur**, tek sütuna bakmak listenin
     yarısını ölçmek olur. İki hedefli düğümün puntosu 40 (50'de %97).
  7. **Render durumları geliştirici panelinden** gelir
     (`DevPanel.HaritaDurumu` → `NexumDeviceShot`): görüntüdeki hâl,
     cihazda tek dokunuşla kurulabilen hâlin ta kendisi. İkinci bir
     "temsilî kayıt" tablosu tutulmaz.
  **Haritaya yeni bir satır/parça eklenirse** satır yüksekliği (330)
  yeniden ölçülür: `LevelMapFitTests.HaritaSatirlari_BirbirineGirmiyor`
  hem satır çakışmasını hem düğüm parçasının satır dışına taşmasını
  yakalar. Ayrıntı: `docs/DESIGN_TOKENS.md` 16.
- **Hamle sayacı tek biçim (2.5):** "kullandığın / sınır", bu sırayla ve
  kalıbı kuran tek yer `UI/MoveCount`. Sıra ile birim AYRI (kutuda
  "HAMLE" etiketi zaten var). `CodeStrings.MovesUsedOfLimit` /
  `MovesUnit` anahtarlarına **başka dosya dokunamaz**: `MoveFormatTests`
  `Assets/Scripts` altını tarar ve kaçak dosyada düşer. Yeni bir hamle
  gösterimi eklenirse kendi kalıbını kurmaz, `MoveCount`'u çağırır.
- **Araştırma Puanı (tasarım 25 Kasım 2026'da ONAYLANDI, KOD YOK):**
  `docs/ECONOMY_PROPOSAL.md`. Üç bağlayıcı karar: (1) **bölüm skoru
  bölüm içi cüzdan olarak KALIR** — ipucu/geri al/Joker bedelleri
  değişmez; RP yalnızca KALICI yükseltmelerin para birimidir.
  (2) **İade yok** (denge ölçülebilir kalsın); karşılığında her
  yükseltmenin etkisi ekranda somut yazılır ve ilk basamaklar ucuz
  tutulur. (3) **Yükseltme listesi bugünkü arzın altında kalır**
  (arz 491 RP, liste 470 RP) — hub'daki "uygulanmamış giriş tamamen
  gizli" kuralı yükseltme ekranında da geçerli, erişilemez madde
  gösterilmez. Bunun bedeli %100 tamamlayan oyuncuda para biriminin
  susması; bu yüzden **Faz 3'ün günlük bulmaca turu arzı ve yeni
  maddeleri BİRLİKTE getirmek zorunda**. Uygulama turu, yükseltmeleri
  `baseHintCost` / `currentUndoLimit` / `CatalystChargeLimit` /
  `startingTileCount` değerlerine bağlayacağı için oyun hissini
  değiştirir: kendi analiz + onay turunu ister.
- **Araştırma Puanı ve laboratuvar donanımı (2.6, UYGULANDI):** tasarım
  `docs/ECONOMY_PROPOSAL.md`. Kesin kurallar:
  1. **RP'nin İKİNCİ DEFTERİ YOK.** Bakiye (`researchPoints`) +
     `UpgradeService.SpentTotal()` her zaman XP defterlerinden türetilen
     `ResearchService.Derive` toplamına eşit; kapı
     `ResearchTests.Degismez_BakiyePlusHarcanan_DefterlerdenTureyenEsit`.
     Yeni bir RP kaynağı eklenirse hem `ResearchTable`'a hem `Derive`'a
     hem `ResearchSources` bayrak tablosuna yazılır. Çiftlik korumaları
     XP'ninkiyle ORTAK (bölüm "en iyi sonuç", tarif/soru bir kez, yıldız
     yalnızca yeni bit, rozet bir kez).
  2. **Arz tavanı 576 RP, liste 560 RP (%97,2).** Tavan HESAPLANIR
     (`ResearchTable.SupplyCeiling`); liste arzın %90–%100'ü olmak zorunda
     (`ResearchTests.ListeArzinYuzde90ileYuzde100Arasinda`). Yeni kaynak
     ya da yeni madde bu aralığı bozarsa ikisi BİRLİKTE güncellenir.
  3. **Etkisi ölçülemeyen yükseltme SATILMAZ.** Her basamak
     `Tools/sim_upgrades.py` ile ölçülür (`docs/upgrade_measurements.json`);
     ölçüm CANLI `UpgradeTable` ile aynı olmak zorunda
     (`UpgradeTests.OlcumDosyasi_CanliTabloyla_AyniTablo`), tüm
     yükseltmeler açıkken ★2 oranı %90'ı geçemez. Tablo değişirse araç
     yeniden koşturulur. **Asistan ödeneği (ipucu 25 → 20 → 15) kazanma
     oranıyla DEĞİL bütçe oranıyla ölçülür** (referans bot ipucu
     kullanmaz; "ilk ipucu / kazanılan puan" ve "3 ipucunun toplamı /
     kazanılan puan", L1–L7); **ilk basamağı listenin en ucuz maddesidir**
     (`UpgradeTests.AsistanIlkBasamagi_ListeninEnUcuzMaddesi`).
     Yükseltme kimlikleri ekran sırasıdır: katalizör 0, asistan 1,
     reaktif 2, imza 3 (`UpgradeTable`).
  4. **İade YOK; satın alma ONAY KARTINDAN geçer.** Fiyat butonu satın
     almaz, kart açar; vazgeç ve geri tuşu hiçbir şey harcamaz.
  5. **Sınav modunda yükseltmeler KAPALI** ve bu tek kapıda
     (`UpgradeService.ActiveFor`); oyun tarafı değerleri yalnızca
     `UpgradeService`'ten okur (dağıtık sabit yok). Faz 5'in KAYNAMA
     NOKTASI modu da bu kapıdan geçer.
  6. **Panel yalnızca MainMenu'de** (`LabEquipmentBuilder.Scenes`);
     oyun içinden açma yolu YOK — satın alma oyun içi karar değil.
     Oyun içinden girişi eklenirse Game sahnesine de kurulur.
  7. **Faz 3 şartı (3.4'te arz ve numune alımı geldi; yeni harcama yerleri Faz 4):** günlük bulmaca RP arzını ve yeni harcama yerlerini
     BİRLİKTE getirmek zorunda (`docs/STATUS.md`).
  Ölçüm: `ResearchTests`, `UpgradeTests`, `LabEquipmentTests`,
  `BackButtonTests`.
- **Laboratuvarım / koleksiyon vitrini (2.4):** içerik
  `Assets/Scripts/UI/Collection.cs` içinde **türetilir, yazılmaz** —
  koleksiyon = `RecipeCatalog`'da bir tarifin ÜRÜNÜ olan her taş (temel
  elementler yok, cevabı `TileLevels` verir). Dört kesin kural:
  1. **"Üretildi" İKİNCİ KEZ KAYDEDİLMEZ.** Tek kayıt tarif defterinin
     keşif kümesi (`SaveData.discoveredRecipes`); bir bileşiği üreten
     tariflerden HERHANGİ BİRİ keşfedilmişse üretilmiş sayılır.
     `SaveData`'ya "üretilen bileşikler" alanı eklemek YASAK ve kapı
     `CollectionTests.Kayitta_IkinciBirUretimKaydiYok`.
  2. **Kararsız ara ürünler NH · C₂ · Fe₂** (8 Aralık 2026 kararı,
     başka taş eklenmez/çıkarılmaz) vitrinde KALIR ama mühürlü ampul +
     "KARARSIZ ARA ÜRÜN" etiketiyle; bayrak TEK yerde
     (`RecipeCatalog.TileInfo.unstable`, `NexumRecipeCatalog` yazar).
     Yeni bir kararsız ürün eklenirse o listeye yazılır, ikinci bir
     tablo tutulmaz.
  3. **Üretilmemiş bileşiğin FORMÜLÜ GÖSTERİLMEZ** (siluet yuva);
     keşfi bozmamak için, defterdeki `? + ? → ?` ile aynı dil.
  4. **Sıvı rengi = seviye rengi**, tek kaynak
     `Assets/Scripts/Core/TileLevelPalette.cs` — sprite düz beyaz
     çizilir, renk çalışma zamanında verilir; `generate_ui_kit.py`
     rolleri o dosyadan okur, yani seviye paleti iki yerde durmaz.
  5. **"Görüldü" kaydı ÜRETİM KAYDI DEĞİL.** Yeni şişe animasyonu
     (açılışta bir kez, her şişe için) mührünü `SaveData.seenCompounds`
     (`saveVersion` 6) içinde tutar; mühür animasyon BAŞLARKEN vurulur,
     bitişinde değil. Listeyi silmek animasyonu tekrar oynatır, hiçbir
     bileşiği üretilmemiş YAPMAZ. 2. maddenin alan taraması `seen` geçen
     alanları da yakalar; bu iki alan ad ad muaf ve muafiyetin bedeli
     `CollectionTests.GorulduKaydi_UretimKaydiDegil`. Göçte mevcut
     keşiflerin HEPSİ görüldü sayılır; anlık görüntüyü
     `Collection.RunSeenBackfillOnce` alır ve `ProgressionBootstrap` onu
     defter doldurmasından SONRA çağırır.
  Panel bugün yalnızca `MainMenu`'ye kurulu ve bu bir parametre
  (`MyLabBuilder.Scenes`); oyun içinden giriş eklenirse Game sahnesine
  de kurulur. Hub girişi (`LabRow/MyLabCard`) `MenuHubBuilder`'ın işi:
  üç eşit kart ölçümde sığmadığı için (%120 / %132 / %155, sınır %85)
  Laboratuvarım kendi tam genişlik satırında — gerekçe ve tablo
  `docs/DESIGN_TOKENS.md` 15.11, kapı `HubInfoRowTests`. **Kurucu panel objesini kuruluştan ÖNCE kapatır** (açık
  panelde ARF/LayoutGroup kurucunun rect'lerini ezip sahneye yazıyor ve
  ilk koşu depodaki sahneyi üretmiyor). Ölçüm: `CollectionTests`,
  `MyLabPanelTests`, `LabFitTests`, `BackButtonTests`. Ayrıntı:
  `docs/DESIGN_TOKENS.md` 15.
- **Üç yıldız (2.2):** kurallar `StarRules`, muhasebe `StarService`.
  - **Yıldızlar BİT MASKESİ, sayı DEĞİL.** ★2 kaçıp ★3 kazanılabilir;
    sayı tutmak hangi yıldızın alındığını kaybeder ve ekranda yanlış
    yuvayı doldurur. Yeni bir yıldız eklenirse maskeye bit eklenir.
  - **Katalizörün BEDAVA Joker hakkı ★3'ü BOZMAZ** (ödül cezaya
    dönmemeli); yalnızca ücretli Joker bozar. **Geri alma bozmaz:**
    hamle sayısı geri gider, yardım bayrakları GİTMEZ.
  - **Serbest modda yıldız YOK** ve bu sessiz bir varsayıma
    bırakılmadı: çağrı `starsAllowed` parametresini açıkça geçer.
  - **Çiftlik koruması maskeden gelir:** XP yalnızca YENİ bitler için
    ödenir (`yeni & ~eski`), ikinci bir sayaç yazılmaz.
  - **Hamle sınırları ÖLÇÜMLE kalibre edilir** (`Tools/sim_stars.py`):
    kazanan oyunların %75'i, yükseltmesiz zeminde. Sınır değişecekse
    araç yeniden koşturulup `docs/DESIGN_TOKENS.md` 13.3 güncellenir.
    **Tablo 3 Aralık 2026'da yeniden kalibre edildi ve ONAY BEKLİYOR:**
    8 · 11 · 16 · 37 · 30 · 38 · 43 (eski onaylı tablo
    8 · 11 · 15 · 33 · 29 · 28 · 37 geçersiz — denge turu L4–L7'yi
    kolaylaştırdı ve ölçüm referans bota geçti).
    **Sınır değişse bile kazanılmış yıldız DÜŞMEZ:** maske `Record`
    içinde OR ile birikir, hiçbir yol bit düşürmez
    (`StarTests.SinirDegisse_KazanilmisYildizDusmez`).
    Yükseltmeler geldiğinde kalibrasyonun bozulmaması
    `docs/ECONOMY_PROPOSAL.md` §3.1'de şart olarak duruyor.
  - Ölçüm: `StarTests`, `StarWiringTests`, `StarFitTests`.
- **Günlük bulmaca (3.1, UYGULANDI; ekran YOK):** ayrıntı ve verilen
  kararlar `docs/DAILY_PUZZLE.md`. Bağlayıcı kurallar:
  1. **Bulmaca KAYDEDİLMEZ**, `Generate(DailyDate, DailyCatalog)` ile tarihten
     üretilir; `Nexum.Daily` hiçbir oyun derlemesine bağlanamaz (kişisel
     zorluk ayarı yok). **Zorluk yalnızca haftanın gününe bağlıdır.**
  2. **Yasak:** `string.GetHashCode`, `System.Random`, `UnityEngine.Random`,
     saat, kayan nokta üreteçte. Yerel günü YALNIZCA `DailyService.Today()`
     okur. Kapı: `DailySourceGuard` (kaynak taraması) + derleme izolasyonu.
  3. **Bir tablo, tarif ya da katalog değişirse bulmacalar değişir:** altın
     dosya (`docs/daily_golden.txt`) düşer. Çözüm: `DailyTables.GeneratorVersion`
     artırılır, eski sürümün davranışı/kataloğu dondurulur, altın dosya editör
     menüsüyle yeniden yazılır (test dosyayı ASLA kendisi yazmaz).
  4. **Bilgi türleri** (Formül bilmecesi, Kazayı bul) yalnızca `KnowledgeSafe`
     tarifleri kullanır: kararsız tür (NH, C₂, Fe₂) YOK ve atom sayısı
     KORUNUYOR. Katalogdaki 4 korunumsuz tarif dışlanır (oyun dokunulmadı).
  5. **Benzetim = gerçek oyun:** `DailyBoard.Shift` `GridManager.Shift`'in
     kopyasıdır; `GridManager.Shift` kuralı değişirse benzetim de değişir ve
     `DailyParityTests` bunu yakalar (üreteç sürümü de artırılır).
  6. RP kaynağı bayrağı (`ResearchSources.DailyPuzzle`) KAPALI; ekran, kayıt,
     seri ve RP arzı sonraki adımda, harcama yerleriyle BİRLİKTE gelir.
- **Bulmaca oyun ekranları (3.2, UYGULANDI):** ayrıntı `docs/DAILY_PUZZLE.md` §11.
  1. **Bulmaca modu kayda YALNIZ günlük + ödül alanlarını yazar** (3.3 ve 3.4 istisnaları;
     ömür boyu sayaç, tarif keşfi, yıldız, kaza sayacı, açılan bölüm, bölüm XP'si YAZILMAZ). Kapı:
     `PuzzleModeTests.Izolasyon_BesTur_Cozulunce_KayitBirebirAyniKalir`. **Oyun
     koduna eklenen her yeni kayıt yazıcısı `PuzzleMode.Active` altında da düşünülür.**
  2. **Yeni sahne yok:** ızgara türleri Game'de, `PuzzleMode.Active` koruyucuları
     arkasında; modu yalnızca Game sahnesinde yaşar (`AppBootstrap` başka sahnede
     kapatır). `GridManager`/`LevelManager`/`UIManager`'daki koruyucular normal bölümde
     davranışı DEĞİŞTİRMEZ (regresyon: `BulmacadanCikinca_NormalBolum_EskisiGibi`).
  3. **Izgarasız türler yalnızca MainMenu'de** (`PuzzlePanel`) ve bugün yalnızca
     geliştirici panelinden; hub kartı 3.3. Game'e eklenirse `PuzzlePanelBuilder.Scenes`'e yazılır.
  4. **Ödüller 3.4'te geldi** (aşağıdaki 3.4 maddesi): bulmaca modu artık ödül alanlarını da yazabilir.
- **Günlük seri, takvim, Donmuş Numune (3.3, UYGULANDI):** ayrıntı `docs/DAILY_PUZZLE.md` §13.
  1. **Kayıt v8** (`saveVersion` 8): `dailySolvedDays`, `streakCurrent`, `streakLongest`,
     `streakLastDay`, `freezeUsedMonths`, `latestUtcSeconds`, `freezeNoticePending`. Eski kayıtlara
     geriye dönük doldurma YOK (gerçek geçmiş yoktu). Seri ve takvim TEK kayıttan okunur; "seri"
     için ikinci bir sayaç yazılmaz.
  2. **Bulmaca modu izolasyonunun istisnası:** bulmaca modu kayda hiçbir şey yazmaz (3.2) —
     YALNIZ bu yedi günlük alan hariç (`PuzzleModeTests` izolasyon testi bu alanları maskeler ve
     kalanın birebir aynı kaldığını ölçer). Yeni bir günlük alan eklenirse maskeye de yazılır.
  3. **Seri kuralı:** yalnızca BUGÜNÜN bulmacası BUGÜN çözülünce ilerler; arşivden çözüm takvimi
     doldurur, seriyi ilerletmez. Tek gün atlanıp o günün ayının Numune hakkı varsa Numune otomatik
     devreye girer (`freezeNoticePending` → hub bilgisi bir kez); ≥2 gün atlama ya da hak yok =
     seri 0, en uzun seri KALIR; seri yokken Numune YAKILMAZ.
  4. **Saat arayüzü:** oyunun "şimdi"si yalnızca `DailyClock` üzerinden (yerel gün + UTC). Cihaz saatini
     `SystemDailyClock` dışında kimse okumaz. Saat `MaxSeenUtc`'nin 1 saatten fazla gerisindeyse seri
     ilerlemez, Numune kullanılmaz (takvim yine dolar). Gelecek gün oynanamaz ve kaydedilmez.
  5. **Geri tuşu açan ekrana döner:** `MainMenuManager.GoBack()` + `openedFrom`; birden fazla yerden
     açılan her panelin ekrandaki geri butonu `BackToMainMenu` değil `GoBack` çağırır. Tarama testi
     (`BackNavigationTests`) her `Open*` girişini hem geri tuşuyla hem ekrandaki butonla ölçer; yeni
     panel eklenirse kendiliğinden kapsanır.
  6. **Hub satır bütçesi:** hepsi açıkken toplam ≤ 1920 (`MenuHubTests.GizliGirisBoslukBirakmiyor`).
     Günlük kart KENDİ tam genişlik satırı (OYNA + TAKVİM iki 144 dokunma alanı + üç metin satırı yarım
     karta sığmıyor); kartın kendisi düğme DEĞİL (iç içe dokunma alanları kesişirdi). Yükseklikler:
     günlük 210, ikili 170, mod 160, bilgi 170, aralık 20, üst pay 50.
  7. **UIBuilder `SetActive` değişikliği de "güncellendi" sayılır** (`UIBuilder.NoteUpdate`): aksi hâlde
     başka değişiklik yoksa sahne kaydedilmiyor ve bayrak her koşuda yeniden çevriliyordu.
  8. **Font kapısı:** sözlükteki (tr + en) her karakter üç Oxanium atlasında olmalı, yoksa
     `NexumValidation` FAIL (`NexumFontGate.DenetleSozlukKarakterleri`). Şapkalı ünlüler
     `â î û Â Î Û` atlasta (`NexumFontAtlas.BaseSet`).
  9. **Geliştirici paneli (yalnız DEVELOPMENT_BUILD/Editor):** sahte saat (±1 gün/ay, gerçeğe dön),
     seriyi sıfırla, Numune hakkını yenile. Sahte saat geri koruma kuralını DELMEZ.
  Ölçüm: `DailyStreakTests` (24), `CalendarPanelTests`, `ProfileStreakTests`, `BackNavigationTests`,
  `MenuHubTests` (günlük kart), `DevPanelTests`, `PuzzleModeTests` (izolasyon).
- **Günlük ödüller, RP harcaması, Donmuş Numune alımı (3.4, UYGULANDI):** ayrıntı `docs/DAILY_PUZZLE.md` §14.
  1. **Tek tablo `DailyRewardTable`:** canlı XP 15/15/20/20/25/25/30 (bulmacanın KENDİ gününün haftanın günü), +3 RP;
     arşiv yarım XP, 0 RP. Kilometre taşı 7/30/100 gün → 10/25/50 RP (genel rozet RP'si 20'nin YERİNE); ×10 rozeti 0 RP.
  2. **Her tarih bir kez:** `dailyRewardDays` defteri; canlı olanlar ayrıca `dailyRewardLiveDays`. **Saat geri alınmışsa
     ödül, rozet, ay işareti yok ve defter TÜKETİLMEZ.** Gelecek gün ödenmez.
  3. **RP'nin ikinci defteri yok:** günlük RP = `dailyRewardLiveDays.Count × 3` türetilir; numune harcaması
     `freezePurchased × 30`. Değişmez `bakiye + harcanan = Derive` (`DailyRewardTests`).
  4. **Günlük rozetler SONLU arz tavanına sayılmaz** (`Badges.FiniteAvailableCount`): tavan 576, liste 560 (%97,2) aynı.
  5. **Çağrı sırası:** önce `DailyProgress.RecordSolved`, sonra ödül (`DailyRewards.Solved` ikisini yapar). İki çözüm
     yolu (`PuzzleMode.Evaluate`, `PuzzlePanel.Choose`) buradan geçer; yeni bir çözüm yolu da geçer.
  6. **Donmuş Numune:** 30 RP, en fazla 2 stok (`freezeStock`), onay kartı, iade yok; `UpgradeTable` DIŞINDA ayrı satır
     (`LabEquipmentSection.FreezeRowId`). Kullanım sırası: önce ayın bedava hakkı, sonra stok (`DailyStreak.Reconcile`).
  7. **Ay tamamlama:** ayın oynanabilir (epoch sonrası) bütün günleri çözülünce `completedMonths`; takvim başlığında
     "TAMAMLANDI" METNİ (yeni sprite değil). XP/RP vermez; özel ansiklopedi kartı Faz 4.
  8. **Kayıt v9:** `dailyRewardDays`, `dailyRewardLiveDays`, `completedMonths`, `freezeStock`, `freezePurchased`;
     geriye dönük ödeme YOK. **Yeni bir günlük/ödül alanı eklenirse** bulmaca izolasyon testinin maskesine de yazılır.
  9. **Bilinen sınır:** liste (560 RP) bitince RP yalnız numuneye harcanır; Faz 4 yeni harcama yerleri getirmek zorunda.
  Ölçüm: `DailyRewardTests`, `PuzzleModeTests` (izolasyon), `ResearchTests`, `BadgeTests`, `LabEquipmentTests`;
  benzetim `python Tools/sim_daily.py [tohum]`.
- **Günlük hatırlatma ve paylaşım (3.5, UYGULANDI):** ayrıntı `docs/DAILY_PUZZLE.md` §15. Bağlayıcı kurallar:
  1. **Kayıt v10** (`saveVersion` 10): `sessionCount`, `reminderEnabled` (varsayılan 0), `reminderMinutes` (1200),
     `notifPermission` (0 bilinmiyor / 1 verildi / 2 reddedildi), `reminderPromptShown`. Geriye dönük doldurma YOK.
  2. **Günde en fazla 1 bildirim, ufuk 7 gün:** her açılışta, odak dönüşünde, çözüm olayında ve saat/gün/dilim
     değişince `ReminderService.Replan` ÖNCE hepsini iptal eder, sonra planlar (yarım plan kalmaz). Bugünün
     bulmacası çözüldüyse bugünkü bildirim planlanmaz; bugünün saati geçtiyse de planlanmaz. Kapalıyken ya da
     izin yokken HİÇBİR ŞEY planlanmaz.
  3. **İzin akışı:** ilk oturumda gerekçe kartı YOK; ikinci oturumda BİR kez (`PromptFromSession = 2`, açılırken
     "gösterildi" işaretlenir, geri tuşu = ŞİMDİ DEĞİL). Sistem izni yalnızca oyuncunun eyleminde (İZİN VER ya da
     Ayarlar'da anahtarı açmak) istenir; reddedilirse bir daha KENDİLİĞİNDEN sorulmaz. Android 13 altında izin
     istenmez. Varsayılan KAPALI.
  4. **Metin:** bulmacanın içeriğini (element, formül, cevap) ASLA söylemez; seri metni yalnızca ilk girişte ve seri
     hâlâ canlıyken; seri 0 ise nötr; ateş emojisi yok.
  5. **Kesin alarm YOK:** `SCHEDULE_EXACT_ALARM` / `USE_EXACT_ALARM` istenmez; bildirim hassas olmayan zamanlamayla gelir.
  6. **Manifest beyaz listesi (`NexumManifestGate`):** yalnızca `VIBRATE`, `POST_NOTIFICATIONS`, `RECEIVE_BOOT_COMPLETED`
     (+ paketin kendi `<appId>.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`'ı). Listede olmayan izin `NexumValidation` FAIL;
     `NexumBuild` üretilen APK'nın `aapt2 dump permissions` çıktısını da denetler. **Yeni izin eklenirse önce
     `docs/privacy-policy.html` güncellenir, sonra liste.**
  7. **Paylaşım metni SAF fonksiyon** (`DailyShare.Compose`) ve emoji YALNIZCA orada (oyun içinde gösterilmez).
     Bulmacanın element/formül/ürün/tarif adı ASLA yazılmaz (kapı: `DailyShareTests` sızıntı testi, 5 tür × 60 altın
     tarih × tr/en); mağaza bağlantısı yok (Faz 7). PAYLAŞ yalnızca çözülünce görünür.
  8. **Panel erişimi:** hatırlatma paneli ve gerekçe kartı YALNIZCA MainMenu (`ReminderBuilder.Scenes`); oyun içinden
     açma yolu yok. Panel "Ayarlar → HATIRLATMA ›" ile açılır, geri tuşu/butonu Ayarlar'a döner (`GoBack`).
     Ayarlar kartına iki satır sığmadığı için aç/kapa ve saat ayrı panelde.
  9. **Gizlilik:** bildirimler cihazda planlanır, hiçbir veri çıkmaz; `docs/privacy-policy.html` güncellendi.
  Ölçüm: `ReminderTests`, `DailyShareTests`, `NexumValidation` (manifest kapısı).
- **Panel standardı ve UI kapıları (3.6, UYGULANDI):** ayrıntı `docs/UI_CONSISTENCY.md`, `docs/DESIGN_TOKENS.md` 17. Kesin kurallar:
  1. **Geri düğmesi TEK standart:** `PanelStandard` değerleri (120 / sol 50 · üst 40 / TouchArea 144) ve `StandardBackButton` bileşeni;
     yalnız tam ekran ve alt sayfa panellerinde. Modal kartlardaki KAPAT/İPTAL ve tarih/saat adım düğmeleri geri DEĞİL.
     Yeni panel eklenince geri düğmesi `BackButtonBuilder.Ensure` ile kurulur, elle boyutlandırılmaz.
  2. **Panel kökünde `AspectRatioFitter` YASAK:** Envelope paneli ekrandan büyütür, düğme dışarı çıkar (cihaz bulgusu).
     Arka plan `Backdrop` çocuğunda; ARF yalnız `Background/Backdrop/BG/MapBG/GlassBackground/BackgroundTreatment` adlarında.
  3. **Dört UI kapısı `NexumValidation.Run` içinde, hepsi FAIL** (`NexumUiGate`): geri/panel standardı, güvenli alan bandı,
     metin taşması (+ glif sınırlarıyla görsel çakışması), literal `\n`. Her biri negatif kontrolle doğrulandı.
  4. **PlayMode yalıtımı:** her fixture `NexumTestBase`'ten türer (`[UnitySetUp]` temiz kayıt). Unity PlayMode koşucusu NUnit
     `ITestAction`'ı ÇAĞIRMIYOR (ölçüldü): kanca ya da öznitelik denenmez. Yeni fixture tabansız olursa
     `TestSaveIsolationTests.HerFixture_OrtakTabandanTuruyor` düşer. Süit gerçek editör kaydına dokunmaz (yedek + geri yazma testi var).
  5. **Yerel "Development Build" işareti** (`EditorUserBuildSettings.development`) test kapısını düşürür; kapı gevşetilmedi,
     doğrulayıcı batch'te `NexumValidation.RunAsRelease` kullanılır (bayrağı koşu boyunca kapatıp geri yazar).
  6. **`GetComponentInParent<T>()` pasif nesneleri atlar** — kapı/ölçüm kodunda `(true)` verilir.
- **Referans bot (`sim_core_loop.REFERANS_BOT`):** bütün ölçüm araçları
  **aynı** botu kullanır — bugünkü kurallar (melez doğma, duvara kadar
  kayma, entropi cezası) + **katalizörün BEDAVA Joker hakkı**; ücretli
  Joker ve ipucu YOK (ikisi de ★3'ü bozar, yani bot kazandığı her oyunda
  ★3'ü de alır). Parçalama hamle saymaz, doğuş tetiklemez, puan
  harcamaz; şarj o hamledeki birleşme sayısı kadar artar ve artan şarj
  taşınır (`GridManager.AddCatalystCharge`). Kurban sezgisi: zincir dışı
  (+100) ve tahtada eşi olmayan (+50) taş, 13 hücre dolunca ya da tahta
  kilitlenince. Giriş noktaları: `play_reference` (tam oyun) ve
  `referans_game` (kendi döngüsünü yazan araçlar için).
  **Yeni bir ölçüm aracı bu botu kullanmak zorundadır**; farklı bot
  kullanan iki araç aynı oyunu farklı ölçer ve sınırlar birbirinden
  kopuk çıkar (`sim_balance` + `sim_stars` + `sim_xp` üçü de bağlı).
  Katalizör `sim_core_loop.Game` içinde **varsayılan KAPALI**, çünkü o
  aracın kendi çıktısı önce/sonra karşılaştırması için sabit kalmalı.
- **`Tools/sim_stars.py`:** yıldız hamle sınırlarını ölçer (bölüm başına
  N tohum, kazanan oyunların hamle dağılımı). `sim_core_loop` üzerine
  kurulu, onun çıktısını değiştirmez.
- **`Tools/sim_xp.py`:** kazanılan puanı ölçer (`sim_core_loop`'u
  kullanır, çıktısını değiştirmez). Rütbe eşiklerinin gerekçesi bu
  ölçümdür; eşik değişirse araç yeniden koşturulup
  `docs/DESIGN_TOKENS.md` 12.2 tablosu güncellenir.

## YAML düzenleme kuralları
- Düzenlemeden önce Unity Editor'ün **kapalı** olduğunu kullanıcıya sorarak teyit et.
- Sadece ilgili alanların **değerlerini** değiştir. Elle blok ekleme / silme yok; `fileID` ve `guid` değerlerine dokunma. (Mevcut bir bileşene tek satırlık referans alanı yazmak, hedef obje zaten sahnedeyse serbesttir.)
- Obje ve bileşen ekleme/silme YAML ile yapılmaz: **Faz 0 / Adım 5'ten itibaren idempotent UIBuilder Editor scriptiyle**, o zamana kadar kullanıcının Editor işi olarak.
- Satır sonlarını ve girintiyi koru. Depoda her şey LF; çalışma kopyasında `core.autocrlf=true` yüzünden dosyalar CRLF olabilir (dal değiştirdikten sonra sahneler de CRLF olur). Düzenleme araçları satır sonunu satır satır korumalı, karşılaştırma yaparken `
` kırpmalı.
- Satır numarası + beklenen eski içerik doğrulamasıyla düzenle; eşleşmezse hiçbir şey yazma.
- Her düzenlemeden sonra `git diff` ile yalnızca hedeflenen satırların değiştiğini doğrula; beklenmeyen satır varsa geri al ve kullanıcıya bildir.
- Float değerleri Unity biçiminde yaz (float32'nin en kısa geri-dönüşümlü gösterimi, örn. `0.41666666`).

## Kapsam (12. turda güncellendi — ürün dönemi)
- **Her şey kapsam içidir:** GridManager, LevelManager, tarif tabloları, spawn ağırlıkları, puanlama, ElementData alanları ve sahne yapısı.
- **Kapsam kuralı yerine onay kuralı:** oyunun hissini değiştiren değişiklikler önce analiz + seçenek olarak sunulur, kullanıcı onaylar, sonra uygulanır (bkz. Kesin kurallar).
- Değişmeyenler: keystore / imza / şifreler (dokunulmaz), Unity Editor kapalıyken çalışma, dosya silmeme, `.meta` ile taşıma.

## Bilinen durumlar (sonraki turlarda ele alınacak)
- **Arka plan ve avatar çözünürlüğü:** Bazı görsellerin kaynağı ekrandaki kullanımın 1,5 katından küçük (avatarlar 1024 kaynak / 724 birim kullanım, `arkaplan` 941×1672, `grid.png` 783, `gamepanel` 1536). Import ayarıyla çözülmez, daha büyük kaynak görsel gerekir; validator bu durumda bilerek uyarmaz.
- **Beher etiketi kabı aşıyor:** `BeakerGoalPrefab`'ın `AmountText` kutusu 120×80 ama TMP iki satır için 91 birim istiyor; etiket `GoalsContainer`'ın 22 birim altına taşıyor. Skor göstergesi yatayda kaydırılarak çakışma giderildi, prefab'a dokunulmadı.
- **Yayın öncesi kalanlar:** release keystore ve imza (kullanıcıya ait; `ProjectSettings` içindeki `AndroidKeystoreName` / `AndroidKeyaliasName` / `androidUseCustomKeystore` alanlarına **dokunulmaz**, şifreler depoya girmez), Play Console ekran görüntüleri, içerik derecelendirme anketi, Data safety formu ve gizlilik politikası URL'sinin GitHub Pages'te yayınlanması.
- **ProjectSettings'teki şifre benzeri alanlar:** `ps4Passcode` Unity'nin her yeni projeye koyduğu sabit varsayılandır (projenin ilk commit'inden beri depoda, Android ile ilgisi yok), `metroCertificatePassword` boştur. Keystore şifreleri ProjectSettings'e yazılmaz. Bu alanlara dokunulmaz; yeni bir şifre alanı dolu görülürse iş durdurulup kullanıcıya sorulur.

## Açık oyun mantığı konuları (artık kapsam içi, sırayla ele alınacak)
Bunlar önceki dönemde "kapsam dışı" idi; ürün döneminde her biri analiz + onay akışıyla ele alınır. Güncel liste ve ayrıntılar `docs/STATUS.md` içindedir.
**13. turda kapandı:** spawn kuralı (melez), duvara kadar kayma, aynı element tarifleri (N₂ / Cl₂ / C₂), undo sayaçları, kazanma ekranının tekrar tetiklenmesi, `TotalScore`, `Shift()` refactor'ü.

Açık kalanlar:
- Joker / revive silme hatası (DOKill ile iptal olan Destroy)
- Entropi uyarısının yanlış metne yazılması
- TotalAccidents / flashcard / mentor ipucu özelliklerinin anlamı
- ~~**L4–L7 dengesi**~~ — **3 Aralık 2026'da kapandı.** Zincir dışı doğma ağırlıkları zayıflatıldı (L4 f=0,25 · L5 f=0,35 · L6 f=0,50 · L7 f=0); kazanma %84/%70/%64/%27. L7 için önerilen içerik değişikliği (tek hedef) UYGULANMADI. Ayrıntı: `docs/BALANCE_ANALYSIS.md` 6.
- **Na₂ / Ca₂ tarifleri** — bilerek eklenmedi (karar).

**2.5'te kapandı:** bölüm seçim ekranı (fasıllar, düğüm hâlleri,
önizleme kartı), hamle sayacının ters sıralı gösterimi, kahraman kartın
"hepsi bitti" hâli. **Sonraki adım 2.6: Araştırma Puanı ekonomisi**
(Faz 3'ten önce; arz hesabı denge turundan sonra yeniden türetilecek —
`docs/ECONOMY_PROPOSAL.md`).
