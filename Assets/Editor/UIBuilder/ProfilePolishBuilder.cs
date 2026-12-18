using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Profil paneli cihaz bulguları (3.6) — <c>ProfileBuilder</c>'ın yönetmediği
/// üç parça. Üçü de elle kurulmuş objelerdir ve bu kurucu onları AÇIKÇA devralır.
///
/// 1) <b>"Ekle" düğmesi</b> (e-posta ekleme): 86,9×30 birimlik, açık gri
///    (#DADADA), sprite'sız varsayılan dikdörtgendi. Panelin ikincil düğme dili
///    (btn_secondary kit çerçevesi, palet metin rolü) ve okunur boyut
///    (150×64; altında 144'lük TouchArea) verildi.
/// 2) <b>Yatay kaydırma çubuğu</b>: profil yalnızca DİKEY kayar ama yatay
///    <c>Scrollbar</c> paneli alt kenarda 20 birimlik açık renk şeritle kesiyor ve
///    görünüm alanını küçültüyordu. ScrollRect.horizontal kapandı, çubuk kaldırıldı.
/// 3) <b>Alt boşluk</b>: içerik kaydırma sonunda görünüm alanının dibine
///    DAYANIYORDU; son bölümün alt çerçevesi kesik görünüyordu. İçeriğin altına
///    tema boşluğu (<c>spacing.xl</c>) eklendi.
///
/// Menüden: NEXUM → Profil Cilasını Kur
/// Batch:   -executeMethod ProfilePolishBuilder.Run
/// </summary>
public static class ProfilePolishBuilder
{
    private const string Scene = "Assets/Scenes/MainMenu.unity";
    private const string PanelPath = "Canvas/SafeAreaRoot/ProfilePanel";
    private const string ScrollPath = PanelPath + "/Scroll View";
    private const string ContentPath = ScrollPath + "/Viewport/Content";
    private const string EmailTextPath = ContentPath + "/HeroCard/ProfileEmailText";
    private const string AddPath = EmailTextPath + "/AddEmailButton";
    private const string ButtonFramePath = "Assets/Art/UI/btn_secondary_normal.png";

    private static readonly Vector2 AddSize = new Vector2(150f, 64f);
    private const float AddX = 250f;     // e-posta metninin merkezine göre

    [MenuItem("NEXUM/Profil Cilasını Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    public static void Build(bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("ProfilePolish", Scene, dryRun);
        NexumTheme theme = UITokens.Theme;

        // --- 1) Ekle düğmesi
        GameObject add = b.Ensure(EmailTextPath, "AddEmailButton", adopt: true);
        b.SetFixed(add, UITokens.Center, AddSize, new Vector2(AddX, 0f));
        b.EnsureComponent<Image>(add, image =>
        {
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ButtonFramePath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = true;
        });
        b.EnsureComponent<Button>(add, bt => bt.transition = Selectable.Transition.ColorTint);

        GameObject touch = b.Ensure(AddPath, "TouchArea", adopt: true);
        b.SetFixed(touch, UITokens.Center, new Vector2(AddSize.x, UITokens.TouchMin), Vector2.zero);

        GameObject label = b.Ensure(AddPath, "Text (TMP)", adopt: true);
        b.SetStretch(label, UITokens.Zero, UITokens.One);
        b.EnsureComponent<TextMeshProUGUI>(label, tmp =>
        {
            tmp.font = theme.typography.label.font;
            tmp.fontSize = theme.typography.label.size;
            tmp.enableAutoSizing = false;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = theme.palette.textPrimary;
        });

        // --- 2) yatay kaydırma çubuğu
        // Çubuk varsa devralınıp kaldırılır; yoksa (sonraki koşular) HİÇBİR ŞEY
        // yaratılmaz — Ensure kaldırılmış objeyi yeniden kurardı.
        GameObject scroll = b.Ensure(PanelPath, "Scroll View", adopt: true);
        if (scroll != null)
        {
            b.EnsureComponent<ScrollRect>(scroll, sr =>
            {
                sr.horizontal = false;
                sr.horizontalScrollbar = null;
            });
        }
        if (b.FindObject(ScrollPath + "/Scrollbar Horizontal") != null)
        {
            b.Ensure(ScrollPath, "Scrollbar Horizontal", adopt: true);
            b.Remove(ScrollPath, "Scrollbar Horizontal");
        }

        // Yatay çubuk yokken görünüm alanı ve dikey çubuk TAM yüksekliği kullanır
        // (çalışma zamanında ScrollRect böyle sürüyor; sahnedeki kayıtlı değer de aynı olsun).
        GameObject viewport = b.Ensure(ScrollPath, "Viewport", adopt: true);
        b.SetRect(viewport, UITokens.Zero, UITokens.One, new Vector2(0f, 1f),
                  Vector2.zero, new Vector2(-17f, 0f));
        GameObject vbar = b.Ensure(ScrollPath, "Scrollbar Vertical", adopt: true);
        b.SetRect(vbar, new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 1f),
                  new Vector2(-20f, 0f), Vector2.zero);

        // --- 3) içeriğin alt boşluğu
        GameObject content = b.Ensure(ScrollPath + "/Viewport", "Content", adopt: true);
        if (content != null)
        {
            b.EnsureComponent<VerticalLayoutGroup>(content, g =>
            {
                RectOffset p = g.padding;
                g.padding = new RectOffset(p.left, p.right, p.top, Mathf.RoundToInt(theme.spacing.xl));
            });
        }

        b.End();
    }
}
