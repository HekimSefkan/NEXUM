using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// TEK geri düğmesi bileşeni (3.6). Tam ekran ve alt sayfa panellerinin sol üst
/// köşesindeki ok düğmesi bu bileşeni taşır; boyutu, konumu, simgesi ve dokunma
/// alanı <see cref="PanelStandard"/>'dan gelir ve <c>BackButtonBuilder.Ensure</c>
/// ile yazılır. <c>NexumValidation</c> geri simgesi taşıyan her düğmenin bu
/// bileşeni taşımasını ve değerlerin standartla aynı olmasını ister.
///
/// Bileşenin kendisi davranış taşımaz: tıklama, sahnedeki <c>Button.onClick</c>
/// bağıyla (MainMenuManager.GoBack / BackToMainMenu) çalışır. Bileşen, düğmenin
/// STANDARDA BAĞLI olduğunu işaretler ve çalışma zamanında geometri kontrolü sunar.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class StandardBackButton : MonoBehaviour
{
    /// <summary>Geometri standartla uyuşuyor mu? (kayıtlı değerler, referans birimi)</summary>
    public bool MatchesStandard(out string reason)
    {
        RectTransform rt = transform as RectTransform;
        if (rt == null) { reason = "RectTransform yok"; return false; }

        if (rt.anchorMin != PanelStandard.BackAnchor || rt.anchorMax != PanelStandard.BackAnchor)
        {
            reason = $"anchor {rt.anchorMin}-{rt.anchorMax} (beklenen {PanelStandard.BackAnchor})";
            return false;
        }

        if (Vector2.Distance(rt.sizeDelta, Vector2.one * PanelStandard.BackSize) > 0.01f)
        {
            reason = $"boyut {rt.sizeDelta} (beklenen {PanelStandard.BackSize}×{PanelStandard.BackSize})";
            return false;
        }

        if (Vector2.Distance(rt.pivot, new Vector2(0.5f, 0.5f)) > 0.001f)
        {
            reason = $"pivot {rt.pivot} (beklenen 0.5,0.5)";
            return false;
        }

        if (Vector2.Distance(rt.anchoredPosition, PanelStandard.BackCenter) > 0.01f)
        {
            reason = $"konum {rt.anchoredPosition} (beklenen {PanelStandard.BackCenter})";
            return false;
        }

        Transform touch = transform.Find("TouchArea");
        RectTransform tr = touch as RectTransform;
        if (tr == null || Vector2.Distance(tr.sizeDelta, Vector2.one * PanelStandard.BackTouch) > 0.01f)
        {
            reason = "TouchArea yok ya da 144×144 değil";
            return false;
        }

        reason = null;
        return true;
    }
}
