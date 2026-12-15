using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ANA MENÜ HUB'I (1.7).
///
/// Eski hâl: ortada dikey sıralanmış beş eşit buton. Hangisinin birincil
/// eylem olduğu belli değildi, oyuncunun kaldığı yer hiçbir yerde
/// yazmıyordu ve yeni bir giriş eklemek beş butonun y değerlerini elle
/// yeniden hesaplamak demekti.
///
/// Yeni düzen yukarıdan aşağı: logo · profil şeridi · kahraman kart ·
/// ikili kart · mod satırı · bilgi satırı · ikon şeridi.
///
/// <b>Yerleşim akar.</b> Satırlar <c>VerticalLayoutGroup</c>, satır içi
/// kartlar <c>HorizontalLayoutGroup</c> ile dizilir; her çocukta AÇIK
/// <c>LayoutElement</c> var. Açık LayoutElement şart: sliced bir Image'in
/// preferred değeri dokunun genişliği değil KENARLIK TOPLAMIDIR, layout
/// grubu onu okursa kart çöker (CLAUDE.md, SlicedCollapseTests).
/// Gizlenen giriş layout'tan düşer, satır kendiliğinden yeniden akar.
///
/// <b>Mevcut beş butonun bağına DOKUNULMAZ.</b> PlayButton,
/// HowToPlayButton, EncyclopediaButton, RecipeBookButton ve SettingButton
/// devralınır (adopt) ve yeni yerlerine taşınır; OnClick listeleri olduğu
/// gibi kalır. Kurucu hiçbir OnClick silmez. Bunu
/// <c>MenuHubBehaviourTests</c> ölçüyor.
///
/// Menüden: NEXUM → Ana Menü Hub'ını Kur
/// Batch:   -executeMethod MenuHubBuilder.Run
/// </summary>
public static class MenuHubBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string PanelPath = "Canvas/SafeAreaRoot/MainMenuPanel";
    private const string RootName = "HubRoot";

    private static string RootPath { get { return PanelPath + "/" + RootName; } }

    private const string IconDir = "Assets/Art/Icons/UI";
    private const string CardFramePath = "Assets/Art/UI/panel_md_normal.png";
    private const string HeroFramePath = "Assets/Art/UI/panel_lg_normal.png";
    private const string StripFramePath = "Assets/Art/UI/panel_sm_normal.png";
    private const string RingPath = "Assets/Art/UI/compound_ring_normal.png";
    private const string StarEmptyPath = "Assets/Art/UI/star_empty_normal.png";
    private const string StarFullPath = "Assets/Art/UI/star_full_normal.png";
    private const string BarPath = "Assets/Art/UI/progress_fill_selected.png";
    private const string TrackPath = "Assets/Art/UI/progress_track_normal.png";

    // --- dikey ritim ------------------------------------------------------
    // Hepsi açıkken toplam: 130+150+300+210+170+160+170+170+190 = 1650, 8 aralık
    // x20 = 160, dolgu 2x50 = 100 -> 1910 < 1920. Kaydırma GEREKMEZ.
    // Bugünkü bayraklarla mod satırı düşer: 1910-160-20 = 1730.
    // (2.4: LabRow eklendi; 3.3: günlük bulmaca KENDİ SATIRINA taşındı — iki
    //  düğmeli (OYNA + TAKVİM) kart yarım genişliğe sığmıyor; bütçe için
    //  ikili/mod/bilgi satırları, aralık ve dolgu kısıldı. Ölçüm:
    //  MenuHubTests.GizliGirisBoslukBirakmiyor.)
    private const float LogoH = 130f;
    private const float ProfileH = 150f;
    private const float HeroH = 300f;

    /// <summary>
    /// Günlük bulmaca kartı (3.3). 210: iç yükseklik 154 (kenarlık 2x28);
    /// başlık/tür/durum satırları 56+42+42 ve 96 birimlik düğmeler sığıyor.
    /// </summary>
    private const float DailyH = 210f;
    private const float DualH = 170f;
    private const float ModeH = 160f;
    private const float InfoH = 170f;

    /// <summary>
    /// Laboratuvarım satırı. 170: etiket (56 @ +26) ve durum (42 @ -32)
    /// birlikte 107 birim; çerçeve kenarlığı 2x28 düşünce 114 birim iç
    /// yükseklik kalıyor. Dokunma hedefi sınırının (144) üstünde.
    /// </summary>
    private const float LabH = 170f;

    private const float IconsH = 190f;
    private const float RowSpacing = 20f;
    private const float SidePad = 40f;
    private const float TopPad = 50f;

    private static readonly Vector2 IconSize = new Vector2(132f, 132f);

    [MenuItem("NEXUM/Ana Menü Hub'ını Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    private static void Build(bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("MenuHub", ScenePath, dryRun);
        NexumTheme theme = UITokens.Theme;

        GameObject panel = b.FindObject(PanelPath);
        if (panel == null) { b.Error("MainMenuPanel yok: " + PanelPath); b.End(); return; }

        // --- kök: dikey akış
        GameObject root = b.Ensure(PanelPath, RootName);
        if (root == null) { b.End(); return; }
        b.SetStretch(root, UITokens.Zero, UITokens.One);
        b.EnsureComponent<VerticalLayoutGroup>(root, v =>
        {
            v.padding = new RectOffset((int)SidePad, (int)SidePad, (int)TopPad, (int)TopPad);
            v.spacing = RowSpacing;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.childScaleWidth = false;
            v.childScaleHeight = false;
        });

        // --- 1) logo (mevcut varlık devralınır)
        GameObject logo = Devral(b, "Logo");
        if (logo != null)
        {
            Tasi(logo, root);
            Yukseklik(b, logo, LogoH);
            b.EnsureComponent<Image>(logo, i => i.preserveAspect = true);
        }

        // --- 2) profil şeridi
        GameObject profile = Satir(b, theme, "ProfileStrip", ProfileH, StripFramePath);
        GameObject avatar = Devral(b, "ProfileButton");
        if (avatar != null)
        {
            Tasi(avatar, profile);
            b.SetFixed(avatar, new Vector2(0f, 0.5f), new Vector2(120f, 120f), new Vector2(84f, 0f));
            LayoutDisi(b, avatar);   // şeritte elle konumlanır, layout sürmesin
        }

        GameObject nameText = Metin(b, theme, profile, "PlayerNameText", new Vector2(420f, 52f),
                                    new Vector2(-70f, 28f), theme.typography.subtitle,
                                    theme.palette.textPrimary, TextAlignmentOptions.Left);
        LayoutDisi(b, nameText);

        // --- Araştırma Puanı bakiyesi (2.6): şeridin SAĞ ÜSTÜ, adın hizasında.
        // Ad 420 birim (-280..140); çip 280 birim ve sağ kenardan 180 içeride
        // (180..460; çerçeve kenarından 40 pay — 150'de metin çerçeveye
        // yapışıyordu, cihaz görüntüsünde görüldü) — ikisi arasında 40 birim boşluk. Rütbe grubu (y -30)
        // ile aynı sütunda DEĞİL: çip y +28 (2..54), grup y -30.
        // Gün serisi rozeti (Faz 3, şimdilik gizli) çipin ALTINA alındı
        // (y -36, -72..0): gizli de olsa çakışma ölçülüyor ve açıldığında
        // çip ile yerleşim yeniden pazarlık edilmesin.
        GameObject researchChip = b.Ensure(RootPath + "/ProfileStrip", "ResearchPointsText");
        b.SetFixed(researchChip, new Vector2(1f, 0.5f), new Vector2(280f, 52f), new Vector2(-180f, 28f));
        Yazi(b, theme, researchChip, theme.typography.label, theme.palette.textPrimary,
             TextAlignmentOptions.Right);
        LayoutDisi(b, researchChip);

        // --- rütbe + XP (2.1'de AÇILDI)
        // Şerit 1000 geniş (-500..500; kök 1080, dikey düzenin yan dolgusu
        // 2x40). Avatar solda -476..-356, seri rozeti sağda 284..484.
        // Gruba kalan açıklık -356..284; grup 580 birim, iki yana 36 ve 24
        // birim pay bırakıyor.
        GameObject rankXp = b.Ensure(RootPath + "/ProfileStrip", "RankXpGroup");
        b.SetFixed(rankXp, UITokens.Center, new Vector2(580f, 56f), new Vector2(-30f, -30f));
        Gorunurluk(b, rankXp, HubFeatures.RankAndXp);

        // Rütbe adı textPrimary: şeridin yüzeyi panel_sm ve orada
        // textSecondary 4,5:1'in altında kalıyor (sonuç kartının sayı
        // kutusunda ölçüldü, 3,93:1). Hiyerarşi renkle değil PUNTOYLA
        // kuruluyor: oyuncu adı 40, rütbe 30.
        GameObject rankText = Metin(b, theme, rankXp, "RankText", new Vector2(300f, 44f),
                                    new Vector2(-135f, 0f), theme.typography.label,
                                    theme.palette.textPrimary, TextAlignmentOptions.Left);

        // Çubuk İKİ parçalı: iz + dolgu. Tek sprite'la "ne kadar dolu"
        // anlatılamıyordu. Dolgunun genişliği anchorMax.x ile sürülür
        // (MenuHub.ApplyRank); Image.Type.Filled KULLANILMAZ, 9-dilimi
        // kapatır.
        //
        // 20 birim yükseklik progress_fill_selected'ın 17+17 kenarlığına
        // SIĞMIYOR: orta alan negatife düşüyor, 9-dilim çöküyor
        // (SlicedCollapseTests ölçtü). 56 birimde orta alan 22.
        GameObject xpBar = b.Ensure(RootPath + "/ProfileStrip/RankXpGroup", "XpBar");
        b.SetFixed(xpBar, UITokens.Center, new Vector2(200f, 56f), new Vector2(155f, 0f));
        b.EnsureComponent<Image>(xpBar, i =>
        {
            i.sprite = LoadSprite(TrackPath);
            i.type = Image.Type.Sliced;
            i.color = Color.white;
            i.raycastTarget = false;
        });

        // Dolgu izin TAMAMINI kaplar ve YATAY KIRPILIR (Image.Type.Filled).
        // Sliced + daralan rect denendi ve ÇÖKTÜ: progress_fill_selected'ın
        // kenarlığı 17+17, yani 34 birimden dar her dolgu 9-dilimi bozuyor
        // (SlicedCollapseTests 3x56 rect'te "orta alan -31x22" ölçtü).
        // Filled'da sprite kendi ölçüsünde çizilip kırpılıyor: sol uç
        // yuvarlak kalıyor, sağ uç dolgu sınırında kesiliyor.
        GameObject xpFill = b.Ensure(RootPath + "/ProfileStrip/RankXpGroup/XpBar", "Fill");
        b.SetStretch(xpFill, UITokens.Zero, UITokens.One);
        b.EnsureComponent<Image>(xpFill, i =>
        {
            i.sprite = LoadSprite(BarPath);
            i.type = Image.Type.Filled;
            i.fillMethod = Image.FillMethod.Horizontal;
            i.fillOrigin = (int)Image.OriginHorizontal.Left;
            i.fillAmount = 0f;
            i.color = Color.white;
            i.raycastTarget = false;
        });

        GameObject streak = b.Ensure(RootPath + "/ProfileStrip", "StreakBadge");
        b.SetFixed(streak, new Vector2(1f, 0.5f), new Vector2(200f, 72f), new Vector2(-116f, -36f));
        Gorunurluk(b, streak, HubFeatures.Streak);
        b.EnsureComponent<Image>(streak, i =>
        {
            i.sprite = LoadSprite(StripFramePath);
            i.type = Image.Type.Sliced;
            i.fillCenter = true;
            i.color = Color.white;
            i.raycastTarget = false;
        });
        GameObject streakText = Metin(b, theme, streak, "StreakText", new Vector2(180f, 44f), Vector2.zero,
              theme.typography.label, theme.palette.warning, TextAlignmentOptions.Center);

        // --- 3) kahraman kart: mevcut OYNA eylemi
        GameObject hero = Devral(b, "PlayButton");
        GameObject heroLabel = null, heroStatus = null, heroStars = null;
        List<Image> heroStarImages = new List<Image>();
        if (hero != null)
        {
            Tasi(hero, root);
            Yukseklik(b, hero, HeroH);
            Cerceve(b, hero, HeroFramePath);

            heroLabel = DevralCocuk(b, hero, "Label");
            if (heroLabel != null)
            {
                // 50 punto 70 birimlik kutuda %90 dolduruyordu (ölçüldü)
                // Yıldızlar 130..430'u tutuyor; metin kutuları onlara
                // giriyordu (ölçüldü: 1500 ve 7200 birim² çakışma).
                // Kart 1000 geniş (-500..500). Yıldızlar sağda 220..460'ı
                // tutuyor; metin kutuları 200'de bitiyor, 20 birim pay var.
                // (Ölçüm: 570x-145 kutusu 140'a taşıp yıldızlara giriyordu.)
                b.SetFixed(heroLabel, UITokens.Center, new Vector2(640f, 90f), new Vector2(-120f, 70f));
                Yazi(b, theme, heroLabel, theme.typography.title, theme.palette.textPrimary,
                     TextAlignmentOptions.Left);

                // Sahnedeki varsayılan anahtar. 2.5'te MenuHub bu anahtarı
                // DEĞİŞTİRİYOR (her bölüm üç yıldızlı olduğunda kart bölüm
                // başlatmıyor, haritayı açıyor): metni yine LocalizedText
                // yazıyor, yalnızca anahtarı kod seçiyor. Metni koddan
                // yazmak ikinci bir yazıcı demekti ve dil değişiminde
                // LocalizedText onu geri alırdı.
                Yerellestir(b, heroLabel, CodeStrings.HubHero);
            }

            heroStatus = Metin(b, theme, hero, "HeroStatusText", new Vector2(640f, 48f),
                               new Vector2(-120f, -10f), theme.typography.body,
                               theme.palette.primaryBright, TextAlignmentOptions.Left);

            heroStars = Yildizlar(b, hero, "HeroStars", new Vector2(340f, -10f), heroStarImages);
            Gorunurluk(b, heroStars, HubFeatures.Stars);
        }

        // --- 4) ikili kart: artık TEK kart (Bölüm Seçimi, tam genişlik)
        GameObject dual = Satir(b, theme, "DualRow", DualH, null);
        Yatay(b, dual, 24f);

        GameObject levelCard = Kart(b, theme, dual, "LevelSelectCard",
                                    CodeStrings.MenuLevelSelect, CodeStrings.HubLevelStatus);
        GameObject levelStatus = b.FindObject(Yol(dual) + "/LevelSelectCard/StatusText");

        // --- 4b) GÜNLÜK BULMACA KARTI (3.3): kendi satırı, TAM GENİŞLİK
        //
        // Kart iki düğme (OYNA, TAKVİM) taşıyor ve yarım genişlikteki yuvaya
        // (448x230) sığmıyor: iki 144'lük dokunma alanı + üç metin satırı
        // için en az ~1000 birim gerek. Eski gizli kart (DualRow altında)
        // DEVRALINIR ve kendi satırına taşınır (fileID korunur); düğmeli
        // kart olduğu için kartın KENDİSİ düğme DEĞİL (iç içe iki düğmenin
        // dokunma alanları kesişirdi, TouchTargetTests).
        GameObject daily = Devral(b, "DailyPuzzleCard");
        GameObject dailyType = null, dailyStatus = null, dailyStreak = null, dailyNotice = null;
        GameObject dailyPlay = null, dailyCalendar = null;
        if (daily != null)
        {
            Tasi(daily, root);

            // Yeni yol kayıtta yok: taşınan kart yeni yolunda devralınır
            // (eski yol kaydı kalır, zararsız).
            GameObject tasinan = b.Ensure(RootPath, "DailyPuzzleCard", adopt: true);
            if (tasinan != null) daily = tasinan;

            Yukseklik(b, daily, DailyH);

            // Kart artık düğme DEĞİL. Eski düğme kartına NexumTouchTargets'ın
            // eklediği TouchArea kaldı: kartın tamamını kaplıyor ve çocuk
            // düğmelerin dokunma alanıyla kesişiyordu (MenuHubFitTests).
            if (daily.transform.Find("TouchArea") != null)
            {
                b.Ensure(Yol(daily), "TouchArea", adopt: true);
                b.Remove(Yol(daily), "TouchArea");
            }

            b.RemoveComponent<Button>(daily);
            // TEK yapılandırma: Cerceve (raycast açık) + ardından kapatma iki ayrı
            // "güncellendi" raporluyordu (kök neden; kontrol gevşetilmedi).
            b.EnsureComponent<Image>(daily, i =>
            {
                i.sprite = LoadSprite(CardFramePath);
                i.type = Image.Type.Sliced;
                i.fillCenter = true;
                i.color = Color.white;
                i.preserveAspect = false;
                i.raycastTarget = false;   // kart düğme değil; düğmeler çocukta
            });

            // Kartın içinde: üst satırda başlık + seri, altta tür/durum ve düğmeler.
            GameObject dailyLabel = DevralCocuk(b, daily, "Label");
            if (dailyLabel != null)
            {
                b.SetFixed(dailyLabel, UITokens.Center, new Vector2(520f, 56f), new Vector2(-212f, 49f));
                Yazi(b, theme, dailyLabel, theme.typography.subtitle, theme.palette.textPrimary,
                     TextAlignmentOptions.Left);
                Yerellestir(b, dailyLabel, CodeStrings.MenuDailyPuzzle);
            }

            dailyStreak = Metin(b, theme, daily, "StreakText", new Vector2(400f, 42f),
                                new Vector2(272f, 49f), theme.typography.label,
                                theme.palette.warning, TextAlignmentOptions.Right);
            dailyType = Metin(b, theme, daily, "TypeText", new Vector2(440f, 42f),
                              new Vector2(-252f, -6f), theme.typography.label,
                              theme.palette.primaryBright, TextAlignmentOptions.Left);
            dailyStatus = Metin(b, theme, daily, "StatusText", new Vector2(440f, 42f),
                                new Vector2(-252f, -50f), theme.typography.label,
                                theme.palette.textPrimary, TextAlignmentOptions.Left);

            // Numune bilgisi tür+durum satırlarının YERİNE (iki satırlık kutu)
            dailyNotice = Metin(b, theme, daily, "NoticeText", new Vector2(440f, 92f),
                                new Vector2(-252f, -28f), theme.typography.label,
                                theme.palette.success, TextAlignmentOptions.Left);
            Gizle(b, dailyNotice);

            dailyPlay = Dugme(b, theme, daily, "DailyPlayButton", new Vector2(106f, -28f),
                              CodeStrings.DailyPlay, MenuRoleBuilder.PrimaryPath);
            dailyCalendar = Dugme(b, theme, daily, "DailyCalendarButton", new Vector2(358f, -28f),
                                  CodeStrings.DailyCalendar, MenuRoleBuilder.SecondaryPath);

            // SIRA: kahraman kart · günlük bulmaca · ikili kart. b.Ensure/Tasi
            // objeyi sona koyar; satır elle yerleştirilir (ikinci koşuda doğru).
            if (dual != null)
            {
                int dualIndex = dual.transform.GetSiblingIndex();
                int hedef = daily.transform.GetSiblingIndex() < dualIndex ? dualIndex - 1 : dualIndex;
                if (daily.transform.GetSiblingIndex() != hedef) daily.transform.SetSiblingIndex(hedef);
            }

            Gorunurluk(b, daily, HubFeatures.DailyPuzzle);
        }

        // --- 5) mod satırı (Faz 5, üçü de gizli)
        GameObject modes = Satir(b, theme, "ModeRow", ModeH, null);
        Yatay(b, modes, 20f);
        // Üç kart 920'yi paylaşıyor: her biri ~293 geniş. Etiket kutusu
        // kartın içinde kalmalı, uzun adlar iki satıra kırılır
        // ("KAYNAMA NOKTASI" tek satırda kartı 380'de taşırıyordu).
        // 40 puntoda "HAFTANIN DENEYİ" iki satırda %146 dolduruyordu
        // (ölçüldü). Mod kartlarının etiketi 30 punto, kutu 250x120.
        Vector2 modEtiket = new Vector2(250f, 100f);   // 3.3: satır 160 (iç yükseklik 104)
        GameObject boiling = Kart(b, theme, modes, "BoilingPointCard",
                                  CodeStrings.MenuBoilingPoint, null, modEtiket, true);
        GameObject endless = Kart(b, theme, modes, "EndlessLabCard",
                                  CodeStrings.MenuEndlessLab, null, modEtiket, true);
        GameObject weekly = Kart(b, theme, modes, "WeeklyExperimentCard",
                                 CodeStrings.MenuWeeklyExperiment, null, modEtiket, true);
        // Üç kart + iki 20 aralık -> 293x160
        Vector2 modOlcu = new Vector2(293f, 160f);
        Gizle(b, boiling, modOlcu); Gizle(b, endless, modOlcu); Gizle(b, weekly, modOlcu);
        Gizle(b, modes);

        // --- 6) bilgi satırı: ansiklopedi + tarif defteri (eşit ağırlık)
        GameObject info = Satir(b, theme, "InfoRow", InfoH, null);
        Yatay(b, info, 24f);

        GameObject enc = Devral(b, "EncyclopediaButton");
        if (enc != null)
        {
            Tasi(enc, info);
            Esnek(b, enc);
            Cerceve(b, enc, CardFramePath);
            GameObject encLabel = DevralCocuk(b, enc, "Label");
            if (encLabel != null)
            {
                b.SetStretch(encLabel, UITokens.Zero, UITokens.One);
                Yazi(b, theme, encLabel, theme.typography.subtitle, theme.palette.textPrimary,
                     TextAlignmentOptions.Center);
                Yerellestir(b, encLabel, CodeStrings.HubEncyclopedia);
            }
        }

        GameObject book = Devral(b, "RecipeBookButton");
        GameObject bookStatus = null;
        if (book != null)
        {
            Tasi(book, info);
            Esnek(b, book);
            Cerceve(b, book, CardFramePath);
            GameObject bookLabel = DevralCocuk(b, book, "Label");
            if (bookLabel != null)
            {
                b.SetFixed(bookLabel, UITokens.Center, new Vector2(400f, 56f), new Vector2(0f, 26f));
                Yazi(b, theme, bookLabel, theme.typography.subtitle, theme.palette.textPrimary,
                     TextAlignmentOptions.Center);
                Yerellestir(b, bookLabel, CodeStrings.HubRecipeBook);
            }
            bookStatus = Metin(b, theme, book, "StatusText", new Vector2(400f, 42f),
                               new Vector2(0f, -32f), theme.typography.label,
                               theme.palette.primaryBright, TextAlignmentOptions.Center);
        }

        // --- 6b) LABORATUVARIM (2.4): KENDİ SATIRINDA, TAM GENİŞLİK
        //
        // Üçüncü kart bilgi satırına SIĞMIYOR. Ölçüm (HubInfoRowTests,
        // 1080 canvas, iç pay 28+24=52): üç eşit kartta (317 birim)
        // ANSİKLOPEDİ %120, TARİF DEFTERİ %132, LABORATUVARIM %155 —
        // üçü de %85 sınırının üstünde, yani yalnızca yeni kart değil
        // MEVCUT İKİSİ de taşıyordu. Bugünkü iki kart 488'de kalıyor
        // (%66 / %73), Laboratuvarım 1000 birimlik kendi satırında (%37).
        GameObject labRow = Satir(b, theme, "LabRow", LabH, null);
        Yatay(b, labRow, 24f);

        // SIRA: bilgi satırının hemen ALTINDA. b.Ensure yeni objeyi en sona
        // ekler; ikon şeridi sahnede ÖNCEDEN var olduğu için satır elle
        // yerleştirilir (ikinci koşuda indeks zaten doğru, dokunulmaz).
        if (labRow != null && info != null)
        {
            int hedef = info.transform.GetSiblingIndex() + 1;
            if (labRow.transform.GetSiblingIndex() != hedef)
                labRow.transform.SetSiblingIndex(hedef);
        }

        GameObject lab = b.Ensure(Yol(labRow), "MyLabCard");
        GameObject labStatus = null;
        if (lab != null)
        {
            Esnek(b, lab);
            Cerceve(b, lab, CardFramePath);
            b.EnsureComponent<Button>(lab, btn => btn.transition = Selectable.Transition.ColorTint);

            // Etiket kutusu: kart - 2x(kenarlık 28 + pay 24) = 1000 - 104.
            GameObject labLabel = b.Ensure(Yol(labRow) + "/MyLabCard", "Label");
            b.SetFixed(labLabel, UITokens.Center, new Vector2(896f, 56f), new Vector2(0f, 26f));
            Yazi(b, theme, labLabel, theme.typography.subtitle, theme.palette.textPrimary,
                 TextAlignmentOptions.Center);
            Yerellestir(b, labLabel, CodeStrings.HubMyLab);

            labStatus = Metin(b, theme, lab, "StatusText", new Vector2(896f, 42f),
                              new Vector2(0f, -32f), theme.typography.label,
                              theme.palette.primaryBright, TextAlignmentOptions.Center);
        }

        // --- 7) ikon şeridi
        GameObject icons = Satir(b, theme, "IconStrip", IconsH, null);
        Yatay(b, icons, 16f);

        GameObject settings = Devral(b, "SettingButton");
        Simge(b, theme, settings, icons, "icon_settings", CodeStrings.HubSettings);

        GameObject howTo = Devral(b, "HowToPlayButton");
        Simge(b, theme, howTo, icons, "icon_hint", CodeStrings.HubHowToPlay);

        GameObject mentor = b.Ensure(Yol(icons), "MentorButton");
        Simge(b, theme, mentor, icons, "icon_person", CodeStrings.HubMentor);
        Gizle(b, mentor, IconSize);

        GameObject sound = b.Ensure(Yol(icons), "SoundButton");
        Simge(b, theme, sound, icons, "icon_sound_on", CodeStrings.HubSound);

        // --- denetleyici
        MenuHub hub = b.EnsureComponent<MenuHub>(root, h =>
        {
            h.playerNameText = Tmp(nameText);
            h.rankXpGroup = rankXp;
            h.rankText = Tmp(rankText);
            h.xpFill = xpFill != null ? xpFill.GetComponent<Image>() : null;
            h.streakBadge = streak;
            h.streakBadgeText = Tmp(streakText);
            h.researchPointsText = Tmp(researchChip);
            h.heroLabel = heroLabel != null ? heroLabel.GetComponent<LocalizedText>() : null;
            h.heroStatusText = Tmp(heroStatus);
            h.heroStars = heroStars;
            h.heroStarImages = heroStarImages.ToArray();
            h.starFullSprite = LoadSprite(StarFullPath);
            h.starEmptySprite = LoadSprite(StarEmptyPath);
            h.levelSelectCard = levelCard;
            h.levelSelectStatusText = Tmp(levelStatus);
            h.dailyPuzzleCard = daily;
            h.dailyTypeText = Tmp(dailyType);
            h.dailyStatusText = Tmp(dailyStatus);
            h.dailyStreakText = Tmp(dailyStreak);
            h.dailyNoticeText = Tmp(dailyNotice);
            h.modeRow = modes;
            h.boilingPointCard = boiling;
            h.endlessLabCard = endless;
            h.weeklyExperimentCard = weekly;
            h.recipeBookCard = book;
            h.recipeBookStatusText = Tmp(bookStatus);
            h.myLabCard = lab;
            h.myLabStatusText = Tmp(labStatus);
            h.labRow = labRow;
            h.mentorButton = mentor;
            h.soundIconImage = sound != null ? sound.GetComponent<Image>() : null;
            h.soundOnSprite = LoadSprite($"{IconDir}/icon_sound_on_normal.png");
            h.soundOffSprite = LoadSprite($"{IconDir}/icon_sound_off_normal.png");
        });

        if (!dryRun)
        {
            MainMenuManager menu = Object.FindObjectOfType<MainMenuManager>(true);

            // YENİ girişler bağlanır; devralınanların bağına DOKUNULMAZ.
            Button levelButton = levelCard != null ? levelCard.GetComponent<Button>() : null;
            if (menu != null && levelButton != null) Bagla(levelButton, menu, menu.OpenLevelSelection);

            // KAHRAMAN KART: bölüm haritasını açmak yerine sıradaki bölümü
            // doğrudan başlatır (kullanıcı onayı, PR #30 eki). Harita için
            // ayrı kart var; ikisi aynı hedefe gidiyordu ve kart
            // "kaldığın yerden" sözünü tutmuyordu.
            Button heroButton = hero != null ? hero.GetComponent<Button>() : null;
            if (hub != null && heroButton != null)
            {
                // b.Apply üzerinden: kalıcı çağrı listesi Button'ın
                // serileştirilmiş hâlinin parçası, yani değişiklik
                // "güncellendi" olarak sayılır ve sahne KAYDEDİLİR.
                // Doğrudan çağrılsaydı kurucu 0 değişiklik raporlar,
                // End() sahneyi kaydetmez ve düzeltme hiç diske inmezdi
                // (1.7 negatif kontrolünde bu tuzağa düşüldü).
                b.Apply(hero, heroButton, btn =>
                {
                    // 2.5: StartNextLevel yerine HeroTap. Kartın yazdığı
                    // iş neyse onu yapıyor (bölüm başlat / harita aç);
                    // StartNextLevel kararı vermiyor, işi yapıyor.
                    Degistir(btn, "OpenLevelSelection", hub, hub.HeroTap);
                    Sil(btn, "StartNextLevel");

                    // BackToMainMenu da düşer: panel geçiş döneminden kalma
                    // ve artık GERÇEKTEN çalışıyor. Eskiden OpenLevelSelection
                    // önce koşup IsSwitching'i kaldırdığı için engelleniyordu;
                    // kahraman artık panel değiştirmiyor, sahne yüklüyor.
                    // Sahne yüklenmeden hemen önce panel tween'i başlatmanın
                    // anlamı yok.
                    Sil(btn, "BackToMainMenu");
                });
            }

            // LABORATUVARIM: panel MainMenu sahnesinde KURULU (MyLabBuilder),
            // "paneli aç" bir sahne yüklemesi DEĞİL (CLAUDE.md panel erişimi).
            Button labButton = lab != null ? lab.GetComponent<Button>() : null;
            if (menu != null && labButton != null) Bagla(labButton, menu, menu.OpenMyLab);

            // GÜNLÜK BULMACA: OYNA bugünün bulmacasını açar; TAKVİM paneli AÇAR
            // (CalendarBuilder kurar, sahne YÜKLENMEZ). TAKVİM doğrudan
            // MainMenuManager'a bağlı: açan ekran hub, geri tuşu ona döner
            // (BackNavigationTests her giriş noktasını bu bağdan tarar).
            Button dailyPlayButton = dailyPlay != null ? dailyPlay.GetComponent<Button>() : null;
            if (hub != null && dailyPlayButton != null) Bagla(dailyPlayButton, hub, hub.PlayDaily);

            Button dailyCalendarButton = dailyCalendar != null ? dailyCalendar.GetComponent<Button>() : null;
            if (menu != null && dailyCalendarButton != null) Bagla(dailyCalendarButton, menu, menu.OpenCalendar);

            Button soundButton = sound != null ? sound.GetComponent<Button>() : null;
            if (hub != null && soundButton != null) Bagla(soundButton, hub, hub.ToggleMute);
        }

        b.End();
    }

    // ------------------------------------------------------------- parçalar

    /// <summary>Dikey akıştaki bir satır.</summary>
    private static GameObject Satir(UIBuilder b, NexumTheme theme, string ad, float yukseklik,
                                    string cerceve)
    {
        GameObject row = b.Ensure(RootPath, ad);
        if (row == null) return null;

        Yukseklik(b, row, yukseklik);
        if (!string.IsNullOrEmpty(cerceve)) Cerceve(b, row, cerceve);
        return row;
    }

    private static void Yatay(UIBuilder b, GameObject row, float spacing)
    {
        if (row == null) return;
        b.EnsureComponent<HorizontalLayoutGroup>(row, h =>
        {
            h.padding = new RectOffset(0, 0, 0, 0);
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            h.childScaleWidth = false;
            h.childScaleHeight = false;
        });
    }

    /// <summary>Başlık + (varsa) durum satırı taşıyan kart.</summary>
    private static GameObject Kart(UIBuilder b, NexumTheme theme, GameObject row, string ad,
                                   string baslikKey, string durumKey, Vector2 etiketOlcusu = default,
                                   bool kucukPunto = false)
    {
        if (row == null) return null;

        GameObject card = b.Ensure(Yol(row), ad);
        if (card == null) return null;

        Esnek(b, card);
        Cerceve(b, card, CardFramePath);
        b.EnsureComponent<Button>(card, btn => btn.transition = Selectable.Transition.ColorTint);

        bool durumVar = !string.IsNullOrEmpty(durumKey);
        Vector2 olcu = etiketOlcusu == default(Vector2) ? new Vector2(380f, 56f) : etiketOlcusu;

        GameObject label = b.Ensure(Yol(row) + "/" + ad, "Label");
        b.SetFixed(label, UITokens.Center, olcu, new Vector2(0f, durumVar ? 26f : 0f));
        Yazi(b, theme, label,
             kucukPunto ? theme.typography.label : theme.typography.subtitle,
             theme.palette.textPrimary, TextAlignmentOptions.Center);
        Yerellestir(b, label, baslikKey);

        if (durumVar)
        {
            GameObject status = b.Ensure(Yol(row) + "/" + ad, "StatusText");
            b.SetFixed(status, UITokens.Center, new Vector2(380f, 42f), new Vector2(0f, -32f));
            Yazi(b, theme, status, theme.typography.label, theme.palette.primaryBright,
                 TextAlignmentOptions.Center);
        }

        return card;
    }

    /// <summary>
    /// Kart içindeki metin düğmesi (OYNA / TAKVİM): kit çerçevesi, ortalı
    /// etiket, altında 144'lük saydam dokunma alanı (grafik BÜYÜTÜLMEZ).
    /// </summary>
    private static readonly Vector2 DugmeBoyutu = new Vector2(228f, 96f);

    private static GameObject Dugme(UIBuilder b, NexumTheme theme, GameObject card, string ad,
                                    Vector2 pos, string locKey, string cerceve)
    {
        GameObject btn = b.Ensure(Yol(card), ad);
        if (btn == null) return null;

        b.SetFixed(btn, UITokens.Center, DugmeBoyutu, pos);
        b.EnsureComponent<Image>(btn, i =>
        {
            i.sprite = LoadSprite(cerceve);
            i.type = Image.Type.Sliced;
            i.fillCenter = true;
            i.color = Color.white;
            i.preserveAspect = false;
            i.raycastTarget = true;
        });
        b.EnsureComponent<Button>(btn, button => button.transition = Selectable.Transition.ColorTint);
        LayoutDisi(b, btn);

        GameObject label = b.Ensure(Yol(btn), "Label");
        b.SetFixed(label, UITokens.Center, new Vector2(DugmeBoyutu.x - 24f, 56f), Vector2.zero);
        Yazi(b, theme, label, theme.typography.label, theme.palette.textPrimary,
             TextAlignmentOptions.Center);
        Yerellestir(b, label, locKey);

        GameObject touch = b.Ensure(Yol(btn), "TouchArea");
        b.SetFixed(touch, UITokens.Center,
                   new Vector2(Mathf.Max(DugmeBoyutu.x, UITokens.TouchMin),
                               Mathf.Max(DugmeBoyutu.y, UITokens.TouchMin)),
                   Vector2.zero);
        b.EnsureComponent<Image>(touch, i =>
        {
            i.sprite = null;
            i.color = new Color(1f, 1f, 1f, 0f);
            i.raycastTarget = true;
        });
        if (touch != null && touch.transform.GetSiblingIndex() != 0) touch.transform.SetSiblingIndex(0);
        return btn;
    }

    /// <summary>İkon şeridindeki dairesel buton + altında etiket.</summary>
    private static void Simge(UIBuilder b, NexumTheme theme, GameObject go, GameObject strip,
                              string icon, string locKey)
    {
        if (go == null || strip == null) return;

        Tasi(go, strip);
        Esnek(b, go);

        // Grafik 132, dokunma alanını NexumTouchTargets 144'e tamamlar.
        b.EnsureComponent<Image>(go, i =>
        {
            i.sprite = LoadSprite($"{IconDir}/{icon}_normal.png");
            i.type = Image.Type.Simple;
            i.color = Color.white;
            i.preserveAspect = true;
            i.raycastTarget = true;
        });
        b.EnsureComponent<Button>(go, btn => btn.transition = Selectable.Transition.ColorTint);

        GameObject label = DevralCocuk(b, go, "Label");
        if (label == null) label = b.Ensure(Yol(strip) + "/" + go.name, "Label");
        b.SetFixed(label, new Vector2(0.5f, 0f), new Vector2(220f, 40f), new Vector2(0f, -14f));
        Yazi(b, theme, label, theme.typography.label, theme.palette.textSecondary,
             TextAlignmentOptions.Center);
        Yerellestir(b, label, locKey);
    }

    private static GameObject Yildizlar(UIBuilder b, GameObject parent, string ad, Vector2 pos,
                                        List<Image> toplanan = null)
    {
        GameObject row = b.Ensure(Yol(parent), ad);
        if (row == null) return null;

        b.SetFixed(row, UITokens.Center, new Vector2(240f, 90f), pos);
        for (int i = 0; i < 3; i++)
        {
            GameObject star = b.Ensure(Yol(parent) + "/" + ad, "Star" + i);
            b.SetFixed(star, UITokens.Center, new Vector2(72f, 72f), new Vector2((i - 1) * 84f, 0f));
            Image img = b.EnsureComponent<Image>(star, i2 =>
            {
                // Sahnede BOŞ kaydedilir; dolu hâli çalışma zamanında
                // MenuHub yazar (kayıttan okunur).
                i2.sprite = LoadSprite(StarEmptyPath);
                i2.type = Image.Type.Simple;
                i2.color = Color.white;
                i2.preserveAspect = true;
                i2.raycastTarget = false;
            });

            if (toplanan != null && img != null) toplanan.Add(img);
        }
        return row;
    }

    // -------------------------------------------------------------- yardımcı

    /// <summary>
    /// Paneldeki eski çocuğu devralır. İLK koşuda panelin altında, sonraki
    /// koşularda hub ağacının içinde bulunur; aranan yer yanlışsa kurucu
    /// ikinci koşuda YENİSİNİ oluşturur ve sapar (1.6b'de yaşandı).
    /// </summary>
    private static GameObject Devral(UIBuilder b, string ad)
    {
        GameObject mevcut = Ara(b, ad);
        if (mevcut != null)
        {
            string ebeveyn = Yol(mevcut.transform.parent.gameObject);
            return b.Ensure(ebeveyn, ad, adopt: true);
        }
        return b.Ensure(PanelPath, ad, adopt: true);
    }

    /// <summary>Hub ağacında ya da panelin altında ada göre arar.</summary>
    private static GameObject Ara(UIBuilder b, string ad)
    {
        GameObject panel = b.FindObject(PanelPath);
        if (panel == null) return null;

        foreach (Transform t in panel.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == ad) return t.gameObject;
        }
        return null;
    }

    private static GameObject DevralCocuk(UIBuilder b, GameObject parent, string ad)
    {
        if (parent == null) return null;
        Transform t = parent.transform.Find(ad);
        return t != null ? b.Ensure(Yol(parent), ad, adopt: true) : b.Ensure(Yol(parent), ad);
    }

    private static void Tasi(GameObject go, GameObject parent)
    {
        if (go == null || parent == null) return;
        if (go.transform.parent == parent.transform) return;
        go.transform.SetParent(parent.transform, false);
    }

    private static void Yukseklik(UIBuilder b, GameObject go, float h)
    {
        b.EnsureComponent<LayoutElement>(go, le =>
        {
            le.ignoreLayout = false;
            le.preferredHeight = h;
            le.minHeight = h;
            le.flexibleHeight = 0f;
            le.preferredWidth = -1f;
            le.flexibleWidth = 1f;
        });
    }

    private static void Esnek(UIBuilder b, GameObject go)
    {
        b.EnsureComponent<LayoutElement>(go, le =>
        {
            le.ignoreLayout = false;
            le.preferredWidth = -1f;
            le.minWidth = 0f;
            le.flexibleWidth = 1f;
            le.preferredHeight = -1f;
            le.flexibleHeight = 1f;
        });
    }

    /// <summary>
    /// Layout grubunun sürmediği, elle konumlanan çocuk. GÖRÜNÜR KALIR.
    /// </summary>
    private static void LayoutDisi(UIBuilder b, GameObject go)
    {
        if (go == null) return;
        if (go.transform.parent != null &&
            go.transform.parent.GetComponent<LayoutGroup>() != null)
        {
            b.EnsureComponent<LayoutElement>(go, le => le.ignoreLayout = true);
        }

        // AÇIK OLDUĞU SÖYLENİR: bayrakla yönetilmeyen bir giriş, önceki bir
        // koşudan kapalı kalmış olabilir (1.7'de yaşandı: profil avatarı ve
        // kimyager adı boş şeritte görünmüyordu).
        if (!go.activeSelf) go.SetActive(true);
    }

    /// <summary>
    /// Bayrakla yönetilen giriş: sahnede KAPALI kaydedilir. Görünürlüğün
    /// tek karar yeri <c>MenuHub.Apply</c>; burada kapalı başlatılmasının
    /// nedeni, bayrak kapalıyken ilk karede görünüp kaybolmaması.
    /// </summary>
    private static void Gizle(UIBuilder b, GameObject go, Vector2 etkinOlcu = default)
    {
        Gorunurluk(b, go, false, etkinOlcu);
    }

    /// <summary>
    /// Bayrakla yönetilen girişin sahnedeki hâlini BAYRAĞA eşitler.
    ///
    /// 1.7'de bütün bayraklar kapalıydı ve giriş her koşuda kapalı
    /// kaydediliyordu. 2.1'de <see cref="HubFeatures.RankAndXp"/> açıldı:
    /// sahne hâlâ kapalı kaydedilseydi sahnenin kayıtlı hâli ile çalışma
    /// zamanı ayrışırdı (bir kare boş şerit; editörde alınan görüntüde
    /// hiç görünmez). Tek kaynak bayrak; kurucu sahneyi ona eşitler.
    /// </summary>
    private static void Gorunurluk(UIBuilder b, GameObject go, bool gorunur,
                                   Vector2 etkinOlcu = default)
    {
        if (go == null) return;

        // ignoreLayout KURULMAZ: bayrak açılınca giriş layout akışına
        // girmeli. 1.7'de ignoreLayout kalınca üç mod kartı da açıldıkları
        // anda sıfır boyutta ekranın ortasında üst üste bindi (tüm
        // bayraklar açık görüntüsünde ölçüldü).

        // Kapalı objeyi layout SÜRMEZ, yani rect'i oluşturulduğu hâlde
        // (100x100) kalır. Dokunma hedefi taraması kapalı objeleri de
        // ölçtüğü için bu "grafik çok küçük" diye rapor ediliyordu.
        // Etkinleşince alacağı ölçü şimdiden yazılır; layout zaten üzerine
        // yazacak, yani çakışma olmaz.
        if (etkinOlcu != default(Vector2))
        {
            RectTransform rt = go.transform as RectTransform;
            if (rt != null && rt.sizeDelta != etkinOlcu) rt.sizeDelta = etkinOlcu;
        }

        if (go.activeSelf != gorunur)
        {
            b.NoteUpdate(Yol(go) + " :: aktif=" + gorunur);
            if (!b.IsDryRun) go.SetActive(gorunur);
        }
    }

    private static void Cerceve(UIBuilder b, GameObject go, string path)
    {
        b.EnsureComponent<Image>(go, i =>
        {
            i.sprite = LoadSprite(path);
            i.type = Image.Type.Sliced;
            i.fillCenter = true;
            i.color = Color.white;
            i.preserveAspect = false;
            i.raycastTarget = true;
        });
    }

    private static GameObject Metin(UIBuilder b, NexumTheme theme, GameObject parent, string ad,
                                    Vector2 boyut, Vector2 pos, NexumTheme.TypeStyle stil,
                                    Color renk, TextAlignmentOptions hiza)
    {
        if (parent == null) return null;
        GameObject go = b.Ensure(Yol(parent), ad);
        if (go == null) return null;

        b.SetFixed(go, UITokens.Center, boyut, pos);
        Yazi(b, theme, go, stil, renk, hiza);
        return go;
    }

    private static void Yazi(UIBuilder b, NexumTheme theme, GameObject go,
                             NexumTheme.TypeStyle stil, Color renk, TextAlignmentOptions hiza)
    {
        b.EnsureComponent<TextMeshProUGUI>(go, tmp =>
        {
            tmp.font = stil.font;
            tmp.fontSize = stil.size;
            tmp.enableAutoSizing = false;
            tmp.alignment = hiza;
            tmp.color = renk;
            tmp.raycastTarget = false;
            tmp.spriteAsset = Resources.Load<TMP_SpriteAsset>(ReactionText.SpriteAssetResource);
        });
    }

    private static void Yerellestir(UIBuilder b, GameObject go, string key)
    {
        if (go == null) return;
        b.EnsureComponent<LocalizedText>(go, loc => loc.key = key);
    }

    /// <summary>Sahnedeki tam yol (Canvas'tan itibaren).</summary>
    private static string Yol(GameObject go)
    {
        string yol = go.name;
        Transform t = go.transform;
        while (t.parent != null)
        {
            t = t.parent;
            yol = t.name + "/" + yol;
        }
        return yol;
    }

    private static TextMeshProUGUI Tmp(GameObject go)
    {
        return go != null ? go.GetComponent<TextMeshProUGUI>() : null;
    }

    /// <summary>
    /// Var olan bir kalıcı çağrıyı BAŞKASIYLA değiştirir. Eski çağrı
    /// kaldırılır, yenisi aynı yere eklenir; listenin geri kalanına
    /// dokunulmaz.
    ///
    /// Not: <c>onClick.RemoveAllListeners()</c> burada İŞE YARAMAZ —
    /// o yalnızca çalışma zamanı dinleyicilerini siler, sahneye kaydedilmiş
    /// (persistent) çağrılara dokunmaz (1.7 negatif kontrolünde ölçüldü).
    /// </summary>
    private static void Degistir(Button button, string eskiMetot, Object yeniHedef,
                                 UnityEngine.Events.UnityAction yeniAction)
    {
        bool zatenVar = false;
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == yeniHedef &&
                button.onClick.GetPersistentMethodName(i) == yeniAction.Method.Name)
            {
                zatenVar = true;
                break;
            }
        }

        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            if (button.onClick.GetPersistentMethodName(i) != eskiMetot) continue;
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick, i);
        }

        if (!zatenVar)
        {
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, yeniAction);
        }

        // SetDirty YOK: çağrı b.Apply içinden geliyor, kirletmeyi ve
        // dry-run'da geri almayı o yönetiyor.
    }

    /// <summary>Adı verilen kalıcı çağrıyı listeden çıkarır.</summary>
    private static void Sil(Button button, string metot)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            if (button.onClick.GetPersistentMethodName(i) != metot) continue;
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick, i);
        }
    }

    private static void Bagla(Button button, Object target, UnityEngine.Events.UnityAction action)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == target &&
                button.onClick.GetPersistentMethodName(i) == action.Method.Name) return;
        }
        UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
