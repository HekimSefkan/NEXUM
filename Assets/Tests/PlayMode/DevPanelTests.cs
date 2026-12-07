using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// GELİŞTİRİCİ PANELİ (2.3 eki) — kaydı ayarlar, kuralları DELMEZ.
///
/// Panelin tek vaadi şu: "yalnızca kaydı ayarlar". Bu vaat ölçülmezse
/// sessizce bozulur — paneli genişleten biri XP'yi
/// <c>ProgressionService.AwardLevelComplete</c> ile vermeyi daha kolay
/// bulur, o da çiftlik defterini (<c>levelXpGranted</c>) yazar ve aynı
/// bölümü tekrar bitirmek XP vermeye başlar. Bu test o yolu kapatıyor:
/// panel bir şey yazdıktan SONRA çiftlik defterleri ve ömür boyu sayaçlar
/// bit bit aynı kalmak zorunda.
///
/// <c>DevPanel</c> yalnızca <c>UNITY_EDITOR || DEVELOPMENT_BUILD</c> içinde
/// derlendiği için yansımayla bulunur; bulunamazsa test DÜŞER (sessiz
/// geçmez), çünkü PlayMode testi Editor'de koşar ve orada tip VARDIR.
/// Yayında olmadığı ayrıca <c>NexumTestGates</c> ile ölçülüyor.
/// </summary>
public class DevPanelTests
{
    private const string Tag = "NEXUM_DEVPANELTEST";

    private string yedek;

    private static System.Type Tip
    {
        get
        {
            System.Type t = System.Type.GetType("DevPanel, Assembly-CSharp");
            Assert.IsNotNull(t, "DevPanel bulunamadı (Assembly-CSharp). " +
                "#if UNITY_EDITOR || DEVELOPMENT_BUILD koruması mı kaldırıldı, " +
                "yoksa dosya mı taşındı?");
            return t;
        }
    }

    /// <summary>Oyundaki bölüm sayısı; StatsIntegrity Assembly-CSharp'ta.</summary>
    private static int BolumSayisi()
    {
        return Reflect.Call<int>("StatsIntegrity", "LevelCount");
    }

    private static void Cagir(string ad, params object[] args)
    {
        MethodInfo m = Tip.GetMethod(ad, BindingFlags.Public | BindingFlags.Static);
        Assert.IsNotNull(m, "DevPanel." + ad + " yok");
        m.Invoke(null, args);
    }

    [SetUp]
    public void SetUp()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ResetAll();
    }

    [TearDown]
    public void TearDown()
    {
        SaveService.ImportRaw(yedek);
    }

    // ------------------------------------------------------------ açılış

    [Test]
    public void AcKapat_BayragiCeviriyor()
    {
        PropertyInfo acik = Tip.GetProperty("Acik", BindingFlags.Public | BindingFlags.Static);
        Assert.IsNotNull(acik, "DevPanel.Acik yok");

        Cagir("Kapat");
        Assert.IsFalse((bool)acik.GetValue(null), "başlangıçta kapalı olmalı");

        Cagir("Ac");
        Assert.IsTrue((bool)acik.GetValue(null), "Ac() açmalı");

        Cagir("Kapat");
        Assert.IsFalse((bool)acik.GetValue(null), "Kapat() kapatmalı");
    }

    // --------------------------------------------------- açılış hareketi

    [Test]
    public void Hareket_BesinciDokunustaAciliyor()
    {
        Cagir("HareketiSifirla");

        for (int i = 1; i <= 4; i++)
        {
            Assert.IsFalse(Tetikledi(i * 0.2f),
                i + ". dokunuşta açılmamalı (eşik 5)");
        }

        Assert.IsTrue(Tetikledi(1.0f), "5. dokunuşta açılmalı");
        Assert.IsFalse(Tetikledi(1.2f), "sayaç sıfırlanmalı, 6. dokunuş tetiklememeli");
    }

    [Test]
    public void Hareket_PencereDolunca_SayacSifirlaniyor()
    {
        Cagir("HareketiSifirla");

        Tetikledi(0f);
        Tetikledi(0.2f);
        Tetikledi(0.4f);
        Tetikledi(0.6f);

        // Pencere 3 sn: beşinci dokunuş geç gelirse sayma BAŞTAN başlar,
        // yani yavaş yavaş beş kez dokunmak paneli açmaz.
        Assert.IsFalse(Tetikledi(10f), "pencere dolduktan sonraki dokunuş açmamalı");

        for (int i = 1; i <= 3; i++) Assert.IsFalse(Tetikledi(10f + i * 0.2f));
        Assert.IsTrue(Tetikledi(10.8f), "yeni pencerede 5. dokunuş açmalı");
    }

    private static bool Tetikledi(float zaman)
    {
        MethodInfo m = Tip.GetMethod("DokunusuIsle", BindingFlags.Public | BindingFlags.Static);
        Assert.IsNotNull(m, "DevPanel.DokunusuIsle yok");
        return (bool)m.Invoke(null, new object[] { zaman });
    }

    // ------------------------------------------- çiftlik defteri delinmiyor

    [Test]
    public void XpYazmak_CiftlikDefterineDokunmuyor()
    {
        SaveData d = SaveService.Data;
        d.levelXpGranted = new List<int> { 60, 0, 0 };
        d.quizXpAwarded = new List<string> { "soru_1" };
        d.quizXpPaid = 12;
        SaveService.MarkDirty();

        Cagir("XpYaz", 4000);

        d = SaveService.Data;
        Assert.AreEqual(4000, d.xp, "XP yazılmalı");
        Assert.AreEqual(new[] { 60, 0, 0 }, d.levelXpGranted.ToArray(),
            "levelXpGranted DEĞİŞMEMELİ: panel XP'yi doğrudan yazar, " +
            "bölüm bitirme yolunu taklit etmez");
        Assert.AreEqual(new[] { "soru_1" }, d.quizXpAwarded.ToArray(),
            "quizXpAwarded değişmemeli");
        Assert.AreEqual(12, d.quizXpPaid, "quizXpPaid değişmemeli");

        Debug.Log($"{Tag}: xp={d.xp} rütbe={ProgressionService.RankIndex + 1} " +
                  $"defter={d.levelXpGranted.Count} quizXpPaid={d.quizXpPaid}");
    }

    [Test]
    public void HicbirYazma_OmurBoyuSayaclariOynatmiyor()
    {
        SaveData d = SaveService.Data;
        d.totalSynthesis = 41;
        d.totalAccidents = 3;
        d.quizCorrect = 7;
        d.quizAttempts = 9;
        d.totalScore = 1234;
        d.discoveredRecipes = new List<string> { "H+H" };
        SaveService.MarkDirty();

        Cagir("XpYaz", 1500);
        Cagir("BolumAc", 5);
        Cagir("YildizMaskesi", 2, StarRules.All);
        Cagir("RozetAyarla", Badges.FirstSynthesis, true);
        Cagir("KutlamayiSifirla");

        d = SaveService.Data;
        Assert.AreEqual(41, d.totalSynthesis, "TotalSynthesis oynadı");
        Assert.AreEqual(3, d.totalAccidents, "TotalAccidents oynadı");
        Assert.AreEqual(7, d.quizCorrect, "QuizCorrect oynadı");
        Assert.AreEqual(9, d.quizAttempts, "QuizAttempts oynadı");
        Assert.AreEqual(1234, d.totalScore, "TotalScore oynadı");
        Assert.AreEqual(1, d.discoveredRecipes.Count, "discoveredRecipes oynadı");
    }

    // ------------------------------------------------------------ bölüm

    [Test]
    public void BolumAc_SinirinUstuneKirpiliyor()
    {
        int bolumSayisi = BolumSayisi();
        Assert.Greater(bolumSayisi, 0, "bölüm sayısı okunamadı (RecipeCatalog)");

        Cagir("BolumAc", bolumSayisi + 50);

        SaveData d = SaveService.Data;
        Assert.AreEqual(bolumSayisi, d.maxLevelUnlocked,
            "var olmayan bölüm açık görünemez (StatsIntegrity kırpması)");
        Assert.LessOrEqual(d.unlockedLevel, bolumSayisi - 1, "unlockedLevel kırpılmalı");

        Debug.Log($"{Tag}: bölüm sayısı {bolumSayisi}, " +
                  $"yazılan {bolumSayisi + 50} -> max={d.maxLevelUnlocked} " +
                  $"unlocked={d.unlockedLevel}");
    }

    // ------------------------------------------------------------ yıldız

    [Test]
    public void YildizMaskesi_BitKaldirabiliyor()
    {
        Cagir("YildizMaskesi", 0, StarRules.All);
        Assert.AreEqual(StarRules.Count, StarRules.CountOf(StarService.StarsFor(0)),
            "üç yıldız yazılmalı");

        Cagir("YildizMaskesi", 0, StarRules.Complete);
        int maske = StarService.StarsFor(0);
        Assert.IsTrue(StarRules.Has(maske, StarRules.Complete), "1. yıldız kalmalı");
        Assert.IsFalse(StarRules.Has(maske, StarRules.UnderMoveLimit),
            "panel bit KALDIRABİLMELİ: StarService.Record yalnızca OR ile " +
            "biriktirdiği için yıldızı geri almanın tek yolu listeye yazmak");

        Debug.Log($"{Tag}: maske {maske} ({StarRules.CountOf(maske)} yıldız)");
    }

    // ------------------------------------------------------------ rozet

    [Test]
    public void Rozet_VerisiOlmayaniVermiyor()
    {
        // available = false olan rozet panelden de kazanılamaz; BadgeTable
        // bunu hata olarak loglar, o yüzden log beklentisi kuruluyor.
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
            "verisi olmayan rozet reddedildi"));

        Cagir("RozetAyarla", Badges.Streak7, true);
        Assert.IsFalse(Badges.IsEarned(Badges.Streak7),
            "Faz 3 rozeti panelden kazanılamaz: oyunun üretemeyeceği bir " +
            "kayıt doğardı");
    }

    [Test]
    public void Rozet_VerilipGeriAlinabiliyor()
    {
        Cagir("RozetAyarla", Badges.ThreeStars, true);
        Assert.IsTrue(Badges.IsEarned(Badges.ThreeStars), "rozet verilmeli");

        Cagir("RozetAyarla", Badges.ThreeStars, false);
        Assert.IsFalse(Badges.IsEarned(Badges.ThreeStars), "rozet geri alınmalı");
    }

    // ------------------------------------------------------------ sıfırlama

    [Test]
    public void KaydiSifirla_HerSeyiSiliyor()
    {
        Cagir("XpYaz", 2400);
        Cagir("BolumAc", 4);
        Cagir("RozetAyarla", Badges.FirstSynthesis, true);
        SaveService.Data.playerName = "Olcum";
        SaveService.MarkDirty();
        SaveService.Flush();

        Cagir("KaydiSifirla");

        SaveData d = SaveService.Data;
        Assert.AreEqual(0, d.xp, "XP sıfırlanmalı");
        Assert.AreEqual(0, d.badges.Count, "rozetler silinmeli");
        Assert.IsTrue(string.IsNullOrEmpty(d.playerName), "profil silinmeli");
    }

    // --------------------------------------------- sahnede izi olmamalı

    [UnityTest]
    public IEnumerator SahnedeKayitliIzBirakmiyor()
    {
        // Panel sahneye obje KOYMAZ: yayın sürümünde script derlenmediği
        // için kayıtlı sahnedeki bir obje "missing script" olurdu.
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.3f);

        foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
        {
            // Çalışma zamanında kurulan gizli host SAYILMAZ (HideAndDontSave).
            if (go.hideFlags != HideFlags.None) continue;
            Assert.AreNotEqual("DevPanel", go.name,
                "panel sahneye obje bırakmış: yayın sürümünde missing script olur");
        }
    }
}
