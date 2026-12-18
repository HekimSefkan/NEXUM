using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Arka planı PANELİN KÖKÜNDEN çocuğuna taşır (3.6).
///
/// KÖK NEDEN (cihaz bulgusu: "yuvarlak düğmenin yarısı ekranın dışında"):
/// <c>HowToPlayPanel</c> ve <c>ProfilePanel</c> arka plan görselini kendi
/// <c>Image</c>'ında taşıyor ve KÖKÜNDE EnvelopeParent <c>AspectRatioFitter</c>
/// var. Envelope paneli ekranı KAPLAYACAK şekilde büyütür; ekran 9:16'dan
/// uzunsa (1080×2300) ya da geniş/kısaysa (1440×1920) panel ekrandan GENİŞ olur
/// ve soldan taşar. Panelin sol üstüne bağlı geri düğmesi de taşar
/// (1080×2300'de yarısı, 1440×1920'de hiç görünmez).
///
/// Doğru kalıp (Tarif Defteri, Laboratuvarım, Takvim, Hatırlatma'da zaten
/// var): panel kökü sabit stretch + sprite'sız, alfa 0 ve raycast açık;
/// arka plan <c>Backdrop</c> çocuğunda. Çocuğun ARF'si kendi rect'ini sürer,
/// kardeşlerinin anchor'ına dokunmaz.
///
/// Zemin görselinin ve işleme katmanının sahibi hâlâ
/// <see cref="BackgroundBuilder"/>: yeni <c>Backdrop</c> da arka plan sprite'ı
/// taşıdığı için onu kendisi bulur (ARF + BackgroundTreatment). Bu kurucu
/// yalnızca YAPIYI taşır.
///
/// Menüden: NEXUM → Panel Zeminlerini Çocuğa Taşı
/// Batch:   -executeMethod PanelBackdropBuilder.Run
/// </summary>
public static class PanelBackdropBuilder
{
    private const string MainMenuScene = "Assets/Scenes/MainMenu.unity";
    private const string Parent = "Canvas/SafeAreaRoot";

    private static readonly string[] Panels = { "HowToPlayPanel", "ProfilePanel" };

    [MenuItem("NEXUM/Panel Zeminlerini Çocuğa Taşı")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    public static void Build(bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("PanelBackdrop", MainMenuScene, dryRun);
        foreach (string name in Panels) Move(b, name, dryRun);
        b.End();
    }

    private static void Move(UIBuilder b, string name, bool dryRun)
    {
        string panelPath = Parent + "/" + name;
        GameObject panel = b.Ensure(Parent, name, adopt: true);
        if (panel == null) return;

        // Kök: stretch, ARF'siz
        b.SetStretch(panel, UITokens.Zero, UITokens.One);
        b.RemoveComponent<AspectRatioFitter>(panel);
        b.EnsureComponent<Image>(panel, image =>
        {
            image.sprite = null;
            image.color = new Color(1f, 1f, 1f, 0f);     // alfa tam 0 (Linear uzay kuralı)
            image.raycastTarget = true;                  // tıklama arkaya geçmesin
        });

        // Eski işleme katmanı (kökün çocuğu) yeni Backdrop'a BackgroundBuilder tarafından yeniden kurulur
        b.Remove(panelPath, "BackgroundTreatment");

        GameObject backdrop = b.Ensure(panelPath, "Backdrop");
        if (backdrop == null) return;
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
        if (!dryRun && backdrop.transform.GetSiblingIndex() != 0)
            backdrop.transform.SetSiblingIndex(0);        // içeriğin ALTINDA
    }
}
