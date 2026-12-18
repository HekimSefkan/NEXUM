using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// PROFİL PANELİNİN KAYDIRMASI (Faz 2 / 2.3).
///
/// 2.3 paneli 2976 birimden ~4100 birime çıkardı (rozet duvarı + mentor
/// bölümü). İki soru ölçülüyor:
///
///  1. <b>HER AÇILIŞTA EN ÜSTTEN BAŞLIYOR MU.</b> Yöntem ansiklopedininki:
///     <c>MainMenuManager.ResetScrollPositionsNextFrame</c> iki kare
///     boyunca <c>StopMovement()</c> + <c>anchoredPosition = (0,0)</c>
///     yazıyor. <c>normalizedPosition</c> KULLANILMIYOR (panel aktif
///     edildiği karede viewport/content sınırları güncel değil) ve
///     <c>ForceRebuildLayoutImmediate</c> YASAK (içeriği
///     <c>ContentSizeFitter</c> sürüyor). <c>PanelScrollTests</c> bunu
///     beş döngüde ölçüyor; buradaki ölçüm BÜYÜMÜŞ içerikle ve
///     kaydırıldıktan SONRA kapatılıp açılma durumuyla.
///
///  2. <b>HAVUZLAMA GEREKİYOR MU.</b> Cevap sayıyla verilir, tahminle
///     değil: panelin kaç çizilebilir elemanı (Graphic) ve kaç raycast
///     hedefi var. uGUI'nin maliyeti eleman sayısıyla artar; bugünkü
///     sayı bütçenin çok altındaysa havuzlama ÖLÜ KARMAŞIKLIK olur.
///     Bütçe aşılırsa bu test düşer ve havuzlama o turun işi olur.
/// </summary>
public class ProfileScrollTests : NexumTestBase
{
    private const string Tag = "NEXUM_PROFIL_KAYDIRMA";

    /// <summary>
    /// Çizilebilir eleman bütçesi. Ölçülen referans: ansiklopedi paneli
    /// (bugünün en kalabalık kaydırmalı paneli) — bütçe onun üstünde
    /// tutuldu ki profil "en kalabalık panel" olduğunda uyarsın.
    /// </summary>
    private const int GrafikButcesi = 220;

    /// <summary>Raycast hedefi bütçesi: her hedef dokunuşta taranıyor.</summary>
    private const int RaycastButcesi = 40;

    private string yedek;
    private MonoBehaviour menu;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.6f);

        menu = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "MainMenuManager");
        Assert.IsNotNull(menu, "MainMenuManager yok");

        // Canvas REFERANS boyutuna sabitlenir. Batch modda ekran boyutu
        // makineye göre değişiyor ve viewport içerikten uzun çıkabiliyor;
        // o zaman "kaydırma" ölçümü hiçbir şey ölçmez.
        LayoutCheck.SetCanvasSize(LayoutCheck.PrepareSafeRoot(), LayoutCheck.CanvasSizes[0]);
        yield return null;
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    /// <summary>
    /// Dibe kaydırıp kapatıp yeniden açınca içerik EN ÜSTTE. Panel
    /// kapalıyken kaydırma konumu sahnede kalıyor; sıfırlama olmasaydı
    /// oyuncu paneli rozet duvarının ortasından açardı.
    /// </summary>
    [UnityTest]
    public IEnumerator DibeKaydirilipKapatilinca_YenidenUsttenAciliyor()
    {
        ScrollRect scroll = null;
        List<string> satirlar = new List<string>();

        for (int tur = 1; tur <= 3; tur++)
        {
            Reflect.Call(menu, "OpenProfile");
            yield return new WaitForSeconds(0.9f);

            scroll = Scroll();
            float acilis = scroll.content.anchoredPosition.y;
            float yukseklik = scroll.content.rect.height;

            // Dibe kaydır
            scroll.StopMovement();
            scroll.content.anchoredPosition =
                new Vector2(scroll.content.anchoredPosition.x,
                            Mathf.Max(0f, yukseklik - scroll.viewport.rect.height));
            yield return null;

            float dip = scroll.content.anchoredPosition.y;

            satirlar.Add($"#{tur}: açılış y={acilis:F1}  dip y={dip:F1}  " +
                         $"içerik {yukseklik:F0}  viewport {scroll.viewport.rect.height:F0}");

            Assert.AreEqual(0f, acilis, 1f,
                $"{tur}. açılışta içerik en üstte değil (y={acilis:F1})");

            Reflect.Call(menu, "BackToMainMenu");
            yield return new WaitForSeconds(0.9f);
        }

        foreach (string s in satirlar) Debug.Log($"{Tag}_USTTEN: {s}");

        Assert.Greater(scroll.content.rect.height, scroll.viewport.rect.height,
            "içerik viewport'tan kısa: kaydırma ölçümü anlamsız");
    }

    /// <summary>
    /// HAVUZLAMA KARARI. Sayılar log'a yazılır; karar
    /// docs/DESIGN_TOKENS.md'de bu ölçüme dayanır.
    /// </summary>
    [UnityTest]
    public IEnumerator ElemanSayisi_HavuzlamaButcesininAltinda()
    {
        Reflect.Call(menu, "OpenProfile");
        yield return new WaitForSeconds(0.9f);

        ScrollRect scroll = Scroll();
        RectTransform content = scroll.content;

        Graphic[] hepsi = content.GetComponentsInChildren<Graphic>(true);
        Graphic[] etkin = hepsi.Where(g => g.isActiveAndEnabled).ToArray();
        Graphic[] raycast = etkin.Where(g => g.raycastTarget).ToArray();

        // Bölüm bölüm döküm: hangi bölüm kalabalık, sayıyla görülsün.
        foreach (Transform bolum in content)
        {
            Graphic[] b = bolum.GetComponentsInChildren<Graphic>(true);
            int aktif = b.Count(g => g.isActiveAndEnabled);
            Debug.Log($"{Tag}_BOLUM: {bolum.name,-16} " +
                      $"{(bolum.gameObject.activeSelf ? "açık " : "GİZLİ")} " +
                      $"grafik {aktif}/{b.Length}  yükseklik {((RectTransform)bolum).rect.height:F0}");
        }

        Debug.Log($"{Tag}_SAYIM: etkin grafik {etkin.Length} (toplam {hepsi.Length}), " +
                  $"raycast hedefi {raycast.Length}, içerik {content.rect.height:F0} birim");
        Debug.Log($"{Tag}_BUTCE: grafik {GrafikButcesi}, raycast {RaycastButcesi}");

        Assert.LessOrEqual(etkin.Length, GrafikButcesi,
            $"kaydırmalı içerik {etkin.Length} grafiğe çıktı: havuzlama gerekebilir");
        Assert.LessOrEqual(raycast.Length, RaycastButcesi,
            $"{raycast.Length} raycast hedefi: her dokunuşta taranıyor");
    }

    /// <summary>
    /// Gizli bölümler düzende YER KAPLAMIYOR: içerik yüksekliği yalnızca
    /// açık bölümlerin toplamı. (Hub kuralı: gizli giriş boşluk bırakmaz.)
    /// </summary>
    [UnityTest]
    public IEnumerator GizliBolumler_YukseklikEklemiyor()
    {
        Reflect.Call(menu, "OpenProfile");
        yield return new WaitForSeconds(0.9f);

        ScrollRect scroll = Scroll();
        RectTransform content = scroll.content;
        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        Assert.IsNotNull(vlg, "Content'te dikey düzen yok");

        float toplam = 0f;
        int acik = 0;
        foreach (Transform t in content)
        {
            if (!t.gameObject.activeSelf) continue;
            acik++;
            toplam += ((RectTransform)t).rect.height;
        }
        if (acik > 1) toplam += (acik - 1) * vlg.spacing;
        toplam += vlg.padding.top + vlg.padding.bottom;

        Debug.Log($"{Tag}_YUKSEKLIK: açık bölüm {acik}, beklenen {toplam:F0}, " +
                  $"ölçülen {content.rect.height:F0}");

        Assert.AreEqual(toplam, content.rect.height, 2f,
            "içerik yüksekliği açık bölümlerin toplamı değil: gizli bölüm yer kaplıyor olabilir");
    }

    // ------------------------------------------------------------ yardımcı

    private static ScrollRect Scroll()
    {
        Transform t = LayoutCheck.Find("SafeAreaRoot/ProfilePanel/Scroll View");
        Assert.IsNotNull(t, "ProfilePanel/Scroll View yok");

        ScrollRect scroll = t.GetComponent<ScrollRect>();
        Assert.IsNotNull(scroll, "ScrollRect yok");
        return scroll;
    }
}
