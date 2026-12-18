using UnityEditor;
using UnityEngine;

/// <summary>
/// Asistan (ipucu) bandını SafeArea içine taşır (3.6, Game sahnesi).
///
/// <c>AssistantPanel</c> 1080×350'lik bir alt banttı ve <c>Canvas</c>'ın doğrudan
/// çocuğuydu: SafeArea'nın DIŞINDA. Kapat düğmesi ekranın altından 67–127 birim
/// yukarıda (tipik hareket çubuğu bandının içinde), ipucu metninin kutusu alt kenara
/// dayalıydı. Yeni UI kapısı (<c>NexumUiGate</c>) "SafeArea dışında ve çentik/hareket
/// çubuğu bandına giren etkileşimli obje"yi FAIL sayar.
///
/// Çözüm yapıyı değiştirir, ölçüyü DEĞİL: panel <c>SafeAreaRoot</c>'un çocuğu olur;
/// anchor (0.5, 0), boyut 1080×350 ve konum aynen kalır. Alt güvenli alan payı olmayan
/// cihazlarda görüntü birebir aynıdır; payı olan cihazlarda panel payın üstünde durur.
///
/// Menüden: NEXUM → Asistan Bandını SafeArea'ya Taşı
/// Batch:   -executeMethod AssistantPanelBuilder.Run
/// </summary>
public static class AssistantPanelBuilder
{
    private const string Scene = "Assets/Scenes/Game.unity";
    private const string SafeRoot = "Canvas/SafeAreaRoot";
    private const string OldParent = "Canvas";
    private const string PanelName = "AssistantPanel";

    [MenuItem("NEXUM/Asistan Bandını SafeArea'ya Taşı")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    public static void Build(bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("AssistantPanel", Scene, dryRun);

        GameObject root = b.FindObject(SafeRoot);
        GameObject old = b.FindObject(OldParent + "/" + PanelName);
        if (old != null && root != null)
        {
            b.Ensure(OldParent, PanelName, adopt: true);     // kayda al (elle yapılmış obje, bilerek devralınır)
            b.Reparent(old, root);
        }

        GameObject panel = b.Ensure(SafeRoot, PanelName, adopt: true);
        // Zemin: palet "scrim" rolü (eski literal #000000 yerine), alfa 200/255 aynen
        b.EnsureComponent<UnityEngine.UI.Image>(panel, image =>
        {
            Color scrim = UITokens.Theme.palette.scrim;
            scrim.a = 200f / 255f;
            image.color = scrim;
        });
        if (panel != null && !dryRun && panel.transform.GetSiblingIndex() != panel.transform.parent.childCount - 1)
            panel.transform.SetAsLastSibling();               // HUD'un üstünde

        b.End();
    }
}
