using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// LABORATUVARIM — METİNLERİN SIĞMASI (Faz 2 / 2.4).
///
/// Dört canvas boyutu × iki dil, %85 doluluk + genişlik sığma kuralı.
/// Ölçülen kutular:
///
///   · YUVANIN FORMÜLÜ — görselin içine basılmadı, TMP etiketi. İki plaka
///     genişliği var (şişe ve ampul) ve en uzun formül (H₂CO₃) ikisinde de
///     sığmak zorunda. Nesne listesi elle yazılmaz, vitrin gezilir.
///   · "KARARSIZ ARA ÜRÜN" etiketi.
///   · Sayaç ("18 / 18 bileşik üretildi") ve halkanın içindeki sayı — en
///     kötü hâl: iki basamaklı iki sayı.
///   · Raf başlıkları.
///   · ANSİKLOPEDİ KARTININ AÇIKLAMASI. 2.4 kararsız ürünlerde açıklamaya
///     bir not EKLİYOR; kart kaydırılamaz, yani not kutuyu taşırabilir.
///     Bu yüzden not DA ölçülüyor.
///
/// Formül alt simgeleri TMP <c>&lt;sub&gt;</c> etiketiyle; ölçüm işlenmiş
/// metinle yapılır (ham etiketi ölçmek yanıltır).
/// </summary>
public class LabFitTests : NexumTestBase
{
    private const string Tag = "NEXUM_LAB_FIT";

    private static readonly Loc.Language[] Diller = { Loc.Language.Turkish, Loc.Language.English };

    private string yedek;
    private MonoBehaviour panel;
    private MonoBehaviour ansiklopedi;
    private Loc.Language onceki;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
        SaveService.Data.recipeBackfillDone = 1;
        onceki = Loc.Current;

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        panel = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "MyLabPanel");
        Assert.IsNotNull(panel, "MyLabPanel yok");

        ansiklopedi = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "EncyclopediaManager");
        Assert.IsNotNull(ansiklopedi, "EncyclopediaManager yok");

        // Bütün yuvalar DOLU ölçülür: formül etiketi yalnızca üretilmiş
        // yuvada açık ve kapalı nesnede TMP ölçüm yapmak anlamsız.
        object catalog = Reflect.Call("RecipeCatalog", "Load");
        foreach (object e in (IEnumerable)Reflect.Get(catalog, "entries"))
        {
            Reflect.Call("RecipeBook", "Discover", (string)Reflect.Get(e, "key"));
        }

        panel.gameObject.SetActive(true);
        panel.transform.localScale = Vector3.one;
        Reflect.Call(panel, "Refresh");
        yield return null;
    }

    [TearDown]
    public void GeriYukle()
    {
        Loc.SetLanguage(onceki);
        SaveService.ImportRaw(yedek);
    }

    [UnityTest]
    public IEnumerator VitrinMetinleri_DortBoyutIkiDilde_Siginiyor()
    {
        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        Assert.IsNotNull(safeRoot, "SafeAreaRoot yok");

        int toplam = Reflect.Prop<int>("Collection", "TotalCount");
        List<string> asanlar = new List<string>();
        List<string> tablo = new List<string>();

        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            LayoutCheck.SetCanvasSize(safeRoot, canvas);
            yield return null;

            foreach (Loc.Language dil in Diller)
            {
                Loc.SetLanguage(dil);
                Reflect.Call(panel, "Refresh");
                yield return null;

                string ekran = $"{canvas.x:F0}x{canvas.y:F0} [{dil}]";

                // --- yuvaların formülleri (iki plaka genişliği)
                foreach (object s in Yuvalar())
                {
                    string ad = (string)Reflect.Get(s, "tileName");
                    string formul = (string)Reflect.Get(s, "symbol");
                    TMP_Text kutu = Metin(ad, "Formula");

                    Olc(asanlar, tablo, ekran, "Formula/" + ad, kutu, formul, true);

                    if ((bool)Reflect.Get(s, "unstable"))
                    {
                        TMP_Text etiket = Metin(ad, "UnstableTag");
                        Olc(asanlar, tablo, ekran, "Tag/" + ad, etiket,
                            Loc.Get(CodeStrings.LabUnstableTag), false);
                    }
                }

                // --- sayaç ve halka: en kötü hâl iki basamaklı iki sayı
                TMP_Text sayac = (TMP_Text)Reflect.Get(panel, "counterText");
                TMP_Text halka = (TMP_Text)Reflect.Get(panel, "ringValueText");

                Olc(asanlar, tablo, ekran, "Counter", sayac,
                    Loc.Format(CodeStrings.LabCounter, toplam, toplam), false);
                Olc(asanlar, tablo, ekran, "Counter(0)", sayac,
                    Loc.Format(CodeStrings.LabCounter, 0, toplam), false);
                Olc(asanlar, tablo, ekran, "Ring", halka,
                    Loc.Format(CodeStrings.LabRingValue, toplam, toplam), true);

                // --- raf başlıkları
                foreach (int seviye in Yuvalar().Select(s => (int)Reflect.Get(s, "level")).Distinct())
                {
                    TMP_Text basliklar = Baslik(seviye);
                    Olc(asanlar, tablo, ekran, "Header" + seviye, basliklar,
                        Loc.Format(CodeStrings.LabShelfLevel, seviye), true);
                }
            }
        }

        Debug.Log($"{Tag}: ölçülen {tablo.Count} metin, aşan {asanlar.Count}, " +
                  $"sınır %{LayoutCheck.MaxFillRatio * 100f:F0}");
        foreach (string s in tablo.OrderByDescending(Doluluk).Take(8)) Debug.Log($"{Tag}_EN_KOTU: {s}");

        Assert.IsEmpty(asanlar, "sığmayan metin: " + string.Join(" | ", asanlar.Take(6)));
    }

    /// <summary>
    /// ANSİKLOPEDİ KARTI: kararsız üründe açıklama + NOT, kararlıda yalnızca
    /// açıklama. Kutu kaydırılamaz, %85 kuralı burada da geçerli.
    /// </summary>
    [UnityTest]
    public IEnumerator AnsiklopediKarti_NotlaBirlikteSigiyor()
    {
        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();

        Transform detay = LayoutCheck.Find("SafeAreaRoot/EncyclopediaPanel/ElementDetailPanel");
        Assert.IsNotNull(detay, "ElementDetailPanel yok");
        detay.parent.gameObject.SetActive(true);
        detay.gameObject.SetActive(true);
        detay.localScale = Vector3.one;
        yield return null;

        TMP_Text kutu = (TMP_Text)Reflect.Get(ansiklopedi, "detailDescText");
        Assert.IsNotNull(kutu, "detailDescText bağlı değil");

        List<string> asanlar = new List<string>();
        List<string> tablo = new List<string>();

        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            LayoutCheck.SetCanvasSize(safeRoot, canvas);
            yield return null;

            foreach (Loc.Language dil in Diller)
            {
                Loc.SetLanguage(dil);
                yield return null;

                string ekran = $"{canvas.x:F0}x{canvas.y:F0} [{dil}]";
                string not = Loc.Get(CodeStrings.LabUnstableNote);

                foreach (object s in Yuvalar())
                {
                    string ad = (string)Reflect.Get(s, "tileName");
                    object data = Reflect.Get(s, "data");
                    if (data == null) continue;

                    string aciklama = (string)Reflect.Get(data, "description");
                    if (string.IsNullOrWhiteSpace(aciklama)) continue;

                    bool kararsiz = (bool)Reflect.Get(s, "unstable");
                    string metin = kararsiz
                        ? aciklama + System.Environment.NewLine + System.Environment.NewLine + not
                        : aciklama;

                    Olc(asanlar, tablo, ekran, (kararsiz ? "Kart+NOT/" : "Kart/") + ad,
                        kutu, metin, false);
                }
            }
        }

        Debug.Log($"{Tag}_KART: ölçülen {tablo.Count} metin, aşan {asanlar.Count}");
        foreach (string s in tablo.OrderByDescending(Doluluk).Take(8)) Debug.Log($"{Tag}_KART_EN_KOTU: {s}");

        Assert.IsEmpty(asanlar, "karta sığmayan metin: " + string.Join(" | ", asanlar.Take(6)));
    }

    // ------------------------------------------------------------ yardımcı

    private static List<object> Yuvalar()
    {
        List<object> sonuc = new List<object>();
        foreach (object o in (IEnumerable)Reflect.Call("Collection", "Slots")) sonuc.Add(o);
        return sonuc;
    }

    private TMP_Text Metin(string tileName, string cocuk)
    {
        Transform yuva = panel.transform.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(x => x.name == "Slot_" + tileName);
        Assert.IsNotNull(yuva, "yuva yok: " + tileName);

        Transform t = yuva.Find(cocuk);
        Assert.IsNotNull(t, $"{tileName}: {cocuk} yok");

        TMP_Text tmp = t.GetComponent<TMP_Text>();
        Assert.IsNotNull(tmp, $"{tileName}/{cocuk}: TMP yok");
        return tmp;
    }

    private TMP_Text Baslik(int seviye)
    {
        Transform t = panel.transform.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(x => x.name == "LevelHeader" + seviye);
        Assert.IsNotNull(t, "raf başlığı yok: " + seviye);
        return t.GetComponent<TMP_Text>();
    }

    /// <summary>
    /// Bir metni kutusunda ölçer. <paramref name="tekSatir"/> true ise
    /// satıra kırılma da kusurdur (formül, sayı ve başlık tek satırlık).
    /// </summary>
    private static void Olc(List<string> asanlar, List<string> tablo, string ekran,
                            string etiket, TMP_Text tmp, string metin, bool tekSatir)
    {
        if (tmp == null || string.IsNullOrWhiteSpace(metin)) return;

        float y = LayoutCheck.FillRatio(tmp, metin);
        float x = LayoutCheck.FillRatioWidth(tmp, metin);
        int satir = LayoutCheck.LineCount(tmp, metin);

        tablo.Add($"{ekran} {etiket,-22} \"{Kisalt(metin)}\" " +
                  $"kutu {tmp.rectTransform.rect.width:F0}x{tmp.rectTransform.rect.height:F0} " +
                  $"y%{y * 100f:F0} x%{x * 100f:F0} satır {satir}");

        if (y > LayoutCheck.MaxFillRatio)
            asanlar.Add($"{ekran} {etiket} yükseklik %{y * 100f:F0}");
        if (tekSatir && x > LayoutCheck.MaxFillRatio)
            asanlar.Add($"{ekran} {etiket} genişlik %{x * 100f:F0}");
        if (tekSatir && satir > 1)
            asanlar.Add($"{ekran} {etiket} {satir} satıra kırıldı");
    }

    private static float Doluluk(string satir)
    {
        int i = satir.IndexOf("y%");
        float v;
        return i >= 0 && float.TryParse(new string(satir.Substring(i + 2)
            .TakeWhile(char.IsDigit).ToArray()), out v) ? v : 0f;
    }

    private static string Kisalt(string s)
    {
        s = s.Replace(System.Environment.NewLine, " / ").Replace("\n", " / ");
        return s.Length <= 60 ? s : s.Substring(0, 60) + "…";
    }
}
