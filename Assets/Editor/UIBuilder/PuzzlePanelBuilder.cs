using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// IZGARASIZ BULMACA PANELİ (Faz 3 / 3.2) — YALNIZCA MainMenu sahnesi.
///
/// <b>Panel erişimi kararı (CLAUDE.md):</b> Formül bilmecesi ve Kazayı bul
/// ızgara kullanmaz, oyun sahnesiyle işleri yok; panel yalnızca MainMenu'ye
/// kurulur ve bugün yalnızca geliştirici panelinden açılır (hub kartı 3.3).
/// Kurucu sahneleri parametre olarak alır (<see cref="Scenes"/>); oyun
/// içinden giriş eklenirse listeye Game eklenir.
///
/// Canvas'ın DOĞRUDAN ve SON çocuğu (perde güvenli alanın dışında, her şeyin
/// üstünde). Perde sabit alfalı düz; tek hareket kartın bir seferlik ölçek
/// tween'i (RankUpPanel dili). İki kart: ana kart (başlık, ipucu, 5 seçenek
/// yuvası, geri bildirim, KAPAT) ve doğru cevapta açılan sonuç kartı.
///
/// Yuva sayısı ölçümden: 730 günde en uzun kaza kaydı 5 satır, en uzun formül
/// ipucu 3 atom (<c>NexumDaily.Report</c>).
///
/// Menüden: NEXUM → Bulmaca Panelini Kur
/// Batch:   -executeMethod PuzzlePanelBuilder.Run
/// </summary>
public static class PuzzlePanelBuilder
{
    private const string Tag = "NEXUM_PUZZLEPANEL";

    /// <summary>Panelin kurulduğu sahneler. Yeni bir erişim yolu eklenirse buraya.</summary>
    public static readonly string[] Scenes = { "Assets/Scenes/MainMenu.unity" };

    private const string ParentPath = "Canvas";
    private const string PanelName = "PuzzlePanel";
    private const string PanelPath = ParentPath + "/" + PanelName;
    private const string CardPath = PanelPath + "/Card";
    private const string ResultPath = PanelPath + "/Result";
    private const string ResultCardPath = ResultPath + "/Card";

    private const string CardFramePath = "Assets/Art/UI/panel_lg_normal.png";
    private const string OptionFramePath = "Assets/Art/UI/quiz_option_normal.png";

    private static readonly Vector2 CardSize = new Vector2(920f, 1500f);
    private static readonly Vector2 OptionSize = new Vector2(840f, 120f);
    private static readonly Vector2 ButtonSize = new Vector2(420f, 120f);

    // Ana kart bantları (kart merkezine göre, yarı yükseklik 750):
    //   başlık 695..605 · numara 607..563 · soru 545..415 · ipucu 390..310
    //   seçenekler 290..170 / 140..20 / -10..-130 / -160..-280 / -310..-430
    //   geri bildirim -435..-555 · KAPAT -580..-700
    private const float TitleY = 650f;
    private const float NumberY = 585f;
    private const float PromptY = 480f;
    private const float ClueY = 350f;
    private const float FirstOptionY = 230f;
    private const float OptionPitch = 150f;
    private const float FeedbackY = -495f;
    private const float CloseY = -640f;

    // Sonuç kartı (yarı yükseklik 350)
    // 3.4: ödül bloğu (140 birim, üç satır) deneme sayısı ile cevap arasına girdi;
    // kart 700 -> 860, üstteki parçalar +80, alttakiler -80 kaydı.
    // 860 -> 1040 (3.5): PAYLAŞ düğmesi için bir satır; kart simetrik büyüdü, satırlar +90 yukarı.
    private static readonly Vector2 ResultCardSize = new Vector2(760f, 1140f);
    private static readonly Vector2 RewardSize = new Vector2(680f, 140f);
    // 1040 -> 1140 (3.6): "Kopyalandı" yazısı KARTIN İÇİNDE, düğmelerin altında kendi yuvasında. Eskiden kartın
    // hemen altında (-570) yüzüyordu: kart perdesiz alanda hub'ın ikon şeridinin (Nasıl Oynanır) üstüne biniyordu.
    // Kart simetrik büyüdü, satırlar +50 yukarı kaydı.
    private const float RTitleY = 475f;
    private const float RTypeY = 390f;
    private const float RAttemptLabelY = 330f;
    private const float RAttemptValueY = 260f;
    private const float RRewardY = 132f;
    private const float RAnswerY = -25f;
    private const float RShareY = -185f;
    private const float RButtonY = -345f;
    private const float RToastY = -462f;     // kartın İÇİ: kapat düğmesinin altı (-405) ile iç kenar (-518) arası

    private const float ScrimAlpha = 0.72f;

    [MenuItem("NEXUM/Bulmaca Panelini Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    private static void Build(bool dryRun)
    {
        foreach (string scene in Scenes) BuildScene(scene, dryRun);
    }

    private static void BuildScene(string scene, bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("PuzzlePanel", scene, dryRun);
        NexumTheme theme = UITokens.Theme;

        GameObject panel = b.Ensure(ParentPath, PanelName);
        if (panel == null) { b.End(); return; }

        b.SetStretch(panel, UITokens.Zero, UITokens.One);
        b.EnsureComponent<Image>(panel, image => Perde(image, theme));

        // ------------------------------------------------------------ ana kart
        GameObject card = b.Ensure(PanelPath, "Card");
        b.SetFixed(card, UITokens.Center, CardSize, Vector2.zero);
        b.EnsureComponent<Image>(card, image => Cerceve(image, CardFramePath));

        GameObject title = Metin(b, CardPath, "TitleText", new Vector2(840f, 90f), TitleY,
                                 theme.typography.title, theme.palette.primaryBright);
        // Kartın zemini textSecondary için fazla AÇIK (ContrastTests 3,87:1 ölçtü): beyaz.
        GameObject number = Metin(b, CardPath, "NumberText", new Vector2(840f, 44f), NumberY,
                                  theme.typography.label, theme.palette.textPrimary);
        GameObject prompt = Metin(b, CardPath, "PromptText", new Vector2(840f, 130f), PromptY,
                                  theme.typography.body, theme.palette.textPrimary);
        GameObject clue = Metin(b, CardPath, "ClueText", new Vector2(840f, 80f), ClueY,
                                theme.typography.subtitle, theme.palette.warning);

        List<Button> optionButtons = new List<Button>();
        List<TextMeshProUGUI> optionLabels = new List<TextMeshProUGUI>();
        List<GameObject> optionObjects = new List<GameObject>();
        for (int i = 0; i < PuzzlePanel.OptionSlots; i++)
        {
            string ad = "Option" + (i + 1);
            GameObject opt = b.Ensure(CardPath, ad);
            b.SetFixed(opt, UITokens.Center, OptionSize, new Vector2(0f, FirstOptionY - i * OptionPitch));
            b.EnsureComponent<Image>(opt, image =>
            {
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(OptionFramePath);
                image.type = Image.Type.Sliced;
                image.fillCenter = true;
                image.color = Color.white;
                image.raycastTarget = true;
            });
            Button btn = b.EnsureComponent<Button>(opt, button => button.transition = Selectable.Transition.ColorTint);

            GameObject label = b.Ensure(CardPath + "/" + ad, "Label");
            b.SetFixed(label, UITokens.Center, new Vector2(OptionSize.x - 60f, 100f), Vector2.zero);   // 80'de denklem satırı %89 doldurdu (PuzzleFitTests)
            b.EnsureComponent<TextMeshProUGUI>(label, tmp => Yazi(tmp, theme.typography.body,
                                                                  theme.palette.textPrimary, true));
            TouchArea(b, CardPath + "/" + ad, OptionSize);

            optionButtons.Add(btn);
            optionLabels.Add(label != null ? label.GetComponent<TextMeshProUGUI>() : null);
            optionObjects.Add(opt);
        }

        GameObject feedback = Metin(b, CardPath, "FeedbackText", new Vector2(840f, 120f), FeedbackY,
                                    theme.typography.body, theme.palette.warning);
        GameObject close = Buton(b, theme, CardPath, "CloseButton", new Vector2(0f, CloseY),
                                 CodeStrings.PuzzleClose, MenuRoleBuilder.SecondaryPath);

        // ------------------------------------------------------------ sonuç kartı
        GameObject result = b.Ensure(PanelPath, "Result");
        b.SetStretch(result, UITokens.Zero, UITokens.One);
        // Kap yalnızca bir kapsayıcı: perde panelin kendisinde (ikinci perde alfayı
        // iki katına çıkarırdı). Çizim ve raycast bileşeni TAŞIMAZ.
        b.RemoveComponent<Image>(result);

        GameObject rCard = b.Ensure(ResultPath, "Card");
        b.SetFixed(rCard, UITokens.Center, ResultCardSize, Vector2.zero);
        b.EnsureComponent<Image>(rCard, image => Cerceve(image, CardFramePath));

        GameObject rTitle = Metin(b, ResultCardPath, "TitleText", new Vector2(680f, 90f), RTitleY,
                                  theme.typography.title, theme.palette.primaryBright);
        GameObject rType = Metin(b, ResultCardPath, "TypeText", new Vector2(680f, 64f), RTypeY,
                                 theme.typography.subtitle, theme.palette.textPrimary);
        GameObject rAttemptLabel = Metin(b, ResultCardPath, "AttemptsLabel", new Vector2(680f, 44f), RAttemptLabelY,
                                         theme.typography.label, theme.palette.textPrimary);
        b.EnsureComponent<LocalizedText>(rAttemptLabel, loc => loc.key = CodeStrings.PuzzleAttemptsLabel);
        GameObject rAttempts = Metin(b, ResultCardPath, "AttemptsText", new Vector2(680f, 92f), RAttemptValueY,
                                     theme.typography.value, theme.palette.warning);
        GameObject rReward = Metin(b, ResultCardPath, "RewardText", RewardSize, RRewardY,
                                   theme.typography.label, theme.palette.success);
        GameObject rAnswer = Metin(b, ResultCardPath, "AnswerText", new Vector2(680f, 150f), RAnswerY,
                                   theme.typography.label, theme.palette.textPrimary);
        GameObject rShare = Buton(b, theme, ResultCardPath, "ShareButton", new Vector2(0f, RShareY),
                                  CodeStrings.ResultShare, MenuRoleBuilder.SecondaryPath);
        GameObject rToast = Metin(b, ResultPath, "ShareToast", new Vector2(680f, 60f), RToastY,
                                  theme.typography.label, theme.palette.textPrimary);
        GameObject rClose = Buton(b, theme, ResultCardPath, "CloseButton", new Vector2(0f, RButtonY),
                                  CodeStrings.PuzzleClose, MenuRoleBuilder.PrimaryPath);

        // ------------------------------------------------------------ denetleyici
        PuzzlePanel ctl = b.EnsureComponent<PuzzlePanel>(panel, c =>
        {
            c.card = card;
            c.titleText = Tmp(title);
            c.numberText = Tmp(number);
            c.promptText = Tmp(prompt);
            c.clueText = Tmp(clue);
            c.optionButtons = optionButtons.ToArray();
            c.optionLabels = optionLabels.ToArray();
            c.feedbackText = Tmp(feedback);
            c.resultRoot = result;
            c.resultCard = rCard;
            c.resultTitleText = Tmp(rTitle);
            c.resultTypeText = Tmp(rType);
            c.resultAttemptsText = Tmp(rAttempts);
            c.resultAnswerText = Tmp(rAnswer);
            c.resultRewardText = Tmp(rReward);
            c.resultShareButton = rShare;
            c.resultShareToast = Tmp(rToast);
            c.appearDuration = theme.motion.durationMedium;
        });

        if (!dryRun && ctl != null)
        {
            for (int i = 0; i < optionButtons.Count; i++) WireInt(optionButtons[i], ctl, i);
            if (close != null) WireClose(close.GetComponent<Button>(), ctl);
            if (rClose != null) WireClose(rClose.GetComponent<Button>(), ctl);
            if (rShare != null) WireShare(rShare.GetComponent<Button>(), ctl);

            // KAPALI başlar: yalnızca PuzzlePanel.Open açar.
            if (result != null && result.activeSelf) result.SetActive(false);
            if (panel.activeSelf) panel.SetActive(false);
        }

        Debug.Log($"{Tag}: {System.IO.Path.GetFileNameWithoutExtension(scene)} -> kart " +
                  $"{CardSize.x:F0}x{CardSize.y:F0}, {PuzzlePanel.OptionSlots} yuva, perde alfa {ScrimAlpha:F2}");
        b.End();
    }

    // --------------------------------------------------------------- parçalar

    private static void Perde(Image image, NexumTheme theme)
    {
        image.sprite = null;
        image.type = Image.Type.Simple;
        Color perde = theme.palette.scrim;
        perde.a = ScrimAlpha;
        image.color = perde;
        image.raycastTarget = true;
    }

    private static void Cerceve(Image image, string path)
    {
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        image.type = Image.Type.Sliced;
        image.fillCenter = true;
        image.color = Color.white;
        image.raycastTarget = false;
    }

    private static GameObject Metin(UIBuilder b, string parent, string ad, Vector2 boyut, float y,
                                    NexumTheme.TypeStyle stil, Color renk)
    {
        GameObject go = b.Ensure(parent, ad);
        b.SetFixed(go, UITokens.Center, boyut, new Vector2(0f, y));
        b.EnsureComponent<TextMeshProUGUI>(go, tmp => Yazi(tmp, stil, renk, false));
        return go;
    }

    private static void Yazi(TextMeshProUGUI tmp, NexumTheme.TypeStyle stil, Color renk, bool sembol)
    {
        tmp.font = stil.font;
        tmp.fontSize = stil.size;
        tmp.enableAutoSizing = false;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = renk;
        tmp.raycastTarget = false;
        tmp.spriteAsset = Resources.Load<TMP_SpriteAsset>(ReactionText.SpriteAssetResource);
    }

    private static GameObject Buton(UIBuilder b, NexumTheme theme, string parent, string ad, Vector2 pos,
                                    string locKey, string framePath)
    {
        GameObject btn = b.Ensure(parent, ad);
        b.SetFixed(btn, UITokens.Center, ButtonSize, pos);
        b.EnsureComponent<Image>(btn, image =>
        {
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(framePath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = true;
        });
        b.EnsureComponent<Button>(btn, button => button.transition = Selectable.Transition.ColorTint);

        GameObject label = b.Ensure(parent + "/" + ad, "Label");
        b.SetFixed(label, UITokens.Center, new Vector2(ButtonSize.x - 40f, 72f), Vector2.zero);
        b.EnsureComponent<TextMeshProUGUI>(label, tmp => Yazi(tmp, theme.typography.label,
                                                              theme.palette.textPrimary, false));
        b.EnsureComponent<LocalizedText>(label, loc => loc.key = locKey);

        TouchArea(b, parent + "/" + ad, ButtonSize);
        return btn;
    }

    /// <summary>
    /// Grafik BÜYÜTÜLMEZ; altına saydam dokunma alanı konur. Ölçü
    /// NexumTouchTargets'ın üreteceğiyle birebir aynı (yalnız eksik eksen).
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

    private static TextMeshProUGUI Tmp(GameObject go)
    {
        return go != null ? go.GetComponent<TextMeshProUGUI>() : null;
    }

    private static void WireInt(Button button, PuzzlePanel target, int index)
    {
        if (button == null) return;
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == target &&
                button.onClick.GetPersistentMethodName(i) == "Choose") return;
        }
        UnityEditor.Events.UnityEventTools.AddIntPersistentListener(
            button.onClick, new UnityEngine.Events.UnityAction<int>(target.Choose), index);
        EditorUtility.SetDirty(button);
    }

    private static void WireShare(Button button, PuzzlePanel target)
    {
        if (button == null) return;
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == target &&
                button.onClick.GetPersistentMethodName(i) == "Share") return;
        }
        UnityEditor.Events.UnityEventTools.AddPersistentListener(
            button.onClick, new UnityEngine.Events.UnityAction(target.Share));
        EditorUtility.SetDirty(button);
    }

    private static void WireClose(Button button, PuzzlePanel target)
    {
        if (button == null) return;
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == target &&
                button.onClick.GetPersistentMethodName(i) == "ClosePressed") return;
        }
        UnityEditor.Events.UnityEventTools.AddPersistentListener(
            button.onClick, new UnityEngine.Events.UnityAction(target.ClosePressed));
        EditorUtility.SetDirty(button);
    }
}
