using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Nexum.Daily;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// GÜNLÜK BULMACA — benzetim ile GERÇEK OYUN eşliği.
///
/// Günlük bulmacanın çözülebilirliği, <c>DailyBoard.Shift</c>'in
/// <c>GridManager.Shift</c> ile AYNI davranmasına bağlı: benzetim oyundan
/// ayrışırsa "çözülebilir" damgası yalan olur. Bu test ikisini yan yana
/// koşturur:
///  1. rastgele tahtalar, art arda hamleler — her adımda hücre hücre aynı;
///  2. üretilen bulmacaların çözümü gerçek oyunda adım adım oynanır, her
///     adımda tahta aynı ve gerçek <c>totalSynthesis</c> artışı benzetimin
///     ürün sayısına eşit;
///  3. negatif kontrol: kasten yanlış bir kayma kuralı (tek hücrelik kayma)
///     gerçek oyundan AYRIŞIR — yani karşılaştırma gerçekten bir şey ölçüyor.
/// Rastgelelik yalnızca TEST tarafında (sabit tohum); üreteçte yok.
/// </summary>
public class DailyParityTests : NexumTestBase
{
    private const string Tag = "NEXUM_DAILY_PARITY";

    private MonoBehaviour grid;
    private List<Transform> cells;
    private string saveBackup;
    private DailyCatalog cat;

    private static readonly Vector2[] Dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        saveBackup = SaveService.ExportRaw();

        SaveService.Data.selectedLevel = 0;
        SaveService.SetTutorialRead(0);

        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSeconds(1f);

        grid = Object.FindObjectsOfType<MonoBehaviour>().FirstOrDefault(m => m.GetType().Name == "GridManager");
        Assert.IsNotNull(grid, "GridManager yok");
        cells = Reflect.Get<List<Transform>>(grid, "cells");
        Assert.AreEqual(16, cells.Count);

        // Kazanma ekranı kapalı kalsın: bu test tahtayı ölçer, bölümü oynamaz.
        Reflect.Set(grid, "hasWon", true);

        cat = Reflect.Call<DailyCatalog>("DailyService", "Catalog");
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        SaveService.ImportRaw(saveBackup);
        yield return null;
    }

    // ------------------------------------------------------------- yardımcılar

    private GameObject Prefab(string tileName)
    {
        return (GameObject)Reflect.Call(grid, "FindPrefabByName", tileName);
    }

    private void SetBoard(string[] names)
    {
        foreach (Transform cell in cells)
        {
            for (int i = cell.childCount - 1; i >= 0; i--)
            {
                Transform child = cell.GetChild(i);
                child.SetParent(null);
                Object.DestroyImmediate(child.gameObject);
            }
        }

        for (int i = 0; i < 16; i++)
        {
            if (string.IsNullOrEmpty(names[i])) continue;
            GameObject prefab = Prefab(names[i]);
            Assert.IsNotNull(prefab, "oyunda böyle bir taş yok: " + names[i]);
            GameObject tile = Object.Instantiate(prefab, cells[i]);
            tile.name = prefab.name;
            tile.transform.localScale = Vector3.one;
            tile.transform.localPosition = Vector3.zero;
        }
    }

    private string[] ReadBoard()
    {
        string[] r = new string[16];
        for (int i = 0; i < 16; i++)
        {
            r[i] = cells[i].childCount > 0 ? cells[i].GetChild(0).name.Replace("(Clone)", "") : "";
        }
        return r;
    }

    private string[] ToNames(byte[] b)
    {
        string[] r = new string[16];
        for (int i = 0; i < 16; i++) r[i] = b[i] == 0 ? "" : cat.NameOf(b[i]);
        return r;
    }

    private byte[] ToIds(string[] names)
    {
        byte[] b = new byte[16];
        for (int i = 0; i < 16; i++) b[i] = string.IsNullOrEmpty(names[i]) ? (byte)0 : (byte)cat.IdOf(names[i]);
        return b;
    }

    private static string Sig(string[] board)
    {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < 16; i++)
        {
            if (i > 0) sb.Append(i % 4 == 0 ? " / " : ",");
            sb.Append(string.IsNullOrEmpty(board[i]) ? "." : board[i].Replace("Tile_", ""));
        }
        return sb.ToString();
    }

    /// <summary>Gerçek oyunda bir hamle; doğmayı iptal eder (benzetimde doğma yok).</summary>
    private void RealShift(int dir)
    {
        grid.GetType().GetMethod("Shift", BindingFlags.Public | BindingFlags.Instance)
            .Invoke(grid, new object[] { Dirs[dir] });
        Reflect.Call(grid, "CancelPendingSpawns");
    }

    private int RealSyntheses()
    {
        return SaveService.Data.totalSynthesis;
    }

    // ---------------------------------------------------- 1. rastgele tahtalar

    [UnityTest]
    public IEnumerator RastgeleTahtalar_BenzetimGercekOyunlaAyni()
    {
        // Tarif yoğun havuz: temel elementler + birkaç molekül (katalogda ve oyunda olanlar)
        string[] aday =
        {
            "Tile_H", "Tile_H", "Tile_H", "Tile_O", "Tile_O", "Tile_O", "Tile_C", "Tile_N", "Tile_Na",
            "Tile_Cl", "Tile_Fe", "Tile_Ca", "Tile_H2", "Tile_O2", "Tile_N2", "Tile_Cl2", "Tile_CO2", "Tile_CaO",
        };
        List<string> havuz = aday.Where(a => { int id; return cat.TryIdOf(a, out id) && Prefab(a) != null; }).Distinct().ToList();
        Assert.GreaterOrEqual(havuz.Count, 10, "havuz çok küçük: " + string.Join(",", havuz));

        System.Random rnd = new System.Random(20270101);   // yalnızca TEST: sabit tohum
        int tahta = 0, kaydirma = 0, birlesenKaydirma = 0, cokluBirlesme = 0, fark = 0;
        byte[] mark = new byte[16];
        int[] urun = new int[16];
        StringBuilder farklar = new StringBuilder();

        for (int b = 0; b < 120; b++)
        {
            string[] ad = new string[16];
            int adet = 4 + rnd.Next(7);
            for (int k = 0; k < adet; k++)
            {
                int hucre;
                do { hucre = rnd.Next(16); } while (!string.IsNullOrEmpty(ad[hucre]));
                ad[hucre] = havuz[rnd.Next(havuz.Count)];
            }

            SetBoard(ad);
            byte[] sim = ToIds(ad);
            tahta++;

            for (int adim = 0; adim < 4; adim++)
            {
                int yon = rnd.Next(4);

                int urunSayisi;
                bool guvensiz;
                int onceki = RealSyntheses();
                DailyBoard.Shift(sim, yon, cat, null, urun, out urunSayisi, out guvensiz, mark);
                RealShift(yon);

                string[] gercek = ReadBoard();
                string[] benzetim = ToNames(sim);
                kaydirma++;
                if (urunSayisi > 0) birlesenKaydirma++;
                if (urunSayisi >= 2) cokluBirlesme++;

                bool ayni = Sig(gercek) == Sig(benzetim) && RealSyntheses() - onceki == urunSayisi;
                if (!ayni)
                {
                    fark++;
                    if (farklar.Length < 3000)
                    {
                        farklar.AppendLine($"tahta {b} adım {adim} yön {DailyBoard.DirectionName(yon)}: gerçek {Sig(gercek)} | benzetim {Sig(benzetim)} " +
                                           $"| sentez gerçek {RealSyntheses() - onceki} benzetim {urunSayisi}");
                    }
                    // ayrışan tahtayı gerçeğe eşitle: sonraki adımlar bağımsız ölçülsün
                    sim = ToIds(gercek);
                }
            }

            if (b % 10 == 9) yield return null;
        }

        Debug.Log($"{Tag}_RASTGELE: {tahta} tahta, {kaydirma} kaydırma, {birlesenKaydirma} birleştiren, {cokluBirlesme} çoklu birleşme, fark {fark}");
        Assert.GreaterOrEqual(birlesenKaydirma, 80, "ölçüm birleşmeyi yeterince sınamadı");
        Assert.GreaterOrEqual(cokluBirlesme, 8, "çoklu birleşme yeterince sınanmadı");
        Assert.AreEqual(0, fark, farklar.ToString());
    }

    // ------------------------------------------- 2. üretilen çözümler gerçek oyunda

    [UnityTest]
    public IEnumerator UretilenCozumler_GercekOyundaAdimAdimOynanir()
    {
        int sinanan = 0, adimSayisi = 0;
        HashSet<DailyPuzzleType> turler = new HashSet<DailyPuzzleType>();

        for (int i = 0; i < 40 && sinanan < 24; i++)
        {
            DailyDate d = DailyCalendar.Epoch.AddDays(i);
            DailyResult r = DailyGenerator.Generate(d, cat);
            DailyPuzzle p = r.Puzzle;

            // Gerçek oyunda bulunmayan taşlı bulmaca (olmamalı) sessizce atlanmaz
            foreach (string t in p.Board.Where(x => !string.IsNullOrEmpty(x)))
            {
                Assert.IsNotNull(Prefab(t), $"{d}: oyunda böyle bir taş yok: {t}");
            }

            SetBoard(p.Board);
            byte[] sim = ToIds(p.Board);
            byte[] mark = new byte[16];
            int[] urun = new int[16];
            Dictionary<string, int> uretilen = new Dictionary<string, int>();

            for (int a = 0; a < r.Solution.Length; a++)
            {
                int n;
                bool guvensiz;
                int onceki = RealSyntheses();
                DailyBoard.Shift(sim, r.Solution[a], cat, null, urun, out n, out guvensiz, mark);
                RealShift(r.Solution[a]);

                Assert.AreEqual(Sig(ToNames(sim)), Sig(ReadBoard()), $"{d} adım {a + 1}/{r.Solution.Length} ({p.Type})");
                Assert.AreEqual(n, RealSyntheses() - onceki, $"{d} adım {a + 1}: sentez sayısı");

                for (int k = 0; k < n; k++)
                {
                    string ad = cat.NameOf(urun[k]);
                    int v;
                    uretilen.TryGetValue(ad, out v);
                    uretilen[ad] = v + 1;
                }
                adimSayisi++;
            }

            // Çözümün sonunda hedefler GERÇEKTEN tamam (üretim olayı sayımı)
            foreach (DailyGoalEntry g in p.Goals)
            {
                int v;
                uretilen.TryGetValue(g.Tile, out v);
                Assert.GreaterOrEqual(v, g.Amount, $"{d}: hedef {g.Tile} x{g.Amount} çözümde tamamlanmıyor");
            }

            turler.Add(p.Type);
            sinanan++;
            if (sinanan % 6 == 0) yield return null;
        }

        Debug.Log($"{Tag}_COZUM: {sinanan} bulmaca, {adimSayisi} adım gerçek oyunda oynandı, tür sayısı {turler.Count}");
        Assert.AreEqual(24, sinanan);
        Assert.AreEqual(5, turler.Count, "ölçüm beş türü de kapsamalı");
    }

    // ------------------------------------------------------ 3. negatif kontrol

    [UnityTest]
    public IEnumerator NegatifKontrol_YanlisKaymaKurali_GercekOyundanAyrisir()
    {
        // Kasten yanlış benzetim: taşlar DUVARA KADAR değil yalnızca BİR hücre kayar.
        // Gerçek oyunla karşılaştırma bunu yakalamalı; yakalamıyorsa test hiçbir şey ölçmüyordur.
        string[] ad = new string[16];
        ad[0] = "Tile_H"; ad[3] = "Tile_O"; ad[12] = "Tile_N";
        SetBoard(ad);

        byte[] yanlis = ToIds(ad);
        // YANLIŞ kural: sağa yalnızca bir hücre
        for (int i = 14; i >= 0; i--)
        {
            if (yanlis[i] != 0 && i % 4 != 3 && yanlis[i + 1] == 0) { yanlis[i + 1] = yanlis[i]; yanlis[i] = 0; }
        }

        RealShift(DailyBoard.Right);
        string[] gercek = ReadBoard();
        Assert.AreNotEqual(Sig(gercek), Sig(ToNames(yanlis)), "yanlış kural gerçek oyundan ayrışmalı");

        // doğru benzetim ise aynı kalır
        byte[] dogru = ToIds(ad);
        byte[] mark = new byte[16];
        int[] urun = new int[16];
        int n;
        bool g;
        DailyBoard.Shift(dogru, DailyBoard.Right, cat, null, urun, out n, out g, mark);
        Assert.AreEqual(Sig(gercek), Sig(ToNames(dogru)));
        yield return null;
    }
}
