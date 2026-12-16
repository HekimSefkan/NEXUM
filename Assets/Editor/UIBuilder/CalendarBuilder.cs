using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// GÜNLÜK BULMACA TAKVİMİ (Faz 3 / 3.3) — yalnızca MainMenu sahnesi.
///
/// <b>Panel erişimi kararı (CLAUDE.md):</b> takvime YALNIZCA hub kartının
/// TAKVİM butonundan girilir ve hub ana menüdedir; oyun içinden açma yolu
/// yok. Kurucu sahneleri parametre alır (<see cref="Scenes"/>); oyun içinden
/// de açılacak olursa Game eklenir. "Paneli aç" eylemi sahne yüklemesi DEĞİLDİR
/// (<c>MainMenuManager.OpenCalendar</c>).
///
/// Yerleşim (güvenli alanın ÜSTÜNDEN, sabit boyut — kanvas uzadıkça boşluk
/// altta kalır): geri · başlık · ay satırı (‹ ay ›) · hafta günleri · 6×7
/// gün hücresi (144 birim = dokunma alanının kendisi, TouchArea gerekmez) ·
/// özet satırları. Hücreler kardeş: yan yana, kesişmez.
///
/// Menüden: NEXUM → Takvimi Kur
/// Batch:   -executeMethod CalendarBuilder.Run
/// </summary>
public static class CalendarBuilder
{
    private const string Tag = "NEXUM_CALENDARBUILD";

    /// <summary>Panelin kurulduğu sahneler. Yeni bir erişim yolu eklenirse buraya.</summary>
    public static readonly string[] Scenes = { "Assets/Scenes/MainMenu.unity" };

    private const string ParentPath = "Canvas/SafeAreaRoot";
    private const string PanelName = "CalendarPanel";
    private const string PanelPath = ParentPath + "/" + PanelName;
    private const string GridPath = PanelPath + "/Grid";
    private const string WeekdayPath = PanelPath + "/Weekdays";

    private const string DonePath = "Assets/Art/UI/level_node_done.png";
    private const string OpenPath = "Assets/Art/UI/level_node_open.png";
    private const string LockedPath = "Assets/Art/UI/level_node_locked.png";
    private const string RingPath = "Assets/Art/UI/chip_selected.png";
    private const string BackIconPath = "Assets/Art/Icons/UI/icon_back_normal.png";
    private const string ForwardIconPath = "Assets/Art/Icons/UI/icon_forward_normal.png";

    // ---- ölçüler (tasarım alanı 1080 geniş; hücre = dokunma alt sınırı)
    private static float Cell { get { return UITokens.TouchMin; } }          // 144
    private static readonly Vector2 FaceSize = new Vector2(124f, 124f);
    private static readonly Vector2 RingSize = new Vector2(140f, 140f);
    private static readonly Vector2 LockSize = new Vector2(44f, 44f);
    private static readonly Vector2 NumberSize = new Vector2(124f, 64f);
    private const float NumberY = 22f;
    private const float LockY = -30f;
    private const float RingBorderScale = 2.5f;     // 27 birimlik kenarlık ≈ 11 birime iner

    private const float BackY = -100f;
    private const float TitleY = -100f;
    private const float MonthY = -270f;
    private const float MonthDoneY = -333f;     // ay başlığı ile hafta günleri arasındaki boşluk
    private const float MonthButtonX = 330f;
    private const float WeekdayY = -385f;
    private const float GridTop = -420f;
    private const float SummaryTop = -1330f;

    private static readonly Vector2 IconSize = new Vector2(120f, 120f);

    [MenuItem("NEXUM/Takvimi Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    private static void Build(bool dryRun)
    {
        foreach (string scene in Scenes) BuildScene(scene, dryRun);
    }

    private static void BuildScene(string scene, bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("Calendar", scene, dryRun);
        NexumTheme theme = UITokens.Theme;

        GameObject panel = b.Ensure(ParentPath, PanelName);
        if (panel == null) { b.End(); return; }
        b.SetStretch(panel, UITokens.Zero, UITokens.One);

        // Kurulmaya BAŞLAMADAN kapatılır (açık panelde ARF/LayoutGroup kurucunun
        // rect'lerini ezer; ilk koşu depodaki sahneyi üretmez — MyLabBuilder notu).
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

        // --- başlık
        GameObject title = b.Ensure(PanelPath, "TitleText");
        b.SetFixed(title, new Vector2(0.5f, 1f), new Vector2(640f, 90f), new Vector2(0f, TitleY));
        b.EnsureComponent<TextMeshProUGUI>(title, tmp => ApplyText(tmp, theme.typography.title,
            theme.palette.primaryBright, TextAlignmentOptions.Center));
        b.EnsureComponent<LocalizedText>(title, loc => loc.key = CodeStrings.CalendarTitle);

        // --- geri (açan ekrana döner: MainMenuManager.GoBack)
        GameObject back = b.Ensure(PanelPath, "BackButton");
        b.SetFixed(back, new Vector2(0f, 1f), IconSize, new Vector2(110f, BackY));
        b.EnsureComponent<Image>(back, image =>
        {
            image.sprite = NexumIconBinder.SimgeYuva("BackButton");
            image.type = Image.Type.Simple;
            image.color = NexumIconBinder.SimgeTinti;
            image.preserveAspect = true;
        });
        TouchArea(b, PanelPath + "/BackButton");
        b.EnsureComponent<Button>(back, button => button.transition = Selectable.Transition.ColorTint);

        // --- ay satırı: ‹ ay ›
        GameObject prev = IconButton(b, "PrevButton", new Vector2(-MonthButtonX, MonthY), BackIconPath);
        GameObject next = IconButton(b, "NextButton", new Vector2(MonthButtonX, MonthY), ForwardIconPath);

        GameObject month = b.Ensure(PanelPath, "MonthText");
        b.SetFixed(month, new Vector2(0.5f, 1f), new Vector2(480f, 80f), new Vector2(0f, MonthY));
        b.EnsureComponent<TextMeshProUGUI>(month, tmp => ApplyText(tmp, theme.typography.subtitle,
            theme.palette.textPrimary, TextAlignmentOptions.Center));

        // --- ay tamamlama işareti (3.4): ay başlığının hemen altı, ay tamamlanmışsa görünür
        GameObject monthDone = b.Ensure(PanelPath, "MonthDoneText");
        b.SetFixed(monthDone, new Vector2(0.5f, 1f), new Vector2(480f, 44f), new Vector2(0f, MonthDoneY));
        b.EnsureComponent<TextMeshProUGUI>(monthDone, tmp => ApplyText(tmp, theme.typography.label,
            theme.palette.success, TextAlignmentOptions.Center));
        EnsureLocalizedKey(b, monthDone, CodeStrings.CalendarMonthDone);

        // --- hafta günleri
        GameObject weekdays = b.Ensure(PanelPath, "Weekdays");
        b.SetFixed(weekdays, new Vector2(0.5f, 1f), new Vector2(Cell * CalendarModel.Columns, 60f),
                   new Vector2(0f, WeekdayY));
        List<TextMeshProUGUI> weekdayTexts = new List<TextMeshProUGUI>();
        for (int c = 0; c < CalendarModel.Columns; c++)
        {
            GameObject w = b.Ensure(WeekdayPath, "Weekday" + (c + 1));
            b.SetFixed(w, new Vector2(0.5f, 0.5f), new Vector2(Cell, 60f),
                       new Vector2((c - (CalendarModel.Columns - 1) * 0.5f) * Cell, 0f));
            b.EnsureComponent<TextMeshProUGUI>(w, tmp => ApplyText(tmp, theme.typography.label,
                theme.palette.textSecondary, TextAlignmentOptions.Center));
            weekdayTexts.Add(Tmp(w));
        }

        // --- gün ızgarası: 6 × 7 hücre, her biri 144×144
        GameObject grid = b.Ensure(PanelPath, "Grid");
        float gridHeight = Cell * CalendarModel.Rows;
        b.SetFixed(grid, new Vector2(0.5f, 1f), new Vector2(Cell * CalendarModel.Columns, gridHeight),
                   new Vector2(0f, GridTop - gridHeight * 0.5f));

        Sprite done = Load(DonePath), open = Load(OpenPath), locked = Load(LockedPath);
        List<CalendarPanel.Cell> cells = new List<CalendarPanel.Cell>();
        for (int i = 0; i < CalendarModel.CellCount; i++)
        {
            cells.Add(BuildCell(b, theme, i, open));
        }

        // --- özet satırları
        GameObject solved = Summary(b, theme, "SolvedText", 0, theme.typography.body, theme.palette.textPrimary, 56f);
        GameObject streak = Summary(b, theme, "StreakText", 1, theme.typography.subtitle, theme.palette.warning, 60f);
        GameObject longest = Summary(b, theme, "LongestText", 2, theme.typography.label, theme.palette.textSecondary, 50f);
        GameObject freeze = Summary(b, theme, "FreezeText", 3, theme.typography.label, theme.palette.primaryBright, 50f);
        GameObject message = Summary(b, theme, "MessageText", 4, theme.typography.label, theme.palette.warning, 50f);

        // --- denetleyici
        CalendarPanel ctl = b.EnsureComponent<CalendarPanel>(panel, c =>
        {
            c.theme = theme;
            c.monthText = Tmp(month);
            c.monthDoneText = Tmp(monthDone);
            c.weekdayTexts = weekdayTexts.ToArray();
            c.cells = cells.ToArray();
            c.prevButton = prev != null ? prev.GetComponent<Button>() : null;
            c.nextButton = next != null ? next.GetComponent<Button>() : null;
            c.solvedText = Tmp(solved);
            c.streakText = Tmp(streak);
            c.longestText = Tmp(longest);
            c.freezeText = Tmp(freeze);
            c.messageText = Tmp(message);
            c.doneSprite = done;
            c.openSprite = open;
            c.lockedSprite = locked;
        });

        if (!dryRun && ctl != null)
        {
            MainMenuManager menu = Object.FindObjectOfType<MainMenuManager>(true);

            b.Apply(back, back.GetComponent<Button>(), btn =>
            {
                if (menu != null) Wire(btn, menu, menu.GoBack);
            });
            b.Apply(prev, prev.GetComponent<Button>(), btn => Wire(btn, ctl, ctl.PreviousMonth));
            b.Apply(next, next.GetComponent<Button>(), btn => Wire(btn, ctl, ctl.NextMonth));

            BaglaPanel(menu, "calendarPanel", panel);
        }

        Debug.Log($"{Tag}: {System.IO.Path.GetFileNameWithoutExtension(scene)} -> " +
                  $"{CalendarModel.CellCount} hücre, hücre {Cell:F0} birim");
        b.End();
    }

    // --------------------------------------------------------------- parçalar

    private static CalendarPanel.Cell BuildCell(UIBuilder b, NexumTheme theme, int index, Sprite open)
    {
        int col = index % CalendarModel.Columns;
        int row = index / CalendarModel.Columns;
        string ad = "Day" + index.ToString("00");
        string path = GridPath + "/" + ad;

        GameObject root = b.Ensure(GridPath, ad);
        b.SetFixed(root, new Vector2(0.5f, 1f), new Vector2(Cell, Cell),
                   new Vector2((col - (CalendarModel.Columns - 1) * 0.5f) * Cell,
                               -(row + 0.5f) * Cell));
        // Kök saydam ama raycast açık: hücrenin tamamı dokunma alanı (144 = alt sınır)
        b.EnsureComponent<Image>(root, image =>
        {
            image.sprite = null;
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
        });
        Button button = b.EnsureComponent<Button>(root, btn => btn.transition = Selectable.Transition.None);

        GameObject face = b.Ensure(path, "Face");
        b.SetFixed(face, UITokens.Center, FaceSize, Vector2.zero);
        Image faceImage = b.EnsureComponent<Image>(face, image =>
        {
            image.sprite = open;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });

        GameObject ring = b.Ensure(path, "Ring");
        b.SetFixed(ring, UITokens.Center, RingSize, Vector2.zero);
        Image ringImage = b.EnsureComponent<Image>(ring, image =>
        {
            image.sprite = Load(RingPath);
            image.type = Image.Type.Sliced;
            image.fillCenter = false;
            image.pixelsPerUnitMultiplier = RingBorderScale;
            image.color = Color.white;
            image.raycastTarget = false;
        });

        GameObject lockIcon = b.Ensure(path, "LockIcon");
        b.SetFixed(lockIcon, UITokens.Center, LockSize, new Vector2(0f, LockY));
        Image lockImage = b.EnsureComponent<Image>(lockIcon, image =>
        {
            image.sprite = NexumIconBinder.SimgeEski("lock_icon");
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });

        GameObject number = b.Ensure(path, "Number");
        b.SetFixed(number, UITokens.Center, NumberSize, new Vector2(0f, NumberY));
        TextMeshProUGUI numberText = b.EnsureComponent<TextMeshProUGUI>(number, tmp =>
            ApplyText(tmp, theme.typography.subtitle, theme.palette.textPrimary, TextAlignmentOptions.Center));

        return new CalendarPanel.Cell
        {
            button = button,
            face = faceImage,
            ring = ringImage,
            lockIcon = lockImage,
            number = numberText,
        };
    }

    private static GameObject IconButton(UIBuilder b, string ad, Vector2 pos, string iconPath)
    {
        GameObject go = b.Ensure(PanelPath, ad);
        b.SetFixed(go, new Vector2(0.5f, 1f), IconSize, pos);
        b.EnsureComponent<Image>(go, image =>
        {
            image.sprite = Load(iconPath);
            image.type = Image.Type.Simple;
            image.color = NexumIconBinder.SimgeTinti;
            image.preserveAspect = true;
        });
        TouchArea(b, PanelPath + "/" + ad);
        b.EnsureComponent<Button>(go, button => button.transition = Selectable.Transition.ColorTint);
        return go;
    }

    private static GameObject Summary(UIBuilder b, NexumTheme theme, string ad, int sira,
                                      NexumTheme.TypeStyle stil, Color renk, float yukseklik)
    {
        // Satırlar üst üste dizilir; adım satır yüksekliği + 8
        float[] yuk = { 56f, 60f, 50f, 50f, 50f };
        float y = SummaryTop;
        for (int i = 0; i < sira; i++) y -= yuk[i] + 8f;
        y -= yukseklik * 0.5f;

        GameObject go = b.Ensure(PanelPath, ad);
        b.SetFixed(go, new Vector2(0.5f, 1f), new Vector2(920f, yukseklik), new Vector2(0f, y));
        b.EnsureComponent<TextMeshProUGUI>(go, tmp => ApplyText(tmp, stil, renk, TextAlignmentOptions.Center));
        return go;
    }

    /// <summary>
    /// Grafik BÜYÜTÜLMEZ; altına saydam 144'lük dokunma alanı konur
    /// (<c>MyLabBuilder</c> geri tuşuyla birebir aynı ölçü).
    /// </summary>
    private static void TouchArea(UIBuilder b, string ownerPath)
    {
        GameObject touch = b.Ensure(ownerPath, "TouchArea");
        b.SetFixed(touch, UITokens.Center, new Vector2(UITokens.TouchMin, UITokens.TouchMin), Vector2.zero);
        b.EnsureComponent<Image>(touch, image =>
        {
            image.sprite = null;
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
        });
        if (touch != null && touch.transform.GetSiblingIndex() != 0) touch.transform.SetSiblingIndex(0);
    }

    // ------------------------------------------------------------- yardımcı

    private static void ApplyText(TextMeshProUGUI tmp, NexumTheme.TypeStyle style, Color color,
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

    private static void EnsureLocalizedKey(UIBuilder b, GameObject go, string key)
    {
        if (go == null) return;
        b.EnsureComponent<LocalizedText>(go, loc => loc.key = key);
    }

    private static TextMeshProUGUI Tmp(GameObject go)
    {
        return go != null ? go.GetComponent<TextMeshProUGUI>() : null;
    }

    private static Sprite Load(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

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
        if (button == null || target == null) return;

        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == target &&
                button.onClick.GetPersistentMethodName(i) == action.Method.Name) return;
        }
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }
}
