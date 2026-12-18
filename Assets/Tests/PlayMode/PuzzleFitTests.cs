using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Nexum.Daily;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// BULMACA EKRANLARININ SIĞMASI (Faz 3 / 3.2).
///
/// Dört canvas boyutu × iki dil; %85 doluluk + genişlik sığma kuralı, EN KÖTÜ
/// metinlerle:
///  - tür adları (beşi de), "No N tarih" en geniş hâli, "99 / 99" sayacı,
///  - 730 günün gerçek formül ipuçları, kaza kaydı denklemleri ve katalogdaki
///    her taşın sembolü (seçenek etiketi olabilir),
///  - sonuç kartı başlıkları ve butonlar.
/// Tek satırlık alanlarda kırılma kusurdur; çok satırlı alanlar (soru, cevap
/// açıklaması, geri bildirim) satır sınırıyla ölçülür.
/// Ayrıca: kartlar canvas'ın içinde, hiçbir iki dokunma alanı kesişmiyor ve
/// her buton ≥ 144 birimlik alana sahip.
/// </summary>
public class PuzzleFitTests : NexumTestBase
{
    private const string Tag = "NEXUM_PUZZLE_FIT";

    private static readonly Loc.Language[] Diller = { Loc.Language.Turkish, Loc.Language.English };

    private string saveBackup;
    private DailyCatalog cat;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        saveBackup = SaveService.ExportRaw();
        SaveService.Data.selectedLevel = 0;
        SaveService.SetTutorialRead(0);
        cat = Reflect.Call<DailyCatalog>("DailyService", "Catalog");
        Reflect.Call("PuzzleMode", "End");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.timeScale = 1f;
        Reflect.Call("PuzzleMode", "End");
        SaveService.ImportRaw(saveBackup);
        yield return null;
    }

    // ------------------------------------------------------------- ölçüm

    private static void Olc(List<string> asanlar, List<string> tablo, Vector2 canvas, Loc.Language dil,
                            string etiket, TMP_Text tmp, string metin, int enFazlaSatir = 1)
    {
        if (tmp == null || string.IsNullOrWhiteSpace(metin)) return;

        float y = LayoutCheck.FillRatio(tmp, metin);
        float x = LayoutCheck.FillRatioWidth(tmp, metin);
        int satir = LayoutCheck.LineCount(tmp, metin);
        string kisa = metin.Length > 48 ? metin.Substring(0, 48) + "…" : metin;

        tablo.Add($"{canvas.x:F0}x{canvas.y:F0} [{dil}] {etiket,-14} \"{kisa}\" y%{y * 100f:F0} x%{x * 100f:F0} s{satir}");

        if (y > LayoutCheck.MaxFillRatio) asanlar.Add($"{etiket} \"{kisa}\" yükseklik %{y * 100f:F0}");
        // Çok satırlı alanlarda genişlik kırma KAPALI ölçülür ve zaten kırılacak: satır sınırı belirler
        if (enFazlaSatir == 1 && x > LayoutCheck.MaxFillRatio) asanlar.Add($"{etiket} \"{kisa}\" genişlik %{x * 100f:F0}");
        if (satir > enFazlaSatir) asanlar.Add($"{etiket} \"{kisa}\" {satir} satıra kırıldı (en fazla {enFazlaSatir})");
    }

    private static void Rapor(List<string> tablo, List<string> asanlar)
    {
        Debug.Log($"{Tag}: ölçülen {tablo.Count} metin, aşan {asanlar.Count}, sınır %{LayoutCheck.MaxFillRatio * 100f:F0}");
        foreach (string s in tablo.OrderByDescending(Doluluk).Take(8)) Debug.Log($"{Tag}_EN_KOTU: {s}");
    }

    private static float Doluluk(string satir)
    {
        int i = satir.IndexOf(" y%");
        int j = satir.IndexOf(" x%");
        float y = 0f, x = 0f;
        if (i >= 0) float.TryParse(satir.Substring(i + 3, j - i - 3), out y);
        if (j >= 0) float.TryParse(satir.Substring(j + 3).Split(' ')[0], out x);
        return Mathf.Max(x, y);
    }

    private DailyResult Find(DailyPuzzleType type, int sira)
    {
        DailyDate d;
        Assert.IsTrue(DailyDate.TryParse("2027-01-01", out d));
        for (int i = 0; i < 400; i++)
        {
            DailyResult r = DailyGenerator.Generate(d.AddDays(i), cat);
            if (r.Puzzle.Type == type && sira-- == 0) return r;
        }
        Assert.Fail("bulmaca yok " + type);
        return null;
    }

    private static string[] TumTurAdlari()
    {
        return new[]
        {
            Loc.Get(CodeStrings.PuzzleTypeTarget), Loc.Get(CodeStrings.PuzzleTypeMissing),
            Loc.Get(CodeStrings.PuzzleTypeFormula), Loc.Get(CodeStrings.PuzzleTypeAccident),
            Loc.Get(CodeStrings.PuzzleTypeChain),
        };
    }

    private static TMP_Text T(object owner, string alan) { return (TMP_Text)Reflect.Get(owner, alan); }

    private static MonoBehaviour Bul(string tip)
    {
        MonoBehaviour m = Object.FindObjectsOfType<MonoBehaviour>(true).FirstOrDefault(x => x != null && x.GetType().Name == tip);
        Assert.IsNotNull(m, tip + " sahnede yok");
        return m;
    }

    // ===================================================== Game: üst bant + sonuç kartı

    [UnityTest]
    public IEnumerator GameSahnesi_UstBantVeSonucKarti_DortBoyuttaVeIkiDildeSigiyor()
    {
        DailyResult r = Find(DailyPuzzleType.MissingRecipe, 0);
        Reflect.Call("PuzzleMode", "Begin", r.Puzzle);
        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        Assert.IsNotNull(safeRoot);

        MonoBehaviour hud = Bul("PuzzleHud");
        MonoBehaviour result = Bul("PuzzleResultPanel");
        result.gameObject.SetActive(true);
        yield return null;

        TMP_Text type = T(hud, "typeText"), number = T(hud, "numberText"), moves = T(hud, "movesText"),
                 hidden = T(hud, "hiddenRecipeText");
        TMP_Text rTitle = T(result, "titleText"), rType = T(result, "typeText"), rMoves = T(result, "movesText");
        string hiddenGercek = hidden.text;
        Assert.IsTrue(hidden.gameObject.activeInHierarchy, "eksik tarif satırı görünür olmalı");

        Loc.Language onceki = Loc.Current;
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

                foreach (string ad in TumTurAdlari())
                {
                    Olc(asanlar, tablo, canvas, dil, "BarType", type, ad);
                    Olc(asanlar, tablo, canvas, dil, "ResultType", rType, ad);
                }
                Olc(asanlar, tablo, canvas, dil, "BarNumber", number,
                    Loc.Format(CodeStrings.PuzzleNumberDate, 99999, "2099-12-31"));
                Olc(asanlar, tablo, canvas, dil, "BarMoves", moves, MoveCount_UsedOfLimit(99, 99));
                Olc(asanlar, tablo, canvas, dil, "ResultMoves", rMoves, MoveCount_UsedOfLimit(99, 99));
                Olc(asanlar, tablo, canvas, dil, "HiddenRecipeTam", hidden, hiddenGercek);

                foreach (string k in new[] { CodeStrings.PuzzleSolvedTitle, CodeStrings.PuzzleOutOfMovesTitle, CodeStrings.PuzzleStuckTitle })
                    Olc(asanlar, tablo, canvas, dil, "ResultTitle", rTitle, Loc.Get(k));

                // Statik etiketler (LocalizedText): "HAMLE", butonlar
                foreach (TMP_Text tmp in Enumerate(hud).Concat(Enumerate(result)))
                    LocalizedOlc(tmp, asanlar, tablo, canvas, dil);
            }
        }
        Loc.SetLanguage(onceki);

        // --- yerleşim: bant ve eksik tarif satırı güvenli alanın içinde, hiçbir şeyle çakışmıyor
        RectTransform goals = (RectTransform)LayoutCheck.Find("SafeAreaRoot/GoalsContainer");
        RectTransform grid = (RectTransform)LayoutCheck.Find("SafeAreaRoot/GridBoard");
        RectTransform pause = (RectTransform)LayoutCheck.Find("SafeAreaRoot/PauseButton");
        RectTransform logo = (RectTransform)LayoutCheck.Find("SafeAreaRoot/Logo") ?? (RectTransform)LayoutCheck.Find("SafeAreaRoot/logo");
        RectTransform bar = (RectTransform)Reflect.Get<GameObject>(hud, "bar").transform;
        RectTransform hiddenRect = hidden.rectTransform;
        Assert.IsNotNull(goals); Assert.IsNotNull(grid); Assert.IsNotNull(pause);

        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            LayoutCheck.SetCanvasSize(safeRoot, canvas);
            yield return null;
            Vector4 sinir = new Vector4(-canvas.x / 2f, -canvas.y / 2f, canvas.x / 2f, canvas.y / 2f);

            foreach (RectTransform rt in new[] { bar, hiddenRect })
            {
                Vector4 lr = LayoutCheck.LocalRect(safeRoot, rt);
                Assert.LessOrEqual(LayoutCheck.Overflow(lr, sinir), 0.5f, $"{rt.name} {canvas}: güvenli alan dışı");
            }

            List<RectTransform> diger = new List<RectTransform> { goals, grid, pause };
            if (logo != null) diger.Add(logo);
            foreach (RectTransform o in diger)
            {
                foreach (RectTransform mine in new[] { bar, hiddenRect })
                {
                    float alan = LayoutCheck.OverlapArea(LayoutCheck.LocalRect(safeRoot, mine), LayoutCheck.LocalRect(safeRoot, o));
                    Assert.AreEqual(0f, alan, 0.5f, $"{mine.name} × {o.name} çakışıyor {canvas}");
                }
            }
        }

        // --- sonuç kartı canvas'ın içinde (Canvas'ın doğrudan çocuğu, sabit ölçülü)
        RectTransform card = (RectTransform)Reflect.Get<GameObject>(result, "card").transform;
        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            Assert.LessOrEqual(card.rect.width, canvas.x - 40f, $"sonuç kartı genişliği {canvas}");
            Assert.LessOrEqual(card.rect.height, canvas.y - 200f, $"sonuç kartı yüksekliği {canvas}");
        }

        // --- dokunma: butonların dokunma alanı ≥ 144 ve kesişmiyor
        TouchKontrol(result.transform, "PuzzleResultPanel");

        Rapor(tablo, asanlar);
        Assert.IsEmpty(asanlar, "sığmayan metin: " + string.Join(" | ", asanlar.Take(8)));
    }

    private static string MoveCount_UsedOfLimit(int a, int b) { return Reflect.MovesUsedOfLimit(a, b); }

    private static IEnumerable<TMP_Text> Enumerate(MonoBehaviour owner)
    {
        return owner.GetComponentsInChildren<TMP_Text>(true);
    }

    private static void LocalizedOlc(TMP_Text tmp, List<string> asanlar, List<string> tablo, Vector2 canvas, Loc.Language dil)
    {
        MonoBehaviour loc = tmp.GetComponents<MonoBehaviour>().FirstOrDefault(m => m != null && m.GetType().Name == "LocalizedText");
        if (loc == null) return;
        string key = Reflect.Get<string>(loc, "key");
        if (string.IsNullOrEmpty(key)) return;
        Olc(asanlar, tablo, canvas, dil, tmp.name, tmp, Loc.Get(key));
    }

    /// <summary>Panelin her butonunun altında ≥144 saydam alan; hiçbir iki alan kesişmez.</summary>
    private static void TouchKontrol(Transform root, string ne)
    {
        List<Rect> alanlar = new List<Rect>();
        List<string> adlar = new List<string>();

        foreach (Button b in root.GetComponentsInChildren<Button>(true))
        {
            if (!b.gameObject.activeInHierarchy) continue;
            Transform t = b.transform.Find("TouchArea");
            RectTransform rt = (t != null ? t : b.transform) as RectTransform;

            Vector3[] c = new Vector3[4];
            rt.GetWorldCorners(c);
            // dünya birimi → canvas birimi
            Canvas canvas = rt.GetComponentInParent<Canvas>();
            float olcek = canvas != null ? canvas.transform.lossyScale.x : 1f;
            float w = (c[2].x - c[0].x) / olcek;
            float h = (c[2].y - c[0].y) / olcek;

            Assert.GreaterOrEqual(w, 143.5f, $"{ne}/{b.name} dokunma genişliği");
            Assert.GreaterOrEqual(h, 143.5f, $"{ne}/{b.name} dokunma yüksekliği");

            alanlar.Add(Rect.MinMaxRect(c[0].x / olcek, c[0].y / olcek, c[2].x / olcek, c[2].y / olcek));
            adlar.Add(b.name);
        }

        Assert.Greater(alanlar.Count, 0, ne + ": etkin buton yok");
        for (int i = 0; i < alanlar.Count; i++)
            for (int j = i + 1; j < alanlar.Count; j++)
            {
                // kenar kenara değmek kesişme değildir (1 birim tolerans)
                Rect a = alanlar[i], b = alanlar[j];
                bool kesisir = a.xMin < b.xMax - 1f && b.xMin < a.xMax - 1f && a.yMin < b.yMax - 1f && b.yMin < a.yMax - 1f;
                Assert.IsFalse(kesisir, $"{ne}: {adlar[i]} ile {adlar[j]} dokunma alanları kesişiyor");
            }
    }

    // ===================================================== MainMenu: ızgarasız panel

    [UnityTest]
    public IEnumerator Menu_IzgarasizPanel_EnKotuMetinler_DortBoyuttaVeIkiDildeSigiyor()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        Assert.IsNotNull(safeRoot);
        MonoBehaviour panel = Bul("PuzzlePanel");

        // Gerçek bir formül bilmecesi ve kazayı bul açılsın (tüm yuvalar etkin olsun)
        DailyResult formul = Find(DailyPuzzleType.FormulaRiddle, 0);
        Assert.IsTrue(Reflect.Call<bool>(panel, "Open", formul.Puzzle));
        yield return null;

        TMP_Text title = T(panel, "titleText"), number = T(panel, "numberText"), prompt = T(panel, "promptText"),
                 clue = T(panel, "clueText"), feedback = T(panel, "feedbackText");
        TMP_Text[] labels = Reflect.Get<TMP_Text[]>(panel, "optionLabels");
        TMP_Text rTitle = T(panel, "resultTitleText"), rType = T(panel, "resultTypeText"),
                 rAttempts = T(panel, "resultAttemptsText"), rAnswer = T(panel, "resultAnswerText");

        // --- en kötü metin kümeleri (730 gün + katalog)
        List<string> ipuclari = new List<string>();
        List<string> denklemler = new List<string>();
        List<string> cevaplar = new List<string>();
        DailyDate d;
        DailyDate.TryParse("2027-01-01", out d);
        for (int i = 0; i < 730; i++)
        {
            DailyPuzzle p = DailyGenerator.Generate(d.AddDays(i), cat).Puzzle;
            if (p.Type == DailyPuzzleType.FormulaRiddle)
            {
                ipuclari.Add(string.Join(", ", p.Clue.Select(a => a.Element + ": " + a.Count).ToArray()));
            }
            if (p.Type == DailyPuzzleType.FindTheAccident)
            {
                foreach (DailyLogLine l in p.Log)
                    denklemler.Add(Reflect.Call<string>("ReactionText", "Equation", Sym(l.A), Sym(l.B), Sym(l.Product)));
                string gercek = DailyChoices.TrueProduct(p, cat);
                DailyLogLine h = p.Log[p.AccidentIndex];
                string eq = Reflect.Call<string>("ReactionText", "Equation", Sym(h.A), Sym(h.B), Sym(gercek));
                string miss = DailyChoices.MissingElement(p, cat);
                string satir = Loc.Format(CodeStrings.PuzzleAccidentAnswer, eq);
                if (miss.Length > 0) satir += "\n" + Loc.Format(CodeStrings.PuzzleAccidentMissing, miss);
                cevaplar.Add(satir);
            }
        }
        List<string> semboller = cat.Tiles.Where(t => !t.Unstable).Select(t => t.Symbol).Distinct().ToList();
        // en uzun 12 aday yeter (hepsini ölçmek 4 boyut × 2 dil için gereksiz yük)
        string[] enUzunIpucu = ipuclari.Distinct().OrderByDescending(s => s.Length).Take(8).ToArray();
        string[] enUzunDenklem = denklemler.Distinct().OrderByDescending(s => s.Length).Take(12).ToArray();
        string[] enUzunCevap = cevaplar.Distinct().OrderByDescending(s => s.Length).Take(8).ToArray();
        string[] enUzunSembol = semboller.OrderByDescending(s => s.Length).Take(10).ToArray();
        Assert.Greater(enUzunDenklem.Length, 0);

        // sonuç kartı ölçülebilsin
        panel.gameObject.SetActive(true);
        Reflect.Get<GameObject>(panel, "resultRoot").SetActive(true);
        yield return null;

        Loc.Language onceki = Loc.Current;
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

                foreach (string ad in TumTurAdlari())
                {
                    Olc(asanlar, tablo, canvas, dil, "Title", title, ad);
                    Olc(asanlar, tablo, canvas, dil, "ResultType", rType, ad);
                }
                Olc(asanlar, tablo, canvas, dil, "Number", number, Loc.Format(CodeStrings.PuzzleNumberDate, 99999, "2099-12-31"));
                Olc(asanlar, tablo, canvas, dil, "Prompt", prompt, Loc.Get(CodeStrings.PuzzleFormulaPrompt), 2);
                Olc(asanlar, tablo, canvas, dil, "Prompt", prompt, Loc.Get(CodeStrings.PuzzleAccidentPrompt), 2);
                foreach (string s in enUzunIpucu)
                    Olc(asanlar, tablo, canvas, dil, "Clue", clue, Loc.Format(CodeStrings.PuzzleFormulaClue, s));
                Olc(asanlar, tablo, canvas, dil, "Clue", clue, Loc.Format(CodeStrings.PuzzleFormulaClue, "Ca: 9, Fe: 9, Na: 9"));
                Olc(asanlar, tablo, canvas, dil, "Feedback", feedback, Loc.Get(CodeStrings.PuzzleWrong), 2);

                foreach (TMP_Text lab in labels)
                {
                    foreach (string s in enUzunDenklem) Olc(asanlar, tablo, canvas, dil, "OptionEq", lab, s);
                    foreach (string s in enUzunSembol) Olc(asanlar, tablo, canvas, dil, "OptionSym", lab, s);
                }

                Olc(asanlar, tablo, canvas, dil, "ResultTitle", rTitle, Loc.Get(CodeStrings.PuzzleSolvedTitle));
                Olc(asanlar, tablo, canvas, dil, "Attempts", rAttempts, "99");
                foreach (string s in enUzunCevap) Olc(asanlar, tablo, canvas, dil, "Answer", rAnswer, s, 3);
                Olc(asanlar, tablo, canvas, dil, "Answer", rAnswer, Loc.Format(CodeStrings.PuzzleFormulaAnswer, enUzunSembol[0]), 3);

                foreach (TMP_Text tmp in panel.GetComponentsInChildren<TMP_Text>(true))
                    LocalizedOlc(tmp, asanlar, tablo, canvas, dil);
            }
        }
        Loc.SetLanguage(onceki);

        // --- kartlar canvas'ın içinde
        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            RectTransform card = (RectTransform)Reflect.Get<GameObject>(panel, "card").transform;
            RectTransform rc = (RectTransform)Reflect.Get<GameObject>(panel, "resultCard").transform;
            Assert.LessOrEqual(card.rect.width, canvas.x - 40f, $"kart genişliği {canvas}");
            Assert.LessOrEqual(card.rect.height, canvas.y - 200f, $"kart yüksekliği {canvas}");
            Assert.LessOrEqual(rc.rect.height, canvas.y - 200f);
        }

        // --- dokunma: ana kart (5 seçenek + KAPAT) ve sonuç kartı (KAPAT) ayrı ayrı
        Reflect.Get<GameObject>(panel, "resultRoot").SetActive(false);
        Reflect.Get<GameObject>(panel, "card").SetActive(true);
        yield return null;
        TouchKontrol(panel.transform, "PuzzlePanel/ana");

        Reflect.Get<GameObject>(panel, "card").SetActive(false);
        Reflect.Get<GameObject>(panel, "resultRoot").SetActive(true);
        yield return null;
        TouchKontrol(panel.transform, "PuzzlePanel/sonuç");

        Rapor(tablo, asanlar);
        Assert.IsEmpty(asanlar, "sığmayan metin: " + string.Join(" | ", asanlar.Take(8)));
    }

    private string Sym(string tile) { return cat.Tile(cat.IdOf(tile)).Symbol; }
}
