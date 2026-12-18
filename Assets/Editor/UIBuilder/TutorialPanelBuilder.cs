using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Deney Föyü (öğretici) paneli kurucusu (3.6). Yalnızca <c>Game</c> sahnesi.
///
/// Cihaz bulguları (render: <c>docs/device-shots/tutarlilik/once/foy-1-*.png</c>):
/// <list type="bullet">
/// <item>içerik metninde <c>\n\n</c> HARFİ HARFİNE görünüyordu (veri düzeltmesi
///   <c>NexumFoyData</c>; kapı <c>NexumValidation</c>),</item>
/// <item>ikinci paragraf iki büyük görselin ALTINDA kalıyordu: metin kutusu 400
///   birim, 40 punto metin ~560 istiyor ve görseller metnin ortasına oturuyordu,</item>
/// <item>kart açık gri (#DCDCE6) DÜZ dikdörtgendi: palet dışı, kit çerçevesi yok,</item>
/// <item>"DENEYİ BAŞLAT" 300 birimlik düğmede iki satıra bölünüyordu.</item>
/// </list>
///
/// ÇÖZÜM: üstten alta TEK İMLEÇLE dizilen bantlar (başlık → metin → görseller →
/// düğme). Bantların yüksekliği elle yazılmaz, bölümden bölüme değişmeyen sabit
/// bütçedir ve ölçümle (<c>TutorialFitTests</c>) doğrulanır: yedi föyün de metni
/// metin bandının %85'ini geçmez; görseller metin bandının ALTINDA, çakışmaz.
/// Kart kit çerçevesi (<c>panel_lg_normal</c>, 9-dilim), renkler palet rollerinden,
/// düğme <c>btn_primary_normal</c>.
///
/// Menüden: NEXUM → Deney Föyü Panelini Kur
/// Batch:   -executeMethod TutorialPanelBuilder.Run
/// </summary>
public static class TutorialPanelBuilder
{
    private const string Tag = "NEXUM_FOY";
    public static readonly string[] Scenes = { "Assets/Scenes/Game.unity" };

    private const string PanelPath = "Canvas/TutorialPanel";
    private const string FramePath = PanelPath + "/ReportFrame";
    private const string FrameSpritePath = "Assets/Art/UI/panel_lg_normal.png";
    private const string ButtonSpritePath = "Assets/Art/UI/btn_primary_normal.png";

    // --- ölçüler (kartın İÇ bantları, 1080 tabanı) ---
    public const float CardWidth = 900f;
    private const float TitleH = 130f;
    public const float BodyH = 480f;
    public const float ImageSize = 300f;
    private const float Gap = 16f;
    private const float ButtonGap = 24f;
    private static readonly Vector2 ButtonSize = new Vector2(520f, 120f);

    /// <summary>Scrim alfası: eski değer #000000C8 = 200/255.</summary>
    private const float ScrimAlpha = 200f / 255f;

    [MenuItem("NEXUM/Deney Föyü Panelini Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    public static void Build(bool dryRun)
    {
        foreach (string scene in Scenes) BuildScene(scene, dryRun);
    }

    private static void BuildScene(string scene, bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("TutorialPanel", scene, dryRun);
        NexumTheme theme = UITokens.Theme;

        GameObject panel = b.Ensure("Canvas", "TutorialPanel", adopt: true);
        if (panel == null) { b.End(); return; }

        // Kurucu paneli kuruluştan ÖNCE kapatır (açık panelde layout kurucunun rect'lerini ezer)
        if (!dryRun && panel.activeSelf) panel.SetActive(false);

        Color scrim = theme.palette.scrim;
        b.EnsureComponent<Image>(panel, image =>
        {
            image.sprite = null;
            image.color = new Color(scrim.r, scrim.g, scrim.b, ScrimAlpha);
            image.raycastTarget = true;
        });

        Sprite frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FrameSpritePath);
        float inset = UITokens.PanelFrameInset(frameSprite) + UITokens.PanelPadding;
        float innerW = CardWidth - 2f * inset;
        float imageRow = ImageSize;
        float cardH = inset + TitleH + Gap + BodyH + Gap + imageRow + ButtonGap + ButtonSize.y + inset;

        GameObject frame = b.Ensure(PanelPath, "ReportFrame", adopt: true);
        b.SetFixed(frame, UITokens.Center, new Vector2(CardWidth, cardH), Vector2.zero);
        b.EnsureComponent<Image>(frame, image =>
        {
            image.sprite = frameSprite;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = true;
        });

        Vector2 top = new Vector2(0.5f, 1f);
        float y = -inset;

        GameObject title = b.Ensure(FramePath, "TutorialTitleText", adopt: true);
        b.SetFixed(title, top, new Vector2(innerW, TitleH), new Vector2(0f, y - TitleH * 0.5f));
        b.EnsureComponent<TextMeshProUGUI>(title, tmp => ApplyText(tmp, theme.typography.subtitle,
            theme.palette.primaryBright, TextAlignmentOptions.Center));
        y -= TitleH + Gap;

        GameObject body = b.Ensure(FramePath, "TutorialContentText", adopt: true);
        b.SetFixed(body, top, new Vector2(innerW, BodyH), new Vector2(0f, y - BodyH * 0.5f));
        b.EnsureComponent<TextMeshProUGUI>(body, tmp => ApplyText(tmp, theme.typography.label,
            theme.palette.textPrimary, TextAlignmentOptions.TopLeft));
        y -= BodyH + Gap;

        float imageX = (ImageSize + 40f) * 0.5f;
        PlaceImage(b, "TutorialLargeImage1", top, new Vector2(-imageX, y - ImageSize * 0.5f));
        PlaceImage(b, "TutorialLargeImage2", top, new Vector2(imageX, y - ImageSize * 0.5f));

        GameObject button = b.Ensure(FramePath, "StartExperimentButton", adopt: true);
        b.SetFixed(button, new Vector2(0.5f, 0f), ButtonSize, new Vector2(0f, inset + ButtonSize.y * 0.5f));
        b.EnsureComponent<Image>(button, image =>
        {
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ButtonSpritePath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = true;
        });
        b.EnsureComponent<Button>(button, bt => bt.transition = Selectable.Transition.ColorTint);

        GameObject touch = b.Ensure(FramePath + "/StartExperimentButton", "TouchArea", adopt: true);
        b.SetFixed(touch, UITokens.Center, new Vector2(ButtonSize.x, UITokens.TouchMin), Vector2.zero);

        GameObject label = b.Ensure(FramePath + "/StartExperimentButton", "Text (TMP)", adopt: true);
        b.SetFixed(label, UITokens.Center, new Vector2(ButtonSize.x - 40f, 72f), Vector2.zero);
        b.EnsureComponent<TextMeshProUGUI>(label, tmp =>
        {
            ApplyText(tmp, theme.typography.label, theme.palette.textPrimary, TextAlignmentOptions.Center);
            tmp.enableWordWrapping = false;     // tek satır: "DENEYİ BAŞLAT" bölünmez
        });

        b.End();
        Debug.Log($"{Tag}: kart {CardWidth}x{cardH} (iç genişlik {innerW}, çerçeve payı {inset})");
    }

    private static void PlaceImage(UIBuilder b, string name, Vector2 anchor, Vector2 pos)
    {
        GameObject go = b.Ensure(FramePath, name, adopt: true);
        b.SetFixed(go, anchor, new Vector2(ImageSize, ImageSize), pos);
        b.EnsureComponent<Image>(go, image =>
        {
            image.color = Color.white;          // sahnedeki gri tint (#DCDCE6) kaldırıldı
            image.preserveAspect = true;
            image.raycastTarget = false;
        });
    }

    private static void ApplyText(TextMeshProUGUI tmp, NexumTheme.TypeStyle style, Color color,
                                  TextAlignmentOptions align)
    {
        tmp.font = style.font;
        tmp.fontSize = style.size;
        tmp.enableAutoSizing = false;
        tmp.enableWordWrapping = true;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.alignment = align;
        tmp.color = color;
        tmp.richText = true;
    }
}
