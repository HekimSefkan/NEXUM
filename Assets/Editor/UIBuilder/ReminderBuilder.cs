using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// GÜNLÜK HATIRLATMA ekranları (Faz 3 / 3.5) — yalnızca MainMenu sahnesi.
///
/// İki parça kurar:
///  1. <c>Canvas/SafeAreaRoot/ReminderPanel</c> — aç/kapa anahtarı, saat seçimi
///     (‹ 20:00 ›), "günde en fazla bir bildirim" notu ve izin reddedildi
///     ipucu. Ayarlar'daki "HATIRLATMA ›" satırından açılır.
///  2. <c>Canvas/ReminderPrompt</c> — ikinci oturumda bir kez çıkan izin
///     gerekçe kartı (İZİN VER / ŞİMDİ DEĞİL). Canvas'ın doğrudan çocuğu:
///     perde güvenli alanın dışına da taşar (rütbe paneliyle aynı kural).
///
/// <b>Panel erişimi kararı (CLAUDE.md):</b> hatırlatma ayarı yalnızca MainMenu'de.
/// Oyun içinden açma yolu YOK ve "paneli aç" eylemi sahne yüklemesi değil
/// (<c>MainMenuManager.OpenReminder</c>). Oyun içinden de açılacak olursa
/// <see cref="Scenes"/> parametresine Game eklenir. Gerekçe kartı da yalnızca
/// ana menüde çıkar: oyunun ortasında izin sormak akışı keser.
///
/// Dokunma hedefleri: grafik BÜYÜTÜLMEZ; altına saydam <c>TouchArea</c> konur
/// (ölçü <c>NexumTouchTargets</c>'ın üreteceğiyle birebir aynı). Hiçbir iki
/// TouchArea kesişmez: satır hatvesi 168, alan yüksekliği 144.
///
/// Menüden: NEXUM → Hatırlatma Ekranlarını Kur
/// Batch:   -executeMethod ReminderBuilder.Run   (rapor için -dryRun)
/// </summary>
public static class ReminderBuilder
{
    private const string Tag = "NEXUM_REMINDERBUILD";

    /// <summary>Ekranların kurulduğu sahneler. Yeni bir erişim yolu eklenirse buraya.</summary>
    public static readonly string[] Scenes = { "Assets/Scenes/MainMenu.unity" };

    private const string ParentPath = "Canvas/SafeAreaRoot";
    private const string PanelName = "ReminderPanel";
    private const string PanelPath = ParentPath + "/" + PanelName;
    private const string CardPath = PanelPath + "/Card";

    private const string PromptParent = "Canvas";
    private const string PromptName = "ReminderPrompt";
    private const string PromptPath = PromptParent + "/" + PromptName;
    private const string PromptCardPath = PromptPath + "/Card";
    private const string RankUpName = "RankUpPanel";

    private const string CardFramePath = "Assets/Art/UI/panel_lg_normal.png";
    private const string ToggleOnPath = "Assets/Art/UI/toggle_on_normal.png";
    private const string ToggleOffPath = "Assets/Art/UI/toggle_off_normal.png";
    private const string BackIconPath = "Assets/Art/Icons/UI/icon_back_normal.png";
    private const string ForwardIconPath = "Assets/Art/Icons/UI/icon_forward_normal.png";

    private static readonly Vector2 UstOrta = new Vector2(0.5f, 1f);
    private static readonly Vector2 IconSize = new Vector2(120f, 120f);
    private static readonly Vector2 ToggleSize = new Vector2(130f, 60f);

    // ---- ayar kartı (birim)
    private const float BackY = -100f;
    private const float TitleY = -100f;
    private const float CardTop = 260f;           // panel üstünden
    private const float CardWidth = 900f;
    private const float RowW = 604f;              // Ayarlar'daki anahtar satırıyla aynı
    private const float RowH = 144f;              // dokunma hedefi = satırın kendisi
    private const float RowGap = 24f;
    private const float NoteH = 130f;
    private const float HintH = 100f;
    private const float TimeTextW = 160f;

    // ---- gerekçe kartı
    private const float PromptWidth = 900f;
    private const float PromptTitleH = 130f;
    private const float PromptBodyH = 230f;
    private static readonly Vector2 PromptButtonSize = new Vector2(340f, 150f);

    [MenuItem("NEXUM/Hatırlatma Ekranlarını Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    public static void RunDryRun() { Build(true); }

    private static void Build(bool dryRun)
    {
        foreach (string scene in Scenes) BuildScene(scene, dryRun);
    }

    private static void BuildScene(string scene, bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("Reminder", scene, dryRun);
        NexumTheme theme = UITokens.Theme;

        ReminderPanel panelCtl = KurPanel(b, theme, dryRun);
        ReminderPrompt promptCtl = KurKart(b, theme, dryRun);

        Debug.Log($"{Tag}: {System.IO.Path.GetFileNameWithoutExtension(scene)} -> " +
                  $"ayar kartı {CardWidth:F0} geniş, satır {RowH:F0}, gerekçe kartı {PromptWidth:F0} geniş " +
                  $"(panel {(panelCtl != null ? "var" : "yok")}, kart {(promptCtl != null ? "var" : "yok")})");
        b.End();
    }

    // ------------------------------------------------------------ ayar paneli

    private static ReminderPanel KurPanel(UIBuilder b, NexumTheme theme, bool dryRun)
    {
        GameObject panel = b.Ensure(ParentPath, PanelName);
        if (panel == null) return null;
        b.SetStretch(panel, UITokens.Zero, UITokens.One);

        // Kurulmaya BAŞLAMADAN kapatılır (açık panelde ARF/LayoutGroup rect'leri ezer).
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
        b.SetFixed(title, UstOrta, new Vector2(640f, 90f), new Vector2(0f, TitleY));
        b.EnsureComponent<TextMeshProUGUI>(title, tmp => ApplyText(tmp, theme.typography.title,
            theme.palette.primaryBright, TextAlignmentOptions.Center, false));
        Localized(b, title, CodeStrings.ReminderPanelTitle);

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
        TouchArea(b, PanelPath + "/BackButton", IconSize);
        b.EnsureComponent<Button>(back, button => button.transition = Selectable.Transition.ColorTint);

        // --- kart: yükseklik elle yazılmaz, içerik imleçle dizilir
        Sprite cerceve = LoadSprite(CardFramePath);
        float pay = UITokens.PanelFrameInset(cerceve) + UITokens.PanelPadding;
        float ic = CardWidth - 2f * pay;

        GameObject card = b.Ensure(PanelPath, "Card");
        float imlec = pay;

        // anahtar satırı
        float toggleCy = imlec + RowH * 0.5f;
        GameObject toggleLabel = Satir(b, theme, "ToggleLabel", 380f, toggleCy, -RowW * 0.5f + 190f + 10f,
                                       theme.typography.body, theme.palette.textPrimary, TextAlignmentOptions.Left);
        Localized(b, toggleLabel, CodeStrings.ReminderToggleLabel);

        GameObject toggle = b.Ensure(CardPath, "ToggleButton");
        b.SetFixed(toggle, UstOrta, ToggleSize, new Vector2(RowW * 0.5f - 65f - 10f, -toggleCy));
        Image toggleImage = b.EnsureComponent<Image>(toggle, image =>
        {
            image.sprite = LoadSprite(ToggleOffPath);
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;
        });
        TouchArea(b, CardPath + "/ToggleButton", ToggleSize);
        Button toggleButton = b.EnsureComponent<Button>(toggle,
            button => button.transition = Selectable.Transition.ColorTint);
        imlec += RowH + RowGap;

        // saat satırı: etiket solda, ‹ 20:00 › sağda
        float timeCy = imlec + RowH * 0.5f;
        GameObject timeLabel = Satir(b, theme, "TimeLabel", 190f, timeCy, -RowW * 0.5f + 95f + 10f,
                                     theme.typography.body, theme.palette.textPrimary, TextAlignmentOptions.Left);
        Localized(b, timeLabel, CodeStrings.ReminderTimeLabel);

        float rightX = RowW * 0.5f - IconSize.x * 0.5f;                       // › merkezi
        float timeX = rightX - IconSize.x * 0.5f - TimeTextW * 0.5f;          // saat metni merkezi
        float leftX = timeX - TimeTextW * 0.5f - IconSize.x * 0.5f;           // ‹ merkezi

        GameObject earlier = IconButton(b, "EarlierButton", new Vector2(leftX, -timeCy), BackIconPath);
        GameObject later = IconButton(b, "LaterButton", new Vector2(rightX, -timeCy), ForwardIconPath);
        GameObject timeText = Satir(b, theme, "TimeText", TimeTextW, timeCy, timeX,
                                    theme.typography.subtitle, theme.palette.textPrimary, TextAlignmentOptions.Center);
        imlec += RowH + RowGap;

        // not + izin ipucu (tam genişlik, kırmalı)
        GameObject note = Not(b, theme, "NoteText", ic, NoteH, ref imlec,
                              theme.palette.textSecondary);
        Localized(b, note, CodeStrings.ReminderNote);
        GameObject hint = Not(b, theme, "HintText", ic, HintH, ref imlec, theme.palette.warning);
        imlec += pay;

        b.SetFixed(card, UstOrta, new Vector2(CardWidth, imlec), new Vector2(0f, -CardTop - imlec * 0.5f));
        b.EnsureComponent<Image>(card, image =>
        {
            image.sprite = cerceve;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = false;
        });
        // Kart çocukları çerçevenin ÜSTÜNDE çizilsin diye çerçeve ilk çocuk olmaz;
        // çocuklar kartın kendisinin altında olduğundan sıra sorunu yok.

        ReminderPanel ctl = b.EnsureComponent<ReminderPanel>(panel, c =>
        {
            c.toggleButton = toggleButton;
            c.toggleImage = toggleImage;
            c.toggleOnSprite = LoadSprite(ToggleOnPath);
            c.toggleOffSprite = LoadSprite(ToggleOffPath);
            c.earlierButton = earlier != null ? earlier.GetComponent<Button>() : null;
            c.laterButton = later != null ? later.GetComponent<Button>() : null;
            c.timeText = Tmp(timeText);
            c.hintText = Tmp(hint);
        });

        if (!dryRun && ctl != null)
        {
            MainMenuManager menu = Object.FindObjectOfType<MainMenuManager>(true);

            b.Apply(back, back.GetComponent<Button>(), btn =>
            {
                if (menu != null) Wire(btn, menu, menu.GoBack);
            });
            b.Apply(toggle, toggleButton, btn => Wire(btn, ctl, ctl.Toggle));
            if (earlier != null) b.Apply(earlier, earlier.GetComponent<Button>(), btn => Wire(btn, ctl, ctl.Earlier));
            if (later != null) b.Apply(later, later.GetComponent<Button>(), btn => Wire(btn, ctl, ctl.Later));

            BaglaPanel(menu, "reminderPanel", panel);
        }
        return ctl;
    }

    // ------------------------------------------------------- gerekçe kartı

    private static ReminderPrompt KurKart(UIBuilder b, NexumTheme theme, bool dryRun)
    {
        GameObject root = b.Ensure(PromptParent, PromptName);
        if (root == null) return null;

        b.SetStretch(root, UITokens.Zero, UITokens.One);
        if (!dryRun && root.activeSelf) root.SetActive(false);

        b.EnsureComponent<Image>(root, image =>
        {
            // Perde: sabit alfalı düz katman (kutlama ve onay kartlarıyla aynı kural).
            // Raycast AÇIK: kart açıkken arkadaki menüye dokunulmamalı.
            image.sprite = null;
            image.color = new Color(theme.palette.scrim.r, theme.palette.scrim.g,
                                    theme.palette.scrim.b, 0.78f);
            image.raycastTarget = true;
        });

        Sprite cerceve = LoadSprite(CardFramePath);
        float pay = UITokens.PanelFrameInset(cerceve) + UITokens.PanelPadding;
        float ic = PromptWidth - 2f * pay;

        GameObject card = b.Ensure(PromptPath, "Card");
        float imlec = pay;

        GameObject title = KartMetni(b, theme, "TitleText", ic, PromptTitleH, ref imlec,
                                     theme.typography.subtitle, theme.palette.textPrimary);
        Localized(b, title, CodeStrings.ReminderPromptTitle);
        imlec += theme.spacing.sm;

        GameObject body = KartMetni(b, theme, "BodyText", ic, PromptBodyH, ref imlec,
                                    theme.typography.label, theme.palette.textSecondary);
        Localized(b, body, CodeStrings.ReminderPromptBody);
        imlec += theme.spacing.md;

        float toplam = PromptButtonSize.x * 2f + theme.spacing.md;
        float butonY = -(imlec + PromptButtonSize.y * 0.5f);

        GameObject allow = KartButonu(b, theme, "AllowButton",
            new Vector2(-toplam * 0.5f + PromptButtonSize.x * 0.5f, butonY),
            CodeStrings.ReminderPromptAllow, MenuRoleBuilder.PrimaryPath);
        GameObject later = KartButonu(b, theme, "LaterButton",
            new Vector2(toplam * 0.5f - PromptButtonSize.x * 0.5f, butonY),
            CodeStrings.ReminderPromptLater, MenuRoleBuilder.SecondaryPath);
        imlec += PromptButtonSize.y + pay;

        b.SetFixed(card, UITokens.Center, new Vector2(PromptWidth, imlec), Vector2.zero);
        b.EnsureComponent<Image>(card, image =>
        {
            image.sprite = cerceve;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = true;
        });

        ReminderPrompt ctl = b.EnsureComponent<ReminderPrompt>(root, c =>
        {
            c.card = card;
            c.titleText = Tmp(title);
            c.bodyText = Tmp(body);
            c.appearDuration = theme.motion.durationMedium;
        });

        if (!dryRun && ctl != null)
        {
            if (allow != null) Wire(allow.GetComponent<Button>(), ctl, ctl.Allow);
            if (later != null) Wire(later.GetComponent<Button>(), ctl, ctl.Later);

            // Kart rütbe kutlamasının hemen ALTINDA: ikisi birlikte açılmaz
            // (ShowReminderPromptWhenIdle rütbe panelini bekler) ama kutlama
            // her zaman üstte kalır.
            GameObject rank = b.FindObject(PromptParent + "/" + RankUpName);
            Transform t = root.transform;
            if (rank != null)
            {
                int hedef = rank.transform.GetSiblingIndex();
                if (t.GetSiblingIndex() > hedef) t.SetSiblingIndex(hedef);
                else if (t.GetSiblingIndex() != hedef - 1) t.SetSiblingIndex(Mathf.Max(0, hedef - 1));
            }
            else if (t.GetSiblingIndex() != t.parent.childCount - 1)
            {
                t.SetAsLastSibling();
            }
        }
        return ctl;
    }

    // --------------------------------------------------------------- parçalar

    /// <summary>Kartın içinde, üstten <paramref name="cy"/> birim aşağıda, yatayda <paramref name="x"/>.</summary>
    private static GameObject Satir(UIBuilder b, NexumTheme theme, string ad, float genislik, float cy, float x,
                                    NexumTheme.TypeStyle stil, Color renk, TextAlignmentOptions hiza)
    {
        GameObject go = b.Ensure(CardPath, ad);
        b.SetFixed(go, UstOrta, new Vector2(genislik, 70f), new Vector2(x, -cy));
        b.EnsureComponent<TextMeshProUGUI>(go, tmp => ApplyText(tmp, stil, renk, hiza, false));
        return go;
    }

    private static GameObject Not(UIBuilder b, NexumTheme theme, string ad, float genislik, float yukseklik,
                                  ref float imlec, Color renk)
    {
        GameObject go = b.Ensure(CardPath, ad);
        b.SetFixed(go, UstOrta, new Vector2(genislik, yukseklik), new Vector2(0f, -(imlec + yukseklik * 0.5f)));
        b.EnsureComponent<TextMeshProUGUI>(go, tmp => ApplyText(tmp, theme.typography.label, renk,
            TextAlignmentOptions.Center, true));
        imlec += yukseklik;
        return go;
    }

    private static GameObject KartMetni(UIBuilder b, NexumTheme theme, string ad, float genislik, float yukseklik,
                                        ref float imlec, NexumTheme.TypeStyle stil, Color renk)
    {
        GameObject go = b.Ensure(PromptCardPath, ad);
        b.SetFixed(go, UstOrta, new Vector2(genislik, yukseklik), new Vector2(0f, -(imlec + yukseklik * 0.5f)));
        b.EnsureComponent<TextMeshProUGUI>(go, tmp => ApplyText(tmp, stil, renk, TextAlignmentOptions.Center, true));
        imlec += yukseklik;
        return go;
    }

    private static GameObject KartButonu(UIBuilder b, NexumTheme theme, string ad, Vector2 pos,
                                         string locKey, string framePath)
    {
        GameObject btn = b.Ensure(PromptCardPath, ad);
        b.SetFixed(btn, UstOrta, PromptButtonSize, pos);
        b.EnsureComponent<Image>(btn, image =>
        {
            image.sprite = LoadSprite(framePath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = true;
        });
        b.EnsureComponent<Button>(btn, button => button.transition = Selectable.Transition.ColorTint);

        GameObject label = b.Ensure(PromptCardPath + "/" + ad, "Label");
        b.SetFixed(label, UITokens.Center, new Vector2(PromptButtonSize.x - 48f, 70f), Vector2.zero);
        b.EnsureComponent<TextMeshProUGUI>(label, tmp => ApplyText(tmp, theme.typography.label,
            theme.palette.textPrimary, TextAlignmentOptions.Center, false));
        Localized(b, label, locKey);
        return btn;
    }

    private static GameObject IconButton(UIBuilder b, string ad, Vector2 pos, string iconPath)
    {
        GameObject go = b.Ensure(CardPath, ad);
        b.SetFixed(go, UstOrta, IconSize, pos);
        b.EnsureComponent<Image>(go, image =>
        {
            image.sprite = LoadSprite(iconPath);
            image.type = Image.Type.Simple;
            image.color = NexumIconBinder.SimgeTinti;
            image.preserveAspect = true;
        });
        TouchArea(b, CardPath + "/" + ad, IconSize);
        b.EnsureComponent<Button>(go, button => button.transition = Selectable.Transition.ColorTint);
        return go;
    }

    /// <summary>
    /// Grafik BÜYÜTÜLMEZ; altına saydam dokunma alanı konur. Ölçü
    /// <c>NexumTouchTargets</c>'ın üreteceğiyle birebir aynı (yalnız eksik eksen).
    /// </summary>
    private static void TouchArea(UIBuilder b, string ownerPath, Vector2 size)
    {
        GameObject touch = b.Ensure(ownerPath, "TouchArea");
        b.SetFixed(touch, UITokens.Center,
                   new Vector2(Mathf.Max(size.x, UITokens.TouchMin), Mathf.Max(size.y, UITokens.TouchMin)),
                   Vector2.zero);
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
                                  TextAlignmentOptions align, bool wrap)
    {
        tmp.font = style.font;
        tmp.fontSize = style.size;
        tmp.enableAutoSizing = false;
        tmp.enableWordWrapping = wrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.spriteAsset = Resources.Load<TMP_SpriteAsset>(ReactionText.SpriteAssetResource);
    }

    private static void Localized(UIBuilder b, GameObject go, string key)
    {
        if (go == null) return;
        b.EnsureComponent<LocalizedText>(go, loc => loc.key = key);
    }

    private static TextMeshProUGUI Tmp(GameObject go)
    {
        return go != null ? go.GetComponent<TextMeshProUGUI>() : null;
    }

    private static Sprite LoadSprite(string path)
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
