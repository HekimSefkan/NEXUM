#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Nexum.Daily;
using UnityEditor;
using Debug = UnityEngine.Debug;

/// <summary>
/// Günlük bulmaca (3.1) editör araçları ve doğrulayıcı kapısı.
///
///  * <see cref="WriteGolden"/> — altın dosyayı yazar. YALNIZCA üreteç
///    sürümü bilerek artırıldığında çalıştırılır; tasarım gereği hiçbir
///    otomatik yol bu dosyayı yazmaz (yazsaydı "özet kaydı" sessizce
///    yeni üretece uyar ve test hiçbir şey ölçmezdi).
///  * <see cref="WriteSamples"/> — bilgi türlerinden 20 örneği
///    <c>docs/DAILY_SAMPLES.md</c> olarak yazar (kimya incelemesi için).
///  * <see cref="Report"/> — 730 günlük üretim raporunu loga basar.
///  * <see cref="Denetle"/> — <c>NexumValidation.Run</c>'ın "bulmaca
///    üretimi sağlıklı" kapısı.
///
/// Batch: <c>-executeMethod NexumDaily.WriteGolden</c> (vb.).
/// </summary>
public static class NexumDaily
{
    public const string Tag = "NEXUM_DAILY";

    private const string GoldenPath = "docs/daily_golden.txt";
    private const string SamplesPath = "docs/DAILY_SAMPLES.md";

    /// <summary>Doğrulayıcı kapısı: önümüzdeki kaç gün üretilir ve çözülür.</summary>
    public const int LookaheadDays = 60;

    /// <summary>Rapor ufku.</summary>
    public const int ReportDays = 730;

    // ------------------------------------------------------------- yollar

    private static string ProjectRoot()
    {
        return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, ".."));
    }

    private static string GoldenFile() { return Path.Combine(ProjectRoot(), GoldenPath); }
    private static string DailySourceFolder() { return Path.Combine(ProjectRoot(), "Assets/Scripts/Daily"); }

    // ------------------------------------------------------------ menüler

    [MenuItem("NEXUM/Günlük Bulmaca/Altın Dosyayı Yaz (üreteç sürümü artınca)")]
    public static void WriteGolden()
    {
        DailyCatalog cat = DailyService.Catalog();
        string icerik = DailyGolden.Format(DailyGolden.Dates(), cat);
        File.WriteAllText(GoldenFile(), icerik, new UTF8Encoding(false));
        Debug.Log($"{Tag}: altın dosya yazıldı -> {GoldenPath} (üreteç {DailyTables.GeneratorVersion}, katalog {cat.Fingerprint})");
    }

    [MenuItem("NEXUM/Günlük Bulmaca/Bilgi Örneklerini Yaz (docs/DAILY_SAMPLES.md)")]
    public static void WriteSamples()
    {
        DailyCatalog cat = DailyService.Catalog();
        string md = SamplesMarkdown(cat);
        File.WriteAllText(Path.Combine(ProjectRoot(), SamplesPath), md, new UTF8Encoding(false));
        Debug.Log($"{Tag}: örnekler yazıldı -> {SamplesPath}");
    }

    [MenuItem("NEXUM/Günlük Bulmaca/730 Gün Raporu")]
    public static void Report()
    {
        DailyCatalog cat = DailyService.Catalog();
        DailyDate bas = DailyCalendar.Epoch;

        int[] tur = new int[DailySchedule.TypeCount];
        int[] zorluk = new int[6];
        List<int>[] sZorluk = new List<int>[6];
        List<int>[] sTur = new List<int>[DailySchedule.TypeCount];
        for (int i = 0; i < sZorluk.Length; i++) sZorluk[i] = new List<int>();
        for (int i = 0; i < sTur.Length; i++) sTur[i] = new List<int>();

        int cozulemeyen = 0, dogrulamaHatasi = 0, maxDeneme = 0;
        long maxMs = 0, toplamMs = 0;
        long dugum = 0;
        int enUzunKayit = 0, enUzunIpucu = 0;
        HashSet<string> icerik = new HashSet<string>();

        for (int i = 0; i < ReportDays; i++)
        {
            DailyDate d = bas.AddDays(i);
            Stopwatch sw = Stopwatch.StartNew();
            DailyResult r;
            try { r = DailyGenerator.Generate(d, cat); }
            catch (Exception e)
            {
                cozulemeyen++;
                Debug.Log($"{Tag}_REPORT_FAIL: {d} {e.Message}");
                continue;
            }
            sw.Stop();

            maxMs = Math.Max(maxMs, sw.ElapsedMilliseconds);
            toplamMs += sw.ElapsedMilliseconds;
            maxDeneme = Math.Max(maxDeneme, r.Attempts);
            dugum += r.Nodes;

            DailyPuzzle p = r.Puzzle;
            enUzunKayit = Math.Max(enUzunKayit, p.Log.Count);
            enUzunIpucu = Math.Max(enUzunIpucu, p.Clue.Count);
            tur[(int)p.Type]++;
            zorluk[p.Difficulty]++;
            sZorluk[p.Difficulty].Add(p.ShortestSolution);
            sTur[(int)p.Type].Add(p.ShortestSolution);
            icerik.Add(p.Type + "|" + string.Join(",", p.Board) + "|" + string.Join(",", p.Goals.Select(g => g.Tile)));

            List<string> sorun = DailyVerifier.Verify(p, cat);
            if (sorun.Count > 0)
            {
                dogrulamaHatasi++;
                Debug.Log($"{Tag}_REPORT_VERIFY: {d} {string.Join(" | ", sorun)}");
            }
        }

        Debug.Log($"{Tag}_REPORT: gün={ReportDays} üretilen={ReportDays - cozulemeyen} çözülemeyen={cozulemeyen} " +
                  $"doğrulama_hatası={dogrulamaHatasi} benzersiz_içerik={icerik.Count}");
        Debug.Log($"{Tag}_REPORT: süre toplam={toplamMs}ms gün_başı_ort={(toplamMs / (double)ReportDays):F2}ms " +
                  $"en_kötü={maxMs}ms en_çok_tohum={maxDeneme} düğüm={dugum}");
        // 3.2: ızgarasız panelin yuva sayısı bu iki değerden kurulur
        Debug.Log($"{Tag}_REPORT: en_uzun_kaza_kaydı={enUzunKayit} en_uzun_formül_ipucu={enUzunIpucu}");
        string[] turAd = Enum.GetNames(typeof(DailyPuzzleType));
        for (int t = 0; t < tur.Length; t++)
        {
            Debug.Log($"{Tag}_REPORT_TUR: {turAd[t]} {tur[t]} gün, en kısa çözüm ort {sTur[t].Average():F2} " +
                      $"[{sTur[t].Min()}..{sTur[t].Max()}]");
        }
        for (int z = 1; z <= 5; z++)
        {
            if (sZorluk[z].Count == 0) continue;
            Debug.Log($"{Tag}_REPORT_ZORLUK: d{z} {zorluk[z]} gün, en kısa çözüm ort {sZorluk[z].Average():F2} " +
                      $"[{sZorluk[z].Min()}..{sZorluk[z].Max()}] pay {DailyTables.PadFor(z)}");
        }
    }

    // ------------------------------------------------- doğrulayıcı kapısı

    /// <summary>
    /// "BULMACA ÜRETİMİ SAĞLIKLI" (3.1). Üç ölçü, üçü de FAIL:
    ///  1. Altın dosya canlı üreteç + katalogla tutarlı (60 tarih).
    ///  2. Önümüzdeki <see cref="LookaheadDays"/> gün üretilir, doğrulayıcıdan
    ///     temiz çıkar (çözülebilir, hamle sınırı = en kısa + pay, bilgi
    ///     türlerinde kararsız tür yok).
    ///  3. Üreteç kaynağında yasaklı API yok ve derleme motordan bağımsız.
    /// </summary>
    public static void Denetle(List<string> problems, List<string> dokum)
    {
        DailyCatalog cat;
        try { cat = DailyService.Catalog(); }
        catch (Exception e)
        {
            problems.Add("Günlük bulmaca: katalog kurulamadı (" + e.Message + ")");
            return;
        }

        // 1) altın dosya
        string yol = GoldenFile();
        if (!File.Exists(yol))
        {
            problems.Add("Günlük bulmaca: altın dosya yok (" + GoldenPath + ")");
        }
        else
        {
            List<string> altin = DailyGolden.Check(File.ReadAllText(yol), cat);
            foreach (string s in altin) problems.Add("Günlük bulmaca altın dosyası -> " + s);
            dokum.Add($"altın dosya: {DailyGolden.ExpectedCount} tarih, sorun {altin.Count}");
        }

        // 2) önümüzdeki günler
        DailyDate bugun = DailyService.Today();
        int sorunlu = 0;
        Stopwatch sw = Stopwatch.StartNew();
        for (int i = 0; i < LookaheadDays; i++)
        {
            DailyDate d = bugun.AddDays(i);
            try
            {
                DailyResult r = DailyGenerator.Generate(d, cat);
                List<string> v = DailyVerifier.Verify(r.Puzzle, cat);
                foreach (string s in v) problems.Add($"Günlük bulmaca {d}: {s}");
                if (v.Count > 0) sorunlu++;
            }
            catch (Exception e)
            {
                problems.Add($"Günlük bulmaca {d}: üretilemedi ({e.Message})");
                sorunlu++;
            }
        }
        sw.Stop();
        dokum.Add($"önümüzdeki {LookaheadDays} gün ({bugun} …): sorunlu {sorunlu}, {sw.ElapsedMilliseconds} ms");

        // 3) kaynak taraması + derleme izolasyonu
        int dosya = 0;
        foreach (string f in Directory.GetFiles(DailySourceFolder(), "*.cs"))
        {
            dosya++;
            foreach (string b in DailySourceGuard.Scan(Path.GetFileName(f), File.ReadAllText(f)))
            {
                problems.Add("Günlük bulmaca kaynağı -> " + b);
            }
        }
        string asmdef = File.ReadAllText(Path.Combine(DailySourceFolder(), "Nexum.Daily.asmdef"));
        if (!asmdef.Contains("\"noEngineReferences\": true"))
        {
            problems.Add("Günlük bulmaca: Nexum.Daily noEngineReferences=true olmak zorunda");
        }
        dokum.Add($"kaynak taraması: {dosya} dosya");
    }

    // ----------------------------------------------------------- örnekler

    private static string Pretty(string tmp)
    {
        // TMP etiketli formül → okunur metin (belge için; oyunda TMP çizer)
        string s = tmp;
        string[] alt = { "₀", "₁", "₂", "₃", "₄", "₅", "₆", "₇", "₈", "₉" };
        for (int i = 0; i < 10; i++) s = s.Replace("<sub>" + i + "</sub>", alt[i]);
        return s;
    }

    private static string Sym(DailyCatalog cat, string tileName)
    {
        return Pretty(cat.Tile(cat.IdOf(tileName)).Symbol);
    }

    private static string SymName(DailyCatalog cat, string tileName)
    {
        DailyTile t = cat.Tile(cat.IdOf(tileName));
        string ad = string.IsNullOrEmpty(t.DisplayName) ? t.Name : t.DisplayName;
        return Pretty(t.Symbol) + " (" + ad + ")";
    }

    private static string SamplesMarkdown(DailyCatalog cat)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("# Günlük bulmaca — bilgi türü örnekleri (3.1)");
        sb.AppendLine();
        sb.AppendLine("Bu belge **üreteçten otomatik yazılır** (`NEXUM → Günlük Bulmaca → Bilgi Örneklerini Yaz`); elle düzenlenmez.");
        sb.AppendLine("Amaç: iki bilgi türünün (**Formül bilmecesi**, **Kazayı bul**) kimya içeriğini satır satır incelemek.");
        sb.AppendLine();
        sb.AppendLine("Kurallar (kodda zorunlu, `DailyVerifier` ve `DailyTests`):");
        sb.AppendLine();
        sb.AppendLine("- Yalnızca **katalogdaki** taşlar ve tarifler. Hiçbir madde, tarif ya da özellik uydurulmaz.");
        sb.AppendLine("- **Kararsız ara ürünler** (NH, C₂, Fe₂) ve onları içeren tarifler bu türlerde YOKTUR (katalog bayrağı).");
        sb.AppendLine("- Ek kural: bu türlerde yalnızca **atom sayısı KORUNAN** tarifler kullanılır (girdilerin atomları = ürünün atomları).");
        sb.AppendLine("  Katalogdaki dört tarif bu ölçütü sağlamadığı için bu türlerden dışlanır — bkz. `docs/DAILY_PUZZLE.md` 4.");
        sb.AppendLine("- Formül bilmecesinin ipucu, formülden **sayılan** atom sayısıdır; başka bilgi içermez.");
        sb.AppendLine("- Kazayı bul'daki yanlış ürün, girdilerde **bulunmayan bir element** içerir (elementler yoktan var olmaz);");
        sb.AppendLine("  doğru satırlar katalogdaki gerçek tariflerdir.");
        sb.AppendLine();

        // 10 + 10: epoch'tan başlayarak ilk bulunanlar (deterministik)
        List<DailyPuzzle> riddles = new List<DailyPuzzle>();
        List<DailyPuzzle> accidents = new List<DailyPuzzle>();
        for (int i = 0; i < 400 && (riddles.Count < 10 || accidents.Count < 10); i++)
        {
            DailyDate d = DailyCalendar.Epoch.AddDays(i);
            DailyPuzzle p = DailyGenerator.Generate(d, cat).Puzzle;
            if (p.Type == DailyPuzzleType.FormulaRiddle && riddles.Count < 10) riddles.Add(p);
            if (p.Type == DailyPuzzleType.FindTheAccident && accidents.Count < 10) accidents.Add(p);
        }

        sb.AppendLine("## Formül bilmecesi (10 örnek)");
        sb.AppendLine();
        sb.AppendLine("Oyuncuya hedefin adı/formülü **söylenmez**; yalnızca atom sayımı verilir. Cevap hedef taştır.");
        sb.AppendLine();
        int n = 0;
        foreach (DailyPuzzle p in riddles)
        {
            n++;
            string ipucu = string.Join(" · ", p.Clue.Select(a => a.Count + " " + a.Element));
            sb.AppendLine($"**{n}. {p.Date}** (zorluk {p.Difficulty}, en kısa çözüm {p.ShortestSolution}, sınır {p.MoveLimit})");
            sb.AppendLine();
            sb.AppendLine($"- İpucu: *{ipucu}* atomu içerir.");
            sb.AppendLine($"- Cevap: **{SymName(cat, p.Goals[0].Tile)}**");
            sb.AppendLine($"- Tahta: {BoardText(cat, p)}");
            sb.AppendLine();
        }

        sb.AppendLine("## Kazayı bul (10 örnek)");
        sb.AppendLine();
        sb.AppendLine("Deney kaydındaki satırlardan biri **imkânsız bir ürün** gösterir (kaza). Oyuncu doğru ürünü üretir; hedef budur.");
        sb.AppendLine();
        n = 0;
        foreach (DailyPuzzle p in accidents)
        {
            n++;
            sb.AppendLine($"**{n}. {p.Date}** (zorluk {p.Difficulty}, en kısa çözüm {p.ShortestSolution}, sınır {p.MoveLimit})");
            sb.AppendLine();
            for (int i = 0; i < p.Log.Count; i++)
            {
                DailyLogLine l = p.Log[i];
                string satir = $"{Sym(cat, l.A)} + {Sym(cat, l.B)} → {Sym(cat, l.Product)}";
                if (i == p.AccidentIndex)
                {
                    DailyRecipe gercek = cat.RecipeFor(cat.IdOf(l.A), cat.IdOf(l.B));
                    string dogru = Pretty(cat.Tile(gercek.Product).Symbol);
                    List<string> yok = new List<string>();
                    int w = cat.IdOf(l.Product);
                    for (int e = 0; e < cat.Elements.Count; e++)
                    {
                        if (cat.Tile(w).Atoms[e] > 0 && !cat.InputsHaveElement(cat.IdOf(l.A), cat.IdOf(l.B), e)) yok.Add(cat.Elements[e]);
                    }
                    sb.AppendLine($"  {i + 1}. ❌ **{satir}** — KAZA: ürün girdilerde olmayan {string.Join(", ", yok)} elementini içeriyor; doğrusu **{dogru}** ({cat.Tile(gercek.Product).DisplayName}).");
                }
                else
                {
                    sb.AppendLine($"  {i + 1}. ✓ {satir}");
                }
            }
            sb.AppendLine();
            sb.AppendLine($"- Hedef (düzeltilmiş ürün): **{SymName(cat, p.Goals[0].Tile)}**");
            sb.AppendLine($"- Tahta: {BoardText(cat, p)}");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string BoardText(DailyCatalog cat, DailyPuzzle p)
    {
        List<string> rows = new List<string>();
        for (int r = 0; r < 4; r++)
        {
            List<string> cells = new List<string>();
            for (int c = 0; c < 4; c++)
            {
                string ad = p.Board[r * 4 + c];
                cells.Add(string.IsNullOrEmpty(ad) ? "·" : Sym(cat, ad));
            }
            rows.Add(string.Join(" ", cells));
        }
        return "`" + string.Join(" / ", rows) + "`";
    }
}
#endif
