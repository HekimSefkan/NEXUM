using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// LABORATUVARIM — VİTRİNİN SAHNEDEKİ DAVRANIŞI (Faz 2 / 2.4).
///
/// Dört şart:
///
///  1. <b>HER BİLEŞİĞİN YUVASI VAR.</b> Yuvalar kurucu tarafından taş
///     adıyla kuruluyor; eksik yuva vitrini SESSİZCE eksik bırakır.
///  2. <b>ÜRETİLMEMİŞ BİLEŞİĞİN FORMÜLÜ GÖSTERİLMEZ.</b> Vitrin "ne
///     üretebilirim" sorusunu cevaplarsa keşfi bozar (defterdeki
///     "? + ? → ?" ile aynı dil).
///  3. <b>SIVININ RENGİ SEVİYE RENGİDİR</b> ve tek kaynaktan gelir
///     (<c>TileLevelPalette</c>) — sprite'a boyanmaz, burada verilir.
///  4. <b>KARARSIZ ARA ÜRÜN MÜHÜRLÜ AMPUL.</b> Üç bileşik ampul + etiket,
///     geri kalanı şişe; dokununca açılan kart notu içerir.
///
/// Yuva listesi testin içinde yazılmaz, <c>Collection</c>'dan gezilir.
/// </summary>
public class MyLabPanelTests
{
    private const string Tag = "NEXUM_LAB_PANEL";

    private string yedek;
    private MonoBehaviour panel;
    private MonoBehaviour menu;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
        SaveService.Data.playerName = "Test Kimyager";
        SaveService.Data.recipeBackfillDone = 1;   // uydurma veri gelmesin

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        panel = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "MyLabPanel");
        Assert.IsNotNull(panel, "MyLabPanel yok (MyLabBuilder koşturuldu mu?)");

        menu = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "MainMenuManager");
        Assert.IsNotNull(menu, "MainMenuManager yok");

        panel.gameObject.SetActive(true);
        panel.transform.localScale = Vector3.one;
        yield return null;
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    // --------------------------------------------------- 1. yuva eşleşmesi

    [UnityTest]
    public IEnumerator HerBilesiginYuvasiVar()
    {
        Reflect.Call(panel, "Refresh");
        yield return null;

        List<object> yuvalar = Yuvalar();
        List<string> eksik = new List<string>();

        foreach (object s in yuvalar)
        {
            string ad = (string)Reflect.Get(s, "tileName");
            if (!Reflect.Call<bool>(panel, "HasSlot", ad)) eksik.Add(ad);
        }

        int sahnede = Reflect.Get<int>(panel, "SlotCount");
        Debug.Log($"{Tag}: koleksiyon {yuvalar.Count}, sahnedeki yuva {sahnede}");

        Assert.IsEmpty(eksik, "sahnede yuvası olmayan bileşik: " + string.Join(", ", eksik));
        Assert.AreEqual(yuvalar.Count, sahnede,
            "sahnede fazladan yuva var: tarif tablosu küçüldüyse kurucu yeniden koşmalı");

        // Raf başlıkları da seviyelerden geliyor, metinleri dolu.
        foreach (int seviye in yuvalar.Select(s => (int)Reflect.Get(s, "level")).Distinct())
        {
            string metin = Reflect.Call<string>(panel, "HeaderText", seviye);
            Debug.Log($"{Tag}_RAF: {seviye} -> \"{metin}\"");
            Assert.IsFalse(string.IsNullOrWhiteSpace(metin), $"{seviye}. rafın başlığı boş");
            Assert.AreEqual(Loc.Format(CodeStrings.LabShelfLevel, seviye), metin);
        }
    }

    // ------------------------------------------- 2. üretilmemiş = formül yok

    [UnityTest]
    public IEnumerator UretilmemisBilesik_SiluetVeFormulYok()
    {
        Reflect.Call(panel, "Refresh");
        yield return null;

        List<string> sorunlar = new List<string>();

        foreach (object s in Yuvalar())
        {
            string ad = (string)Reflect.Get(s, "tileName");
            Assert.IsFalse((bool)Reflect.Get(s, "produced"), ad + ": boş kayıtta üretilmiş");

            if (Reflect.Call<bool>(panel, "FormulaVisible", ad))
            {
                sorunlar.Add($"{ad}: üretilmemiş ama formülü görünüyor (keşif bozulur)");
            }
            if (!Reflect.Call<bool>(panel, "IsEmptyLook", ad))
            {
                sorunlar.Add($"{ad}: üretilmemiş ama siluet yuva değil");
            }
            if (Reflect.Call<bool>(panel, "UnstableTagVisible", ad))
            {
                sorunlar.Add($"{ad}: üretilmemiş ama kararsızlık etiketi görünüyor (ipucu)");
            }
        }

        TMP_Text sayac = (TMP_Text)Reflect.Get(panel, "counterText");
        Debug.Log($"{Tag}_BOS: sayaç \"{sayac.text}\", halka {Reflect.Get<float>(panel, "RingFill"):F2}");

        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar.Take(5)));
        Assert.AreEqual(Loc.Format(CodeStrings.LabCounter, 0, Reflect.Prop<int>("Collection", "TotalCount")),
            sayac.text, "boş vitrinde sayaç yanlış");
        Assert.AreEqual(0f, Reflect.Get<float>(panel, "RingFill"), 0.001f);
    }

    // ----------------------------------- 3. + 4. dolu vitrin: renk, formül, ampul

    [UnityTest]
    public IEnumerator DoluVitrin_FormulSeviyeRengiVeAmpul()
    {
        HepsiniKesfet();
        Reflect.Call(panel, "Refresh");
        yield return null;

        List<string> sorunlar = new List<string>();
        List<string> dokum = new List<string>();

        foreach (object s in Yuvalar())
        {
            string ad = (string)Reflect.Get(s, "tileName");
            string formul = (string)Reflect.Get(s, "symbol");
            int seviye = (int)Reflect.Get(s, "level");
            bool kararsiz = (bool)Reflect.Get(s, "unstable");

            if (!Reflect.Call<bool>(panel, "FormulaVisible", ad))
            {
                sorunlar.Add(ad + ": üretildi ama formülü gizli");
            }
            else if (Reflect.Call<string>(panel, "FormulaText", ad) != formul)
            {
                sorunlar.Add($"{ad}: formül \"{Reflect.Call<string>(panel, "FormulaText", ad)}\" " +
                             $"beklenen \"{formul}\"");
            }

            if (Reflect.Call<bool>(panel, "IsEmptyLook", ad)) sorunlar.Add(ad + ": dolu ama siluet");

            // SIVI RENGİ: tek kaynak TileLevelPalette
            Color beklenen = Reflect.Call<Color>("TileLevelPalette", "Of", seviye);
            Color gercek = Reflect.Call<Color>(panel, "LiquidColor", ad);
            if (Fark(beklenen, gercek) > 0.004f)
            {
                sorunlar.Add($"{ad}: sıvı rengi {gercek} ≠ seviye rengi {beklenen}");
            }

            // CAM: kararsız -> ampul, kararlı -> şişe
            Sprite cam = Reflect.Call<Sprite>(panel, "GlassSprite", ad);
            Assert.IsNotNull(cam, ad + ": cam sprite'ı yok");
            bool ampul = cam.name.Contains("ampoule");

            if (ampul != kararsiz)
            {
                sorunlar.Add($"{ad}: kararsız={kararsiz} ama cam \"{cam.name}\"");
            }
            if (Reflect.Call<bool>(panel, "UnstableTagVisible", ad) != kararsiz)
            {
                sorunlar.Add($"{ad}: kararsızlık etiketi yanlış durumda");
            }

            dokum.Add($"{ad} s{seviye} {(kararsiz ? "AMPUL" : "sise")} {cam.name}");
        }

        foreach (string d in dokum) Debug.Log($"{Tag}_YUVA: {d}");

        int toplam = Reflect.Prop<int>("Collection", "TotalCount");
        TMP_Text sayac = (TMP_Text)Reflect.Get(panel, "counterText");
        TMP_Text halka = (TMP_Text)Reflect.Get(panel, "ringValueText");

        Debug.Log($"{Tag}_DOLU: sayaç \"{sayac.text}\", halka \"{halka.text}\", " +
                  $"dolum {Reflect.Get<float>(panel, "RingFill"):F2}");

        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar.Take(5)));
        Assert.AreEqual(Loc.Format(CodeStrings.LabCounter, toplam, toplam), sayac.text);
        Assert.AreEqual(Loc.Format(CodeStrings.LabRingValue, toplam, toplam), halka.text);
        Assert.AreEqual(1f, Reflect.Get<float>(panel, "RingFill"), 0.001f);
    }

    /// <summary>
    /// Şişeye dokunmak ANSİKLOPEDİ KARTINI açıyor (ikinci bir kart yazılmadı);
    /// kararsız üründe kartın açıklaması notu içeriyor. Üretilmemiş yuva
    /// dokunulamaz.
    /// </summary>
    [UnityTest]
    public IEnumerator Dokunma_AnsiklopediKartiniAciyor_KararsizdaNotVar()
    {
        Reflect.Call(panel, "Refresh");
        yield return null;

        // Boş kayıtta hiçbir yuva dokunulamaz.
        List<string> acilabilenler = Yuvalar()
            .Select(s => (string)Reflect.Get(s, "tileName"))
            .Where(ad => Buton(ad).interactable)
            .ToList();
        Assert.IsEmpty(acilabilenler,
            "üretilmemiş yuva dokunulabilir: " + string.Join(", ", acilabilenler));

        HepsiniKesfet();
        Reflect.Call(panel, "Refresh");
        yield return null;

        MonoBehaviour ansiklopedi = (MonoBehaviour)Reflect.Get(panel, "encyclopedia");
        Assert.IsNotNull(ansiklopedi, "ansiklopedi bağlı değil (sessiz geçmemeli)");

        TMP_Text aciklama = (TMP_Text)Reflect.Get(ansiklopedi, "detailDescText");
        Assert.IsNotNull(aciklama, "detailDescText bağlı değil");

        string not = Loc.Get(CodeStrings.LabUnstableNote);

        // Kararsız bir ürün: notu içermeli.
        object kararsiz = Yuvalar().First(s => (bool)Reflect.Get(s, "unstable"));
        string kararsizAd = (string)Reflect.Get(kararsiz, "tileName");

        Buton(kararsizAd).onClick.Invoke();
        yield return null;

        Debug.Log($"{Tag}_KART: {kararsizAd} -> \"{Kisalt(aciklama.text)}\"");
        StringAssert.Contains(not, aciklama.text, kararsizAd + ": kartta kararsızlık notu yok");

        // Kararlı bir ürün: not YOK (her karta yazılmıyor).
        object kararli = Yuvalar().First(s => !(bool)Reflect.Get(s, "unstable"));
        string kararliAd = (string)Reflect.Get(kararli, "tileName");

        Buton(kararliAd).onClick.Invoke();
        yield return null;

        Debug.Log($"{Tag}_KART: {kararliAd} -> \"{Kisalt(aciklama.text)}\"");
        Assert.IsFalse(aciklama.text.Contains(not), kararliAd + ": kararlı üründe kararsızlık notu var");
        Assert.IsFalse(string.IsNullOrWhiteSpace(aciklama.text), kararliAd + ": kart açıklaması boş");
    }

    /// <summary>
    /// Panel ana menüde KURULU ve "paneli aç" bir sahne yüklemesi DEĞİL.
    /// 2d-3c/1'de defter yalnızca MainMenu'ye kurulduğu için duraklat
    /// menüsünden açmak oyunu terk ettiriyordu.
    /// </summary>
    [UnityTest]
    public IEnumerator PanelAcmak_SahneYuklemiyor()
    {
        string once = SceneManager.GetActiveScene().name;

        Reflect.Call(menu, "OpenMyLab");
        yield return new WaitForSeconds(1f);

        Debug.Log($"{Tag}_ACILIS: sahne {once} -> {SceneManager.GetActiveScene().name}, " +
                  $"vitrin açık={Reflect.Get<bool>(menu, "IsMyLabOpen")}");

        Assert.AreEqual(once, SceneManager.GetActiveScene().name, "panel açılışı sahne yükledi");
        Assert.IsTrue(Reflect.Get<bool>(menu, "IsMyLabOpen"), "vitrin açılmadı");
    }

    // ------------------------------------------------------------ yardımcı

    private static List<object> Yuvalar()
    {
        List<object> sonuc = new List<object>();
        foreach (object o in (IEnumerable)Reflect.Call("Collection", "Slots")) sonuc.Add(o);
        return sonuc;
    }

    /// <summary>Katalogdaki her tarifi keşfedilmiş yapar (vitrin dolar).</summary>
    private static void HepsiniKesfet()
    {
        object catalog = Reflect.Call("RecipeCatalog", "Load");
        foreach (object e in (IEnumerable)Reflect.Get(catalog, "entries"))
        {
            Reflect.Call("RecipeBook", "Discover", (string)Reflect.Get(e, "key"));
        }
    }

    private Button Buton(string tileName)
    {
        Transform t = panel.transform.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(x => x.name == "Slot_" + tileName);
        Assert.IsNotNull(t, "yuva yok: " + tileName);

        Button b = t.GetComponent<Button>();
        Assert.IsNotNull(b, tileName + ": yuvada buton yok");
        return b;
    }

    private static float Fark(Color a, Color b)
    {
        return Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Max(Mathf.Abs(a.g - b.g),
               Mathf.Max(Mathf.Abs(a.b - b.b), Mathf.Abs(a.a - b.a))));
    }

    private static string Kisalt(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = s.Replace("\n", " / ");
        return s.Length <= 90 ? s : s.Substring(0, 90) + "…";
    }
}
