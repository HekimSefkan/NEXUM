using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// LABORATUVARIM vitrinini kurar (2.4).
///
/// Yapı:
///   MyLabPanel (stretch, kapalı)
///     Backdrop · Logo · TitleText
///     ProgressRingTrack / ProgressRing / RingValueText
///     CounterText
///     Scroll View / Viewport / Content
///       LevelHeader{n}                 "2. SEVİYE" (metni panel yazar)
///       Shelf{n}_{j}                   bir raf satırı
///         Board                        raf tahtası (9-slice, yatay gerilir)
///         Slot_Tile_XX                 yuva (Button)
///           Empty · Liquid · Glass · Formula · UnstableTag
///     BackButton
///
/// <b>Yuva listesi ELLE YAZILMAZ.</b> Raflar ve yuvalar
/// <see cref="Collection.Layout"/>'tan gelir, yani tarif kataloğundan.
/// Tarif tablosu değişirse kurucu yeniden koşturulur; koşturulmazsa panel
/// çalışma zamanında hata loglar (sessiz eksik yuva yok).
///
/// <b>Formül plakasının yeri de elle yazılmaz:</b> çizimin içinde tanımlı
/// ve <c>Tools/ui-kit/manifest.json</c>'un "vitrin" bölümünden okunur.
/// Plaka kayarsa etiket onunla birlikte kayar.
///
/// Menüden: NEXUM → Laboratuvarımı Kur
/// Batch:   -executeMethod MyLabBuilder.Run   (rapor için -dryRun)
/// </summary>
public static class MyLabBuilder
{
    private const string Tag = "NEXUM_LABBUILD";

    /// <summary>
    /// Panelin kurulacağı sahneler. KURUCU SAHNELERİ PARAMETRE ALIR
    /// (CLAUDE.md "Panel erişimi"): bugün vitrine YALNIZCA ana menüdeki
    /// profil panelinden giriliyor, o yüzden tek sahne. Oyun içinden de
    /// açılacak olursa Game sahnesi bu diziye eklenir — "paneli aç"
    /// eylemi hiçbir zaman sahne yüklemesi olarak yazılmaz.
    /// </summary>
    private static readonly string[] Scenes =
    {
        "Assets/Scenes/MainMenu.unity",
    };

    private const string ParentPath = "Canvas/SafeAreaRoot";
    private const string PanelName = "MyLabPanel";

    private const string ManifestPath = "Tools/ui-kit/manifest.json";

    private const string LogoPath = "Assets/Art/Figures/NEXUM_logo_metal.png";
    private static readonly Vector2 LogoSize = new Vector2(500f, 130f);
    private static readonly Vector2 LogoPosition = new Vector2(0f, -83.88f);

    private const string RingSpritePath = "Assets/Art/Figures/ring_progress.png";
    private static readonly Vector2 RingAnchor = new Vector2(0.5f, 0.785f);
    private static readonly Vector2 RingSize = new Vector2(220f, 220f);

    private const string ShelfPath = "Assets/Art/UI/lab_shelf.png";
    private const string EmptyPath = "Assets/Art/UI/lab_slot_empty.png";
    private const string BottleGlassPath = "Assets/Art/UI/lab_bottle_glass.png";
    private const string BottleLiquidPath = "Assets/Art/UI/lab_bottle_liquid.png";
    private const string AmpouleGlassPath = "Assets/Art/UI/lab_ampoule_glass.png";
    private const string AmpouleLiquidPath = "Assets/Art/UI/lab_ampoule_liquid.png";

    /// <summary>
    /// Satır başına yuva. ÜÇ: kaydırma alanı 929 birim ve yuva grafiği
    /// 240 birim; dörde çıkarmak yuvayı 180'e indirir, orada formül
    /// plakası 96 birime düşer ve en uzun formül (H₂CO₃) %85 sığma
    /// sınırını aşar. Üçte plaka 128 birim.
    /// </summary>
    private const int Columns = 3;

    private static readonly Vector2 SlotGraphic = new Vector2(240f, 320f);
    /// <summary>
    /// Raf tahtasının yüksekliği. SABİT YAZILMAZ: tahta 9-slice ve yatayda
    /// 800 birime geriliyor; kutu kenarlık toplamının altında kalırsa
    /// Sliced çizim DİKEYDE ÇÖKER (`SlicedCollapseTests`; 40 birimde orta
    /// alan −6 çıkıyordu). Değer çizimin kendi yüksekliğinden
    /// (manifest `vitrin.raf`) gelir, ama sprite'ın gerçek kenarlığının
    /// altına da düşemez — kenarlık kit üretecinin köşe yarıçapından
    /// geliyor ve o değişirse tahta kendiliğinden büyür.
    /// </summary>
    private static float BoardHeight
    {
        get
        {
            Sprite raf = LoadSprite(ShelfPath);
            float kenarlik = raf != null ? raf.border.y + raf.border.w : 0f;
            float cizim = RafYuksekligi();
            return Mathf.Max(cizim, kenarlik + 4f);
        }
    }

    /// <summary>
    /// "KARARSIZ ARA ÜRÜN" şeridi. 88, ÖLÇÜMLE: etiket 240 birimlik yuvada
    /// iki satıra düşüyor ve 67 birim istiyor; 64'lük şeritte doluluk %105
    /// çıkıp %85 kuralını aşıyordu (LabFitTests). Metni küçültmek ya da tek
    /// satıra sığdırmak yerine ŞERİT YÜKSELTİLDİ (CLAUDE.md: listelerde
    /// alan taşırmak yerine satır yüksekliği artırılır) — 67/88 = %76.
    /// </summary>
    private const float TagHeight = 88f;

    /// <summary>Yuva kutusu: grafik + raf tahtası + etiket şeridi.</summary>
    private static float SlotHeight { get { return SlotGraphic.y + BoardHeight + TagHeight + 8f; } }

    private static float ColumnPitch { get { return SlotGraphic.x + UITokens.SpaceLg; } }

    private static float RowWidth { get { return Columns * SlotGraphic.x + (Columns - 1) * UITokens.SpaceLg; } }

    private const float HeaderHeight = 60f;

    private static string PanelPath { get { return ParentPath + "/" + PanelName; } }
    private static string ContentPath { get { return PanelPath + "/Scroll View/Viewport/Content"; } }

    [MenuItem("NEXUM/Laboratuvarımı Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    public static void RunDryRun() { Build(true); }

    private static void Build(bool dryRun)
    {
        foreach (string scene in Scenes) BuildPanel(scene, dryRun);
    }

    private static void BuildPanel(string scene, bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("MyLab", scene, dryRun);
        NexumTheme theme = UITokens.Theme;

        // Katalog Editor'de de Resources'tan okunur; onbellek bayat kalmasin
        RecipeCatalog.ClearCache();
        TileLevels.Clear();

        List<Collection.Slot> yuvalar = Collection.Layout();
        if (yuvalar.Count == 0)
        {
            b.Error("RecipeCatalog bos ya da yok (NEXUM -> Tarif Katalogunu Kur)");
            b.End();
            return;
        }

        Dictionary<string, Rect> plakalar = PlakalariOku();
        if (plakalar == null)
        {
            b.Error($"{ManifestPath} icinde \"vitrin\" bolumu yok " +
                    "(once python Tools/generate_ui_kit.py)");
            b.End();
            return;
        }

        GameObject panel = b.Ensure(ParentPath, PanelName);
        if (panel == null) { b.End(); return; }
        b.SetStretch(panel, UITokens.Zero, UITokens.One);

        // Panel kurulmaya BASLAMADAN kapatilir. Acik kalirsa AspectRatioFitter
        // ve LayoutGroup'lar kurucunun yazdigi rect'leri kurulus sirasinda
        // ezer ve sahne o surulen degerlerle kaydedilir: ILK kosu depodaki
        // sahneyi aynen uretmez (Backdrop sizeDelta y=2629 olarak kaydedildi,
        // kurucu 0 yaziyor -> kalici sapma). Kapali objede surucu kosmaz.
        if (!dryRun && panel.activeSelf) panel.SetActive(false);

        // --- zemin: projedeki TEK arka plan (BackgroundBuilder tek kaynak)
        GameObject backdrop = b.Ensure(PanelPath, "Backdrop");
        b.SetStretch(backdrop, UITokens.Zero, UITokens.One);
        b.EnsureComponent<Image>(backdrop, image =>
        {
            image.sprite = BackgroundBuilder.ArkaPlanSprite;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = true;
        });
        b.EnsureComponent<AspectRatioFitter>(backdrop, fitter =>
        {
            fitter.enabled = true;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = BackgroundBuilder.ArkaPlanOrani;
        });

        GameObject logo = b.Ensure(PanelPath, "Logo");
        b.SetFixed(logo, new Vector2(0.5f, 1f), LogoSize, LogoPosition);
        b.EnsureComponent<Image>(logo, image =>
        {
            image.sprite = LoadSprite(LogoPath);
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });

        // --- baslik: defterle AYNI bant (iki panel kardes, hizalari ayni)
        GameObject title = b.Ensure(PanelPath, "TitleText");
        b.SetBand(title, 0.22f, 0.78f, 0.862f, 0.912f);
        b.EnsureComponent<TextMeshProUGUI>(title, tmp => ApplyText(tmp, theme,
            theme.typography.title, theme.palette.primaryBright, TextAlignmentOptions.Center));
        EnsureLocalized(b, title, CodeStrings.ProfileLabTitle);

        // --- ilerleme halkasi (defterdekinin aynisi: ayni sprite, ayni olcu)
        GameObject track = b.Ensure(PanelPath, "ProgressRingTrack");
        b.SetFixed(track, RingAnchor, RingSize);
        b.EnsureComponent<Image>(track, image =>
        {
            image.sprite = LoadSprite(RingSpritePath);
            image.color = new Color(theme.palette.textSecondary.r, theme.palette.textSecondary.g,
                                    theme.palette.textSecondary.b, 0.25f);
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });

        GameObject ring = b.Ensure(PanelPath, "ProgressRing");
        b.SetFixed(ring, RingAnchor, RingSize);
        b.EnsureComponent<Image>(ring, image =>
        {
            image.sprite = LoadSprite(RingSpritePath);
            image.color = theme.palette.primary;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Top;
            image.fillClockwise = true;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });

        GameObject ringValue = b.Ensure(PanelPath, "RingValueText");
        b.SetFixed(ringValue, RingAnchor, new Vector2(RingSize.x * 0.72f, RingSize.y * 0.45f));
        b.EnsureComponent<TextMeshProUGUI>(ringValue, tmp => ApplyText(tmp, theme,
            theme.typography.subtitle, theme.palette.primaryBright, TextAlignmentOptions.Center));

        GameObject counter = b.Ensure(PanelPath, "CounterText");
        b.SetBand(counter, 0.10f, 0.90f, 0.676f, 0.716f);
        b.EnsureComponent<TextMeshProUGUI>(counter, tmp => ApplyText(tmp, theme,
            theme.typography.body, theme.palette.textSecondary, TextAlignmentOptions.Center));

        // --- kaydirma
        GameObject scroll = b.Ensure(PanelPath, "Scroll View");
        b.SetBand(scroll, 0.07f, 0.93f, 0.085f, 0.665f);
        b.EnsureComponent<Image>(scroll, image =>
        {
            image.color = theme.palette.cardBackground;
            image.raycastTarget = true;
        });

        GameObject viewport = b.Ensure(PanelPath + "/Scroll View", "Viewport");
        b.SetStretch(viewport, UITokens.Zero, UITokens.One);
        b.EnsureComponent<Image>(viewport, image =>
        {
            image.color = theme.palette.cardBackground;
            image.raycastTarget = true;
        });
        b.EnsureComponent<Mask>(viewport, mask => mask.showMaskGraphic = false);

        GameObject content = b.Ensure(PanelPath + "/Scroll View/Viewport", "Content");
        b.SetRect(content, new Vector2(0f, 1f), new Vector2(1f, 1f),
                  new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        b.EnsureComponent<VerticalLayoutGroup>(content, layout =>
        {
            layout.spacing = theme.spacing.lg;
            layout.padding = new RectOffset((int)theme.spacing.md, (int)theme.spacing.md,
                                            (int)theme.spacing.md, (int)theme.spacing.md);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
        });
        b.EnsureComponent<ContentSizeFitter>(content, fitter =>
        {
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        });

        ScrollRect scrollRect = b.EnsureComponent<ScrollRect>(scroll, rect =>
        {
            rect.horizontal = false;
            rect.vertical = true;
            rect.movementType = ScrollRect.MovementType.Elastic;
            rect.scrollSensitivity = 30f;
        });

        // --- raflar
        foreach (KeyValuePair<int, List<Collection.Slot>> raf in Collection.Shelves(yuvalar))
        {
            KurRaf(b, theme, raf.Key, raf.Value, plakalar);
        }

        // --- geri
        GameObject back = b.Ensure(PanelPath, "BackButton");
        b.SetFixed(back, new Vector2(0.12f, 0.955f), new Vector2(120f, 120f));
        b.EnsureComponent<Image>(back, image =>
        {
            image.sprite = NexumIconBinder.SimgeYuva("BackButton");
            image.type = Image.Type.Simple;
            image.color = NexumIconBinder.SimgeTinti;
            image.preserveAspect = true;
        });

        // DOKUNMA ALANI: simge 120 birim ve GRAFIK BUYUTULMEZ; altina
        // saydam bir TouchArea cocugu konur (defterin geri tusuyla ayni).
        // Alan BURADA kuruluyor, NexumTouchTargets'a BIRAKILMIYOR: o arac
        // butun sahneyi tariyor ve edit mode'da layout kosmadigi icin
        // calisma zamaninda zaten yeterli olan baska panellerin
        // butonlarina da (MentorGrid) gereksiz alan ekliyor. Olculer
        // aracin uretecegiyle BIREBIR ayni (UITokens.TouchMin, merkez
        // anchor, saydam raycast), yani arac kosarsa "zaten yeterli"
        // der ve sahne ileri geri gitmez.
        GameObject touch = b.Ensure(PanelPath + "/BackButton", "TouchArea");
        b.SetFixed(touch, UITokens.Center,
                   new Vector2(UITokens.TouchMin, UITokens.TouchMin), Vector2.zero);
        b.EnsureComponent<Image>(touch, image =>
        {
            image.sprite = null;
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
        });
        if (touch != null && touch.transform.GetSiblingIndex() != 0)
        {
            touch.transform.SetSiblingIndex(0);     // grafigin ALTINDA kalsin
        }
        b.EnsureComponent<Button>(back, button => button.transition = Selectable.Transition.ColorTint);

        // --- denetleyici
        b.EnsureComponent<MyLabPanel>(panel, p =>
        {
            p.theme = theme;
            p.scrollRect = scrollRect;
            p.counterText = counter != null ? counter.GetComponent<TextMeshProUGUI>() : null;
            p.progressRing = ring != null ? ring.GetComponent<Image>() : null;
            p.ringValueText = ringValue != null ? ringValue.GetComponent<TextMeshProUGUI>() : null;
            p.shelfContainer = content != null ? content.transform : null;
            p.encyclopedia = Object.FindObjectOfType<EncyclopediaManager>(true);
        });

        if (!dryRun && scrollRect != null && viewport != null && content != null)
        {
            b.Apply(scroll, scrollRect, rect =>
            {
                rect.viewport = viewport.GetComponent<RectTransform>();
                rect.content = content.GetComponent<RectTransform>();
            });
        }

        // --- geri tusu ve panel referansi
        if (!dryRun && back != null)
        {
            MainMenuManager menu = Object.FindObjectOfType<MainMenuManager>(true);
            Button backButton = back.GetComponent<Button>();

            // Vitrine HUB kartindan da PROFILDEN de giriliyor: geri tusu onu
            // ACAN ekrana doner (MainMenuManager.GoBack, 3.3). Eskiden
            // "OpenProfile" sabitti ve hub'dan girenleri Profil'e atiyordu.
            // b.Apply uzerinden: kalici cagri listesi Button'in serilestirilmis
            // halinin parcasi; dogrudan degistirmek "0 degisiklik" raporlar,
            // End() sahneyi kaydetmez ve duzeltme diske inmez.
            if (menu != null && backButton != null)
            {
                b.Apply(back, backButton, btn =>
                {
                    for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                    {
                        if (btn.onClick.GetPersistentMethodName(i) != "OpenProfile") continue;
                        UnityEventTools.RemovePersistentListener(btn.onClick, i);
                    }
                    Wire(btn, menu, menu.GoBack);
                });
            }
            BaglaPanel(menu, "myLabPanel", panel);
        }

        b.End();
    }

    // --------------------------------------------------------------- raf

    private static void KurRaf(UIBuilder b, NexumTheme theme, int seviye,
                               List<Collection.Slot> yuvalar,
                               Dictionary<string, Rect> plakalar)
    {
        // Baslik: metni PANEL yazar (Loc.Format "{0}. SEVİYE"); burada
        // pisirilseydi ceviri disinda kalirdi.
        GameObject header = b.Ensure(ContentPath, "LevelHeader" + seviye);
        b.SetFixed(header, new Vector2(0.5f, 1f), new Vector2(RowWidth, HeaderHeight));
        b.EnsureComponent<TextMeshProUGUI>(header, tmp => ApplyText(tmp, theme,
            theme.typography.label, theme.palette.textSecondary, TextAlignmentOptions.Left));
        b.EnsureComponent<LayoutElement>(header, el =>
        {
            el.minHeight = HeaderHeight;
            el.preferredHeight = HeaderHeight;
            el.preferredWidth = RowWidth;
        });

        int satir = 0;
        for (int i = 0; i < yuvalar.Count; i += Columns, satir++)
        {
            string rowName = "Shelf" + seviye + "_" + satir;
            GameObject row = b.Ensure(ContentPath, rowName);
            if (row == null) continue;

            b.SetFixed(row, new Vector2(0.5f, 1f), new Vector2(RowWidth, SlotHeight));
            b.EnsureComponent<LayoutElement>(row, el =>
            {
                el.minHeight = SlotHeight;
                el.preferredHeight = SlotHeight;
                el.preferredWidth = RowWidth;
            });

            // Raf tahtasi: satirin TAM GENISLIGI, siseler uzerinde durur.
            // Ilk cocuk oldugu icin yuvalarin ARKASINDA ciziliyor.
            GameObject board = b.Ensure(ContentPath + "/" + rowName, "Board");
            b.SetFixed(board, new Vector2(0.5f, 1f), new Vector2(RowWidth, BoardHeight),
                       new Vector2(0f, -SlotGraphic.y));
            b.EnsureComponent<Image>(board, image =>
            {
                image.sprite = LoadSprite(ShelfPath);
                image.type = Image.Type.Sliced;
                image.fillCenter = true;
                image.color = Color.white;
                image.preserveAspect = false;
                image.raycastTarget = false;
            });

            for (int k = 0; k < Columns && i + k < yuvalar.Count; k++)
            {
                KurYuva(b, theme, rowName, yuvalar[i + k], k, plakalar);
            }
        }
    }

    private static void KurYuva(UIBuilder b, NexumTheme theme, string rowName,
                                Collection.Slot yuva, int sutun,
                                Dictionary<string, Rect> plakalar)
    {
        string rowPath = ContentPath + "/" + rowName;
        string ad = "Slot_" + yuva.tileName;

        float x = (sutun - (Columns - 1) * 0.5f) * ColumnPitch;

        GameObject slot = b.Ensure(rowPath, ad);
        if (slot == null) return;

        // PIVOT MERKEZ (UIBuilder.SetFixed boyle kuruyor): konum objenin
        // MERKEZINI soyluyor, ust kenarini degil. Yuva satirin tamamini
        // kaplayacaksa merkezi yarim boy asagidadir.
        b.SetFixed(slot, new Vector2(0.5f, 1f), new Vector2(SlotGraphic.x, SlotHeight),
                   new Vector2(x, -SlotHeight * 0.5f));
        b.EnsureComponent<Image>(slot, image =>
        {
            // Saydam ama raycast acik: dokunma hedefi TUM yuva.
            // Grafik buyutulmedi; yuva zaten 144 biriminin cok ustunde.
            image.sprite = null;
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
        });
        b.EnsureComponent<Button>(slot, btn => btn.transition = Selectable.Transition.ColorTint);

        string slotPath = rowPath + "/" + ad;
        bool ampul = yuva.unstable;

        // Grafikler yuvanin UST bandini kapliyor; pivot merkez oldugu icin
        // konum yariboy asagida.
        Vector2 grafikMerkezi = new Vector2(0f, -SlotGraphic.y * 0.5f);

        GameObject empty = b.Ensure(slotPath, "Empty");
        b.SetFixed(empty, new Vector2(0.5f, 1f), SlotGraphic, grafikMerkezi);
        b.EnsureComponent<Image>(empty, image =>
        {
            image.sprite = LoadSprite(EmptyPath);
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });

        GameObject liquid = b.Ensure(slotPath, "Liquid");
        b.SetFixed(liquid, new Vector2(0.5f, 1f), SlotGraphic, grafikMerkezi);
        b.EnsureComponent<Image>(liquid, image =>
        {
            image.sprite = LoadSprite(ampul ? AmpouleLiquidPath : BottleLiquidPath);
            image.type = Image.Type.Simple;
            // Renk CALISMA ZAMANINDA TileLevelPalette'ten gelir; burada
            // seviyenin rengi yazilsaydi iki kaynak olurdu.
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });

        GameObject glass = b.Ensure(slotPath, "Glass");
        b.SetFixed(glass, new Vector2(0.5f, 1f), SlotGraphic, grafikMerkezi);
        b.EnsureComponent<Image>(glass, image =>
        {
            image.sprite = LoadSprite(ampul ? AmpouleGlassPath : BottleGlassPath);
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });

        // --- formul: plakanin UZERINDE, olculeri manifestten
        Rect plaka = plakalar[ampul ? "ampoule" : "bottle"];
        GameObject formula = b.Ensure(slotPath, "Formula");
        b.SetFixed(formula, new Vector2(0.5f, 1f),
                   new Vector2(plaka.width, plaka.height),
                   new Vector2(0f, -plaka.center.y));
        b.EnsureComponent<TextMeshProUGUI>(formula, tmp => ApplyText(tmp, theme,
            theme.typography.label, theme.palette.textPrimary, TextAlignmentOptions.Center));

        // --- "KARARSIZ ARA URUN": rafin ALTINDA, muze etiketi gibi.
        // Yalnizca kararsiz urunlerde kuruluyor; otekilerde obje bile yok.
        if (ampul)
        {
            GameObject tag = b.Ensure(slotPath, "UnstableTag");
            b.SetFixed(tag, new Vector2(0.5f, 1f), new Vector2(SlotGraphic.x, TagHeight),
                       new Vector2(0f, -(SlotGraphic.y + BoardHeight + TagHeight * 0.5f)));
            b.EnsureComponent<TextMeshProUGUI>(tag, tmp => ApplyText(tmp, theme,
                theme.typography.label, theme.palette.warning, TextAlignmentOptions.Center));
            EnsureLocalized(b, tag, CodeStrings.LabUnstableTag);
        }
    }

    // ------------------------------------------------------------ manifest

    /// <summary>
    /// Plaka dikdortgenlerini manifestten okur (birim). Cizim ile kurucu
    /// AYNI sayiyi kullansin diye; burada elle yazilsaydi plaka kayinca
    /// etiket yerinde kalirdi.
    /// </summary>
    /// <summary>Tahtanın çizim yüksekliği (manifest `vitrin.raf`).</summary>
    private static float RafYuksekligi()
    {
        if (!File.Exists(ManifestPath)) return 48f;

        string metin = File.ReadAllText(ManifestPath);
        int i = metin.IndexOf("\"raf\"", metin.IndexOf("\"vitrin\""));
        if (i < 0) return 48f;

        MatchCollection say = Regex.Matches(metin.Substring(i, Mathf.Min(120, metin.Length - i)),
                                            @"-?\d+(\.\d+)?");
        return say.Count >= 2 ? float.Parse(say[1].Value, CultureInfo.InvariantCulture) : 48f;
    }

    private static Dictionary<string, Rect> PlakalariOku()
    {
        if (!File.Exists(ManifestPath)) return null;

        string metin = File.ReadAllText(ManifestPath);
        int vitrin = metin.IndexOf("\"vitrin\"");
        if (vitrin < 0) return null;

        Dictionary<string, Rect> sonuc = new Dictionary<string, Rect>();
        foreach (string kind in new[] { "bottle", "ampoule" })
        {
            int plaka = metin.IndexOf("\"plaka\"", vitrin);
            if (plaka < 0) return null;

            int bas = metin.IndexOf("\"" + kind + "\"", plaka);
            if (bas < 0) return null;

            MatchCollection m = Regex.Matches(metin.Substring(bas, 200), @"-?\d+(\.\d+)?");
            if (m.Count < 4) return null;

            float x0 = Say(m[0].Value), x1 = Say(m[1].Value);
            float y0 = Say(m[2].Value), y1 = Say(m[3].Value);
            sonuc[kind] = new Rect(x0, y0, x1 - x0, y1 - y0);
        }
        return sonuc;
    }

    private static float Say(string s)
    {
        return float.Parse(s, CultureInfo.InvariantCulture);
    }

    // ------------------------------------------------------------ yardimci

    private static void BaglaPanel(Object hedef, string alan, GameObject panel)
    {
        if (hedef == null) return;

        SerializedObject so = new SerializedObject(hedef);
        SerializedProperty prop = so.FindProperty(alan);
        if (prop == null || prop.objectReferenceValue == panel) return;

        prop.objectReferenceValue = panel;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(hedef);
    }

    private static void Wire(Button button, Object target, UnityEngine.Events.UnityAction action)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == target &&
                button.onClick.GetPersistentMethodName(i) == action.Method.Name) return;
        }
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static void ApplyText(TextMeshProUGUI tmp, NexumTheme theme,
                                  NexumTheme.TypeStyle style, Color color, TextAlignmentOptions align)
    {
        tmp.font = style.font;
        tmp.fontSize = style.size;
        tmp.enableAutoSizing = false;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.spriteAsset = Resources.Load<TMP_SpriteAsset>(ReactionText.SpriteAssetResource);
    }

    private static void EnsureLocalized(UIBuilder b, GameObject go, string key)
    {
        b.EnsureComponent<LocalizedText>(go, loc => loc.key = key);
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
