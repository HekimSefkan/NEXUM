using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// LABORATUVAR DONANIMI KURALLARININ ÖLÇÜMÜ (Faz 2 / 2.6).
///
///  1. <b>Satın alma:</b> bakiye yetmezse hiçbir şey olmaz; yeterse tam fiyat
///     düşer; son basamaktan sonra alınmaz; <b>iade yok</b> (bakiye hiçbir
///     yoldan geri artmaz).
///  2. <b>Sınav modunda yükseltmeler kapalı</b> — hem servis hem GridManager.
///  3. <b>Ölçülemeyen yükseltme satılmaz:</b> <c>docs/upgrade_measurements.json</c>
///     (<c>Tools/sim_upgrades.py</c> çıktısı) CANLI tabloyla aynı olmak
///     zorunda; tablo değişip ölçüm yenilenmezse test düşer.
///  4. <b>★2 tavanı:</b> tüm yükseltmeler açıkken hiçbir bölümde ★2 oranı %90'ı
///     geçmez (ECONOMY_PROPOSAL §3.1).
///  5. <b>Onay adımı:</b> fiyat butonu SATIN ALMAZ, kart açar; vazgeçmek ve
///     geri tuşu hiçbir şey harcamaz.
/// </summary>
public class UpgradeTests : NexumTestBase
{
    private const string Tag = "NEXUM_UPG_TEST";

    private string yedek;

    [SetUp]
    public void TemizKayit()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
        SaveService.Data.xpBackfillDone = 1;
        SaveService.Data.rpBackfillDone = 1;
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    // ===================================================== satın alma

    [Test]
    public void YetersizBakiye_HicbirSeyDegismez()
    {
        SaveService.Data.researchPoints = UpgradeTable.CatalystPrices[0] - 1;

        UpgradeService.PurchaseResult r = UpgradeService.TryPurchase(UpgradeTable.CatalystId);

        Assert.AreEqual(UpgradeService.PurchaseResult.NotEnoughRp, r);
        Assert.AreEqual(UpgradeTable.CatalystPrices[0] - 1, ResearchService.Balance);
        Assert.AreEqual(0, UpgradeService.TierOf(UpgradeTable.CatalystId));
    }

    [Test]
    public void YeterliBakiye_TamFiyatDuserBasamakArtar_SonBasamaktanSonraAlinmaz()
    {
        SaveService.Data.researchPoints = 100000;
        int toplamFiyat = 0;

        for (int tier = 0; tier < UpgradeTable.MaxTier(UpgradeTable.CatalystId); tier++)
        {
            int once = ResearchService.Balance;
            int fiyat = UpgradeService.NextPrice(UpgradeTable.CatalystId);
            Assert.AreEqual(UpgradeTable.CatalystPrices[tier], fiyat);

            Assert.AreEqual(UpgradeService.PurchaseResult.Ok,
                            UpgradeService.TryPurchase(UpgradeTable.CatalystId));
            Assert.AreEqual(once - fiyat, ResearchService.Balance, "yalnızca fiyat düşmeli");
            Assert.AreEqual(tier + 1, UpgradeService.TierOf(UpgradeTable.CatalystId));
            toplamFiyat += fiyat;
        }

        int sonBakiye = ResearchService.Balance;
        Assert.AreEqual(UpgradeService.PurchaseResult.MaxTier,
                        UpgradeService.TryPurchase(UpgradeTable.CatalystId));
        Assert.AreEqual(sonBakiye, ResearchService.Balance, "son basamaktan sonra puan harcandı");
        Assert.AreEqual(-1, UpgradeService.NextPrice(UpgradeTable.CatalystId));
        Assert.AreEqual(toplamFiyat, UpgradeService.SpentTotal());
    }

    [Test]
    public void IadeYok_BakiyeHicbirYoldanGeriArtmaz()
    {
        SaveService.Data.researchPoints = 100000;
        UpgradeService.TryPurchase(UpgradeTable.ReagentId);
        int bakiye = ResearchService.Balance;

        // yükseltmeyi bir daha almaya çalışmak, yeniden okumak, kaydı
        // yeniden yüklemek bakiyeyi artırmaz
        UpgradeService.TryPurchase(UpgradeTable.ReagentId);
        SaveService.SaveNow();
        SaveService.ImportRaw(SaveService.ExportRaw());
        Assert.AreEqual(bakiye, ResearchService.Balance);
        Assert.AreEqual(1, UpgradeService.TierOf(UpgradeTable.ReagentId));
    }

    [Test]
    public void BilinmeyenKimlik_ReddedilirVeHicbirSeyYazmaz()
    {
        SaveService.Data.researchPoints = 100000;
        Assert.AreEqual(UpgradeService.PurchaseResult.UnknownId, UpgradeService.TryPurchase(-1));
        Assert.AreEqual(UpgradeService.PurchaseResult.UnknownId, UpgradeService.TryPurchase(UpgradeTable.Count));
        Assert.AreEqual(100000, ResearchService.Balance);
    }

    // ===================================================== değerler tek kaynaktan

    [Test]
    public void EtkiDegerleri_TablodanGelir_YukseltmesizTabandir()
    {
        Assert.AreEqual(UpgradeTable.BaseCatalystLimit, UpgradeService.CatalystLimit(0));
        Assert.AreEqual(0, UpgradeService.ExtraStartingTiles(0));
        Assert.AreEqual(UpgradeTable.BaseHintCost, UpgradeService.HintBaseCost(0));

        SaveService.Data.researchPoints = 100000;
        for (int i = 0; i < UpgradeTable.MaxTier(UpgradeTable.AssistantId); i++)
        {
            UpgradeService.TryPurchase(UpgradeTable.AssistantId);
            Assert.AreEqual(UpgradeTable.AssistantValues[i], UpgradeService.HintBaseCost(0),
                            "asistan basamağı ipucu taban bedelini yazmıyor");
        }
        Assert.Less(UpgradeService.HintBaseCost(0), UpgradeTable.BaseHintCost, "asistan bedeli düşürmeli");

        for (int i = 0; i < UpgradeTable.MaxTier(UpgradeTable.CatalystId); i++)
        {
            UpgradeService.TryPurchase(UpgradeTable.CatalystId);
            Assert.AreEqual(UpgradeTable.CatalystValues[i], UpgradeService.CatalystLimit(0));
        }

        UpgradeService.TryPurchase(UpgradeTable.ReagentId);
        Assert.AreEqual(UpgradeTable.ReagentValues[0], UpgradeService.ExtraStartingTiles(0));
        Assert.AreEqual(UpgradeTable.ReagentValues[0], UpgradeService.ExtraStartingTiles(2),
                        "serbest modda da çalışır (yalnızca sınav kapalı)");
    }

    [Test]
    public void SinavModundaYukseltmelerKapali()
    {
        SaveService.Data.researchPoints = 100000;
        for (int id = 0; id < UpgradeTable.Count; id++)
            while (UpgradeService.TryPurchase(id) == UpgradeService.PurchaseResult.Ok) { }

        Assert.IsTrue(UpgradeService.ActiveFor(0));
        Assert.IsFalse(UpgradeService.ActiveFor(UpgradeTable.ExamGameMode));

        Assert.Less(UpgradeService.CatalystLimit(0), UpgradeTable.BaseCatalystLimit, "normal modda etkin olmalı");
        Assert.AreEqual(UpgradeTable.BaseCatalystLimit, UpgradeService.CatalystLimit(UpgradeTable.ExamGameMode));
        Assert.AreEqual(0, UpgradeService.ExtraStartingTiles(UpgradeTable.ExamGameMode));

        Assert.Less(UpgradeService.HintBaseCost(0), UpgradeTable.BaseHintCost, "asistan normal modda etkin olmalı");
        Assert.AreEqual(UpgradeTable.BaseHintCost, UpgradeService.HintBaseCost(UpgradeTable.ExamGameMode),
                        "sınav modunda asistan ödeneği çalıştı");
    }

    /// <summary>
    /// Asistan ödeneği oyunda GERÇEKTEN uygulanıyor ve sınavda kapalı: bölüm
    /// yüklenirken <c>GridManager.baseHintCost</c> servisten okunur.
    /// </summary>
    [UnityTest]
    public IEnumerator Asistan_OyundaUygulanir_SinavdaKapali()
    {
        SaveService.Data.researchPoints = 100000;
        while (UpgradeService.TryPurchase(UpgradeTable.AssistantId) == UpgradeService.PurchaseResult.Ok) { }
        int enUcuz = UpgradeTable.AssistantValues[UpgradeTable.AssistantValues.Length - 1];

        foreach (int mod in new[] { 0, UpgradeTable.ExamGameMode })
        {
            SaveService.Data.gameMode = mod;
            SceneManager.LoadScene("Game");
            yield return null;
            yield return new WaitForSeconds(0.3f);

            MonoBehaviour grid = Object.FindObjectsOfType<MonoBehaviour>()
                .FirstOrDefault(m => m.GetType().Name == "GridManager");
            Assert.IsNotNull(grid, "GridManager yok");

            int beklenen = mod == 0 ? enUcuz : UpgradeTable.BaseHintCost;
            Assert.AreEqual(beklenen, Reflect.Get<int>(grid, "baseHintCost"),
                            "mod " + mod + ": oyundaki ipucu taban bedeli yanlış");
        }
    }

    /// <summary>Sınav modu kimliği GridManager'ın kimliğiyle aynı olmak zorunda.</summary>
    [UnityTest]
    public IEnumerator SinavModu_OyundaDaYukseltmeKapali()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSeconds(0.5f);

        MonoBehaviour grid = Object.FindObjectsOfType<MonoBehaviour>()
            .FirstOrDefault(m => m.GetType().Name == "GridManager");
        Assert.IsNotNull(grid, "GridManager yok");

        SaveService.Data.researchPoints = 100000;
        for (int id = 0; id < UpgradeTable.Count; id++)
            while (UpgradeService.TryPurchase(id) == UpgradeService.PurchaseResult.Ok) { }

        Reflect.Set(grid, "currentGameMode", 0);
        int normal = Reflect.Get<int>(grid, "CatalystLimit");
        Reflect.Set(grid, "currentGameMode", UpgradeTable.ExamGameMode);
        int sinav = Reflect.Get<int>(grid, "CatalystLimit");

        Assert.AreEqual(UpgradeTable.CatalystValues[UpgradeTable.CatalystValues.Length - 1], normal);
        Assert.AreEqual(UpgradeTable.BaseCatalystLimit, sinav, "sınav modunda katalizör verimi çalıştı");
    }

    // ===================================================== ölçüm

    private static string OlcumDosyasi()
    {
        string kok = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string yol = Path.Combine(kok, "docs", "upgrade_measurements.json");
        Assert.IsTrue(File.Exists(yol), "docs/upgrade_measurements.json yok (Tools/sim_upgrades.py koşturulmadı)");
        return File.ReadAllText(yol);
    }

    private static int[] Dizi(string json, string ad, string alt)
    {
        Match m = Regex.Match(json, "\"" + ad + "\"\\s*:\\s*\\{\\s*\"prices\"\\s*:\\s*\\[([^\\]]*)\\]\\s*,\\s*" +
                                    "\"values\"\\s*:\\s*\\[([^\\]]*)\\]", RegexOptions.Singleline);
        if (ad == "signature")
            m = Regex.Match(json, "\"signature\"\\s*:\\s*\\{\\s*\"prices\"\\s*:\\s*\\[([^\\]]*)\\]", RegexOptions.Singleline);
        Assert.IsTrue(m.Success, "ölçüm dosyasında tablo yok: " + ad);
        string icerik = alt == "prices" ? m.Groups[1].Value : m.Groups[2].Value;
        return Regex.Matches(icerik, @"-?\d+").Cast<Match>().Select(x => int.Parse(x.Value)).ToArray();
    }

    /// <summary>
    /// Ölçüm CANLI tabloya aittir. Fiyat ya da değer değişip
    /// <c>sim_upgrades.py</c> yeniden koşturulmadıysa test düşer.
    /// </summary>
    [Test]
    public void OlcumDosyasi_CanliTabloyla_AyniTablo()
    {
        string json = OlcumDosyasi();

        CollectionAssert.AreEqual(UpgradeTable.CatalystPrices, Dizi(json, "catalyst", "prices"), "katalizör fiyatı");
        CollectionAssert.AreEqual(UpgradeTable.CatalystValues, Dizi(json, "catalyst", "values"), "katalizör değeri");
        CollectionAssert.AreEqual(UpgradeTable.ReagentPrices, Dizi(json, "reagent", "prices"), "reaktif fiyatı");
        CollectionAssert.AreEqual(UpgradeTable.ReagentValues, Dizi(json, "reagent", "values"), "reaktif değeri");
        CollectionAssert.AreEqual(UpgradeTable.SignaturePrices, Dizi(json, "signature", "prices"), "imza fiyatı");

        // Oyun tarafının taban sayıları da ölçüldükleriyle aynı
        Assert.AreEqual(UpgradeTable.BaseCatalystLimit, int.Parse(Regex.Match(json, "\"base_catalyst\"\\s*:\\s*(\\d+)").Groups[1].Value));
        Assert.AreEqual(UpgradeTable.BaseHintCost, int.Parse(Regex.Match(json, "\"base_hint\"\\s*:\\s*(\\d+)").Groups[1].Value));

        CollectionAssert.AreEqual(UpgradeTable.AssistantPrices, Dizi(json, "assistant", "prices"), "asistan fiyatı");
        CollectionAssert.AreEqual(UpgradeTable.AssistantValues, Dizi(json, "assistant", "values"), "asistan değeri");

        // yedek numune SATILMIYOR (denge analizi de zayıf buldu): ölçümde boş
        Assert.AreEqual(0, Dizi(json, "spare", "prices").Length, "yedek numune satılmıyor");

        int liste = int.Parse(Regex.Match(json, "\"listTotalRp\"\\s*:\\s*(\\d+)").Groups[1].Value);
        Assert.AreEqual(UpgradeTable.ListTotal(), liste, "listenin toplamı ölçümle ayrıştı");
    }

    /// <summary>Satılan her oyun-etkili basamağın ölçülebilir etkisi var; imza kozmetik.</summary>
    [Test]
    public void SatilanHerBasamak_OlculebilirEtkiliyor()
    {
        string json = OlcumDosyasi();

        MatchCollection etkiler = Regex.Matches(json,
            "\"name\"\\s*:\\s*\"([A-Z]\\d)\"\\s*,\\s*\"maxWinGainPp\"\\s*:\\s*(-?[\\d.]+)\\s*,\\s*" +
            "\"maxMoveDrop\"\\s*:\\s*(-?[\\d.]+)\\s*,\\s*\"measurable\"\\s*:\\s*(true|false)");

        int beklenen = UpgradeTable.CatalystValues.Length + UpgradeTable.AssistantValues.Length +
                       UpgradeTable.ReagentValues.Length;
        Assert.AreEqual(beklenen, etkiler.Count, "her satılan basamağın tek başına ölçümü olmalı");

        foreach (Match m in etkiler)
        {
            Debug.Log($"{Tag}_ETKI: {m.Groups[1].Value} kazanma +{m.Groups[2].Value} pp, " +
                      $"hamle -{m.Groups[3].Value} -> {m.Groups[4].Value}");
            Assert.AreEqual("true", m.Groups[4].Value,
                $"{m.Groups[1].Value}: ölçülebilir etkisi yok, satılmamalı");
        }
    }

    [Test]
    public void TumYukseltmelerAcik_HicBolumdeYildiz2Yuzde90uGecmiyor()
    {
        string json = OlcumDosyasi();
        float enYuksek = float.Parse(
            Regex.Match(json, "\"maxStar2PctAllUpgrades\"\\s*:\\s*([\\d.]+)").Groups[1].Value,
            CultureInfo.InvariantCulture);

        Debug.Log($"{Tag}_STAR2: tüm yükseltmeler açık, en yüksek ★2 = %{enYuksek:F1}");
        Assert.LessOrEqual(enYuksek, 90f, "★2 çok kolaylaştı (ECONOMY_PROPOSAL §3.1)");

        // ölçümde HER bölüm için, her iki botta, tüm-açık senaryosu var
        MatchCollection tamSenaryolar = Regex.Matches(json, "\"name\"\\s*:\\s*\"A2\\+C2\\+R1\"");
        Assert.GreaterOrEqual(tamSenaryolar.Count, 2, "tüm-açık senaryosu iki botla da ölçülmeli");
    }

    // ===================================================== asistan ödeneği

    /// <summary>
    /// İlk basamak LİSTENİN EN UCUZ maddesi: iade yok ve ilk seçim bilgisiz
    /// yapılıyor, yanlış ilk seçim pahalı olmamalı (ECONOMY_PROPOSAL 4.2).
    /// </summary>
    [Test]
    public void AsistanIlkBasamagi_ListeninEnUcuzMaddesi()
    {
        int asistanIlk = UpgradeTable.AssistantPrices[0];
        int enUcuz = int.MaxValue;
        for (int id = 0; id < UpgradeTable.Count; id++)
        {
            foreach (int f in UpgradeTable.Prices(id)) enUcuz = Mathf.Min(enUcuz, f);
            if (id == UpgradeTable.AssistantId) continue;
            Assert.Less(asistanIlk, UpgradeTable.Prices(id)[0],
                        "kimlik " + id + " ilk basamağı asistandan ucuz ya da eşit");
        }
        Assert.AreEqual(enUcuz, asistanIlk, "listenin en ucuz basamağı asistanın ilki değil");
    }

    /// <summary>
    /// Asistan ödeneğinin ölçütü KAZANMA ORANI DEĞİL, yardımın bölüm bütçesine
    /// oranıdır (referans bot ipucu kullanmaz). Ölçüm dosyasındaki tablo canlı
    /// tabloyla ve ölçülen kazanılan puanla aynı olmalı; her basamak en az bir
    /// bölümde 3 ipucunun bütçe payını eşik kadar düşürmeli.
    /// </summary>
    [Test]
    public void AsistanOdenegi_ButceOraniylaOlculur_HerBasamakPayiDusuruyor()
    {
        string json = OlcumDosyasi();

        Match kazanilan = Regex.Match(json, "\"budget\"\\s*:\\s*\\{\\s*\"earned\"\\s*:\\s*\\[([^\\]]*)\\]",
                                      RegexOptions.Singleline);
        Assert.IsTrue(kazanilan.Success, "ölçüm dosyasında bütçe tablosu yok (sim_upgrades.py)");
        int[] earned = Regex.Matches(kazanilan.Groups[1].Value, @"\d+").Cast<Match>()
                            .Select(m => int.Parse(m.Value)).ToArray();
        CollectionAssert.AreEqual(ResearchTable.MeasuredLevelScores, earned,
                                  "bütçe ölçümü başka bir kazanılan-puan tablosuyla yapılmış");

        MatchCollection satirlar = Regex.Matches(json,
            "\"name\"\\s*:\\s*\"(TABAN|A\\d)\"\\s*,\\s*\"hintBase\"\\s*:\\s*(\\d+)\\s*,\\s*" +
            "\"hintCosts\"\\s*:\\s*\\[[^\\]]*\\]\\s*,\\s*\"first\"\\s*:\\s*\\[([^\\]]*)\\]\\s*,\\s*" +
            "\"three\"\\s*:\\s*\\[([^\\]]*)\\]", RegexOptions.Singleline);

        int[] beklenenTaban = new[] { UpgradeTable.BaseHintCost }.Concat(UpgradeTable.AssistantValues).ToArray();
        Assert.AreEqual(beklenenTaban.Length, satirlar.Count, "her basamak için bütçe satırı olmalı");

        float[] Sayilar(string s) => Regex.Matches(s, @"-?\d+(\.\d+)?").Cast<Match>()
            .Select(m => float.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();

        float[] tabanUc = null;
        for (int k = 0; k < satirlar.Count; k++)
        {
            Match m = satirlar[k];
            int taban = int.Parse(m.Groups[2].Value);
            Assert.AreEqual(beklenenTaban[k], taban, m.Groups[1].Value + ": ipucu taban bedeli canlı tabloyla ayrıştı");

            float[] ilk = Sayilar(m.Groups[3].Value);
            float[] uc = Sayilar(m.Groups[4].Value);
            Assert.AreEqual(earned.Length, ilk.Length);

            for (int li = 0; li < earned.Length; li++)
            {
                Assert.AreEqual(100f * taban / earned[li], ilk[li], 0.11f,
                                m.Groups[1].Value + " L" + (li + 1) + ": ilk ipucu oranı");
                int toplam = taban * UpgradeTable.MaxHints * (UpgradeTable.MaxHints + 1) / 2;
                Assert.AreEqual(100f * toplam / earned[li], uc[li], 0.11f,
                                m.Groups[1].Value + " L" + (li + 1) + ": 3 ipucu oranı");
            }

            if (k == 0) { tabanUc = uc; continue; }

            float enCokDusus = 0f;
            for (int li = 0; li < earned.Length; li++) enCokDusus = Mathf.Max(enCokDusus, tabanUc[li] - uc[li]);
            Debug.Log($"{Tag}_BUTCE: {m.Groups[1].Value} ({taban}) 3 ipucu payı en çok -{enCokDusus:F1} puan");
            Assert.GreaterOrEqual(enCokDusus, 5f, m.Groups[1].Value + ": bütçe payını düşürmüyor, satılmamalı");
        }
    }
}
