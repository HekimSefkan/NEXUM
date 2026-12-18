using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 3.6 — TEK GERİ DÜĞMESİ STANDARDI, çalışma zamanında ve dört canvas boyutunda.
//
// Cihaz bulgusu: "yuvarlak düğmenin yarısı ekranın dışında". Kök neden, panel köküne takılı
// AspectRatioFitter'ın (Envelope) paneli ekrandan GENİŞ yapmasıydı (1080×2300'de yarısı, 1440×1920'de
// hiç görünmüyordu). Statik kapı (NexumUiGate) kayıtlı değerlere bakar; bu test ARF ve LayoutGroup'un
// ÇALIŞMA ZAMANI etkisini de ölçer: her StandardBackButton, her canvas boyutunda, panelinin sol üst
// köşesinde AYNI yerde (sol 50 / üst 40, 120 birim) ve tamamen ekranın içinde durmalı.
//
// Sahnede StandardBackButton ARAR (elle liste yok): yeni bir panel eklenirse kendiliğinden kapsanır.
public class BackButtonStandardTests : NexumTestBase
{
    private const float Eps = 1.0f;

    private static readonly string[] Scenes = { "MainMenu", "Game" };

    private static List<Transform> Ancestors(Transform t)
    {
        var list = new List<Transform>();
        for (Transform p = t.parent; p != null; p = p.parent) list.Add(p);
        return list;
    }

    [UnityTest]
    public IEnumerator HerGeriDugmesi_DortCanvasBoyutunda_AyniYerdeVeEkranIcinde()
    {
        var sorunlar = new List<string>();
        int olculen = 0;

        foreach (string sahne in Scenes)
        {
            SaveService.Data.playerName = "Test Kimyager";   // kayıt ekranı geri düğmeleri engellemesin
            SceneManager.LoadScene(sahne);
            yield return null;
            yield return new WaitForSeconds(0.5f);

            RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
            Assert.IsNotNull(safeRoot, sahne + ": SafeAreaRoot yok");

            var dugmeler = Object.FindObjectsOfType<MonoBehaviour>(true)
                .Where(m => m != null && m.GetType().Name == "StandardBackButton")
                .Select(m => (RectTransform)m.transform).ToList();
            Assert.Greater(dugmeler.Count, 0, sahne + ": hiç StandardBackButton yok");

            foreach (Vector2 boyut in LayoutCheck.CanvasSizes)
            {
                LayoutCheck.SetCanvasSize(safeRoot, boyut);

                foreach (RectTransform back in dugmeler)
                {
                    // Paneli ve atalarını geçici aç (çalışma zamanında bu panel açılınca olacak olanı ölç)
                    var acilan = new List<GameObject>();
                    foreach (Transform a in Ancestors(back).Concat(new[] { back.transform }))
                    {
                        if (a == safeRoot.parent || a.parent == null) continue;
                        if (!a.gameObject.activeSelf) { a.gameObject.SetActive(true); acilan.Add(a.gameObject); }
                    }
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    yield return null;

                    string ad = $"{sahne}:{Path(back)} @{boyut.x:0}x{boyut.y:0}";
                    Vector4 r = LayoutCheck.LocalRect(safeRoot, back);
                    float sol = r.x - (-boyut.x * 0.5f);
                    float ust = boyut.y * 0.5f - r.w;
                    float w = r.z - r.x, h = r.w - r.y;
                    olculen++;

                    if (Mathf.Abs(w - PanelStandardBackSize) > Eps || Mathf.Abs(h - PanelStandardBackSize) > Eps)
                        sorunlar.Add($"{ad}: boyut {w:0.#}×{h:0.#} (beklenen {PanelStandardBackSize})");
                    if (Mathf.Abs(sol - 50f) > Eps || Mathf.Abs(ust - 40f) > Eps)
                        sorunlar.Add($"{ad}: konum sol {sol:0.#} / üst {ust:0.#} (beklenen 50 / 40)");

                    // ekranın tamamen içinde (grafik + dokunma alanı)
                    Vector4 bounds = new Vector4(-boyut.x * 0.5f, -boyut.y * 0.5f, boyut.x * 0.5f, boyut.y * 0.5f);
                    float tasma = LayoutCheck.Overflow(r, bounds);
                    if (tasma > Eps) sorunlar.Add($"{ad}: ekran dışına {tasma:0.#} birim taşıyor");

                    Transform touch = back.Find("TouchArea");
                    if (touch != null)
                    {
                        Vector4 tr = LayoutCheck.LocalRect(safeRoot, (RectTransform)touch);
                        float tt = LayoutCheck.Overflow(tr, bounds);
                        // dokunma alanı (144) 120'lik simgeden 12 birim büyük: sol/üst kenardan 38/28 içeride kalır
                        if (tt > Eps) sorunlar.Add($"{ad}: dokunma alanı ekran dışına {tt:0.#} taşıyor");
                        if (Mathf.Abs((tr.z - tr.x) - 144f) > Eps) sorunlar.Add($"{ad}: dokunma alanı genişliği {(tr.z - tr.x):0.#} (beklenen 144)");
                    }
                    else sorunlar.Add($"{ad}: TouchArea yok");

                    // paneli (ebeveyn) ekranı AŞMAMALI — ARF'in kök nedeni
                    RectTransform panel = back.parent as RectTransform;
                    if (panel != null && panel != safeRoot)
                    {
                        Vector4 pr = LayoutCheck.LocalRect(safeRoot, panel);
                        float pt = LayoutCheck.Overflow(pr, bounds);
                        if (pt > Eps) sorunlar.Add($"{ad}: panel '{panel.name}' ekranı {pt:0.#} birim aşıyor");
                    }

                    foreach (GameObject g in acilan) g.SetActive(false);
                }
            }
        }

        Assert.Greater(olculen, 0, "hiçbir geri düğmesi ölçülmedi");
        Debug.Log($"NEXUM_BACK_STANDARD: ölçüm {olculen}, sorun {sorunlar.Count}");
        foreach (string s in sorunlar) Debug.Log("NEXUM_BACK_STANDARD_SORUN: " + s);
        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar.Take(12)));
    }

    // Test derlemesi PanelStandard'a doğrudan erişemez (Assembly-CSharp'ı referans almaz); değer burada
    // sabit DEĞİL, canlı StandardBackButton'ın kendi MatchesStandard'ı da çağrılır.
    private const float PanelStandardBackSize = 120f;

    [UnityTest]
    public IEnumerator StandardBackButton_KendiGeometriKontroluGeciyor()
    {
        SaveService.Data.playerName = "Test Kimyager";
        var sorunlar = new List<string>();
        foreach (string sahne in Scenes)
        {
            SceneManager.LoadScene(sahne);
            yield return null;
            yield return new WaitForSeconds(0.3f);

            foreach (MonoBehaviour m in Object.FindObjectsOfType<MonoBehaviour>(true)
                         .Where(x => x != null && x.GetType().Name == "StandardBackButton"))
            {
                object[] args = { null };
                bool ok = (bool)m.GetType().GetMethod("MatchesStandard").Invoke(m, args);
                if (!ok) sorunlar.Add($"{sahne}:{Path((RectTransform)m.transform)}: {args[0]}");
            }
        }
        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar));
    }

    private static string Path(Transform t)
    {
        var parts = new List<string>();
        for (; t != null; t = t.parent) parts.Add(t.name);
        parts.Reverse();
        return string.Join("/", parts);
    }
}
