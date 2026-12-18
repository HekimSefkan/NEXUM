using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// ARAŞTIRMA PUANI KURALLARININ ÖLÇÜMÜ (Faz 2 / 2.6).
///
/// Sahne GEREKMEZ: <c>ResearchService</c> kendi derlemesinde. Oyun içi
/// bağlanma noktaları (kazanma ekranı, geri alma) <c>ResearchWiringTests</c>
/// içinde.
///
/// En önemli iddia <see cref="Degismez_BakiyePlusHarcanan_DefterlerdenTureyenEsit"/>:
/// RP'nin İKİNCİ BİR DEFTERİ YOK — bakiye + harcanan, XP'nin defterlerinden
/// türetilen toplama her zaman eşit. Bu eşitlik her kaynakta ayrı ayrı ve
/// karışık bir oyun akışında ölçülür.
/// </summary>
public class ResearchTests : NexumTestBase
{
    private const string Tag = "NEXUM_RP_TEST";

    private const int QuizBank = 36;
    private const int RecipeTotal = 21;
    private const int LevelCount = 7;

    private string yedek;

    [SetUp]
    public void TemizKayit()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
        SaveService.Data.xpBackfillDone = 1;
        SaveService.Data.rpBackfillDone = 1;
        XpSources.Varsayilana();
        ResearchSources.Varsayilana();
    }

    [TearDown]
    public void GeriYukle()
    {
        XpSources.Varsayilana();
        ResearchSources.Varsayilana();
        SaveService.ImportRaw(yedek);
    }

    private static void EsitlikKontrol(string nerede)
    {
        int tureyen = ResearchService.Derive(RecipeTotal);
        int bakiye = ResearchService.Balance;
        int harcanan = UpgradeService.SpentTotal();
        Debug.Log($"{Tag}_ESITLIK[{nerede}]: bakiye {bakiye} + harcanan {harcanan} = " +
                  $"{bakiye + harcanan} / defterlerden {tureyen}");
        Assert.AreEqual(tureyen, bakiye + harcanan,
            $"{nerede}: bakiye + harcanan defterlerden türeyene eşit değil (ikinci defter kaçtı)");
    }

    // ===================================================== kaynaklar

    [Test]
    public void Kaynaklar_TablodakiTutariVeriyor()
    {
        int xpHak = ProgressionTable.LevelClearXp + ProgressionService.ScoreXp(100);
        ProgressionService.AwardLevelComplete(0, 100);
        Assert.AreEqual(ResearchTable.LevelRp(0, xpHak), ResearchService.Balance, "bölüm RP'si");
        Assert.GreaterOrEqual(ResearchService.Balance, ResearchTable.LevelClearRp);
        EsitlikKontrol("bolum");

        int once = ResearchService.Balance;
        Reflect.Call("RecipeBook", "Discover", "Tile_H_Tile_O");
        ProgressionService.AwardRecipeDiscovery("Tile_H_Tile_O");
        Assert.AreEqual(ResearchTable.RecipeRp, ResearchService.Balance - once, "tarif RP'si");
        EsitlikKontrol("tarif");

        once = ResearchService.Balance;
        ProgressionService.AwardQuizCorrect("Soru_1", QuizBank);
        Assert.AreEqual(ResearchTable.QuizRp, ResearchService.Balance - once, "quiz RP'si");
        EsitlikKontrol("quiz");

        once = ResearchService.Balance;
        StarService.Record(0, StarRules.Complete, 5);
        Assert.AreEqual(ResearchTable.StarRp, ResearchService.Balance - once, "yıldız RP'si");
        EsitlikKontrol("yildiz");

        once = ResearchService.Balance;
        Assert.IsTrue(Badges.TryEarn(Badges.FirstSynthesis));
        Assert.AreEqual(ResearchTable.BadgeRp, ResearchService.Balance - once, "rozet RP'si");
        EsitlikKontrol("rozet");
    }

    [Test]
    public void KapaliKaynakRpVermiyor()
    {
        ResearchSources.LevelComplete = false;
        ResearchSources.RecipeDiscovery = false;
        ResearchSources.QuizCorrect = false;
        ResearchSources.Stars = false;
        ResearchSources.Badges = false;

        ProgressionService.AwardLevelComplete(0, 500);
        ProgressionService.AwardRecipeDiscovery("Tile_H_Tile_O");
        ProgressionService.AwardQuizCorrect("Soru_1", QuizBank);
        StarService.Record(0, StarRules.All, 5);
        Badges.TryEarn(Badges.FirstSynthesis);

        Assert.AreEqual(0, ResearchService.Balance, "RP bayrağı kapalı kaynak RP verdi");
        Assert.Greater(ProgressionService.Xp, 0, "XP tarafı çalışmaya devam etmeli");
    }

    /// <summary>XP vermeyen olay RP de vermez: iki ekonomi AYNI çiftlik korumasını kullanıyor.</summary>
    [Test]
    public void XpKaynagiKapaliysaRpDeVermiyor()
    {
        XpSources.LevelComplete = false;
        XpSources.RecipeDiscovery = false;
        XpSources.QuizCorrect = false;
        XpSources.Stars = false;

        ProgressionService.AwardLevelComplete(0, 500);
        ProgressionService.AwardRecipeDiscovery("Tile_H_Tile_O");
        ProgressionService.AwardQuizCorrect("Soru_1", QuizBank);
        StarService.Record(0, StarRules.All, 5);

        Assert.AreEqual(0, ResearchService.Balance);
    }

    /// <summary>
    /// Günlük bulmaca 3.4'te AÇILDI (XP ve RP bayrağı ikisi birlikte); ansiklopedi
    /// kaynağı tabloda TANIMLI ama bayrak kapalı (Faz 4).
    /// </summary>
    [Test]
    public void Kaynaklar_DailyAcik_EncyclopediaKapali()
    {
        Assert.IsTrue(ResearchSources.DailyPuzzle, "günlük RP bayrağı kapalı");
        Assert.IsTrue(XpSources.DailyPuzzle, "günlük XP bayrağı kapalı: RP XP'siz açık kalamaz");
        Assert.IsFalse(ResearchSources.EncyclopediaRead);
        Assert.Greater(DailyRewardTable.LiveRp, 0);
        Assert.Greater(ResearchTable.EncyclopediaRp, 0);
    }

    // ===================================================== çiftlik

    [Test]
    public void BolumCiftligi_AyniSonucIkinciKezRpVermiyor()
    {
        ProgressionService.AwardLevelComplete(3, 281);
        int ilk = ResearchService.Balance;
        Assert.Greater(ilk, 0);

        ProgressionService.AwardLevelComplete(3, 281);
        ProgressionService.AwardLevelComplete(3, 100);
        Assert.AreEqual(ilk, ResearchService.Balance, "aynı/daha kötü sonuç RP verdi");
        EsitlikKontrol("ciftlik");
    }

    /// <summary>
    /// Daha iyi sonuç yalnızca FARKI verir ve fark TAVANDA durur: puan payı
    /// bölüm başına sınırlı, yoksa "en iyi sonuç" defteriyle RP'nin arz
    /// tavanı tanımsız kalırdı.
    /// </summary>
    [Test]
    public void BolumPuanPayi_TavandaDurur_XpDurmaz()
    {
        int bolum = 3;
        int tavan = ResearchTable.ScoreCap(bolum);

        ProgressionService.AwardLevelComplete(bolum, 5);
        int dusuk = ResearchService.Balance;
        Assert.AreEqual(ResearchTable.LevelClearRp, dusuk, "5 puan: yalnızca bölüm bonusu");

        ProgressionService.AwardLevelComplete(bolum, 281);
        int orta = ResearchService.Balance;
        Assert.AreEqual(ResearchTable.LevelClearRp + tavan, orta, "ölçülen ortalama: tam tavan");

        int xpOnce = ProgressionService.Xp;
        ProgressionService.AwardLevelComplete(bolum, 5000);
        Assert.AreEqual(orta, ResearchService.Balance, "tavan aşıldı: RP artmamalı");
        Assert.Greater(ProgressionService.Xp, xpOnce, "XP tavansız: olağanüstü oyun XP kazanmaya devam eder");
        EsitlikKontrol("tavan");
    }

    [Test]
    public void QuizBirSoruBirKez_BankaTavani()
    {
        ProgressionService.AwardQuizCorrect("Soru_1", QuizBank);
        ProgressionService.AwardQuizCorrect("Soru_1", QuizBank);
        Assert.AreEqual(ResearchTable.QuizRp, ResearchService.Balance, "aynı soru iki kez ödedi");

        // banka tavanı: ödenen sayı banka boyutuna ulaşınca yenisi ödemez
        SaveService.Data.quizXpPaid = QuizBank;
        int once = ResearchService.Balance;
        ProgressionService.AwardQuizCorrect("Soru_YENI", QuizBank);
        Assert.AreEqual(once, ResearchService.Balance, "banka tavanı aşıldı");
    }

    [Test]
    public void Yildiz_YalnizcaYeniBitlerOder()
    {
        StarService.Record(0, StarRules.Complete, 9);
        Assert.AreEqual(ResearchTable.StarRp, ResearchService.Balance);

        StarService.Record(0, StarRules.Complete, 9);
        Assert.AreEqual(ResearchTable.StarRp, ResearchService.Balance, "aynı yıldız iki kez ödendi");

        StarService.Record(0, StarRules.Complete | StarRules.UnderMoveLimit, 7);
        Assert.AreEqual(2 * ResearchTable.StarRp, ResearchService.Balance, "yalnızca yeni bit ödenmeli");
        EsitlikKontrol("yildiz2");
    }

    [Test]
    public void Rozet_BirKez_KapaliRozetOdemez()
    {
        Badges.TryEarn(Badges.FirstSynthesis);
        Badges.TryEarn(Badges.FirstSynthesis);
        Assert.AreEqual(ResearchTable.BadgeRp, ResearchService.Balance);

        // verisi olmayan (kapalı) rozet reddedilir ve RP yazmaz
        bool kapaliVar = Badges.All.Any(r => !r.available);
        Assert.IsTrue(kapaliVar, "tabloda kapalı rozet yok: bu kontrolün konusu kalmadı");

        string kapaliAnahtar = Badges.All.First(r => !r.available).key;
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("verisi olmayan rozet"));
        Assert.IsFalse(Badges.TryEarn(kapaliAnahtar));
        Assert.AreEqual(ResearchTable.BadgeRp, ResearchService.Balance, "kapalı rozet RP verdi");
        EsitlikKontrol("rozet2");
    }

    // ===================================================== değişmez

    [Test]
    public void Degismez_BakiyePlusHarcanan_DefterlerdenTureyenEsit()
    {
        // karışık bir oyun akışı: bölümler, tarifler, quiz, yıldız, rozet, harcama
        object katalog = Reflect.Call("RecipeCatalog", "Load");
        List<string> anahtarlar = new List<string>();
        foreach (object e in (System.Collections.IEnumerable)Reflect.Get(katalog, "entries"))
            anahtarlar.Add((string)Reflect.Get(e, "key"));
        Assert.AreEqual(RecipeTotal, anahtarlar.Count);

        int[] puan = { 57, 56, 82, 281, 209, 298, 389 };
        for (int i = 0; i < LevelCount; i++)
        {
            ProgressionService.AwardLevelComplete(i, puan[i]);
            ProgressionService.AwardLevelComplete(i, puan[i] / 2);   // daha kötü
            StarService.Record(i, StarRules.Complete | (i % 2 == 0 ? StarRules.NoHelp : 0), 10 + i);
            EsitlikKontrol("bolum" + i);
        }

        foreach (string k in anahtarlar)
        {
            if ((bool)Reflect.Call("RecipeBook", "Discover", k)) ProgressionService.AwardRecipeDiscovery(k);
        }
        EsitlikKontrol("tarifler");

        for (int q = 0; q < QuizBank; q++) ProgressionService.AwardQuizCorrect("Soru_" + q, QuizBank);
        EsitlikKontrol("quiz");

        SaveService.Data.totalSynthesis = 5;
        Badges.Evaluate(RecipeTotal, true);
        EsitlikKontrol("rozetler");

        // harcama: iki basamak al, değişmez korunur
        Assert.AreEqual(UpgradeService.PurchaseResult.Ok, UpgradeService.TryPurchase(UpgradeTable.CatalystId));
        EsitlikKontrol("alim1");
        Assert.AreEqual(UpgradeService.PurchaseResult.Ok, UpgradeService.TryPurchase(UpgradeTable.ReagentId));
        EsitlikKontrol("alim2");

        // bir kaynak daha gelirse bakiye artar, değişmez yine korunur
        StarService.Record(0, StarRules.All, 4);
        EsitlikKontrol("sonra");
    }

    // ===================================================== arz ve liste

    [Test]
    public void Tavanlar_OlculenPuandanTureyen_VeRankTablosuylaAyni()
    {
        Assert.AreEqual(LevelCount, ResearchTable.ScoreRpCaps.Length);
        Assert.AreEqual(LevelCount, ResearchTable.MeasuredLevelScores.Length);

        for (int i = 0; i < LevelCount; i++)
        {
            Assert.AreEqual(ResearchTable.MeasuredLevelScores[i] / 25, ResearchTable.ScoreRpCaps[i],
                $"bölüm {i + 1}: tavan ölçülen ortalamanın /25'i değil");
        }

        // XP rütbe eşiklerinin dayandığı ölçümle AYNI dizi: iki ölçüm ayrışamaz.
        FieldInfo f = typeof(RankTableTests).GetField("BolumPuani",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(f, "RankTableTests.BolumPuani bulunamadı");
        CollectionAssert.AreEqual((int[])f.GetValue(null), ResearchTable.MeasuredLevelScores,
            "RP tavanının ölçümü, rütbe eşiğinin ölçümünden ayrıştı");
    }

    [Test]
    public void ListeArzinYuzde90ileYuzde100Arasinda()
    {
        int bolum = Reflect.Call<int>("ProgressionBootstrap", "LevelCount");
        int tarif = Reflect.Call<int>("ProgressionBootstrap", "RecipeCount");
        int quiz = Reflect.Call<int>("ProgressionBootstrap", "QuizCount");
        // Günlük rozetler SONLU arzın dışında (yenilenebilir kaynak, 3.4).
        int rozet = Badges.FiniteAvailableCount;

        int tavan = ResearchTable.SupplyCeiling(bolum, tarif, quiz, rozet);
        int liste = UpgradeTable.ListTotal();
        Debug.Log($"{Tag}_ARZ: bolum {bolum} tarif {tarif} quiz {quiz} rozet {rozet} -> tavan {tavan}, " +
                  $"liste {liste} (%{100f * liste / tavan:F1})");

        Assert.AreEqual(LevelCount, bolum);
        Assert.AreEqual(RecipeTotal, tarif);
        Assert.AreEqual(QuizBank, quiz);
        Assert.LessOrEqual(liste, tavan, "liste arzı aşıyor: %100'de bile alınamayan madde var");
        Assert.GreaterOrEqual(liste * 10, tavan * 9, "liste arzın %90'ının altında: para birimi susar");
    }

    // ===================================================== göç ve onarım

    [Test]
    public void Goc_SurumAltidanYediye_TotalScoreKaybolur_RpDefterdenKurulur()
    {
        SaveService.ImportRaw("{\"saveVersion\":6,\"maxLevelUnlocked\":4,\"unlockedLevel\":3," +
                              "\"quizCorrect\":5,\"totalScore\":999,\"recipeBackfillDone\":1}");
        SaveData d = SaveService.Data;
        Assert.AreEqual(SaveService.CurrentVersion, d.saveVersion);
        Assert.AreEqual(0, d.rpBackfillDone, "göç adımı RP hesaplamaz, bayrağı kurar");
        Assert.AreEqual(0, d.researchPoints);
        Assert.IsFalse(SaveService.ExportRaw().Contains("totalScore"), "totalScore kayıtta kaldı");

        Reflect.Call("ProgressionBootstrap", "Run");

        d = SaveService.Data;
        Assert.AreEqual(1, d.rpBackfillDone);
        // 3 tamamlanan bölüm: bölüm bonusu + ilk yıldız (puan payı verilmez) + 5 quiz
        int en_az = 3 * ResearchTable.LevelClearRp + 3 * ResearchTable.StarRp + 5 * ResearchTable.QuizRp;
        Assert.GreaterOrEqual(ResearchService.Balance, en_az);
        int recipeCount = Reflect.Call<int>("ProgressionBootstrap", "RecipeCount");
        Assert.AreEqual(ResearchService.Derive(recipeCount),
                        ResearchService.Balance + UpgradeService.SpentTotal());

        int bakiye = ResearchService.Balance;
        Reflect.Call("ProgressionBootstrap", "Run");
        Assert.AreEqual(bakiye, ResearchService.Balance, "ikinci açılış RP ekledi (çift sayım)");
    }

    [Test]
    public void Onarim_BozukRpVeBasamaklariKirpiliyor()
    {
        SaveService.ImportRaw("{\"saveVersion\":7,\"researchPoints\":-50,\"rpBackfillDone\":9," +
                              "\"upgradeTiers\":[99,-3,9,7]}");
        SaveData d = SaveService.Data;
        Assert.GreaterOrEqual(d.researchPoints, 0);
        Assert.That(d.rpBackfillDone, Is.InRange(0, 1));

        Assert.AreEqual(UpgradeTable.MaxTier(UpgradeTable.CatalystId),
                        UpgradeService.TierOf(UpgradeTable.CatalystId), "tablonun üstü kırpılmalı");
        Assert.AreEqual(0, UpgradeService.TierOf(UpgradeTable.AssistantId), "negatif basamak 0 olmalı");
        Assert.AreEqual(UpgradeTable.MaxTier(UpgradeTable.ReagentId),
                        UpgradeService.TierOf(UpgradeTable.ReagentId), "tablonun üstü kırpılmalı");
        Assert.AreEqual(UpgradeTable.MaxTier(UpgradeTable.SignatureId),
                        UpgradeService.TierOf(UpgradeTable.SignatureId));
    }

    // ===================================================== ölü anahtar

    /// <summary>
    /// 2.5'te harita düğümleri yeniden kuruldu ve <c>mainmenu.level1..7.text_tmp</c>
    /// anahtarları öksüz kaldı. Kodda ve iki dil dosyasında yok olmaları gerekir.
    /// </summary>
    [Test]
    public void OluAnahtarlar_KodtaVeSozluktedeYok()
    {
        string kok = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
        System.Text.RegularExpressions.Regex desen =
            new System.Text.RegularExpressions.Regex(@"mainmenu\.level[1-7]\.text_tmp");

        foreach (string dosya in System.IO.Directory.GetFiles(
                     System.IO.Path.Combine(kok, "Assets", "Scripts"), "*.cs",
                     System.IO.SearchOption.AllDirectories))
        {
            Assert.IsFalse(desen.IsMatch(System.IO.File.ReadAllText(dosya)),
                "koddaki ölü anahtar başvurusu: " + dosya);
        }

        foreach (string dil in new[] { "tr", "en" })
        {
            string yol = System.IO.Path.Combine(kok, "Assets", "Data", "Localization", dil + ".json");
            Assert.IsFalse(desen.IsMatch(System.IO.File.ReadAllText(yol)), $"{dil}.json'da ölü anahtar var");
        }
    }
}
