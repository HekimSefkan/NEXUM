using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BULMACA MODU ARAYÜZÜ (Faz 3 / 3.2) — YALNIZCA Game sahnesi.
///
/// <b>Panel erişimi kararı (CLAUDE.md "Panel erişimi"):</b> ızgara
/// bulmacaları Game sahnesinde oynanır; üst bant ve sonuç kartı yalnızca
/// orada anlamlı ve oraya kurulur. Bulmaca modu başka sahnede yaşamaz
/// (<c>AppBootstrap</c> sahne yüklenince kapatır), yani MainMenu'ye
/// kurulacak bir karşılığı yok. Izgarasız türlerin paneli MainMenu'de
/// (<c>PuzzlePanelBuilder</c>).
///
/// İki parça:
///  1. <c>Canvas/SafeAreaRoot/PuzzleHud</c> — üst bant (tür, "No · tarih",
///     hamle sayacı) ve Eksik tarif satırı. ScoreButton'ın satırında durur
///     (skor bulmacada gösterilmediği için o satır boştur). Normal bölümde
///     KAPALI başlar ve hiçbir şey yapmaz.
///  2. <c>Canvas/PuzzleResultPanel</c> — çözüldü / başarısız sonuç kartı;
///     Canvas'ın SON çocuğu (her şeyin üstünde), perde sabit alfalı düz;
///     tek hareket kartın bir seferlik ölçek tween'i (RankUpPanel ile aynı
///     dil). Dokunma alanları burada kurulur (NexumTouchTargets'ın üreteceğiyle
///     birebir aynı ölçü: 144, merkez anchor, saydam raycast).
///
/// Menüden: NEXUM → Bulmaca Arayüzünü Kur
/// Batch:   -executeMethod PuzzleHudBuilder.Run
/// </summary>
public static class PuzzleHudBuilder
{
    private const string Tag = "NEXUM_PUZZLEHUD";
    private const string ScenePath = "Assets/Scenes/Game.unity";

    private const string HudParent = "Canvas/SafeAreaRoot";
    private const string HudName = "PuzzleHud";
    private const string HudPath = HudParent + "/" + HudName;
    private const string BarPath = HudPath + "/PuzzleBar";

    private const string ResultParent = "Canvas";
    private const string ResultName = "PuzzleResultPanel";
    private const string ResultPath = ResultParent + "/" + ResultName;
    private const string CardPath = ResultPath + "/Card";

    private const string CardFramePath = "Assets/Art/UI/panel_lg_normal.png";

    /// <summary>HUD'un ızgara anchor'ı (GridBoard ile aynı; CLAUDE.md "HUD kümesi").</summary>
    private static readonly Vector2 GridAnchor = new Vector2(0.5f, 0.41666666f);

    // Üst bant: ScoreButton'ın satırı (y=560, 100 yüksek) ile aynı bant.
    private static readonly Vector2 BarSize = new Vector2(1000f, 130f);
    private const float BarY = 545f;

    // Bant içi (bant merkezine göre). Sol blok -500..100, sağ blok 200..500.
    private static readonly Vector2 LeftSize = new Vector2(600f, 60f);
    private static readonly Vector2 LeftSubSize = new Vector2(600f, 44f);
    private static readonly Vector2 RightSize = new Vector2(300f, 44f);
    private static readonly Vector2 RightValueSize = new Vector2(300f, 60f);

    private static readonly Vector2 HiddenRecipeSize = new Vector2(960f, 100f);
    private const float HiddenRecipeY = -540f;

    // Sonuç kartı (kart yarı yüksekliği 430). 3.4: ödül bloğu (140 birim, üç satır)
    // hamle değeri ile butonlar arasına girdi; kart 760 -> 860, üstteki parçalar
    // +50, butonlar -50 kaydı.
    // 860 -> 1040 (3.5): PAYLAŞ düğmesi için bir satır eklendi; kart simetrik büyüdü ve
    // bütün satırlar +80 yukarı alındı (üst/alt iç pay korunur).
    // 1040 -> 1140 (3.6): "Kopyalandı" yazısı kartın İÇİNDE (ana menü sonuç kartıyla aynı yuva); satırlar +50 yukarı.
    private static readonly Vector2 CardSize = new Vector2(760f, 1140f);
    private static readonly Vector2 ButtonSize = new Vector2(420f, 120f);
    private static readonly Vector2 RewardSize = new Vector2(680f, 140f);
    private const float TitleY = 470f;
    private const float TypeY = 380f;
    private const float MovesLabelY = 305f;
    private const float MovesValueY = 245f;
    private const float RewardY = 115f;
    private const float ShareY = -30f;
    private const float RetryY = -190f;
    private const float MenuY = -350f;
    private const float ToastY = -462f;      // kartın İÇİ: ana menü kartıyla aynı yuva (3.6)

    private const float ScrimAlpha = 0.72f;

    /// <summary>Bulmaca modunda gizlenen normal HUD parçaları (ScoreButton satırı dahil).</summary>
    private static readonly string[] Gizlenen =
    {
        HudParent + "/ScoreButton",
        HudParent + "/UndoButton",
        HudParent + "/TipButton",
        HudParent + "/JokerButton",
        HudParent + "/PressureMeter",
    };

    [MenuItem("NEXUM/Bulmaca Arayüzünü Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    private static void Build(bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("PuzzleHud", ScenePath, dryRun);
        NexumTheme theme = UITokens.Theme;

        // ------------------------------------------------------------ üst bant
        GameObject hud = b.Ensure(HudParent, HudName);
        if (hud == null) { b.End(); return; }
        b.SetStretch(hud, UITokens.Zero, UITokens.One);

        GameObject bar = b.Ensure(HudPath, "PuzzleBar");
        b.SetFixed(bar, GridAnchor, BarSize, new Vector2(0f, BarY));

        GameObject type = Metin(b, BarPath, "TypeText", LeftSize, new Vector2(-200f, 32f),
                                theme.typography.subtitle, theme.palette.primaryBright, TextAlignmentOptions.Left);
        GameObject number = Metin(b, BarPath, "NumberText", LeftSubSize, new Vector2(-200f, -26f),
                                  theme.typography.label, theme.palette.textSecondary, TextAlignmentOptions.Left);
        GameObject movesLabel = Metin(b, BarPath, "MovesLabel", RightSize, new Vector2(350f, 32f),
                                      theme.typography.label, theme.palette.textSecondary, TextAlignmentOptions.Right);
        Localized(b, movesLabel, CodeStrings.PuzzleMovesLabel);
        GameObject moves = Metin(b, BarPath, "MovesText", RightValueSize, new Vector2(350f, -24f),
                                 theme.typography.subtitle, theme.palette.textPrimary, TextAlignmentOptions.Right);

        GameObject hidden = Metin(b, HudPath, "HiddenRecipeText", GridAnchor, HiddenRecipeSize,
                                  new Vector2(0f, HiddenRecipeY),
                                  theme.typography.body, theme.palette.textPrimary, TextAlignmentOptions.Center);

        // ------------------------------------------------------------ sonuç kartı
        GameObject panel = b.Ensure(ResultParent, ResultName);
        b.SetStretch(panel, UITokens.Zero, UITokens.One);
        b.EnsureComponent<Image>(panel, image =>
        {
            image.sprite = null;
            image.type = Image.Type.Simple;
            Color perde = theme.palette.scrim;
            perde.a = ScrimAlpha;
            image.color = perde;
            image.raycastTarget = true;     // perde altındaki oyunu yakalar
        });

        GameObject card = b.Ensure(ResultPath, "Card");
        b.SetFixed(card, UITokens.Center, CardSize, Vector2.zero);
        b.EnsureComponent<Image>(card, image =>
        {
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardFramePath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = false;
        });

        GameObject title = Metin(b, CardPath, "TitleText", new Vector2(680f, 90f), new Vector2(0f, TitleY),
                                 theme.typography.title, theme.palette.primaryBright, TextAlignmentOptions.Center);
        GameObject rType = Metin(b, CardPath, "TypeText", new Vector2(680f, 64f), new Vector2(0f, TypeY),
                                 theme.typography.subtitle, theme.palette.textPrimary, TextAlignmentOptions.Center);
        // Kartın zemini textSecondary için fazla AÇIK (ContrastTests 4,39:1 ölçtü, sınır 4,5): beyaz.
        GameObject rLabel = Metin(b, CardPath, "MovesLabel", new Vector2(680f, 44f), new Vector2(0f, MovesLabelY),
                                  theme.typography.label, theme.palette.textPrimary, TextAlignmentOptions.Center);
        Localized(b, rLabel, CodeStrings.PuzzleMovesLabel);
        GameObject rMoves = Metin(b, CardPath, "MovesText", new Vector2(680f, 92f), new Vector2(0f, MovesValueY),
                                  theme.typography.value, theme.palette.warning, TextAlignmentOptions.Center);

        GameObject rReward = Metin(b, CardPath, "RewardText", RewardSize, new Vector2(0f, RewardY),
                                   theme.typography.label, theme.palette.success, TextAlignmentOptions.Center);

        // PAYLAŞ yalnızca çözülünce görünür (PuzzleResultPanel.Show); toast kartın dışında.
        GameObject share = Buton(b, theme, "ShareButton", new Vector2(0f, ShareY),
                                 CodeStrings.ResultShare, MenuRoleBuilder.SecondaryPath);
        GameObject toast = Metin(b, ResultPath, "ShareToast", new Vector2(680f, 60f), new Vector2(0f, ToastY),
                                 theme.typography.label, theme.palette.textPrimary, TextAlignmentOptions.Center);
        GameObject retry = Buton(b, theme, "RetryButton", new Vector2(0f, RetryY),
                                 CodeStrings.PuzzleRetry, MenuRoleBuilder.PrimaryPath);
        GameObject menu = Buton(b, theme, "MenuButton", new Vector2(0f, MenuY),
                                CodeStrings.ResultMenu, MenuRoleBuilder.SecondaryPath);

        PuzzleResultPanel resultCtl = b.EnsureComponent<PuzzleResultPanel>(panel, rc =>
        {
            rc.card = card;
            rc.titleText = Tmp(title);
            rc.typeText = Tmp(rType);
            rc.movesText = Tmp(rMoves);
            rc.rewardText = Tmp(rReward);
            rc.shareButton = share;
            rc.shareToast = Tmp(toast);
            rc.appearDuration = theme.motion.durationMedium;
        });

        // ------------------------------------------------------------ denetleyici
        PuzzleHud hudCtl = b.EnsureComponent<PuzzleHud>(hud, h =>
        {
            h.bar = bar;
            h.typeText = Tmp(type);
            h.numberText = Tmp(number);
            h.movesText = Tmp(moves);
            h.hiddenRecipeText = Tmp(hidden);
            h.result = resultCtl;
            h.hiddenInPuzzle = Bul(b, Gizlenen);
            h.resultDelay = theme.motion.durationMedium;
        });

        if (!dryRun)
        {
            if (retry != null && resultCtl != null) Wire(retry.GetComponent<Button>(), resultCtl, resultCtl.Retry);
            if (menu != null && resultCtl != null) Wire(menu.GetComponent<Button>(), resultCtl, resultCtl.Exit);
            if (share != null && resultCtl != null) Wire(share.GetComponent<Button>(), resultCtl, resultCtl.Share);

            // Normalde HER ŞEY kapalı: bulmaca modu açılınca Start açar.
            if (bar != null && bar.activeSelf) bar.SetActive(false);
            if (hidden != null && hidden.activeSelf) hidden.SetActive(false);
            if (panel != null && panel.activeSelf) panel.SetActive(false);
        }

        Debug.Log($"{Tag}: üst bant {BarSize.x:F0}x{BarSize.y:F0} @ y={BarY:F0}, kart {CardSize.x:F0}x{CardSize.y:F0}, " +
                  $"perde alfa {ScrimAlpha:F2}, tween {theme.motion.durationMedium:F2}s (temadan)");
        b.End();
    }

    // --------------------------------------------------------------- parçalar

    private static GameObject Metin(UIBuilder b, string parent, string ad, Vector2 boyut, Vector2 pos,
                                    NexumTheme.TypeStyle stil, Color renk, TextAlignmentOptions hiza)
    {
        return Metin(b, parent, ad, UITokens.Center, boyut, pos, stil, renk, hiza);
    }

    private static GameObject Metin(UIBuilder b, string parent, string ad, Vector2 anchor, Vector2 boyut,
                                    Vector2 pos, NexumTheme.TypeStyle stil, Color renk, TextAlignmentOptions hiza)
    {
        GameObject go = b.Ensure(parent, ad);
        b.SetFixed(go, anchor, boyut, pos);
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
        return go;
    }

    private static GameObject Buton(UIBuilder b, NexumTheme theme, string ad, Vector2 pos,
                                    string locKey, string framePath)
    {
        GameObject btn = b.Ensure(CardPath, ad);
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

        GameObject label = b.Ensure(CardPath + "/" + ad, "Label");
        b.SetFixed(label, UITokens.Center, new Vector2(ButtonSize.x - 40f, 72f), Vector2.zero);
        b.EnsureComponent<TextMeshProUGUI>(label, tmp =>
        {
            tmp.font = theme.typography.label.font;
            tmp.fontSize = theme.typography.label.size;
            tmp.enableAutoSizing = false;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = theme.palette.textPrimary;
            tmp.raycastTarget = false;
        });
        Localized(b, label, locKey);

        // DOKUNMA ALANI: grafik 420x120 BÜYÜTÜLMEZ; altına saydam çocuk konur.
        // Ölçü NexumTouchTargets'ın üreteceğiyle birebir aynı (yalnız eksik eksen).
        GameObject touch = b.Ensure(CardPath + "/" + ad, "TouchArea");
        b.SetFixed(touch, UITokens.Center,
                   new Vector2(Mathf.Max(ButtonSize.x, UITokens.TouchMin), Mathf.Max(ButtonSize.y, UITokens.TouchMin)),
                   Vector2.zero);
        b.EnsureComponent<Image>(touch, image =>
        {
            image.sprite = null;
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
        });
        if (touch != null && touch.transform.GetSiblingIndex() != 0) touch.transform.SetSiblingIndex(0);
        return btn;
    }

    private static void Localized(UIBuilder b, GameObject go, string key)
    {
        if (go == null) return;
        b.EnsureComponent<LocalizedText>(go, loc => loc.key = key);
    }

    private static GameObject[] Bul(UIBuilder b, string[] yollar)
    {
        System.Collections.Generic.List<GameObject> sonuc = new System.Collections.Generic.List<GameObject>();
        foreach (string yol in yollar)
        {
            GameObject go = b.FindObject(yol);
            if (go != null) sonuc.Add(go);
            else b.Error("gizlenecek HUD parçası yok: " + yol);
        }
        return sonuc.ToArray();
    }

    private static TextMeshProUGUI Tmp(GameObject go)
    {
        return go != null ? go.GetComponent<TextMeshProUGUI>() : null;
    }

    private static void Wire(Button button, Object target, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        string method = action.Method.Name;
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == target &&
                button.onClick.GetPersistentMethodName(i) == method) return;
        }
        UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }
}
