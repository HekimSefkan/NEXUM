using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 3.6 — DENEY FÖYÜ (tutorial) ekranının yerleşimini GERÇEK kutularda ölçer. Cihaz bulgusu: ham "\n\n",
// ikinci paragrafın görsellerin altında kalması, palet dışı açık gri çerçeve ve iki satıra kırılan
// "DENEYİ BAŞLAT" düğmesi. Yedi föyün hepsi gezilir (elle liste yok).
public class TutorialFitTests : NexumTestBase
{
    private const string Tag = "NEXUM_TUTORIAL_FIT";
    private const float MaxFill = 0.85f;

    private MonoBehaviour ui;
    private GameObject panel;
    private TextMeshProUGUI title, content;
    private Image image1, image2;
    private Image frame;
    private TextMeshProUGUI buttonLabel;
    private IList levels;

    private static object F(object o, string name)
    {
        FieldInfo f = o.GetType().GetField(name,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(f, name + " alanı yok");
        return f.GetValue(o);
    }

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        SaveService.Data.selectedLevel = 0;
        SaveService.SetTutorialRead(0);

        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSeconds(1f);

        ui = Object.FindObjectsOfType<MonoBehaviour>(true).FirstOrDefault(m => m.GetType().Name == "UIManager");
        Assert.IsNotNull(ui, "UIManager yok");
        panel = (GameObject)F(ui, "tutorialPanel");
        title = (TextMeshProUGUI)F(ui, "tutorialTitleText");
        content = (TextMeshProUGUI)F(ui, "tutorialContentText");
        image1 = (Image)F(ui, "largeImage1");
        image2 = (Image)F(ui, "largeImage2");
        Assert.IsNotNull(panel); Assert.IsNotNull(title); Assert.IsNotNull(content);

        frame = panel.transform.Find("ReportFrame").GetComponent<Image>();
        buttonLabel = panel.transform.Find("ReportFrame/StartExperimentButton/Text (TMP)").GetComponent<TextMeshProUGUI>();

        MonoBehaviour lm = Object.FindObjectsOfType<MonoBehaviour>(true).FirstOrDefault(m => m.GetType().Name == "LevelManager");
        Assert.IsNotNull(lm, "LevelManager yok");
        levels = (IList)F(lm, "levels");
        Assert.IsNotNull(levels);
    }

    private static Rect WorldRect(RectTransform r)
    {
        Vector3[] c = new Vector3[4];
        r.GetWorldCorners(c);
        return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
    }

    private void Goster(int i)
    {
        MethodInfo m = ui.GetType().GetMethod("ShowTutorialPanel", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(m, "ShowTutorialPanel yok");
        m.Invoke(ui, new object[] { i });
        Canvas.ForceUpdateCanvases();
        title.ForceMeshUpdate();
        content.ForceMeshUpdate();
    }

    [UnityTest]
    public IEnumerator Foyler_YerlesimiTemiz_YediFoyunHepsi()
    {
        List<string> sorunlar = new List<string>();
        int olculen = 0;

        for (int i = 0; i < levels.Count; i++)
        {
            string metin = (string)F(levels[i], "tutorialContent");
            string baslik = (string)F(levels[i], "tutorialTitle");
            if (string.IsNullOrEmpty(metin)) continue;
            olculen++;
            string ad = $"föy {i + 1}";

            // 1) ham kaçış yok
            if (metin.Contains("\\n") || (baslik ?? "").Contains("\\n"))
                sorunlar.Add($"{ad}: harfi harfine \\n var");

            Goster(i);

            // 2) %85 doluluk (gövde + başlık), kutu genişliğinde kırma açık
            float dolGovde = LayoutCheck.FillRatio(content, content.text);
            float dolBaslik = LayoutCheck.FillRatio(title, title.text);
            if (dolGovde > MaxFill) sorunlar.Add($"{ad}: gövde %{dolGovde * 100:F0} > %85");
            if (dolBaslik > MaxFill) sorunlar.Add($"{ad}: başlık %{dolBaslik * 100:F0} > %85");

            // 3) metin görsellerin ALTINDA kalmaz: çizilen metnin altı, görsellerin üstünden yukarıda
            // (çerçeve yerel birimlerinde; canvas ölçeğinden bağımsız)
            content.ForceMeshUpdate();
            Vector4 cr = LayoutCheck.LocalRect(frame.rectTransform, content.rectTransform);
            float tercih = content.GetPreferredValues(content.text, cr.z - cr.x, 0f).y;
            float metinAlti = cr.w - tercih;
            Debug.Log($"{Tag}_SATIR: {ad} gövde %{dolGovde * 100:F0} başlık %{dolBaslik * 100:F0} metin altı {metinAlti:F0}");
            Vector4 fr = LayoutCheck.LocalRect(frame.rectTransform, frame.rectTransform);
            foreach (Image im in new[] { image1, image2 })
            {
                if (im == null || !im.gameObject.activeInHierarchy) continue;
                Vector4 ir = LayoutCheck.LocalRect(frame.rectTransform, im.rectTransform);
                if (metinAlti < ir.w - 0.01f)
                    sorunlar.Add($"{ad}: metin '{im.name}' görselinin üstüne biniyor (metin altı {metinAlti:F0}, görsel üstü {ir.w:F0})");
                if (ir.x < fr.x - 0.5f || ir.z > fr.z + 0.5f || ir.y < fr.y - 0.5f)
                    sorunlar.Add($"{ad}: '{im.name}' çerçevenin dışına taşıyor");
            }

            // 4) çerçeve palet/kit: sprite var, renk beyaz (kit sprite'ı tonlanmaz) — açık gri literal değil
            if (frame.sprite == null || frame.color != Color.white || frame.type != Image.Type.Sliced)
                sorunlar.Add($"{ad}: çerçeve kit 9-slice beyaz değil (sprite={(frame.sprite != null ? frame.sprite.name : "yok")}, renk={frame.color})");

            Tek(ad, sorunlar);
        }

        Assert.Greater(olculen, 0, "hiç föy ölçülmedi");
        Debug.Log($"{Tag}: ölçülen föy {olculen}, sorun {sorunlar.Count}");
        foreach (string s in sorunlar) Debug.Log($"{Tag}_SORUN: {s}");
        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar));
        yield return null;
    }

    // Düğme etiketi İKİ dilde de tek satır ve %85 genişlik.
    [UnityTest]
    public IEnumerator BaslatDugmesi_TekSatir_IkiDilde()
    {
        Loc.Language onceki = Loc.Current;
        List<string> sorunlar = new List<string>();
        Goster(0);

        foreach (Loc.Language dil in new[] { Loc.Language.Turkish, Loc.Language.English })
        {
            Loc.SetLanguage(dil);
            LocalizedText lt = buttonLabel.GetComponent<LocalizedText>();
            if (lt != null) lt.Apply();
            buttonLabel.ForceMeshUpdate();
            int satir = LayoutCheck.LineCount(buttonLabel, buttonLabel.text);
            float gen = LayoutCheck.FillRatioWidth(buttonLabel, buttonLabel.text);
            if (satir != 1) sorunlar.Add($"[{dil}] '{buttonLabel.text}' {satir} satır");
            if (gen > MaxFill) sorunlar.Add($"[{dil}] '{buttonLabel.text}' genişlik %{gen * 100:F0} > %85");
        }

        Loc.SetLanguage(onceki);
        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar));
        yield return null;
    }

    private void Tek(string ad, List<string> sorunlar)
    {
        // düğme etiketi (geçerli dilde) tek satır
        buttonLabel.ForceMeshUpdate();
        int satir = LayoutCheck.LineCount(buttonLabel, buttonLabel.text);
        if (satir != 1) sorunlar.Add($"{ad}: düğme etiketi {satir} satıra kırılıyor");
    }
}
