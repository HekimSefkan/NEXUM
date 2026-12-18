using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// RÜTBE TEK KAYNAK MI (Faz 2 / 2.3).
///
/// Rütbe iki ekranda görünüyor: ana menünün profil şeridi
/// (<c>MenuHub</c>) ve profil panelindeki kimlik kartı
/// (<c>ProfileView</c>). 2.3'ün şartı "aynı değer, aynı hesap, kopya
/// yok" — ve bu İKİ ölçüm gerektiriyor:
///
///  1. <b>Bugün aynı mı:</b> aynı XP'de iki ekran aynı adı ve aynı
///     doluluğu gösteriyor mu. Tek başına yetmez; iki kopya da bugün
///     aynı şeyi yazar.
///  2. <b>Yarın da aynı kalacak mı:</b> <c>ProgressionService</c>'in
///     rütbe özelliklerini (<c>RankNameKey</c> / <c>RankProgress01</c> /
///     <c>RankMaterial</c>) okuyan dosya sayısı BİR olmalı
///     (<c>RankDisplay</c>). İkinci bir okuyucu belirirse bu test düşer
///     — ayrışma sessiz olmasın. İki ekran aynı anda görünmediği için
///     sapmayı oynarken görmek mümkün değil.
///
/// Ölçüm kaynak TARAMASIYLA yapılıyor çünkü soru çalışma zamanı değeri
/// değil, kodun ŞEKLİ: "bir yerde mi yazılı".
/// </summary>
public class RankSingleSourceTests : NexumTestBase
{
    private const string Tag = "NEXUM_RUTBE_TEKKAYNAK";

    /// <summary>Yalnızca bu dosya rütbe özelliklerini okuyabilir.</summary>
    private const string TekOkuyucu = "RankDisplay.cs";

    private static readonly string[] RutbeOzellikleri =
    {
        "RankNameKey", "RankProgress01", "RankMaterial",
    };

    /// <summary>
    /// Taramanın dışında kalanlar: kuralın KENDİSİ (ProgressionService
    /// özellikleri tanımlıyor, ProgressionTable tabloyu tutuyor) ve
    /// ölçüm dosyaları.
    /// </summary>
    private static readonly string[] Muaf =
    {
        "ProgressionService.cs", "ProgressionTable.cs",
    };

    private string yedek;

    [SetUp]
    public void TemizKayit()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
        SaveService.Data.xpBackfillDone = 1;
        SaveService.Data.starBackfillDone = 1;
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    // ------------------------------------------------------- 1. aynı değer

    /// <summary>
    /// Şerit ile kart AYNI XP'de aynı metni ve aynı doluluğu gösteriyor.
    ///
    /// Ölçüm sahnede yapılıyor (iki gerçek bileşen, gerçek alanlar), ama
    /// XP yedi rütbenin HER eşiğinde ve eşiklerin hemen altında
    /// deneniyor: sapma yalnızca bir aralıkta olabilir.
    /// </summary>
    [UnityTest]
    public IEnumerator SeritVeKart_AyniXpdeAyniSeyiGosteriyor()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.6f);

        MonoBehaviour hub = Bul("MenuHub");
        MonoBehaviour view = Bul("ProfileView");
        Assert.IsNotNull(hub, "MenuHub yok");
        Assert.IsNotNull(view, "ProfileView yok (ProfileBuilder koşturuldu mu?)");

        TMP_Text seritAd = (TMP_Text)Reflect.Get(hub, "rankText");
        Image seritDolgu = (Image)Reflect.Get(hub, "xpFill");
        TMP_Text kartAd = (TMP_Text)Reflect.Get(view, "rankText");
        Image kartDolgu = (Image)Reflect.Get(view, "xpFill");

        Assert.IsNotNull(seritAd, "şeritte rütbe adı bağlı değil");
        Assert.IsNotNull(seritDolgu, "şeritte XP çubuğu bağlı değil");
        Assert.IsNotNull(kartAd, "kartta rütbe adı bağlı değil");
        Assert.IsNotNull(kartDolgu, "kartta XP çubuğu bağlı değil");

        List<string> sapmalar = new List<string>();
        List<string> tablo = new List<string>();

        foreach (int xp in XpAdaylari())
        {
            SaveService.Data.xp = xp;

            Reflect.Call(hub, "ApplyRank");
            Reflect.Call(view, "ApplyRank");
            yield return null;

            if (seritAd.text != kartAd.text)
            {
                sapmalar.Add($"{xp} XP: şerit \"{seritAd.text}\" vs kart \"{kartAd.text}\"");
            }

            if (Mathf.Abs(seritDolgu.fillAmount - kartDolgu.fillAmount) > 0.0005f)
            {
                sapmalar.Add($"{xp} XP: doluluk şerit {seritDolgu.fillAmount:F3} vs " +
                             $"kart {kartDolgu.fillAmount:F3}");
            }

            tablo.Add($"{xp,5} XP -> \"{kartAd.text}\" %{kartDolgu.fillAmount * 100f:F0}");
        }

        Debug.Log($"{Tag}: {tablo.Count} XP noktasında ölçüldü, sapma {sapmalar.Count}");
        foreach (string s in tablo) Debug.Log($"{Tag}_NOKTA: {s}");

        Assert.IsEmpty(sapmalar, string.Join(" | ", sapmalar.Take(5)));
    }

    /// <summary>
    /// Kesin XP metni YALNIZCA kartta. Şeritte kutu 190 birim ve
    /// "1736/2400" orada %85 kuralını aşıyor (2.1'de ölçüldü); ikisi de
    /// aynı çağrıyı kullanıyor, fark yalnızca alanın bağlı olup olmaması.
    /// </summary>
    [UnityTest]
    public IEnumerator KesinXp_SeritteYokKarttaVar()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.6f);

        MonoBehaviour hub = Bul("MenuHub");
        MonoBehaviour view = Bul("ProfileView");

        // Şeritte böyle bir ALAN bile yok; varsa da boş olmalı.
        System.Reflection.FieldInfo seritXp = hub.GetType().GetField("xpText",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance);

        Assert.IsTrue(seritXp == null || seritXp.GetValue(hub) == null,
            "şeride kesin XP bağlanmış: kutu 190 birim, %85 kuralı aşılır");

        TMP_Text kartXp = (TMP_Text)Reflect.Get(view, "xpText");
        Assert.IsNotNull(kartXp, "kartta kesin XP bağlı değil");

        SaveService.Data.xp = ProgressionTable.Ranks[2].threshold + 25;
        Reflect.Call(view, "ApplyRank");
        yield return null;

        Debug.Log($"{Tag}_XP_METNI: \"{kartXp.text}\"");
        Assert.IsNotEmpty(kartXp.text, "kesin XP boş");
        StringAssert.Contains("XP", kartXp.text);

        // Son rütbede "sonraki eşik" yok: "4120 / -1" yazılmamalı.
        SaveService.Data.xp = ProgressionTable.Ranks[ProgressionTable.Ranks.Length - 1].threshold + 500;
        Reflect.Call(view, "ApplyRank");
        yield return null;

        Debug.Log($"{Tag}_XP_METNI_SON: \"{kartXp.text}\"");
        Assert.IsFalse(kartXp.text.Contains("-1"), "son rütbede negatif eşik yazılmış");
    }

    // ------------------------------------------------- 2. tek okuyucu var

    [Test]
    public void RutbeOzellikleriniOkuyanDosyaSayisi_BIR()
    {
        string kok = Path.Combine(Application.dataPath, "Scripts");
        string[] dosyalar = Directory.GetFiles(kok, "*.cs", SearchOption.AllDirectories);

        Dictionary<string, List<string>> okuyanlar = new Dictionary<string, List<string>>();

        foreach (string yol in dosyalar)
        {
            string ad = Path.GetFileName(yol);
            if (Muaf.Contains(ad)) continue;

            string metin = File.ReadAllText(yol);
            foreach (string ozellik in RutbeOzellikleri)
            {
                if (!metin.Contains("ProgressionService." + ozellik)) continue;

                if (!okuyanlar.ContainsKey(ozellik)) okuyanlar[ozellik] = new List<string>();
                okuyanlar[ozellik].Add(ad);
            }
        }

        List<string> sorunlar = new List<string>();

        foreach (string ozellik in RutbeOzellikleri)
        {
            List<string> liste = okuyanlar.ContainsKey(ozellik)
                ? okuyanlar[ozellik] : new List<string>();

            Debug.Log($"{Tag}_OKUYAN: {ozellik} -> " +
                      (liste.Count == 0 ? "(yok)" : string.Join(", ", liste)));

            if (liste.Count == 0)
            {
                sorunlar.Add($"{ozellik} hiç okunmuyor (ekrana yazılmıyor mu?)");
                continue;
            }

            if (liste.Count > 1 || liste[0] != TekOkuyucu)
            {
                sorunlar.Add($"{ozellik} {liste.Count} dosyada okunuyor " +
                             $"({string.Join(", ", liste)}); tek okuyucu {TekOkuyucu} olmalı");
            }
        }

        Debug.Log($"{Tag}: {dosyalar.Length} kaynak dosya tarandı");
        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar));
    }

    /// <summary>
    /// İki çağıranın da <c>RankDisplay.Apply</c>'dan geçtiği: ekrana
    /// yazan kodu kopyalamak YERİNE çağırdıkları.
    /// </summary>
    [Test]
    public void IkiEkranDa_RankDisplayCagiriyor()
    {
        string kok = Path.Combine(Application.dataPath, "Scripts");
        string[] cagiranlar = { "MenuHub.cs", "ProfileView.cs", "RankUpPanel.cs" };

        foreach (string ad in cagiranlar)
        {
            string yol = Directory.GetFiles(kok, ad, SearchOption.AllDirectories).FirstOrDefault();
            Assert.IsNotNull(yol, "dosya yok: " + ad);

            string metin = File.ReadAllText(yol);
            Assert.IsTrue(metin.Contains("RankDisplay.Apply"),
                $"{ad} rütbeyi kendisi yazıyor: RankDisplay.Apply çağırmıyor");

            Debug.Log($"{Tag}_CAGIRAN: {ad} -> RankDisplay.Apply");
        }
    }

    // ------------------------------------------------------------ yardımcı

    private static IEnumerable<int> XpAdaylari()
    {
        yield return 0;
        foreach (ProgressionTable.Rank r in ProgressionTable.Ranks)
        {
            if (r.threshold > 0) yield return r.threshold - 1;
            yield return r.threshold;
        }
        yield return ProgressionTable.Ranks[ProgressionTable.Ranks.Length - 1].threshold + 2000;
    }

    private static MonoBehaviour Bul(string tip)
    {
        return Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == tip);
    }
}
