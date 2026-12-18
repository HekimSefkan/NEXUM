using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Nexum.Daily;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// BULMACA OYUN EKRANLARI (Faz 3 / 3.2) — ölçümler.
///
///  1. GERÇEK SAHNEDE ÇÖZÜM: üreteçin doğruladığı çözüm Game sahnesinde,
///     bulmaca modunda, gerçek <c>GridManager.Shift</c> ile oynanır; durum
///     ÇÖZÜLDÜ olur, sayılan hamle çözümün uzunluğudur, sonuç kartı açılır.
///  2. İZOLASYON: beş türün hepsi çözülür (ve bir başarısız + tekrar deneme
///     yapılır); kayıt (bellekteki JSON ve diskteki ham metin) BİREBİR aynı.
///  3. BAŞARISIZLIK: hamle sınırı dolunca kart açılır; TEKRAR DENE tahtayı
///     baştan kurar, sınırsız, ceza yok.
///  4. REGRESYON: bulmaca modundan çıkınca normal bölüm eskisi gibi (hedefler,
///     doğma, HUD).
///  5. Izgarasız türlerin seçenekleri deterministik ve katalogdan.
/// </summary>
public class PuzzleModeTests : NexumTestBase
{
    private const string Tag = "NEXUM_PUZZLE_TEST";

    private string saveBackup;
    private DailyCatalog cat;

    private static readonly Vector2[] Dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        saveBackup = SaveService.ExportRaw();
        SaveService.Data.selectedLevel = 0;
        SaveService.SetTutorialRead(0);
        // Ön koşul diske de yazılsın: izolasyon testi "diskteki kayıt" ile "bellekteki kayıt"ı ayrı ayrı karşılaştırır;
        // yazılmazsa bulmacanın ilk Flush'ı bu ön koşulu diske geçirir ve bulmaca değişikliği gibi görünür.
        SaveService.Flush();
        cat = Reflect.Call<DailyCatalog>("DailyService", "Catalog");
        Reflect.Call("PuzzleMode", "End");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Reflect.Call("PuzzleMode", "End");
        Reflect.SetField("DailyClock", "current", null);
        SaveService.ImportRaw(saveBackup);
        yield return null;
    }

    // ------------------------------------------------------------- yardımcılar

    private static DailyDate Epoch()
    {
        DailyDate d;
        Assert.IsTrue(DailyDate.TryParse("2027-01-01", out d));
        return d;
    }

    /// <summary>Epoch'tan başlayarak istenen türün <paramref name="sira"/>. bulmacası.</summary>
    private DailyResult Find(DailyPuzzleType type, int sira)
    {
        DailyDate d = Epoch();
        for (int i = 0; i < 400; i++)
        {
            DailyResult r = DailyGenerator.Generate(d.AddDays(i), cat);
            if (r.Puzzle.Type != type) continue;
            if (sira-- == 0) return r;
        }
        Assert.Fail("bulmaca bulunamadı: " + type);
        return null;
    }

    private IEnumerator LoadGameInPuzzleMode(DailyPuzzle p)
    {
        Reflect.Call("PuzzleMode", "Begin", p);
        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSeconds(0.8f);
    }

    private static MonoBehaviour Grid()
    {
        MonoBehaviour g = Object.FindObjectsOfType<MonoBehaviour>().FirstOrDefault(m => m.GetType().Name == "GridManager");
        Assert.IsNotNull(g, "GridManager yok");
        return g;
    }

    private static string State() { return Reflect.Prop("PuzzleMode", "Current").ToString(); }
    private static int Moves() { return (int)Reflect.Prop("PuzzleMode", "MovesUsed"); }

    private static string[] ReadBoard(MonoBehaviour grid)
    {
        List<Transform> cells = Reflect.Get<List<Transform>>(grid, "cells");
        string[] sonuc = new string[16];
        for (int i = 0; i < 16; i++)
        {
            sonuc[i] = "";
            // Yok edilmeyi bekleyen taşlar hâlâ çocuk: yalnızca etkin olanlar sayılır
            for (int c = 0; c < cells[i].childCount; c++)
            {
                Transform t = cells[i].GetChild(c);
                if (t.gameObject.activeInHierarchy) { sonuc[i] = t.name.Replace("(Clone)", "").Trim(); break; }
            }
        }
        return sonuc;
    }

    private static void RealShift(MonoBehaviour grid, int dir)
    {
        Reflect.Call(grid, "Shift", Dirs[dir]);
    }

    private IEnumerator PlaySolution(MonoBehaviour grid, DailyResult r)
    {
        foreach (int dir in r.Solution)
        {
            RealShift(grid, dir);
            yield return null;
        }
        yield return null;
    }

    /// <summary>Çözülmeyecek hareketlerle bulmacayı başarısızlığa sürükler.</summary>
    private IEnumerator DriveToFailure(MonoBehaviour grid)
    {
        int[] desen = { 0, 2, 1, 3 };   // yukarı, sol, aşağı, sağ
        for (int i = 0; i < 400 && State() == "Playing"; i++)
        {
            RealShift(grid, desen[i % 4]);
            yield return null;
        }
        yield return null;
    }

    private static string SaveJson() { return Mask(JsonUtility.ToJson(SaveService.Data)); }

    /// <summary>
    /// 3.3'ten itibaren bulmaca modu kayda günlük alanları, 3.4'ten itibaren ayrıca
    /// yalnızca günlük ödül alanlarını (XP, RP, rozet, ödenen günler, tamamlanan aylar,
    /// numune stoğu) yazabilir. Karşılaştırmadan önce bu alanlar sıfırlanır: geri kalan
    /// HER ŞEY (keşif, sentez, yıldız, bölüm verisi) birebir aynı olmalı.
    /// Alan listesi tek yerde (<c>DailyFields</c>); birisi bulmaca moduna başka
    /// bir kayıt yazdırırsa JSON farklı çıkar ve test düşer.
    /// </summary>
    private static string Mask(string json)
    {
        SaveData d = JsonUtility.FromJson<SaveData>(json);
        d.dailySolvedDays = new List<string>();
        d.streakCurrent = 0;
        d.streakLongest = 0;
        d.streakLastDay = "";
        d.freezeUsedMonths = new List<string>();
        d.latestUtcSeconds = 0;
        d.freezeNoticePending = 0;
        // 3.4: ödül alanları (XP, RP, rozet, ödenen günler, tamamlanan aylar, numune stoğu).
        // Keşif, toplam sentez, yıldız, bölüm verisi, quiz, ömür boyu sayaçlar MASKELENMEZ.
        d.xp = 0;
        d.researchPoints = 0;
        d.badges = new List<string>();
        d.dailyRewardDays = new List<string>();
        d.dailyRewardLiveDays = new List<string>();
        d.completedMonths = new List<string>();
        d.freezeStock = 0;
        return JsonUtility.ToJson(d);
    }

    // ===================================================== 1. gerçek sahnede çözüm

    [UnityTest]
    public IEnumerator GercekSahnede_UreteccinCozumu_BulmacayiCozer_UcIzgaraTuru()
    {
        DailyPuzzleType[] turler =
        {
            DailyPuzzleType.TargetSynthesis, DailyPuzzleType.MissingRecipe, DailyPuzzleType.Chain,
        };

        foreach (DailyPuzzleType tur in turler)
        {
            for (int sira = 0; sira < 3; sira++)
            {
                DailyResult r = Find(tur, sira);
                yield return LoadGameInPuzzleMode(r.Puzzle);

                MonoBehaviour grid = Grid();
                string ne = $"{tur} #{sira} {r.Puzzle.Date}";

                // Tahta üreteçten gelen SABİT tahta
                CollectionAssert.AreEqual(r.Puzzle.Board, ReadBoard(grid), ne + " başlangıç tahtası");
                Assert.AreEqual("Playing", State(), ne);
                Assert.AreEqual(0, Moves(), ne);

                yield return PlaySolution(grid, r);

                Assert.AreEqual("Solved", State(), ne + " çözülmedi");
                Assert.AreEqual(r.Solution.Length, Moves(), ne + " kazandıran hamle de sayılmalı");
                Assert.LessOrEqual(Moves(), r.Puzzle.MoveLimit, ne);

                // Hedef sayaçları bulmacanın hedefleri
                var levelManager = Object.FindObjectsOfType<MonoBehaviour>().First(m => m.GetType().Name == "LevelManager");
                var levels = (System.Collections.IList)Reflect.Get(levelManager, "levels");
                int idx = (int)Reflect.Get(levelManager, "currentLevelIndex");
                var goals = (System.Collections.IList)Reflect.Get(levels[idx], "levelGoals");
                Assert.AreEqual(r.Puzzle.Goals.Count, goals.Count, ne);
                for (int g = 0; g < goals.Count; g++)
                {
                    int target = (int)Reflect.Get(goals[g], "targetAmount");
                    int cur = (int)Reflect.Get(goals[g], "currentAmount");
                    Assert.AreEqual(r.Puzzle.Goals[g].Amount, target, ne);
                    Assert.GreaterOrEqual(cur, target, ne + " hedef tamamlanmamış");
                }

                // Normal bölüm kazanma ekranı AÇILMAMALI; bulmaca sonuç kartı açılmalı
                yield return new WaitForSeconds(0.8f);
                var ui = Object.FindObjectsOfType<MonoBehaviour>().First(m => m.GetType().Name == "UIManager");
                var winPanel = (GameObject)Reflect.Get(ui, "winPanel");
                Assert.IsFalse(winPanel.activeInHierarchy, ne + " normal kazanma ekranı açıldı");

                var result = Object.FindObjectsOfType<MonoBehaviour>(true).First(m => m.GetType().Name == "PuzzleResultPanel");
                Assert.IsTrue(result.gameObject.activeInHierarchy, ne + " sonuç kartı açılmadı");
                var title = Reflect.Get<TMPro.TextMeshProUGUI>(result, "titleText");
                Assert.AreEqual(Loc.Get(CodeStrings.PuzzleSolvedTitle), title.text, ne);
            }
        }
    }

    [UnityTest]
    public IEnumerator BulmacaModunda_UstBantGorunur_NormalHudGizli_EksikTarifSatiriYalnizEksikTarifte()
    {
        foreach (DailyPuzzleType tur in new[] { DailyPuzzleType.TargetSynthesis, DailyPuzzleType.MissingRecipe })
        {
            DailyResult r = Find(tur, 0);
            yield return LoadGameInPuzzleMode(r.Puzzle);

            var hud = Object.FindObjectsOfType<MonoBehaviour>(true).First(m => m.GetType().Name == "PuzzleHud");
            var bar = Reflect.Get<GameObject>(hud, "bar");
            Assert.IsTrue(bar.activeInHierarchy, "üst bant açık olmalı");

            Assert.AreEqual(PuzzleTypeName(tur), Reflect.Get<TMPro.TextMeshProUGUI>(hud, "typeText").text);
            StringAssert.Contains(r.Puzzle.Number.ToString(), Reflect.Get<TMPro.TextMeshProUGUI>(hud, "numberText").text);
            StringAssert.Contains(r.Puzzle.Date.ToString(), Reflect.Get<TMPro.TextMeshProUGUI>(hud, "numberText").text);
            Assert.AreEqual(Reflect.MovesUsedOfLimit(0, r.Puzzle.MoveLimit),
                            Reflect.Get<TMPro.TextMeshProUGUI>(hud, "movesText").text, "hamle sayacı tek biçim");

            var hidden = Reflect.Get<TMPro.TextMeshProUGUI>(hud, "hiddenRecipeText");
            Assert.AreEqual(tur == DailyPuzzleType.MissingRecipe, hidden.gameObject.activeInHierarchy,
                            "eksik tarif satırı yalnız eksik tarifte");
            if (tur == DailyPuzzleType.MissingRecipe)
            {
                // Tarif defterindeki "? + ? → ?" dili: sembol "?" üç kez
                Assert.AreEqual(3, hidden.text.Count(c => c == '?'), hidden.text);
                StringAssert.Contains("NexumSymbols", hidden.text, "ok sprite'ı ReactionText'ten gelmeli");
            }

            foreach (GameObject go in Reflect.Get<GameObject[]>(hud, "hiddenInPuzzle"))
            {
                Assert.IsFalse(go.activeInHierarchy, "bulmacada gizli olmalı: " + go.name);
            }

            // Bulmacada yardım yok: ipucu ve geri alma çağrıları sessizce yok sayılır
            MonoBehaviour grid = Grid();
            Assert.AreEqual(0, (int)Reflect.Get(grid, "currentUndoLimit"));
            Assert.AreEqual(0, (int)Reflect.Get(grid, "currentGameMode"), "oyun modu Normal olmalı");
        }
    }

    private static string PuzzleTypeName(DailyPuzzleType t)
    {
        return (string)Reflect.Call("PuzzleMode", "TypeName", t);
    }

    // ===================================================== 3. başarısızlık + tekrar dene

    [UnityTest]
    public IEnumerator HamleSiniriDolunca_KartAcilir_TekrarDene_TahtayiBastanKurar_SinirsizCeza_Yok()
    {
        bool basarisizGordum = false;

        for (int sira = 0; sira < 6 && !basarisizGordum; sira++)
        {
            DailyResult r = Find(DailyPuzzleType.Chain, sira);
            yield return LoadGameInPuzzleMode(r.Puzzle);
            MonoBehaviour grid = Grid();

            yield return DriveToFailure(grid);
            if (State() != "Failed") continue;   // tesadüfen çözüldü: sıradaki bulmaca

            basarisizGordum = true;
            string reason = Reflect.Prop("PuzzleMode", "Reason").ToString();
            Assert.That(reason == "OutOfMoves" || reason == "Stuck", reason);
            Assert.LessOrEqual(Moves(), r.Puzzle.MoveLimit);
            if (reason == "OutOfMoves") Assert.AreEqual(r.Puzzle.MoveLimit, Moves());

            yield return new WaitForSeconds(0.8f);
            var result = Object.FindObjectsOfType<MonoBehaviour>(true).First(m => m.GetType().Name == "PuzzleResultPanel");
            Assert.IsTrue(result.gameObject.activeInHierarchy, "başarısızlık kartı açılmalı");
            string beklenen = reason == "Stuck" ? CodeStrings.PuzzleStuckTitle : CodeStrings.PuzzleOutOfMovesTitle;
            Assert.AreEqual(Loc.Get(beklenen), Reflect.Get<TMPro.TextMeshProUGUI>(result, "titleText").text);

            // Girdi kilitli: başarısız bulmacada hamle SAYILMAZ
            int onceki = Moves();
            RealShift(grid, 0);
            yield return null;
            Assert.AreEqual(onceki, Moves());

            // TEKRAR DENE: aynı sahne, tahta BAŞTAN, sayaç sıfır, deneme 2
            Reflect.Call(result, "Retry");
            yield return null;
            yield return new WaitForSeconds(0.8f);

            grid = Grid();
            Assert.AreEqual("Playing", State());
            Assert.AreEqual(0, Moves());
            Assert.AreEqual(2, (int)Reflect.Prop("PuzzleMode", "Attempt"));
            CollectionAssert.AreEqual(r.Puzzle.Board, ReadBoard(grid), "tekrar denemede tahta baştan kurulmalı");

            // Ve sınırsız: bu kez çöz
            yield return PlaySolution(grid, r);
            Assert.AreEqual("Solved", State(), "tekrar denemede de çözülebilmeli");
        }

        Assert.IsTrue(basarisizGordum, "hiçbir bulmaca başarısızlığa sürüklenemedi (test deseni)");
    }

    // ===================================================== 2. izolasyon

    [UnityTest]
    public IEnumerator Izolasyon_BesTur_Cozulunce_KayitBirebirAyniKalir()
    {
        // Isınma: normal sahneleri bir kez yükle (tek seferlik göçler/doldurmalar yazılsın)
        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSeconds(0.8f);
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        // Sahte saat: bulmaca günleri epoch sonrası, yani "bugün" onların ilerisinde
        // olmalı ki arşiv çözümü deftere işlensin (günlük alanlar GERÇEKTEN yazılsın).
        DailyDate bugun = Epoch().AddDays(500);
        Reflect.SetField("DailyClock", "current",
            System.Activator.CreateInstance(Reflect.Type("FixedDailyClock"), bugun,
                                            (long)bugun.UnixDays * 86400L + 43200L));

        string jsonOnce = SaveJson();
        string hamOnce = Mask(SaveService.ExportRaw());

        // --- üç ızgara türü
        foreach (DailyPuzzleType tur in new[] { DailyPuzzleType.TargetSynthesis, DailyPuzzleType.MissingRecipe, DailyPuzzleType.Chain })
        {
            DailyResult r = Find(tur, 0);
            yield return LoadGameInPuzzleMode(r.Puzzle);
            yield return PlaySolution(Grid(), r);
            Assert.AreEqual("Solved", State(), tur.ToString());
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(jsonOnce, SaveJson(), $"{tur}: bellekteki kayıt değişti");
            Assert.AreEqual(hamOnce, Mask(SaveService.ExportRaw()), $"{tur}: diskteki kayıt değişti");
        }

        // --- bir başarısızlık + tekrar dene
        {
            DailyResult r = Find(DailyPuzzleType.Chain, 1);
            yield return LoadGameInPuzzleMode(r.Puzzle);
            yield return DriveToFailure(Grid());
            yield return new WaitForSeconds(0.8f);
            Reflect.Call(Object.FindObjectsOfType<MonoBehaviour>(true).First(m => m.GetType().Name == "PuzzleResultPanel"), "Retry");
            yield return null;
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(jsonOnce, SaveJson(), "başarısızlık/tekrar: bellekteki kayıt değişti");
            Assert.AreEqual(hamOnce, Mask(SaveService.ExportRaw()), "başarısızlık/tekrar: diskteki kayıt değişti");
        }

        // --- iki ızgarasız tür (ana menüdeki panel): yanlış + doğru cevap
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        foreach (DailyPuzzleType tur in new[] { DailyPuzzleType.FormulaRiddle, DailyPuzzleType.FindTheAccident })
        {
            DailyResult r = Find(tur, 0);
            var panel = Object.FindObjectsOfType<MonoBehaviour>(true).First(m => m.GetType().Name == "PuzzlePanel");
            Assert.IsTrue(Reflect.Call<bool>(panel, "Open", r.Puzzle), tur.ToString());

            int dogru = (int)Reflect.Get(panel, "CorrectIndex");
            int yanlis = (dogru + 1) % (int)Reflect.Get(panel, "OptionCount");

            Reflect.Call(panel, "Choose", yanlis);
            Assert.IsFalse((bool)Reflect.Get(panel, "Solved"), "yanlış cevap çözmemeli");
            Reflect.Call(panel, "Choose", dogru);
            Assert.IsTrue((bool)Reflect.Get(panel, "Solved"), tur.ToString());
            yield return new WaitForSeconds(0.4f);

            Assert.AreEqual(jsonOnce, SaveJson(), $"{tur}: bellekteki kayıt değişti");
            Assert.AreEqual(hamOnce, Mask(SaveService.ExportRaw()), $"{tur}: diskteki kayıt değişti");
            Reflect.Call(panel, "Close");
        }

        // Günlük alanlar GERÇEKTEN yazıldı (maske boşuna her şeyi yutmuyor):
        // beş tür çözüldü -> beş arşiv günü takvimde; arşiv olduğu için seri 0.
        Assert.AreEqual(5, SaveService.Data.dailySolvedDays.Count, "beş çözüm takvime işlenmeli");
        Assert.AreEqual(0, SaveService.Data.streakCurrent, "arşiv çözümü seriyi artırmaz");
        Assert.AreNotEqual(0L, SaveService.Data.latestUtcSeconds);
    }

    // ===================================================== 4. regresyon

    [UnityTest]
    public IEnumerator BulmacadanCikinca_NormalBolum_EskisiGibi()
    {
        // Normal bölümün hedefleri (bulmacadan ÖNCE)
        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        var lm0 = Object.FindObjectsOfType<MonoBehaviour>().First(m => m.GetType().Name == "LevelManager");
        List<string> hedefOnce = GoalSignature(lm0);
        int baslangicTasi = Object.FindObjectsOfType<MonoBehaviour>().Count(m => m.GetType().Name == "GridManager") == 1
            ? CountTiles(Grid()) : -1;
        Assert.IsFalse((bool)Reflect.Prop("PuzzleMode", "Active"), "normal oyunda bulmaca modu kapalı olmalı");

        // Bulmaca modu
        DailyResult r = Find(DailyPuzzleType.TargetSynthesis, 0);
        yield return LoadGameInPuzzleMode(r.Puzzle);
        Assert.IsTrue((bool)Reflect.Prop("PuzzleMode", "Active"));
        yield return PlaySolution(Grid(), r);

        // Çıkış: sonuç kartının ANA MENÜ eylemi
        var result = Object.FindObjectsOfType<MonoBehaviour>(true).First(m => m.GetType().Name == "PuzzleResultPanel");
        Reflect.Call(result, "Exit");
        yield return null;
        yield return new WaitForSeconds(0.8f);
        Assert.IsFalse((bool)Reflect.Prop("PuzzleMode", "Active"), "ana menüye dönünce mod kapanmalı");

        // Normal bölüme geri dön
        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        Assert.IsFalse((bool)Reflect.Prop("PuzzleMode", "Active"));
        var lm = Object.FindObjectsOfType<MonoBehaviour>().First(m => m.GetType().Name == "LevelManager");
        CollectionAssert.AreEqual(hedefOnce, GoalSignature(lm), "normal bölüm hedefleri değişmiş");
        Assert.AreEqual(baslangicTasi, CountTiles(Grid()), "normal bölümün başlangıç taşı sayısı değişmiş");
        Assert.AreEqual(SaveService.Data.gameMode, (int)Reflect.Get(Grid(), "currentGameMode"));

        var hud = Object.FindObjectsOfType<MonoBehaviour>(true).First(m => m.GetType().Name == "PuzzleHud");
        Assert.IsFalse(Reflect.Get<GameObject>(hud, "bar").activeInHierarchy, "üst bant normal bölümde kapalı olmalı");
        foreach (GameObject go in Reflect.Get<GameObject[]>(hud, "hiddenInPuzzle"))
        {
            Assert.IsTrue(go.activeInHierarchy, "normal bölümde görünür olmalı: " + go.name);
        }

        // Doğma çalışıyor: birleşmesiz hamleler tahtaya taş ekler
        int once = CountTiles(Grid());
        for (int i = 0; i < 6; i++)
        {
            RealShift(Grid(), i % 4);
            yield return new WaitForSeconds(0.45f);
        }
        Assert.Greater(CountTiles(Grid()) + 1, once, "normal bölümde doğma çalışmalı");
    }

    private static List<string> GoalSignature(MonoBehaviour levelManager)
    {
        var levels = (System.Collections.IList)Reflect.Get(levelManager, "levels");
        int idx = (int)Reflect.Get(levelManager, "currentLevelIndex");
        var goals = (System.Collections.IList)Reflect.Get(levels[idx], "levelGoals");
        List<string> sig = new List<string>();
        foreach (object g in goals)
        {
            GameObject prefab = (GameObject)Reflect.Get(g, "targetPrefab");
            sig.Add(prefab.name + "x" + Reflect.Get(g, "targetAmount"));
        }
        return sig;
    }

    private static int CountTiles(MonoBehaviour grid)
    {
        return ReadBoard(grid).Count(s => s.Length > 0);
    }

    // ===================================================== 5. ızgarasız seçenekler (saf)

    [Test]
    public void FormulBilmecesi_730Gun_SecenekDeterministik_TekDogru_CeldiriciAtomlariFarkli()
    {
        DailyDate d = Epoch();
        int sinanan = 0;
        for (int i = 0; i < 730; i++)
        {
            DailyPuzzle p = DailyGenerator.Generate(d.AddDays(i), cat).Puzzle;
            if (p.Type != DailyPuzzleType.FormulaRiddle) continue;
            sinanan++;

            int dogru1, dogru2;
            string[] a = DailyChoices.FormulaOptions(p, cat, out dogru1);
            string[] b = DailyChoices.FormulaOptions(p, cat, out dogru2);
            CollectionAssert.AreEqual(a, b, p.Date + " seçenekler belirli olmalı");
            Assert.AreEqual(dogru1, dogru2);

            Assert.AreEqual(DailyChoices.FormulaOptionCount, a.Length);
            Assert.AreEqual(a.Length, a.Distinct().Count(), "seçenekler birbirinden farklı");
            Assert.AreEqual(p.Goals[0].Tile, a[dogru1]);

            int[] hedefAtom = cat.Tile(cat.IdOf(p.Goals[0].Tile)).Atoms;
            for (int k = 0; k < a.Length; k++)
            {
                if (k == dogru1) continue;
                DailyTile t = cat.Tile(cat.IdOf(a[k]));
                Assert.IsFalse(t.Unstable, "çeldirici kararlı olmalı: " + a[k]);
                Assert.IsFalse(t.Atoms.SequenceEqual(hedefAtom), $"{p.Date}: çeldirici {a[k]} ipucuyla aynı atomlara sahip");
            }
        }
        Assert.Greater(sinanan, 100);
    }

    [Test]
    public void KazayiBul_730Gun_KayitPanelYuvasinaSigar_GercekUrunVeEksikElementKatalogdan()
    {
        DailyDate d = Epoch();
        int sinanan = 0;
        for (int i = 0; i < 730; i++)
        {
            DailyPuzzle p = DailyGenerator.Generate(d.AddDays(i), cat).Puzzle;
            if (p.Type != DailyPuzzleType.FindTheAccident) continue;
            sinanan++;

            Assert.LessOrEqual(p.Log.Count, (int)Reflect.Type("PuzzlePanel").GetField("OptionSlots").GetValue(null),
                               p.Date + ": kayıt satırı yuva sayısını aşıyor");
            Assert.That(p.AccidentIndex, Is.InRange(0, p.Log.Count - 1));

            string gercek = DailyChoices.TrueProduct(p, cat);
            Assert.IsNotEmpty(gercek, p.Date);
            Assert.AreNotEqual(p.Log[p.AccidentIndex].Product, gercek, p.Date + ": hatalı satırın ürünü gerçek ürün olmamalı");

            // Hatasız satırlar katalogdaki tarifle birebir
            for (int k = 0; k < p.Log.Count; k++)
            {
                if (k == p.AccidentIndex) continue;
                DailyRecipe rec = cat.RecipeFor(cat.IdOf(p.Log[k].A), cat.IdOf(p.Log[k].B));
                Assert.IsNotNull(rec, $"{p.Date} satır {k}: tarif yok");
                Assert.AreEqual(cat.NameOf(rec.Product), p.Log[k].Product, $"{p.Date} satır {k}");
            }
        }
        Assert.Greater(sinanan, 100);
    }
}
