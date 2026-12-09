using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BÖLÜM HARİTASI (Faz 2 / 2.5) — fasıllar, kaydırma, düğümler, önizleme.
///
/// Yapı:
///   LevelSelectionPanel
///     LevelMap                       (devralındı; 1080x1920, merkez)
///       MapBG                        (dokunulmaz: arka plan)
///       Scroll View / Viewport / MapContent
///         Chapter{k}                 fasıl başlığı (LocalizedText)
///         Row{i}                     bir bölüm satırı
///           Level{i+1}               devralınan kapsül (taşındı)
///             NextBadge · LockIcon · BestText · Stars · Text (TMP)
///         EndlessRow / EndlessNode   Faz 5 girişi, bayrakla GİZLİ
///       MessageBand                  kilitli düğüm satırı
///       LevelPreviewCard             Scrim + Frame + içerik
///
/// <b>Düğümler YENİDEN YARATILMADI, TAŞINDI.</b> <c>Level1..Level7</c>
/// sahnede duruyor ve <c>LevelMenuManager.levelButtons</c> onlara
/// referans veriyor; yenisini kurup eskisini bırakmak iki düğüm kümesi
/// demekti. Taşıma <c>fileID</c>'yi korur, yani diziden
/// <c>Stars</c> alt ağacına kadar her bağ yerinde kalır.
///
/// <b>Düğümlerin yeri TEK KAYNAK:</b> <see cref="NodePath"/>.
/// <c>LevelMapStarsBuilder</c> yıldız satırını hâlâ kendisi kuruyor
/// (sahiplik onda) ama düğümün YOLUNU buradan soruyor — iki kurucu aynı
/// yolu ayrı ayrı yazsaydı taşıma biri için kırılırdı.
///
/// <b>Sütunlar ±150, ±250 DEĞİL.</b> Geri tuşu panelin sol üst köşesinde
/// 14..164 birimi tutuyor; kaydırma içeriği pencereden taşabildiği için
/// (içerik 2894, pencere 1660) bir satır her an o bandın hizasına
/// gelebiliyor. 400 birimlik kapsül x = -250'de 90..490'ı tutar, yani
/// geri tuşunun dokunma alanını 74 birim keserdi — iki dokunma alanı
/// kesişemez (<c>TouchTargetTests</c> 3. kural) ve kesişme kaydırma
/// konumuna bağlı olduğu için ölçüm de kararsız olurdu. -150'de kapsül
/// 190'da başlıyor: 26 birim pay.
///
/// Menüden: NEXUM → Bölüm Haritasını Kur
/// Batch:   -executeMethod LevelMapBuilder.Run   (rapor için -dryRun)
/// </summary>
public static class LevelMapBuilder
{
    private const string Tag = "NEXUM_MAPBUILD";

    /// <summary>
    /// Haritanın kurulacağı sahneler. KURUCU SAHNELERİ PARAMETRE ALIR
    /// (CLAUDE.md "Panel erişimi"): haritaya bugün yalnızca ana menüden
    /// giriliyor. Oyun içinden de açılacak olursa Game sahnesi bu diziye
    /// eklenir — "paneli aç" eylemi hiçbir zaman sahne yüklemesi olarak
    /// yazılmaz.
    /// </summary>
    private static readonly string[] Scenes =
    {
        "Assets/Scenes/MainMenu.unity",
    };

    private const string PanelPath = "Canvas/SafeAreaRoot/LevelSelectionPanel";
    private const string MapPath = PanelPath + "/LevelMap";
    private const string OldNodeParent = MapPath + "/MapBG";
    private const string ScrollPath = MapPath + "/Scroll View";
    private const string ContentPath = ScrollPath + "/Viewport/MapContent";
    private const string CardPath = MapPath + "/LevelPreviewCard";
    private const string FramePath = CardPath + "/Frame";

    private const string NodeOpenPath = "Assets/Art/UI/level_node_open.png";
    private const string NodeDonePath = "Assets/Art/UI/level_node_done.png";
    private const string NodeLockedPath = "Assets/Art/UI/level_node_locked.png";
    private const string LockIconPath = "Assets/Art/Figures/lock_icon.png";
    private const string StarEmptyPath = "Assets/Art/UI/star_empty_normal.png";
    private const string StarFullPath = "Assets/Art/UI/star_full_normal.png";
    private const string CardFramePath = "Assets/Art/UI/panel_lg_normal.png";
    private const string ToastPath = "Assets/Art/UI/toast_normal.png";
    private const string ButtonPrimaryPath = "Assets/Art/UI/btn_primary_normal.png";
    private const string ButtonGhostPath = "Assets/Art/UI/btn_ghost_normal.png";

    // ------------------------------------------------------------ geometri
    // Sayılar ölçülmüş; gerekçeler yanlarında.

    /// <summary>Kaydırma penceresinin üst payı: başlık (200) + geri tuşu.</summary>
    private const float ScrollTopInset = 220f;

    private const float ScrollBottomInset = 40f;

    private const float RowWidth = 1000f;
    private static readonly Vector2 NodeSize = new Vector2(400f, 150f);

    /// <summary>Zigzag genliği; gerekçe sınıf belgesinde.</summary>
    private const float ColumnX = 150f;

    /// <summary>Yıldız satırının kapsül merkezine göre y'si (LevelMapStarsBuilder).</summary>
    public const float StarsY = -95f;

    private static readonly Vector2 BestSize = new Vector2(400f, 44f);
    private const float BestY = -150f;

    private static readonly Vector2 BadgeSize = new Vector2(260f, 44f);
    private const float BadgeY = 105f;

    private static readonly Vector2 LockSize = new Vector2(64f, 64f);
    private static readonly Vector2 LockPos = new Vector2(-150f, 0f);

    /// <summary>Kapsülün üstünde "SIRADAKİ" şeridine kalan pay.</summary>
    private const float NodeTopMargin = 64f;

    /// <summary>Satır yüksekliği: şerit + kapsül + yıldız + en iyi hamle.</summary>
    private const float RowHeight = 330f;

    /// <summary>Kapsülün satır merkezine göre y'si.</summary>
    private static float NodeY { get { return RowHeight * 0.5f - NodeTopMargin - NodeSize.y * 0.5f; } }

    private const float HeaderHeight = 96f;

    private static readonly Vector2 BandSize = new Vector2(900f, 108f);
    private static readonly Vector2 BandPos = new Vector2(0f, 120f);

    // --- önizleme kartı
    private const float CardWidth = 980f;
    /// <summary>
    /// İmleçle dizilen her parçanın anchor'ı. Kartın içeriği ÜSTTEN aşağı
    /// diziliyor; merkez anchor'la konumlanan parça kart büyüdükçe dışarı
    /// kaçar.
    /// </summary>
    private static readonly Vector2 UstOrta = new Vector2(0.5f, 1f);

    private static readonly Vector2 GoalIconSize = new Vector2(140f, 140f);
    private const float GoalSpacing = 260f;
    private const int GoalSlots = 3;
    private static readonly Vector2 StarSize = new Vector2(64f, 64f);
    private const float StarPitch = 96f;
    private static readonly Vector2 StartButtonSize = new Vector2(560f, 150f);
    private static readonly Vector2 CloseButtonSize = new Vector2(150f, 150f);

    [MenuItem("NEXUM/Bölüm Haritasını Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    /// <summary>
    /// Bölümün kapsülünün sahne yolu. <c>LevelMapStarsBuilder</c> da
    /// buradan soruyor (düğümlerin yeri tek kaynak).
    /// </summary>
    public static string NodePath(int levelIndex)
    {
        return ContentPath + "/Row" + levelIndex + "/Level" + (levelIndex + 1);
    }

    private static void Build(bool dryRun)
    {
        foreach (string scene in Scenes) BuildMap(scene, dryRun);
    }

    private static void BuildMap(string scene, bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("LevelMap", scene, dryRun);
        NexumTheme theme = UITokens.Theme;

        RecipeCatalog.ClearCache();
        TileLevels.Clear();

        int bolumSayisi = LevelProgress.Count;
        if (bolumSayisi <= 0)
        {
            b.Error("RecipeCatalog bos ya da yok (NEXUM -> Tarif Katalogunu Kur)");
            b.End();
            return;
        }

        // Fasıl tablosu bölümlerin TAMAMINI kapsamazsa kurucu DURUR: bir
        // bölüm başlıksız (ya da iki fasılda) kalırsa harita yanlış
        // anlatır ve bu sahneye kaydedilirdi.
        if (!LevelChapters.Covers(bolumSayisi))
        {
            b.Error($"LevelChapters tablosu {bolumSayisi} bolumu kapsamiyor " +
                    "(aralikları guncelleyin)");
            b.End();
            return;
        }

        GameObject map = b.Ensure(PanelPath, "LevelMap", adopt: true);
        if (map == null) { b.End(); return; }

        // Panel sahnede KAPALI kaydedilmiş; layout sürücüleri kapalı
        // objede koşmadığı için kurucunun yazdığı rect'ler olduğu gibi
        // kaydediliyor (MyLabBuilder'daki aynı tuzak: açık panelde ARF ve
        // LayoutGroup kurucunun değerlerini eziyor ve İLK koşu depodaki
        // sahneyi üretmiyor).
        b.SetFixed(map, UITokens.Center, new Vector2(1080f, 1920f), Vector2.zero);

        // --- kaydırma
        GameObject scroll = b.Ensure(MapPath, "Scroll View");
        b.SetRect(scroll, UITokens.Zero, UITokens.One, UITokens.Center,
                  new Vector2(0f, ScrollBottomInset), new Vector2(0f, -ScrollTopInset));
        b.EnsureComponent<Image>(scroll, image =>
        {
            // Saydam ama raycast AÇIK: kaydırma hareketi tüm pencereden
            // yakalanmalı (ScrollRect'in kendi grafiği olmadan sürükleme
            // yalnızca düğümlerin üstünde çalışır).
            image.sprite = null;
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
        });

        GameObject viewport = b.Ensure(ScrollPath, "Viewport");
        b.SetStretch(viewport, UITokens.Zero, UITokens.One);
        // MASKE GRAFİĞİNİN ALFASI 1 OLMAK ZORUNDA. Mask stencil'e maske
        // grafiğini çizerek yazıyor ve shader alfası ~0 olan pikseli ATIYOR;
        // alfa 0 verilirse stencil boş kalır ve kaydırma içindeki HER ŞEY
        // görünmez olur (rect'ler yerli yerinde, ekran bomboş). Grafiğin
        // kendisi zaten çizilmiyor: showMaskGraphic = false.
        // Ölçüm: LevelMapFitTests.HaritaDugumu_EkranaCiziliyor.
        b.EnsureComponent<Image>(viewport, image =>
        {
            image.sprite = null;
            image.color = Color.white;
            image.raycastTarget = true;
        });
        b.EnsureComponent<Mask>(viewport, mask => mask.showMaskGraphic = false);

        GameObject content = b.Ensure(ScrollPath + "/Viewport", "MapContent");
        b.SetRect(content, new Vector2(0f, 1f), new Vector2(1f, 1f),
                  UstOrta, Vector2.zero, Vector2.zero);
        b.EnsureComponent<VerticalLayoutGroup>(content, layout =>
        {
            layout.spacing = theme.spacing.md;
            layout.padding = new RectOffset(0, 0, (int)theme.spacing.lg, (int)theme.spacing.lg);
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
            rect.movementType = ScrollRect.MovementType.Clamped;
            rect.scrollSensitivity = 30f;
        });

        // "Bu kaydırma kendi konumunu yönetir": harita açılınca SIRADAKİ
        // bölüme kayıyor, MainMenuManager'ın "en üste al" döngüsü bunu
        // ezmesin.
        b.EnsureComponent<ScrollKeepsOwnPosition>(scroll);

        // --- fasıl başlıkları ve bölüm satırları, SIRA ÖNEMLİ
        // (VerticalLayoutGroup çocuk sırasını okuyor). Fasıl başlığı
        // kendi ilk bölümünün ÜSTÜNE geliyor; harita yukarıdan aşağı
        // okunuyor (I. fasıl en üstte).
        List<LevelNodeView> nodeViews = new List<LevelNodeView>();
        int sira = 0;

        for (int i = 0; i < bolumSayisi; i++)
        {
            int fasil = LevelChapters.ChapterStartingAt(i);
            if (fasil >= 0)
            {
                GameObject header = b.Ensure(ContentPath, "Chapter" + fasil);
                b.SetFixed(header, UstOrta, new Vector2(RowWidth, HeaderHeight));
                b.EnsureComponent<TextMeshProUGUI>(header, tmp => ApplyText(tmp, theme,
                    theme.typography.title, theme.palette.primaryBright,
                    TextAlignmentOptions.Center));
                b.EnsureComponent<LayoutElement>(header, el =>
                {
                    el.minHeight = HeaderHeight;
                    el.preferredHeight = HeaderHeight;
                    el.preferredWidth = RowWidth;
                });

                // Metin SÖZLÜKTEN, anahtar FASIL TABLOSUNDAN: başlık
                // burada yazılsaydı tablo ile sahne ayrışabilirdi.
                EnsureLocalized(b, header, LevelChapters.All[fasil].titleKey);
                SetOrder(header, sira++, dryRun);
            }

            LevelNodeView view = KurDugum(b, theme, i, dryRun);
            if (view != null) nodeViews.Add(view);

            GameObject row = b.FindObject(ContentPath + "/Row" + i);
            SetOrder(row, sira++, dryRun);
        }

        // --- Faz 5 girişi: kurulu ama gizli (hub'daki kuralın aynısı)
        GameObject endless = KurSonsuz(b, theme, dryRun);
        SetOrder(endless, sira++, dryRun);

        // --- kilitli düğüm mesajı (kendi bandı; başka metnin üstüne yazmaz)
        GameObject band = b.Ensure(MapPath, "MessageBand");
        b.SetFixed(band, new Vector2(0.5f, 0f), new Vector2(BandSize.x, BandHeight), BandPos);
        b.EnsureComponent<Image>(band, image =>
        {
            image.sprite = LoadSprite(ToastPath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = false;
        });
        GameObject bandText = Metin(b, theme, band, "MessageText",
                                    new Vector2(BandSize.x - 48f, BandHeight - 24f), Vector2.zero,
                                    theme.typography.body, theme.palette.textPrimary);
        Kapat(band, dryRun);

        // --- önizleme kartı
        LevelPreviewCard card = KurKart(b, theme, dryRun);

        // --- denetleyici
        b.EnsureComponent<LevelMapPanel>(map, p =>
        {
            p.theme = theme;
            p.scrollRect = scrollRect;
            p.content = content != null ? content.GetComponent<RectTransform>() : null;
            p.viewport = viewport != null ? viewport.GetComponent<RectTransform>() : null;
            p.previewCard = card;
            p.messageBand = band;
            p.messageText = Tmp(bandText);
            // GİZLENEN SATIR, düğüm DEĞİL: kapalı düğüm satırın dolgusunu
            // ve aralığını boş bırakırdı (hub'daki "bütün çocukları kapalı
            // olan satır hiç yer kaplamaz" kuralı).
            p.endlessNode = endless;
        });

        if (!dryRun && scrollRect != null && viewport != null && content != null)
        {
            b.Apply(scroll, scrollRect, rect =>
            {
                rect.viewport = viewport.GetComponent<RectTransform>();
                rect.content = content.GetComponent<RectTransform>();
            });
        }

        // --- düğüm butonları: önizleme kartını açar, SAHNE YÜKLEMEZ
        if (!dryRun)
        {
            LevelMapPanel panel = map.GetComponent<LevelMapPanel>();
            AudioManager audio = Object.FindObjectOfType<AudioManager>(true);

            foreach (LevelNodeView view in nodeViews)
            {
                Button button = view != null ? view.button : null;
                if (button == null || panel == null) continue;

                int index = view.levelIndex;
                b.Apply(view.gameObject, button, btn =>
                {
                    // Eski bağ bölümü DOĞRUDAN başlatıyordu; artık önizleme
                    // açılıyor ve bölümü oradaki BAŞLA başlatıyor.
                    Sil(btn, "SelectLevelAndPlay");
                    BaglaInt(btn, panel, panel.TapLevel, index);
                    if (audio != null) Bagla(btn, audio, audio.PlayButtonSound);
                });
            }
        }

        Debug.Log($"{Tag}: {bolumSayisi} bolum, {LevelChapters.All.Length} fasil, " +
                  $"satir yuksekligi {RowHeight:F0}, pencere " +
                  $"{1920f - ScrollTopInset - ScrollBottomInset:F0}");

        b.End();
    }

    // ------------------------------------------------------------- düğümler

    /// <summary>
    /// Bölüm satırı + devralınan kapsül + durum parçaları. Kapsül
    /// TAŞINIYOR (yeniden yaratılmıyor): <c>fileID</c> korunsun ki
    /// <c>LevelMenuManager.levelButtons</c> ve <c>Stars</c> alt ağacı
    /// yerinde kalsın.
    /// </summary>
    private static LevelNodeView KurDugum(UIBuilder b, NexumTheme theme, int index, bool dryRun)
    {
        string rowName = "Row" + index;
        string nodeName = "Level" + (index + 1);

        GameObject row = b.Ensure(ContentPath, rowName);
        if (row == null) return null;        // ilk dry-run: satır henüz yok

        b.SetFixed(row, UstOrta, new Vector2(RowWidth, RowHeight));
        b.EnsureComponent<LayoutElement>(row, el =>
        {
            el.minHeight = RowHeight;
            el.preferredHeight = RowHeight;
            el.preferredWidth = RowWidth;
        });

        // Taşıma: kapsül eski ebeveyninde duruyorsa satıra alınır.
        GameObject node = b.FindObject(OldNodeParent + "/" + nodeName);
        if (node != null) b.Reparent(node, row);

        node = b.Ensure(ContentPath + "/" + rowName, nodeName, adopt: true);
        if (node == null) return null;

        float x = (index % 2 == 0) ? -ColumnX : ColumnX;
        b.SetFixed(node, UITokens.Center, NodeSize, new Vector2(x, NodeY));

        Image fill = b.EnsureComponent<Image>(node, image =>
        {
            // Sahnede "açık" hâli kaydedilir; gerçek durumu çalışma
            // zamanında LevelNodeView yazar (kayıttan okunur).
            image.sprite = LoadSprite(NodeOpenPath);
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = true;
        });

        Button button = b.EnsureComponent<Button>(node);

        // Hedef formülü: metin ÇALIŞMA ZAMANINDA katalogdan geliyor
        // (LevelNodeView), punto burada pişiriliyor — tek hedefli bölümde
        // büyük, iki hedefli bölümde küçük. Auto-size YOK.
        string nodePath = ContentPath + "/" + rowName + "/" + nodeName;
        GameObject goal = b.Ensure(nodePath, "Text (TMP)", adopt: true);
        int hedefSayisi = Mathf.Max(1, LevelPlan.Goals(index).Count);
        b.SetFixed(goal, UITokens.Center, new Vector2(NodeSize.x - 40f, NodeSize.y - 30f),
                   Vector2.zero);
        // İKİ HEDEFLİ bölümde punto küçük: 50'de en uzun satır (L7:
        // "CaCO₃ · CO₂") 360 birimlik kutuda %97 dolduruyordu, sınır %85.
        // 40'ta %78. Tek hedefli bölümde büyük punto kalıyor.
        b.EnsureComponent<TextMeshProUGUI>(goal, tmp => ApplyText(tmp, theme,
            hedefSayisi > 1 ? theme.typography.subtitle : theme.typography.display,
            theme.palette.textPrimary, TextAlignmentOptions.Center));

        // İKİNCİ YAZICI KALDIRILIYOR. Düğümün hedef satırında eski bir
        // otomatik çeviri bağı duruyordu (`LocalizedText`,
        // "mainmenu.levelN.text_tmp"): sözlükteki elle yazılmış eski
        // metni `LevelNodeView.Apply`'ın üstüne yazıyordu ve 4. ile 7.
        // bölümde oyuncu YANLIŞ hedef görüyordu ("F₂CO₃ / NH₃" —
        // doğrusu "Fe₂O₃ · NH₃"). Metnin tek yazıcısı Apply; bu satır
        // bileşeni kaldırıyor (yoksa dokunmuyor).
        b.RemoveComponent<LocalizedText>(goal);

        GameObject badge = b.Ensure(nodePath, "NextBadge");
        b.SetFixed(badge, UITokens.Center, BadgeSize, new Vector2(0f, BadgeY));
        b.EnsureComponent<TextMeshProUGUI>(badge, tmp => ApplyText(tmp, theme,
            theme.typography.label, theme.palette.warning, TextAlignmentOptions.Center));
        EnsureLocalized(b, badge, CodeStrings.MapNextBadge);
        Kapat(badge, dryRun);

        GameObject lockIcon = b.Ensure(nodePath, "LockIcon");
        b.SetFixed(lockIcon, UITokens.Center, LockSize, LockPos);
        b.EnsureComponent<Image>(lockIcon, image =>
        {
            image.sprite = LoadSprite(LockIconPath);
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });
        Kapat(lockIcon, dryRun);

        GameObject best = b.Ensure(nodePath, "BestText");
        b.SetFixed(best, UITokens.Center, BestSize, new Vector2(0f, BestY));
        b.EnsureComponent<TextMeshProUGUI>(best, tmp => ApplyText(tmp, theme,
            theme.typography.label, theme.palette.textSecondary, TextAlignmentOptions.Center));
        b.RemoveComponent<LocalizedText>(best);   // "27 / 37 hamle" koddan gelir
        Kapat(best, dryRun);

        return b.EnsureComponent<LevelNodeView>(node, v =>
        {
            v.levelIndex = index;
            v.fill = fill;
            v.button = button;
            v.goalText = Tmp(goal);
            v.bestText = Tmp(best);
            v.nextBadge = badge;
            v.lockIcon = lockIcon;
            v.doneSprite = LoadSprite(NodeDonePath);
            v.openSprite = LoadSprite(NodeOpenPath);
            v.lockedSprite = LoadSprite(NodeLockedPath);
            v.goalColor = theme.palette.textPrimary;
            v.goalLockedColor = theme.palette.textSecondary;
        });
    }

    /// <summary>
    /// SONSUZ LABORATUVAR düğümü: kurulu, bayrakla gizli (Faz 5).
    ///
    /// <b>Button YOK.</b> Faz 5 modu kurulmadığı için çağıracak bir hedef
    /// de yok; boş bir <c>Button</c> koymak "bağlı ama hiçbir şey
    /// yapmayan buton" demekti (<c>WiredButtonTests</c>'in tam olarak
    /// yakaladığı kusur). Mod geldiğinde bu düğüme buton eklenir.
    /// </summary>
    private static GameObject KurSonsuz(UIBuilder b, NexumTheme theme, bool dryRun)
    {
        GameObject row = b.Ensure(ContentPath, "EndlessRow");
        if (row == null) return null;

        b.SetFixed(row, UstOrta, new Vector2(RowWidth, RowHeight));
        b.EnsureComponent<LayoutElement>(row, el =>
        {
            el.minHeight = RowHeight;
            el.preferredHeight = RowHeight;
            el.preferredWidth = RowWidth;
        });

        GameObject node = b.Ensure(ContentPath + "/EndlessRow", "EndlessNode");
        b.SetFixed(node, UITokens.Center, NodeSize, new Vector2(0f, NodeY));
        b.EnsureComponent<Image>(node, image =>
        {
            image.sprite = LoadSprite(NodeLockedPath);
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = false;
        });

        GameObject label = Metin(b, theme, node, "Label",
                                 new Vector2(NodeSize.x - 40f, NodeSize.y - 30f), Vector2.zero,
                                 theme.typography.label, theme.palette.textSecondary);
        EnsureLocalized(b, label, CodeStrings.MapEndlessLab);

        // Satırın kendisi kapanır: açık kalsa 330 birimlik boş yer tutardı.
        if (!dryRun && row.activeSelf != HubFeatures.EndlessLab)
        {
            row.SetActive(HubFeatures.EndlessLab);
        }
        return row;
    }

    // ---------------------------------------------------------- önizleme

    /// <summary>
    /// ÖNİZLEME KARTI. Yükseklik elle yazılmaz: içerik yukarıdan aşağı
    /// bir imleçle diziliyor ve çerçeve o imleçten hesaplanıyor. Böylece
    /// bir satırın yüksekliği değişince kart kendiliğinden büyüyor.
    /// </summary>
    private static LevelPreviewCard KurKart(UIBuilder b, NexumTheme theme, bool dryRun)
    {
        GameObject card = b.Ensure(MapPath, "LevelPreviewCard");
        if (card == null) return null;

        b.SetStretch(card, UITokens.Zero, UITokens.One);
        b.EnsureComponent<Image>(card, image =>
        {
            // Perde: sabit alfalı düz bir katman (kutlama panelindeki aynı
            // kural — tam ekran parlama/hale yok). Raycast AÇIK: kart
            // açıkken arkadaki düğümlere dokunulmamalı.
            image.sprite = null;
            image.color = new Color(theme.palette.scrim.r, theme.palette.scrim.g,
                                    theme.palette.scrim.b, 0.78f);
            image.raycastTarget = true;
        });

        Sprite cerceve = LoadSprite(CardFramePath);
        float pay = UITokens.PanelFrameInset(cerceve) + UITokens.PanelPadding;

        GameObject frame = b.Ensure(CardPath, "Frame");
        if (frame == null) return null;

        // --- içerik, imleçle (y değerleri çerçevenin ÜST kenarından)
        float imlec = pay;
        float ic = CardWidth - 2f * pay;

        GameObject title = KartSatiri(b, theme, "TitleText", ic, 70f, ref imlec,
                                      theme.typography.title, theme.palette.textPrimary);
        imlec += theme.spacing.sm;

        GameObject goalsLabel = KartSatiri(b, theme, "GoalsLabel", ic, 44f, ref imlec,
                                           theme.typography.label, theme.palette.textSecondary);
        EnsureLocalized(b, goalsLabel, CodeStrings.PreviewGoalsLabel);

        List<Image> goalIcons = new List<Image>();
        List<TextMeshProUGUI> goalSymbols = new List<TextMeshProUGUI>();
        List<TextMeshProUGUI> goalAmounts = new List<TextMeshProUGUI>();
        KurHedefler(b, theme, ic, ref imlec, goalIcons, goalSymbols, goalAmounts);
        imlec += theme.spacing.sm;

        GameObject reactionsLabel = KartSatiri(b, theme, "ReactionsLabel", ic, 44f, ref imlec,
                                               theme.typography.label, theme.palette.textSecondary);
        EnsureLocalized(b, reactionsLabel, CodeStrings.PreviewReactionsLabel);

        // İKİ SÜTUN, ölçümle: en uzun bölüm (L7) on tepkime gerektiriyor
        // ve TEK sütunda 662 birim istiyor (30 puntoda satır 66 birim).
        // 460'lık kutuda %144'e çıkıyordu, üstelik kırpılıyordu; punto
        // küçültmek yasak (çalışma zamanı auto-size yok ve 30 en küçük
        // metin rolü), kutuyu 780'e çıkarmak da kartı 1838 birime
        // taşıyordu. Beş satır = 330 birim, yani 460'ta %72.
        float sutun = (ic - theme.spacing.md) * 0.5f;
        float tepkimeH = 460f;
        GameObject reactions = b.Ensure(FramePath, "ReactionsText");
        GameObject reactions2 = b.Ensure(FramePath, "ReactionsText2");
        if (reactions != null)
        {
            b.SetFixed(reactions, UstOrta, new Vector2(sutun, tepkimeH),
                       new Vector2(-(sutun + theme.spacing.md) * 0.5f,
                                   -(imlec + tepkimeH * 0.5f)));
            b.EnsureComponent<TextMeshProUGUI>(reactions, tmp => ApplyText(tmp, theme,
                theme.typography.label, theme.palette.textSecondary,
                TextAlignmentOptions.Top));
        }
        if (reactions2 != null)
        {
            b.SetFixed(reactions2, UstOrta, new Vector2(sutun, tepkimeH),
                       new Vector2((sutun + theme.spacing.md) * 0.5f,
                                   -(imlec + tepkimeH * 0.5f)));
            b.EnsureComponent<TextMeshProUGUI>(reactions2, tmp => ApplyText(tmp, theme,
                theme.typography.label, theme.palette.textSecondary,
                TextAlignmentOptions.Top));
        }
        imlec += tepkimeH;
        imlec += theme.spacing.sm;

        GameObject starsLabel = KartSatiri(b, theme, "StarsLabel", ic, 44f, ref imlec,
                                           theme.typography.label, theme.palette.textSecondary);
        EnsureLocalized(b, starsLabel, CodeStrings.PreviewStarsLabel);

        List<Image> starImages = new List<Image>();
        KurYildizlar(b, ic, ref imlec, starImages);

        GameObject star2 = KartSatiri(b, theme, "Star2Text", ic, 44f, ref imlec,
                                      theme.typography.label, theme.palette.textSecondary);
        GameObject star3 = KartSatiri(b, theme, "Star3Text", ic, 44f, ref imlec,
                                      theme.typography.label, theme.palette.textSecondary);
        EnsureLocalized(b, star3, CodeStrings.PreviewStar3);
        imlec += theme.spacing.sm;

        GameObject bestLabel = KartSatiri(b, theme, "BestLabel", ic, 44f, ref imlec,
                                          theme.typography.label, theme.palette.textSecondary);
        EnsureLocalized(b, bestLabel, CodeStrings.PreviewBestLabel);

        GameObject best = KartSatiri(b, theme, "BestText", ic, 56f, ref imlec,
                                     theme.typography.subtitle, theme.palette.primaryBright);
        imlec += theme.spacing.md;

        // --- butonlar: yan yana, 24 birim aralıkla (dokunma alanları
        // kesişmesin diye aralık GEREKLİ, bkz. TouchTargetTests 3. kural)
        float toplam = StartButtonSize.x + theme.spacing.md + CloseButtonSize.x;
        float solKenar = -toplam * 0.5f;
        float butonY = -(imlec + StartButtonSize.y * 0.5f);

        GameObject start = b.Ensure(FramePath, "StartButton");
        b.SetFixed(start, UstOrta, StartButtonSize,
                   new Vector2(solKenar + StartButtonSize.x * 0.5f, butonY));
        b.EnsureComponent<Image>(start, image =>
        {
            image.sprite = LoadSprite(ButtonPrimaryPath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = true;
        });
        Button startButton = b.EnsureComponent<Button>(start);
        GameObject startLabel = Metin(b, theme, start, "Label",
                                      new Vector2(StartButtonSize.x - 48f, 70f), Vector2.zero,
                                      theme.typography.title, theme.palette.textPrimary);

        GameObject close = b.Ensure(FramePath, "CloseButton");
        b.SetFixed(close, UstOrta, CloseButtonSize,
                   new Vector2(solKenar + StartButtonSize.x + theme.spacing.md
                               + CloseButtonSize.x * 0.5f, butonY));
        b.EnsureComponent<Image>(close, image =>
        {
            image.sprite = LoadSprite(ButtonGhostPath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = true;
        });
        Button closeButton = b.EnsureComponent<Button>(close);
        GameObject closeIcon = b.Ensure(CardPath + "/Frame/CloseButton", "Icon");
        b.SetFixed(closeIcon, UITokens.Center, new Vector2(72f, 72f), Vector2.zero);
        b.EnsureComponent<Image>(closeIcon, image =>
        {
            image.sprite = NexumIconBinder.SimgeYuva("BackButton");
            image.type = Image.Type.Simple;
            image.color = NexumIconBinder.SimgeTinti;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });

        imlec += StartButtonSize.y + pay;

        // Çerçeve imleçten; SetFixed en SONDA çağrılıyor çünkü yükseklik
        // ancak içerik dizildikten sonra biliniyor.
        b.SetFixed(frame, UITokens.Center, new Vector2(CardWidth, imlec), Vector2.zero);
        b.EnsureComponent<Image>(frame, image =>
        {
            image.sprite = cerceve;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = true;
        });

        LevelPreviewCard controller = b.EnsureComponent<LevelPreviewCard>(card, c =>
        {
            c.theme = theme;
            c.titleText = Tmp(title);
            c.goalIcons = goalIcons.ToArray();
            c.goalSymbolTexts = goalSymbols.ToArray();
            c.goalAmountTexts = goalAmounts.ToArray();
            c.goalSpacing = GoalSpacing;
            c.reactionsText = Tmp(reactions);
            c.reactionsText2 = Tmp(reactions2);
            c.starImages = starImages.ToArray();
            c.starFullSprite = LoadSprite(StarFullPath);
            c.starEmptySprite = LoadSprite(StarEmptyPath);
            c.star2Text = Tmp(star2);
            c.star3Text = Tmp(star3);
            c.bestText = Tmp(best);
            c.startButton = startButton;
            c.startLabel = Tmp(startLabel);
            c.closeButton = closeButton;
            c.menu = Object.FindObjectOfType<MainMenuManager>(true);
        });

        if (!dryRun && controller != null)
        {
            if (startButton != null)
            {
                b.Apply(start, startButton, btn => Bagla(btn, controller, controller.StartLevel));
            }
            if (closeButton != null)
            {
                b.Apply(close, closeButton, btn => Bagla(btn, controller, controller.Close));
            }
        }

        Kapat(card, dryRun);
        return controller;
    }

    private static void KurHedefler(UIBuilder b, NexumTheme theme, float ic, ref float imlec,
                                    List<Image> icons, List<TextMeshProUGUI> symbols,
                                    List<TextMeshProUGUI> amounts)
    {
        float yuvaY = imlec;
        float yuvaH = GoalIconSize.y + 90f;

        for (int i = 0; i < GoalSlots; i++)
        {
            string ad = "Goal" + i;
            GameObject slot = b.Ensure(FramePath, ad);
            if (slot == null) continue;

            // Konum ÇALIŞMA ZAMANINDA ortalanıyor (kullanılan yuva sayısına
            // göre, sonuç kartıyla aynı desen); buradaki x yalnızca
            // sahnedeki başlangıç değeri.
            b.SetFixed(slot, UstOrta, new Vector2(GoalSpacing, yuvaH),
                       new Vector2((i - (GoalSlots - 1) * 0.5f) * GoalSpacing,
                                   -(yuvaY + yuvaH * 0.5f)));

            GameObject icon = b.Ensure(FramePath + "/" + ad, "Icon");
            b.SetFixed(icon, UstOrta, GoalIconSize,
                       new Vector2(0f, -GoalIconSize.y * 0.5f));
            icons.Add(b.EnsureComponent<Image>(icon, image =>
            {
                // Sprite ÇALIŞMA ZAMANINDA katalogdan; sahnede boş.
                image.type = Image.Type.Simple;
                image.color = Color.white;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }));

            GameObject symbol = Metin(b, theme, slot, "Symbol", new Vector2(GoalSpacing, 48f),
                                      new Vector2(0f, -(GoalIconSize.y + 24f)),
                                      theme.typography.body, theme.palette.textPrimary,
                                      UstOrta);
            symbols.Add(Tmp(symbol));

            GameObject amount = Metin(b, theme, slot, "Amount", new Vector2(GoalSpacing, 44f),
                                      new Vector2(0f, -(GoalIconSize.y + 68f)),
                                      theme.typography.label, theme.palette.warning,
                                      UstOrta);
            amounts.Add(Tmp(amount));
        }

        imlec += yuvaH;
    }

    private static void KurYildizlar(UIBuilder b, float ic, ref float imlec, List<Image> stars)
    {
        float satirH = StarSize.y + 8f;
        GameObject row = b.Ensure(FramePath, "StarsRow");
        if (row == null) { imlec += satirH; return; }

        b.SetFixed(row, UstOrta, new Vector2(ic, satirH),
                   new Vector2(0f, -(imlec + satirH * 0.5f)));

        for (int i = 0; i < StarRules.Count; i++)
        {
            GameObject star = b.Ensure(FramePath + "/StarsRow", "Star" + i);
            b.SetFixed(star, UITokens.Center, StarSize,
                       new Vector2((i - 1) * StarPitch, 0f));
            stars.Add(b.EnsureComponent<Image>(star, image =>
            {
                image.sprite = LoadSprite(StarEmptyPath);
                image.type = Image.Type.Simple;
                image.color = Color.white;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }));
        }

        imlec += satirH;
    }

    /// <summary>Kartın tam genişlikte bir satırı; imleci ilerletir.</summary>
    private static GameObject KartSatiri(UIBuilder b, NexumTheme theme, string ad, float genislik,
                                         float yukseklik, ref float imlec,
                                         NexumTheme.TypeStyle style, Color color)
    {
        GameObject go = b.Ensure(FramePath, ad);
        if (go != null)
        {
            b.SetFixed(go, UstOrta, new Vector2(genislik, yukseklik),
                       new Vector2(0f, -(imlec + yukseklik * 0.5f)));
            b.EnsureComponent<TextMeshProUGUI>(go, tmp => ApplyText(tmp, theme, style, color,
                                                                    TextAlignmentOptions.Center));
        }
        imlec += yukseklik;
        return go;
    }

    // ------------------------------------------------------------ yardımcı

    /// <summary>
    /// Bandın yüksekliği. SABİT YAZILMAZ: 9-dilim bir grafik kutu kenarlık
    /// toplamının altına düşerse çizim ÇÖKER (<c>SlicedCollapseTests</c>).
    /// </summary>
    private static float BandHeight
    {
        get
        {
            Sprite s = LoadSprite(ToastPath);
            float kenarlik = s != null ? s.border.y + s.border.w : 0f;
            return Mathf.Max(BandSize.y, kenarlik + 4f);
        }
    }

    /// <summary>
    /// Çocuk sırası: <c>VerticalLayoutGroup</c> satırları BU sıraya göre
    /// diziyor. Dry-run'da hiçbir şey değiştirilmez (kurulu sahnede sıra
    /// zaten doğru olduğu için tarama da bir şey görmez).
    /// </summary>
    private static void SetOrder(GameObject go, int index, bool dryRun)
    {
        if (go == null || dryRun) return;
        if (go.transform.GetSiblingIndex() != index) go.transform.SetSiblingIndex(index);
    }

    /// <summary>
    /// Objeyi sahnede KAPALI bırakır. Dry-run'da dokunmaz: kuru koşu
    /// hiçbir şeyi değiştirmemeli.
    /// </summary>
    private static void Kapat(GameObject go, bool dryRun)
    {
        if (go == null || dryRun) return;
        if (go.activeSelf) go.SetActive(false);
    }

    /// <param name="anchor">
    /// VARSAYILAN MERKEZ, ama imleçle (üstten aşağı) dizilen bir parça için
    /// ÜST verilmek ZORUNDA: merkez anchor'da negatif y kutuyu ebeveynin
    /// ortasından aşağı taşır, yani içerik büyüdükçe parça dışarı kaçar
    /// (2.5'te hedef sembolleri yuvasından 73-115 birim taştı,
    /// <c>LevelMapFitTests.OnizlemeKarti_ParcalariYerinde</c>).
    /// </param>
    private static GameObject Metin(UIBuilder b, NexumTheme theme, GameObject parent, string ad,
                                    Vector2 size, Vector2 pos, NexumTheme.TypeStyle style,
                                    Color color, Vector2? anchor = null)
    {
        if (parent == null) return null;

        GameObject go = b.Ensure(Yol(parent), ad);
        if (go == null) return null;

        b.SetFixed(go, anchor ?? UITokens.Center, size, pos);
        b.EnsureComponent<TextMeshProUGUI>(go, tmp => ApplyText(tmp, theme, style, color,
                                                                TextAlignmentOptions.Center));
        return go;
    }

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

    private static void ApplyText(TextMeshProUGUI tmp, NexumTheme theme,
                                  NexumTheme.TypeStyle style, Color color,
                                  TextAlignmentOptions align)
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
        if (go == null) return;
        b.EnsureComponent<LocalizedText>(go, loc => loc.key = key);
    }

    private static void Bagla(Button button, Object target, UnityEngine.Events.UnityAction action)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == target &&
                button.onClick.GetPersistentMethodName(i) == action.Method.Name) return;
        }
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    /// <summary>
    /// Int argümanlı kalıcı çağrı (düğüm -> <c>TapLevel(i)</c>).
    ///
    /// <b>Argüman KARŞILAŞTIRILMIYOR</b> — kalıcı çağrının int argümanını
    /// okumak <c>SerializedObject</c> ister ve bağ zaten var olduğunda
    /// kaldırıp yeniden eklemek listenin SIRASINI değiştirirdi, yani her
    /// koşuda "güncellendi" raporlanır ve sapma taraması kırmızıya
    /// dönerdi (bağın kendisi değişmese bile).
    ///
    /// Argümanın doğruluğu bu yüzden ÖLÇÜMLE korunuyor:
    /// <c>LevelMapTests.DugumeDokunmak_DogruBolumunKartiniAciyor</c> her
    /// düğümün <c>onClick</c>'ini çağırıp kartın hangi bölümü açtığına
    /// bakıyor. Yanlış argüman testi düşürür.
    /// </summary>
    private static void BaglaInt(Button button, Object target,
                                 UnityEngine.Events.UnityAction<int> action, int arg)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) != target) continue;
            if (button.onClick.GetPersistentMethodName(i) != action.Method.Name) continue;
            return;
        }
        UnityEventTools.AddIntPersistentListener(button.onClick, action, arg);
    }

    private static void Sil(Button button, string metot)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            if (button.onClick.GetPersistentMethodName(i) != metot) continue;
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        }
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
