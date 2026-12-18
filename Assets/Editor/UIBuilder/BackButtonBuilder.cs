using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// TEK geri düğmesi kurucusu (3.6).
///
/// Cihaz bulgusu: neredeyse her panelde geri düğmesinin boyutu ve konumu
/// farklıydı (150 birim sol-üst köşeden 14/18, 120 birim ÖLÇEKLİ (0.12,0.955)
/// anchor'ıyla, 120 birim 50/40, mentor kartında SAĞ üstte). Tek tek yamalamak
/// yerine hepsi <see cref="PanelStandard"/>'a bağlandı:
/// <list type="bullet">
/// <item>120×120 simge, panelin SOL ÜST köşesine 50/40 boşlukla (pivot ortada),</item>
/// <item>altında saydam 144×144 <c>TouchArea</c> (grafik büyütülmez),</item>
/// <item>kit simgesi (<c>NexumIconBinder.SimgeYuva("BackButton")</c>) ve tinti
///   (<c>NexumIconBinder.SimgeTinti</c>) — ikinci bir kaynak yok,</item>
/// <item><see cref="StandardBackButton"/> işareti: kapı bu bileşenden tanır.</item>
/// </list>
///
/// İKİ KULLANIM:
/// 1) <see cref="Ensure"/> — kendi panelini kuran kurucular (Calendar, Reminder,
///    MyLab, RecipeBook) çağırır; geri düğmesini artık kendileri YAZMAZ.
/// 2) <see cref="Build"/> — elle kurulmuş eski panellerin geri düğmeleri
///    <c>adopt</c> ile devralınır (tıklama bağı ve ses sahnede KALIR).
///
/// Menüden: NEXUM → Geri Düğmelerini Standarda Çek
/// Batch:   -executeMethod BackButtonBuilder.Run
/// </summary>
public static class BackButtonBuilder
{
    private const string MainMenuScene = "Assets/Scenes/MainMenu.unity";

    /// <summary>
    /// Bu kurucunun doğrudan yönettiği paneller (başka bir kurucunun sahibi
    /// olduğu paneller DEĞİL; onlar <see cref="Ensure"/>'ı kendileri çağırır).
    /// </summary>
    private static readonly string[] LegacyPanels =
    {
        "Canvas/SafeAreaRoot/LevelSelectionPanel",
        "Canvas/SafeAreaRoot/HowToPlayPanel",
        "Canvas/SafeAreaRoot/EncyclopediaPanel",
        "Canvas/SafeAreaRoot/SettingsPanel",
        "Canvas/SafeAreaRoot/ProfilePanel",
        "Canvas/SafeAreaRoot/RegistrationPanel/MentorDetailPanel",
    };

    [MenuItem("NEXUM/Geri Düğmelerini Standarda Çek")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    public static void Build(bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("BackButton", MainMenuScene, dryRun);
        foreach (string panel in LegacyPanels) Ensure(b, panel);
        b.End();
    }

    /// <summary>
    /// Panelin geri düğmesini standarda getirir (yoksa kurar). Düğme zaten
    /// varsa devralınır: <c>Button.onClick</c> ve içerik DEĞİŞMEZ.
    /// </summary>
    public static GameObject Ensure(UIBuilder b, string panelPath)
    {
        GameObject back = b.Ensure(panelPath, PanelStandard.BackName, adopt: true);
        if (back == null) return null;

        b.SetFixed(back, PanelStandard.BackAnchor,
                   new Vector2(PanelStandard.BackSize, PanelStandard.BackSize),
                   PanelStandard.BackCenter);

        b.EnsureComponent<Image>(back, image =>
        {
            image.sprite = NexumIconBinder.SimgeYuva("BackButton");
            image.type = Image.Type.Simple;
            image.color = NexumIconBinder.SimgeTinti;
            image.preserveAspect = true;
            image.raycastTarget = true;
        });

        // DOKUNMA ALANI: simge 120 birim ve GRAFİK BÜYÜTÜLMEZ; altına saydam
        // 144×144 bir TouchArea çocuğu konur (UITokens.TouchMin). Ölçüler
        // NexumTouchTargets'ın üreteceğiyle birebir aynı: araç koşarsa
        // "zaten yeterli" der, sahne ileri geri gitmez.
        GameObject touch = b.Ensure(panelPath + "/" + PanelStandard.BackName, "TouchArea", adopt: true);
        b.SetFixed(touch, UITokens.Center,
                   new Vector2(UITokens.TouchMin, UITokens.TouchMin), Vector2.zero);
        b.EnsureComponent<Image>(touch, image =>
        {
            image.sprite = null;
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
        });
        if (touch != null && touch.transform.GetSiblingIndex() != 0)
            touch.transform.SetSiblingIndex(0);       // grafiğin ALTINDA kalsın

        b.EnsureComponent<Button>(back, button => button.transition = Selectable.Transition.ColorTint);
        b.EnsureComponent<StandardBackButton>(back);
        return back;
    }
}
