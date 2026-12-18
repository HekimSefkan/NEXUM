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
public class DevPanelTests : NexumTestBase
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

    private static object Cagir(string ad, params object[] args)
    {
        MethodInfo m = Tip.GetMethod(ad, BindingFlags.Public | BindingFlags.Static);
        Assert.IsNotNull(m, "DevPanel." + ad + " yok");
        return m.Invoke(null, args);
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

    /// <summary>
    /// İLERLEME YAZMALARI ömür boyu sayaçları oynatmaz.
    ///
    /// Buradaki çağrı listesi bilerek EKSİK: 2.4'ün "tüm bileşikleri
    /// keşfet" düğmesi <c>discoveredRecipes</c>'i YAZAR (vitrini cihazda
    /// dolu görmenin tek yolu) ve kendi testiyle ölçülür
    /// (<see cref="LabDugmeleri_XpVeCiftlikDefterineDokunmuyor"/>).
    /// Listeye yeni bir yazma eklenirse buraya da eklenir.
    /// </summary>
    [Test]
    public void HicbirYazma_OmurBoyuSayaclariOynatmiyor()
    {
        SaveData d = SaveService.Data;
        d.totalSynthesis = 41;
        d.totalAccidents = 3;
        d.quizCorrect = 7;
        d.quizAttempts = 9;
        d.discoveredRecipes = new List<string> { "H+H" };
        SaveService.MarkDirty();

        Cagir("XpYaz", 1500);
        Cagir("BolumAc", 5);
        Cagir("YildizMaskesi", 2, StarRules.All);
        Cagir("RozetAyarla", Badges.FirstSynthesis, true);
        Cagir("KutlamayiSifirla");
        Cagir("EnIyiHamle", 2, 19);                 // 2.5
        Cagir("HaritaDurumu", 1);                   // 2.5: hazır durum

        d = SaveService.Data;
        Assert.AreEqual(41, d.totalSynthesis, "TotalSynthesis oynadı");
        Assert.AreEqual(3, d.totalAccidents, "TotalAccidents oynadı");
        Assert.AreEqual(7, d.quizCorrect, "QuizCorrect oynadı");
        Assert.AreEqual(9, d.quizAttempts, "QuizAttempts oynadı");
        Assert.AreEqual(1, d.discoveredRecipes.Count, "discoveredRecipes oynadı");
    }

    /// <summary>
    /// 2.5: HARİTA HAZIR DURUMLARI. Panel ilerlemeyi doğrudan yazıyor
    /// (<c>levelStars</c> + <c>levelBestMoves</c>), ama XP defterlerine
    /// DOKUNMUYOR — yoksa cihazda haritaya bakmak için kurulan bir durum
    /// oyuncunun XP geçmişini de uyduruyor olurdu.
    /// </summary>
    [Test]
    public void HaritaHazirDurumlari_XpDefterineDokunmuyor()
    {
        SaveData d = SaveService.Data;
        d.xp = 777;
        d.levelXpGranted = new List<int> { 60, 0, 0 };
        d.quizXpAwarded = new List<string> { "soru_1" };
        d.quizXpPaid = 20;
        SaveService.MarkDirty();

        Cagir("HaritaDurumu", 3);

        d = SaveService.Data;
        int bolumSayisi = BolumSayisi();

        Debug.Log($"{Tag}: ★★★ durumu -> yıldız {string.Join(",", d.levelStars)} " +
                  $"hamle {string.Join(",", d.levelBestMoves)} xp={d.xp}");

        Assert.AreEqual(777, d.xp, "XP oynadı");
        Assert.AreEqual(new[] { 60, 0, 0 }, d.levelXpGranted.ToArray(), "bölüm XP defteri oynadı");
        Assert.AreEqual(new[] { "soru_1" }, d.quizXpAwarded.ToArray(), "quiz XP defteri oynadı");
        Assert.AreEqual(20, d.quizXpPaid, "quiz XP toplamı oynadı");

        for (int i = 0; i < bolumSayisi; i++)
        {
            Assert.AreEqual(StarRules.All, StarService.StarsFor(i),
                $"B{i + 1} üç yıldızlı değil");
            Assert.Greater(StarService.BestMoves(i), 0, $"B{i + 1} en iyi hamlesi yok");
            Assert.LessOrEqual(StarService.BestMoves(i), StarRules.MoveLimit(i),
                $"B{i + 1} hamle sınırını aşıyor ama ★★★ görünüyor");
        }

        // YENİ durumu her şeyi geri alır (düğmeler tek yönlü değil).
        Cagir("HaritaDurumu", 0);
        d = SaveService.Data;
        Assert.AreEqual(0, StarService.StarsFor(0), "yeni oyuncu durumunda yıldız kaldı");
        Assert.AreEqual(0, StarService.BestMoves(0), "yeni oyuncu durumunda hamle kaldı");
        Assert.AreEqual(1, d.maxLevelUnlocked, "yeni oyuncuda yalnız 1. bölüm açık olmalı");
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

        Cagir("RozetAyarla", Badges.Encyclopedia, true);
        Assert.IsFalse(Badges.IsEarned(Badges.Encyclopedia),
            "Faz 4 rozeti panelden kazanılamaz: oyunun üretemeyeceği bir " +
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

    // ------------------------------------------------- 2.4 laboratuvarım

    /// <summary>
    /// LABORATUVARIM DÜĞMELERİ: "tüm bileşikleri keşfet" defteri doldurur
    /// ama XP'ye ve çiftlik defterlerine DOKUNMAZ; "görüldü bilgisini
    /// sıfırla" yalnızca mührü siler, ÜRETİM kaydını değil.
    ///
    /// Tarif XP'si keşfin kendisinden değil GridManager'ın ayrı
    /// <c>AwardRecipeDiscovery</c> çağrısından geliyor; bu ayrım bozulursa
    /// panel 21 tarif × 30 XP = 630 XP'yi sessizce dağıtırdı.
    /// </summary>
    [Test]
    public void LabDugmeleri_XpVeCiftlikDefterineDokunmuyor()
    {
        SaveData d = SaveService.Data;
        d.xp = 250;
        d.levelXpGranted = new List<int> { 60, 0, 0 };
        d.quizXpAwarded = new List<string> { "soru_1" };
        d.quizXpPaid = 12;
        d.totalSynthesis = 41;
        d.xpBackfillDone = 1;
        SaveService.MarkDirty();

        int yeni = (int)Cagir("TumBilesikleriKesfet");

        d = SaveService.Data;
        int toplamTarif = Reflect.Prop<int>("RecipeBook", "TotalCount");
        int vitrin = Reflect.Prop<int>("Collection", "TotalCount");

        Debug.Log($"{Tag}_LAB: +{yeni} tarif -> defter {d.discoveredRecipes.Count}/" +
                  $"{toplamTarif}, xp={d.xp}, vitrin=" +
                  $"{Reflect.Prop<int>("Collection", "ProducedCount")}/{vitrin}");

        Assert.AreEqual(toplamTarif, yeni, "düğme bütün tarifleri keşfetmedi");
        Assert.AreEqual(toplamTarif, d.discoveredRecipes.Count);
        Assert.AreEqual(vitrin, Reflect.Prop<int>("Collection", "ProducedCount"),
            "vitrin dolmadı");

        Assert.AreEqual(250, d.xp, "keşif düğmesi XP dağıttı");
        Assert.AreEqual(new[] { 60, 0, 0 }, d.levelXpGranted.ToArray(),
            "levelXpGranted değişti");
        Assert.AreEqual(new[] { "soru_1" }, d.quizXpAwarded.ToArray(),
            "quizXpAwarded değişti");
        Assert.AreEqual(12, d.quizXpPaid, "quizXpPaid değişti");
        Assert.AreEqual(41, d.totalSynthesis, "totalSynthesis değişti");

        // İkinci kez: yineleme eklemez (defterin kendi kuralı).
        Assert.AreEqual(0, (int)Cagir("TumBilesikleriKesfet"),
            "aynı tarif ikinci kez keşif sayıldı");

        // Görüldü kaydı: mühür silinir, üretim kaydı yerinde kalır.
        Reflect.Call("Collection", "RunSeenBackfillOnce");
        Assert.IsNotEmpty(SaveService.Data.seenCompounds, "mühür yazılamadı");

        Cagir("GorulduKaydiniSifirla");

        d = SaveService.Data;
        Debug.Log($"{Tag}_LAB: muhur sifirlandi -> muhurlu={d.seenCompounds.Count}, " +
                  $"defter={d.discoveredRecipes.Count}, xp={d.xp}");

        Assert.IsEmpty(d.seenCompounds, "görüldü kaydı silinmedi");
        Assert.AreEqual(toplamTarif, d.discoveredRecipes.Count,
            "mühür sıfırlama ÜRETİM kaydını da sildi");
        Assert.AreEqual(vitrin, Reflect.Prop<int>("Collection", "ProducedCount"),
            "mühür sıfırlama vitrini boşalttı");
        Assert.AreEqual(250, d.xp, "mühür sıfırlama XP'yi oynattı");
    }

    /// <summary>
    /// 2.6: RP yazmak ve yükseltmeleri sıfırlamak DEFTERLERE dokunmaz:
    /// XP defterleri ve yıldız maskeleri aynı kalır, yalnızca bakiye ve
    /// basamaklar değişir. Sıfırlamadan sonra bakiye + harcanan değişmezi
    /// korunur (RP'nin ikinci defteri yok).
    /// </summary>
    [Test]
    public void RpAraclari_DefterlereDokunmaz_DegismezKorunur()
    {
        SaveService.Data.levelXpGranted = new System.Collections.Generic.List<int> { 90, 0, 0 };
        SaveService.Data.levelStars = new System.Collections.Generic.List<int> { 1, 0, 0 };
        int xp = SaveService.Data.xp;

        Cagir("RpYaz", 500);
        Assert.AreEqual(500, ResearchService.Balance);
        Assert.AreEqual(UpgradeService.PurchaseResult.Ok, UpgradeService.TryPurchase(UpgradeTable.CatalystId));
        Assert.Greater(UpgradeService.TierOf(UpgradeTable.CatalystId), 0);

        Cagir("YukseltmeleriSifirla");
        Assert.AreEqual(0, UpgradeService.TierOf(UpgradeTable.CatalystId), "basamak sıfırlanmadı");
        Assert.AreEqual(0, UpgradeService.SpentTotal());

        int tarif = Reflect.Call<int>("ProgressionBootstrap", "RecipeCount");
        Assert.AreEqual(ResearchService.Derive(tarif), ResearchService.Balance + UpgradeService.SpentTotal(),
            "sıfırlama sonrası bakiye + harcanan defterlerden türeyene eşit değil");

        Assert.AreEqual(xp, SaveService.Data.xp, "RP aracı XP'ye dokundu");
        Assert.AreEqual(90, SaveService.Data.levelXpGranted[0], "RP aracı bölüm XP defterine dokundu");
        Assert.AreEqual(1, SaveService.Data.levelStars[0], "RP aracı yıldız maskesine dokundu");

        Cagir("RpYaz", -40);
        Assert.AreEqual(0, ResearchService.Balance, "negatif RP yazılabildi");
    }

    // ------------------------------------------------ günlük bulmaca araçları (3.3)

    private static void SaatiTemizle()
    {
        Cagir("SaatiGercegeDondur");
        Reflect.SetField("DailyClock", "current", null);
    }

    private static Nexum.Daily.DailyDate Bugun()
    {
        return (Nexum.Daily.DailyDate)Reflect.Prop("DailyClock", "LocalToday");
    }

    /// <summary>Sahte saat: ±1 gün, ±1 ay ve gerçeğe dönüş. Kayda saat yazılmaz.</summary>
    [Test]
    public void SahteSaat_GunVeAyKaydirir_GercegeDoner()
    {
        try
        {
            SaatiTemizle();
            Nexum.Daily.DailyDate gercek = Bugun();

            Cagir("SaatiGunKaydir", 1);
            Assert.AreEqual(gercek.AddDays(1), Bugun(), "+1 gün");
            Cagir("SaatiGunKaydir", -1);
            Cagir("SaatiGunKaydir", -1);
            Assert.AreEqual(gercek.AddDays(-1), Bugun(), "-1 gün");

            Cagir("SaatiGercegeDondur");
            Assert.AreEqual(gercek, Bugun(), "gerçek saate dönmedi");
            Assert.AreEqual(0, (int)Tip.GetProperty("SaatKaydirmaGunu").GetValue(null));

            Cagir("SaatiAyKaydir", 1);
            Nexum.Daily.DailyDate sonraki = Bugun();
            int beklenenAy = gercek.Month % 12 + 1;
            int beklenenYil = gercek.Month == 12 ? gercek.Year + 1 : gercek.Year;
            Assert.AreEqual(beklenenYil, sonraki.Year, "+1 ay: yıl");
            Assert.AreEqual(beklenenAy, sonraki.Month, "+1 ay: ay");
            Assert.AreEqual(System.Math.Min(gercek.Day, Nexum.Daily.DailyDate.DaysInMonth(beklenenYil, beklenenAy)),
                sonraki.Day, "+1 ay: gün ayın uzunluğuna kırpılır");

            Cagir("SaatiAyKaydir", -1);
            Assert.AreEqual(gercek.Month, Bugun().Month, "-1 ay geri getirir");
        }
        finally { SaatiTemizle(); }
    }

    /// <summary>
    /// Sahte saat KORUMAYI DELMEZ: geri kaydırılan saat gerçek kuralla karşılaşır
    /// (MaxSeenUtc), seri ilerlemez. Panel yalnızca saati değiştirir.
    /// </summary>
    [Test]
    public void SahteSaat_GeriKaydirma_KorumayaTakilir()
    {
        try
        {
            SaatiTemizle();
            Cagir("SaatiGunKaydir", 3);                       // ileri: yeni en yüksek UTC gözlenir
            Reflect.Call("DailyProgress", "Refresh");

            Cagir("SaatiGunKaydir", -2);                      // 2 gün geri
            Assert.IsTrue((bool)Reflect.Prop("DailyProgress", "ClockRolledBack"),
                "geri kaydırma saat geri alma korumasını tetiklemeli");

            Reflect.Call("DailyProgress", "RecordSolved", Bugun());
            Assert.AreEqual(0, (int)Reflect.Prop("DailyProgress", "CurrentStreak"),
                "korumaya takılan gün seriyi ilerletemez");
            Assert.IsTrue((bool)Reflect.Call("DailyProgress", "IsSolved", Bugun()),
                "ama takvime yine işlenir");
        }
        finally { SaatiTemizle(); }
    }

    [Test]
    public void SeriyiSifirla_OncekiCozumlerVeEnUzunKalir()
    {
        try
        {
            SaatiTemizle();
            SaveService.Data.streakCurrent = 3;
            SaveService.Data.streakLongest = 5;
            SaveService.Data.streakLastDay = Bugun().ToString();
            SaveService.Data.dailySolvedDays.Add(Bugun().ToString());

            Cagir("SeriyiSifirla");

            Assert.AreEqual(0, SaveService.Data.streakCurrent, "şu anki seri sıfırlanmalı");
            Assert.AreEqual(5, SaveService.Data.streakLongest, "en uzun seri KALIR");
            Assert.AreEqual(1, SaveService.Data.dailySolvedDays.Count, "çözülen günler KALIR");
        }
        finally { SaatiTemizle(); }
    }

    [Test]
    public void NumuneyiYenile_BuAyinHakkiGeriGelir_DigerAylarDegismez()
    {
        try
        {
            SaatiTemizle();
            Nexum.Daily.DailyDate bugun = Bugun();
            string buAy = bugun.Year.ToString("D4") + "-" + bugun.Month.ToString("D2");
            string baskaAy = (bugun.Year - 1).ToString("D4") + "-" + bugun.Month.ToString("D2");
            SaveService.Data.freezeUsedMonths.Clear();
            SaveService.Data.freezeUsedMonths.Add(buAy);
            SaveService.Data.freezeUsedMonths.Add(baskaAy);
            Assert.IsFalse((bool)Reflect.Prop("DailyProgress", "FreezeAvailableThisMonth"), "kullanılmış görünmeli");

            Cagir("NumuneyiYenile");

            Assert.IsTrue((bool)Reflect.Prop("DailyProgress", "FreezeAvailableThisMonth"), "bu ayın hakkı geri gelmeli");
            CollectionAssert.Contains(SaveService.Data.freezeUsedMonths, baskaAy, "başka ayın kaydına dokunulmamalı");
        }
        finally { SaatiTemizle(); }
    }
}
