using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Nexum.Daily;
using NUnit.Framework;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// GÜNLÜK BULMACA ALTYAPISI (Faz 3 / 3.1) — görsel yok, ölçüm var.
///
/// Altı söz ölçülüyor:
///  1. <b>Aynı tarih → aynı bulmaca</b>: iki bağımsız katalogdan, farklı
///     sırayla, tekrar tekrar üretim; altın dosya (60 tarih).
///  2. <b>Kararlı hesap</b>: FNV-1a ve PCG32 yayınlanmış vektörlerle; üreteç
///     kaynağında yasaklı API yok (tarama + derleme izolasyonu).
///  3. <b>Çözülebilirlik</b>: 730 gün önden, her biri doğrulayıcıdan temiz;
///     çözücü bağımsız bir algoritmayla (yinelemeli derinleşen DFS) çapraz
///     sınanır.
///  4. <b>Zorluk yalnızca haftanın günü</b>; hamle sınırı = en kısa + pay.
///  5. <b>Kimya doğruluğu</b>: bilgi türlerinde kararsız ara ürün (NH, C₂,
///     Fe₂) ve atom korunmayan tarif YOK.
///  6. Her kapı <b>negatif kontrolle</b> sınanır: kapıyı kapatan bir hata
///     elle üretilir ve yakalandığı gösterilir.
/// </summary>
public class DailyTests : NexumTestBase
{
    private const string Tag = "NEXUM_DAILY";
    private const int ReportDays = 730;

    private static DailyCatalog Cat()
    {
        return Reflect.Call<DailyCatalog>("DailyService", "Catalog");
    }

    /// <summary>Önbelleğe girmeyen, taze bir katalog (bağımsızlık ölçümü için).</summary>
    private static DailyCatalog FreshCat()
    {
        UnityEngine.Object asset = Resources.Load("RecipeCatalog");
        Assert.IsNotNull(asset, "RecipeCatalog yok");
        return Reflect.Call<DailyCatalog>("DailyService", "Build", asset);
    }

    private static string ProjectFile(string relative)
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", relative));
    }

    // ================================================ 1. kararlı hesap

    [Test]
    public void Fnv1a_YayinlanmisVektorler()
    {
        // FNV-1a 64: yayınlanmış test vektörleri.
        Assert.AreEqual("cbf29ce484222325", DailyHash.Hex(DailyHash.Fnv1a64("")));
        Assert.AreEqual("af63dc4c8601ec8c", DailyHash.Hex(DailyHash.Fnv1a64("a")));
        Assert.AreEqual("85944171f73967e8", DailyHash.Hex(DailyHash.Fnv1a64("foobar")));
        // Bağımsız (Python) hesaplanmış tohum
        Assert.AreEqual("e5c0a5a908bce7e8", DailyHash.Hex(DailyHash.Fnv1a64("2027-01-01")));
    }

    [Test]
    public void Pcg32_YayinlanmisVektor()
    {
        // pcg-c-basic demo (tohum 42, akış 54) ve bağımsız Python gerçeklemesi.
        DailyRng r = new DailyRng(42UL, 54UL);
        uint[] beklenen = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
        for (int i = 0; i < beklenen.Length; i++) Assert.AreEqual(beklenen[i], r.NextU32(), "çıktı " + i);

        // Günlük tohumdan türeyen ilk üç çıktı (Python ile aynı)
        DailyRng g = new DailyRng(DailyHash.Fnv1a64("2027-01-01"), 1UL);
        Assert.AreEqual(132783976u, g.NextU32());
        Assert.AreEqual(4276371748u, g.NextU32());
        Assert.AreEqual(2918341450u, g.NextU32());
    }

    [Test]
    public void Pcg32_SinirliCekilis_AralikIcinde_VeKaymasiz()
    {
        DailyRng r = new DailyRng(99UL, 3UL);
        int[] sayac = new int[7];
        const int N = 70000;
        for (int i = 0; i < N; i++)
        {
            int v = r.NextBelow(7);
            Assert.IsTrue(v >= 0 && v < 7);
            sayac[v]++;
        }
        for (int k = 0; k < 7; k++)
        {
            Assert.IsTrue(Math.Abs(sayac[k] - N / 7) < N / 7 / 20, $"değer {k}: {sayac[k]} (beklenen ~{N / 7})");
        }
    }

    [Test]
    public void Takvim_HaftaninGunu_ArtikYil_Numara()
    {
        Assert.AreEqual(4, new DailyDate(1970, 1, 1).Weekday, "1970-01-01 Perşembe");
        Assert.AreEqual(5, new DailyDate(2027, 1, 1).Weekday, "2027-01-01 Cuma");
        Assert.AreEqual(2, new DailyDate(2026, 12, 15).Weekday, "2026-12-15 Salı");
        Assert.AreEqual(2, new DailyDate(2000, 2, 29).Weekday, "2000-02-29 Salı");
        Assert.AreEqual(7, new DailyDate(2028, 1, 2).Weekday, "2028-01-02 Pazar");

        Assert.IsTrue(DailyDate.IsLeap(2028));
        Assert.IsFalse(DailyDate.IsLeap(2100), "yüzyıl kuralı");
        Assert.IsTrue(DailyDate.IsLeap(2400), "400 kuralı");
        Assert.IsFalse(DailyDate.IsValid(2100, 2, 29));
        Assert.IsTrue(DailyDate.IsValid(2028, 2, 29));

        Assert.AreEqual(1, DailyCalendar.PuzzleNumber(DailyCalendar.Epoch), "epoch = 1 numaralı bulmaca");
        Assert.AreEqual(0, DailyCalendar.PuzzleNumber(DailyCalendar.Epoch.AddDays(-1)));
        Assert.AreEqual(366, DailyCalendar.PuzzleNumber(new DailyDate(2028, 1, 1)), "2027 artık yıl değil: 365 gün sonra 366");

        // Gidiş-dönüş: 1900'den başlayarak her gün
        DailyDate d = new DailyDate(1900, 1, 1);
        int onceki = d.UnixDays - 1;
        for (int i = 0; i < 219000; i++)
        {
            Assert.AreEqual(onceki + 1, d.UnixDays);
            onceki = d.UnixDays;
            DailyDate geri = DailyDate.FromUnixDays(d.UnixDays);
            Assert.IsTrue(geri.Equals(d), d + " gidiş-dönüş");
            d = d.AddDays(1);
        }
    }

    [Test]
    public void Takvim_Ayristirma_Kati()
    {
        DailyDate d;
        Assert.IsTrue(DailyDate.TryParse("2027-03-01", out d));
        Assert.AreEqual("2027-03-01", d.ToString());
        foreach (string kotu in new[] { null, "", "2027-3-1", "2027/03/01", "2027-13-01", "2027-02-29", "27-03-01", "2027-03-01 ", "２０２７-03-01" })
        {
            Assert.IsFalse(DailyDate.TryParse(kotu, out d), "reddedilmeli: " + (kotu ?? "null"));
        }
    }

    [Test]
    public void Bugun_CihazinYerelTakvimGunu()
    {
        DailyDate d = Reflect.Call<DailyDate>("DailyService", "Today");
        DateTime now = DateTime.Now;
        // gece yarısı sınırında iki okuma arasında gün değişebilir: ±1 gün kabul
        int fark = Math.Abs(d.UnixDays - new DailyDate(now.Year, now.Month, now.Day).UnixDays);
        Assert.LessOrEqual(fark, 1);
    }

    // ===================================================== 2. kaynak taraması

    [Test]
    public void Uretec_YasakliAPIKullanmiyor_KaynakTaramasi()
    {
        string klasor = Path.Combine(Application.dataPath, "Scripts", "Daily");
        string[] dosyalar = Directory.GetFiles(klasor, "*.cs");
        Assert.GreaterOrEqual(dosyalar.Length, 10, "üreteç dosyaları bulunamadı: " + klasor);

        List<string> bulgu = new List<string>();
        foreach (string f in dosyalar) bulgu.AddRange(DailySourceGuard.Scan(Path.GetFileName(f), File.ReadAllText(f)));

        Debug.Log($"{Tag}_KAYNAK: {dosyalar.Length} dosya tarandı, bulgu {bulgu.Count}");
        Assert.IsEmpty(bulgu, string.Join("\n", bulgu));
    }

    [Test]
    public void Uretec_DerlemesiMotordanBagimsiz_VeOyunKaydinaBagliDegil()
    {
        string json = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Daily", "Nexum.Daily.asmdef"));
        StringAssert.Contains("\"noEngineReferences\": true", json, "UnityEngine.Random derlenememeli");
        StringAssert.Contains("\"references\": []", json,
            "üreteç hiçbir derlemeye (Save, Progression…) bağlı olamaz: kişisel zorluk ayarı kapısı");
    }

    [Test]
    public void Uretec_KisiselAyarAlmiyor_YalnizcaTarihVeKatalog()
    {
        System.Reflection.MethodInfo[] m = typeof(DailyGenerator).GetMethods(
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(x => x.Name == "Generate").ToArray();
        Assert.AreEqual(1, m.Length, "tek giriş noktası");
        System.Reflection.ParameterInfo[] p = m[0].GetParameters();
        Assert.AreEqual(2, p.Length);
        Assert.AreEqual(typeof(DailyDate), p[0].ParameterType);
        Assert.AreEqual(typeof(DailyCatalog), p[1].ParameterType);
    }

    [Test]
    public void KaynakTaramasi_NegatifKontrol_YasakliKullanimiYakalar()
    {
        string[] kotu =
        {
            "class A { void F() { var r = new System.Random(5); } }",
            "class A { void F() { var x = UnityEngine.Random.Range(0, 3); } }",
            "class A { int F(string s) { return s.GetHashCode(); } }",
            "class A { void F() { var t = DateTime.Now; } }",
            "class A { float x; }",
            "class A { void F() { var g = Guid.NewGuid(); } }",
        };
        foreach (string k in kotu)
        {
            Assert.IsNotEmpty(DailySourceGuard.Scan("kotu.cs", k), "yakalanmalı: " + k);
        }

        // yorum ve metin sabiti içinde geçen adlar sorun değil
        string temiz = "// System.Random kullanılmaz\nclass A { string s = \"GetHashCode, float, DateTime\"; /* UnityEngine.Random */ int F() { return 1; } }";
        Assert.IsEmpty(DailySourceGuard.Scan("temiz.cs", temiz));
        // GetHashCode TANIMI sorun değil, ÇAĞRISI sorun
        Assert.IsEmpty(DailySourceGuard.Scan("tanim.cs", "struct K { public override int GetHashCode() { return 1; } }"));
    }

    // ============================================ 3. aynı tarih → aynı bulmaca

    [Test]
    public void AyniTarih_AyniBulmaca_IkiBagimsizUretim()
    {
        DailyCatalog a = FreshCat();
        DailyCatalog b = FreshCat();
        Assert.AreNotSame(a, b);
        Assert.AreEqual(a.Fingerprint, b.Fingerprint);

        List<DailyDate> gunler = DailyGolden.Dates();
        string[] ilk = new string[gunler.Count];
        for (int i = 0; i < gunler.Count; i++) ilk[i] = DailyGenerator.Generate(gunler[i], a).Puzzle.Canonical();

        // ikinci üretim: TERS sırada, başka katalog nesnesinden, araya başka günler girerek
        for (int i = gunler.Count - 1; i >= 0; i--)
        {
            DailyGenerator.Generate(gunler[i].AddDays(1), b);   // gizli durum olsaydı kayardı
            string ikinci = DailyGenerator.Generate(gunler[i], b).Puzzle.Canonical();
            Assert.AreEqual(ilk[i], ikinci, gunler[i] + " iki üretimde farklı");
        }
        Debug.Log($"{Tag}_AYNI_TARIH: {gunler.Count} tarih, iki bağımsız üretim birebir aynı");
    }

    [Test]
    public void AyniTarih_KulturdenBagimsiz()
    {
        // Üreteç saat okumaz; tarih dizgisi kültürden bağımsız. Kültürü değiştirip yeniden üret.
        System.Globalization.CultureInfo eski = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            DailyDate d = new DailyDate(2027, 6, 9);
            DailyCatalog cat = Cat();
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
            string tr = DailyGenerator.Generate(d, cat).Puzzle.Canonical();
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("en-US");
            string en = DailyGenerator.Generate(d, cat).Puzzle.Canonical();
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("ar-SA");
            string ar = DailyGenerator.Generate(d, cat).Puzzle.Canonical();
            Assert.AreEqual(tr, en);
            Assert.AreEqual(tr, ar);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = eski;
        }
    }

    [Test]
    public void Katalog_SiraDegisse_BulmacaDegismez()
    {
        // Taş ve tarif listesinin SIRASI katalogda değişirse bulmaca aynı kalmalı.
        DailyCatalog asil = Cat();
        List<DailyTileSpec> taslar = new List<DailyTileSpec>();
        foreach (DailyTile t in asil.Tiles) taslar.Add(new DailyTileSpec { Name = t.Name, Symbol = t.Symbol, DisplayName = t.DisplayName, Unstable = t.Unstable });
        List<DailyRecipeSpec> tarifler = new List<DailyRecipeSpec>();
        foreach (DailyRecipe r in asil.Recipes)
        {
            tarifler.Add(new DailyRecipeSpec { Key = r.Key, A = asil.NameOf(r.A), B = asil.NameOf(r.B), Product = asil.NameOf(r.Product) });
        }
        taslar.Reverse();
        tarifler.Reverse();
        DailyCatalog ters = new DailyCatalog(taslar, tarifler);

        Assert.AreEqual(asil.Fingerprint, ters.Fingerprint);
        foreach (DailyDate d in DailyGolden.Dates().Take(20))
        {
            Assert.AreEqual(DailyGenerator.Generate(d, asil).Puzzle.Canonical(),
                            DailyGenerator.Generate(d, ters).Puzzle.Canonical(), d.ToString());
        }
    }

    // ===================================================== altın dosya

    [Test]
    public void AltinDosya_60Tarih_OzetTutarli()
    {
        string yol = ProjectFile("docs/daily_golden.txt");
        Assert.IsTrue(File.Exists(yol), "altın dosya yok: docs/daily_golden.txt " +
                      "(NEXUM → Günlük Bulmaca → Altın Dosyayı Yaz)");

        string metin = File.ReadAllText(yol);
        List<string> sorun = DailyGolden.Check(metin, Cat());
        foreach (string s in sorun) Debug.Log($"{Tag}_ALTIN_SORUN: {s}");

        DailyGolden.File f = DailyGolden.Parse(metin);
        Debug.Log($"{Tag}_ALTIN: üreteç {f.Generator}, katalog {f.Catalog}, {f.Lines.Count} tarih, sorun {sorun.Count}");

        Assert.AreEqual(60, f.Lines.Count);
        Assert.IsTrue(f.Lines.Any(l => l.Date == "2028-02-29"), "artık gün altın dosyada olmalı");
        Assert.IsTrue(f.Lines.Any(l => l.Date == "2100-03-01"), "yüzyıl kuralı günü altın dosyada olmalı");
        Assert.IsTrue(f.Lines.Any(l => l.Date == "2026-12-31"), "epoch öncesi gün (numara 0) altın dosyada olmalı");
        Assert.IsEmpty(sorun, string.Join("\n", sorun));
    }

    [Test]
    public void AltinDosya_NegatifKontrol_SapmayiYakalar()
    {
        string metin = File.ReadAllText(ProjectFile("docs/daily_golden.txt"));
        DailyCatalog cat = Cat();
        Assert.IsEmpty(DailyGolden.Check(metin, cat));

        // (a) bir özet bozulur
        DailyGolden.File f = DailyGolden.Parse(metin);
        string bozuk = metin.Replace(f.Lines[7].Digest, "0000000000000000");
        List<string> s1 = DailyGolden.Check(bozuk, cat);
        Assert.IsTrue(s1.Any(x => x.StartsWith(f.Lines[7].Date)), "bozulan özet yakalanmalı");

        // (b) katalog değişir: bir tarif kalkar
        List<DailyTileSpec> taslar = cat.Tiles.Select(t => new DailyTileSpec { Name = t.Name, Symbol = t.Symbol, Unstable = t.Unstable }).ToList();
        List<DailyRecipeSpec> tarifler = cat.Recipes.Select(r => new DailyRecipeSpec
        {
            Key = r.Key, A = cat.NameOf(r.A), B = cat.NameOf(r.B), Product = cat.NameOf(r.Product)
        }).ToList();
        DailyRecipeSpec degisen = tarifler.First(r => r.Product == "Tile_NaCl" && r.A == "Tile_Na");
        tarifler.Remove(degisen);
        DailyCatalog eksik = new DailyCatalog(taslar, tarifler);
        List<string> s2 = DailyGolden.Check(metin, eksik);
        Assert.IsTrue(s2.Any(x => x.Contains("KATALOG DEĞİŞTİ")), "katalog değişikliği ilk söylenmeli");

        // (c) üreteç sürümü
        string s3metin = metin.Replace("generator=" + DailyTables.GeneratorVersion, "generator=" + (DailyTables.GeneratorVersion + 1));
        Assert.IsTrue(DailyGolden.Check(s3metin, cat).Any(x => x.Contains("üreteç sürümü")));
    }

    // ====================================== 3. 730 gün: çözülebilirlik, dağılım

    [Test]
    public void Bulmaca730Gun_HepsiUretilir_CozulurVeDogrulanir_RaporYazilir()
    {
        DailyCatalog cat = Cat();
        DailyDate bas = DailyCalendar.Epoch;

        int[] tur = new int[DailySchedule.TypeCount];
        int[] zorluk = new int[6];
        List<int>[] sZorluk = Enumerable.Range(0, 6).Select(_ => new List<int>()).ToArray();
        List<int>[] sTur = Enumerable.Range(0, 5).Select(_ => new List<int>()).ToArray();
        HashSet<string> icerik = new HashSet<string>();
        long toplamMs = 0, enKotuMs = 0;
        int enCokTohum = 0;
        long dugum = 0;
        List<string> sorun = new List<string>();

        for (int i = 0; i < ReportDays; i++)
        {
            DailyDate d = bas.AddDays(i);
            Stopwatch sw = Stopwatch.StartNew();
            DailyResult r = DailyGenerator.Generate(d, cat);
            sw.Stop();

            toplamMs += sw.ElapsedMilliseconds;
            enKotuMs = Math.Max(enKotuMs, sw.ElapsedMilliseconds);
            enCokTohum = Math.Max(enCokTohum, r.Attempts);
            dugum += r.Nodes;

            DailyPuzzle p = r.Puzzle;
            tur[(int)p.Type]++;
            zorluk[p.Difficulty]++;
            sZorluk[p.Difficulty].Add(p.ShortestSolution);
            sTur[(int)p.Type].Add(p.ShortestSolution);
            icerik.Add(p.Type + "|" + string.Join(",", p.Board) + "|" + string.Join(",", p.Goals.Select(g => g.Tile)));

            foreach (string s in DailyVerifier.Verify(p, cat)) sorun.Add(d + ": " + s);
        }

        string[] ad = Enum.GetNames(typeof(DailyPuzzleType));
        Debug.Log($"{Tag}_730: gün={ReportDays} çözülebilir={ReportDays - sorun.Count}/{ReportDays} " +
                  $"benzersiz_içerik={icerik.Count} toplam={toplamMs}ms ort={toplamMs / (double)ReportDays:F2}ms " +
                  $"en_kötü={enKotuMs}ms en_çok_tohum={enCokTohum} düğüm={dugum}");
        for (int t = 0; t < tur.Length; t++)
        {
            Debug.Log($"{Tag}_730_TUR: {ad[t]} {tur[t]} gün, en kısa ort {sTur[t].Average():F2} [{sTur[t].Min()}..{sTur[t].Max()}]");
        }
        for (int z = 1; z <= 5; z++)
        {
            Debug.Log($"{Tag}_730_ZORLUK: d{z} {zorluk[z]} gün, en kısa ort {sZorluk[z].Average():F2} " +
                      $"[{sZorluk[z].Min()}..{sZorluk[z].Max()}] pay {DailyTables.PadFor(z)}");
        }

        Assert.IsEmpty(sorun, string.Join("\n", sorun.Take(20)));

        // tür dağılımı dengeli
        Assert.LessOrEqual(tur.Max() - tur.Min(), 3, "tür dağılımı dengesiz: " + string.Join(",", tur));
        // zorluk dağılımı haftanın gününden: Sal+Çar iki gün
        Assert.AreEqual(zorluk[2], 2 * zorluk[1], "zorluk 2 = Salı+Çarşamba");
        // içerik çeşitliliği
        Assert.GreaterOrEqual(icerik.Count, ReportDays * 0.98, "tekrar eden bulmaca içeriği çok");
        // zorluk basamakları artıyor (en kısa çözüm ortalaması)
        for (int z = 2; z <= 5; z++)
        {
            Assert.Greater(sZorluk[z].Average(), sZorluk[z - 1].Average(), $"d{z} d{z - 1}'den kolay");
        }
    }

    [Test]
    public void Tur_Dagilimi_Dengeli_ArdisikAyniTurYok()
    {
        DailyPuzzleType onceki = (DailyPuzzleType)(-1);
        for (int n = -400; n <= 1200; n++)
        {
            DailyPuzzleType t = DailySchedule.TypeFor(n);
            Assert.AreNotEqual(onceki, t, $"numara {n}: art arda aynı tür");
            onceki = t;
        }

        // her 10 günlük pencerede beş türün hepsi
        for (int bas = -100; bas < 800; bas++)
        {
            HashSet<DailyPuzzleType> gorulen = new HashSet<DailyPuzzleType>();
            for (int k = 0; k < 10; k++) gorulen.Add(DailySchedule.TypeFor(bas + k));
            Assert.AreEqual(5, gorulen.Count, $"numara {bas}…{bas + 9}: eksik tür");
        }
    }

    // ================================================ 4. zorluk ve hamle sınırı

    [Test]
    public void Zorluk_YalnizcaHaftaninGununeBagli_PztKolayPazZor()
    {
        // tablo: Pzt en kolay, Paz en zor, azalmayan
        int onceki = 0;
        for (int w = 1; w <= 7; w++)
        {
            int z = DailyTables.DifficultyFor(w);
            Assert.GreaterOrEqual(z, onceki, "zorluk haftanın günüyle azalmamalı");
            onceki = z;
        }
        Assert.Less(DailyTables.DifficultyFor(1), DailyTables.DifficultyFor(7));

        // üretilen her bulmaca için zorluk = tablodan, başka hiçbir şeyden değil
        DailyCatalog cat = Cat();
        for (int i = 0; i < ReportDays; i++)
        {
            DailyDate d = DailyCalendar.Epoch.AddDays(i);
            DailyPuzzle p = DailyGenerator.Generate(d, cat).Puzzle;
            Assert.AreEqual(DailyTables.DifficultyFor(d.Weekday), p.Difficulty, d.ToString());
        }
    }

    [Test]
    public void HamleSiniri_EnKisaCozumArtiZorlugaBagliPay()
    {
        // pay tablosu: zorlaştıkça azalır
        for (int z = 2; z <= 5; z++) Assert.Less(DailyTables.PadFor(z), DailyTables.PadFor(z - 1));

        DailyCatalog cat = Cat();
        for (int i = 0; i < ReportDays; i++)
        {
            DailyDate d = DailyCalendar.Epoch.AddDays(i);
            DailyPuzzle p = DailyGenerator.Generate(d, cat).Puzzle;
            Assert.AreEqual(p.ShortestSolution + DailyTables.PadFor(p.Difficulty), p.MoveLimit, d.ToString());
            Assert.GreaterOrEqual(p.ShortestSolution, DailyTables.MinShortestFor(p.Type, p.Difficulty), d.ToString());
            Assert.LessOrEqual(p.ShortestSolution, DailyTables.MaxShortestFor(p.Difficulty), d.ToString());
        }
    }

    // ======================================= 5. kimya doğruluğu (bilgi türleri)

    [Test]
    public void Katalog_KararsizUcluk_NH_C2_Fe2_Ve_KorunumsuzDortlu()
    {
        DailyCatalog cat = Cat();

        // 8 Aralık 2026 kararı: başka taş eklenmez / çıkarılmaz
        string[] kararsiz = cat.Tiles.Where(t => t.Unstable).Select(t => t.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        CollectionAssert.AreEqual(new[] { "Tile_C2", "Tile_Fe2", "Tile_NH" }, kararsiz);

        // Atom korunmayan tarifler: KATALOG TESPİTİ (oyunu değiştirmez), bilgi türlerinden
        // dışlanır. Liste değişirse (yeni tarif) bu test de bilerek düşer.
        string[] korunumsuz = cat.Recipes.Where(r => !r.Conserves).Select(r => r.Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Debug.Log($"{Tag}_KORUNUMSUZ: {string.Join(", ", korunumsuz)}");
        CollectionAssert.AreEqual(new[]
        {
            "Tile_C2_Tile_O2", "Tile_Cl2_Tile_Na", "Tile_H2_Tile_N2", "Tile_NH3_Tile_O2",
        }, korunumsuz);

        // bilgi türlerinde kullanılabilen tarifler: 12
        string[] guvenli = cat.Recipes.Where(r => r.KnowledgeSafe).Select(r => r.Key).ToArray();
        Assert.AreEqual(12, guvenli.Length, string.Join(", ", guvenli));
        foreach (DailyRecipe r in cat.Recipes.Where(r => r.KnowledgeSafe))
        {
            Assert.IsFalse(cat.Tile(r.A).Unstable || cat.Tile(r.B).Unstable || cat.Tile(r.Product).Unstable, r.Key);
        }
    }

    [Test]
    public void FormulAyristirma_AtomSayimi()
    {
        List<KeyValuePair<string, int>> a = DailyCatalog.ParseFormula("H<sub>2</sub>CO<sub>3</sub>", "t");
        Assert.AreEqual("H:2,C:1,O:3", string.Join(",", a.Select(x => x.Key + ":" + x.Value)));
        a = DailyCatalog.ParseFormula("Fe<sub>2</sub>O<sub>3</sub>", "t");
        Assert.AreEqual("Fe:2,O:3", string.Join(",", a.Select(x => x.Key + ":" + x.Value)));
        a = DailyCatalog.ParseFormula("CaCO<sub>3</sub>", "t");
        Assert.AreEqual("Ca:1,C:1,O:3", string.Join(",", a.Select(x => x.Key + ":" + x.Value)));
        a = DailyCatalog.ParseFormula("NaCl", "t");
        Assert.AreEqual("Na:1,Cl:1", string.Join(",", a.Select(x => x.Key + ":" + x.Value)));

        Assert.Throws<ArgumentException>(() => DailyCatalog.ParseFormula("H₂O", "u+2082 yasak"));
        Assert.Throws<ArgumentException>(() => DailyCatalog.ParseFormula("h2o", "küçük harf"));
        Assert.Throws<ArgumentException>(() => DailyCatalog.ParseFormula("H<sub>2O", "bozuk etiket"));
    }

    [Test]
    public void BilgiTurleri_KararsizAraUrunYok_ButunTarifler_Guvenli()
    {
        DailyCatalog cat = Cat();
        HashSet<string> kararsiz = new HashSet<string>(cat.Tiles.Where(t => t.Unstable).Select(t => t.Name));
        Assert.AreEqual(3, kararsiz.Count);

        int bilgi = 0, kayitSatiri = 0;
        for (int i = 0; i < ReportDays; i++)
        {
            DailyDate d = DailyCalendar.Epoch.AddDays(i);
            DailyPuzzle p = DailyGenerator.Generate(d, cat).Puzzle;
            if (!p.IsKnowledge) continue;
            bilgi++;

            foreach (string t in p.Board) Assert.IsFalse(kararsiz.Contains(t), $"{d}: tahtada kararsız taş {t}");
            foreach (DailyGoalEntry g in p.Goals) Assert.IsFalse(kararsiz.Contains(g.Tile), $"{d}: hedef kararsız {g.Tile}");
            foreach (DailyLogLine l in p.Log)
            {
                kayitSatiri++;
                Assert.IsFalse(kararsiz.Contains(l.A) || kararsiz.Contains(l.B) || kararsiz.Contains(l.Product), $"{d}: kayıtta kararsız tür");
                DailyRecipe r = cat.RecipeFor(cat.IdOf(l.A), cat.IdOf(l.B));
                Assert.IsNotNull(r, $"{d}: kayıt satırının tarifi yok");
                Assert.IsTrue(r.KnowledgeSafe, $"{d}: bilgi için güvenli olmayan tarif {r.Key}");
            }
        }

        Debug.Log($"{Tag}_BILGI: {bilgi} bilgi bulmacası, {kayitSatiri} kayıt satırı, kararsız tür 0");
        Assert.Greater(bilgi, 250);
    }

    [Test]
    public void BilgiTurleri_NegatifKontrol_KararsizTurVeKorunumsuzTarifYakalanir()
    {
        DailyCatalog cat = Cat();
        DailyPuzzle riddle = FindPuzzle(cat, DailyPuzzleType.FormulaRiddle, 0);
        DailyPuzzle accident = FindPuzzle(cat, DailyPuzzleType.FindTheAccident, 0);
        Assert.IsEmpty(DailyVerifier.Verify(riddle, cat), "başlangıç temiz olmalı");
        Assert.IsEmpty(DailyVerifier.Verify(accident, cat), "başlangıç temiz olmalı");

        // (a) tahtaya kararsız taş (Fe2) konur
        DailyPuzzle a = Clone(riddle);
        int bos = Array.FindIndex(a.Board, s => string.IsNullOrEmpty(s));
        a.Board[bos] = "Tile_Fe2";
        Assert.IsTrue(DailyVerifier.Verify(a, cat).Any(x => x.Contains("kararsız taş")), "kararsız taş yakalanmalı");

        // (b) N ve H yan yana: oyunda NH (kararsız) üretilebilir -> taramada yakalanmalı
        DailyPuzzle b = Clone(riddle);
        for (int i = 0; i < 16; i++) b.Board[i] = "";
        b.Board[0] = "Tile_N";
        b.Board[1] = "Tile_H";
        b.Board[2] = "Tile_O";
        b.Board[3] = "Tile_O";
        b.Goals.Clear();
        b.Goals.Add(new DailyGoalEntry { Tile = "Tile_O2", Amount = 1 });
        List<string> sb = DailyVerifier.Verify(b, cat);
        Assert.IsTrue(sb.Any(x => x.Contains("kararsız/korunumsuz")), "NH üretilebilen tahta yakalanmalı: " + string.Join(" | ", sb));

        // (c) kayıtta atom korunmayan tarif (Cl2 + Na → NaCl) satırı
        DailyPuzzle c = Clone(accident);
        int dogruSatir = c.AccidentIndex == 0 ? 1 : 0;
        c.Log[dogruSatir].A = "Tile_Cl2";
        c.Log[dogruSatir].B = "Tile_Na";
        c.Log[dogruSatir].Product = "Tile_NaCl";
        Assert.IsTrue(DailyVerifier.Verify(c, cat).Any(x => x.Contains("güvenli değil")), "korunumsuz tarif yakalanmalı");

        // (d) kaza satırı aslında doğru bir ürün gösteriyor
        DailyPuzzle d = Clone(accident);
        DailyLogLine ks = d.Log[d.AccidentIndex];
        ks.Product = cat.NameOf(cat.RecipeFor(cat.IdOf(ks.A), cat.IdOf(ks.B)).Product);
        Assert.IsTrue(DailyVerifier.Verify(d, cat).Any(x => x.Contains("aslında doğru")), "sahte kaza yakalanmalı");

        // (e) ipucu yanlış atom sayımı
        DailyPuzzle e = Clone(riddle);
        e.Clue[0].Count += 1;
        Assert.IsTrue(DailyVerifier.Verify(e, cat).Any(x => x.Contains("atom sayımıyla uyuşmuyor")));
    }

    // =========================================== çözücü ve doğrulayıcı kapıları

    [Test]
    public void Dogrulayici_NegatifKontrol_BozukBulmacayiYakalar()
    {
        DailyCatalog cat = Cat();
        DailyPuzzle ok = FindPuzzle(cat, DailyPuzzleType.TargetSynthesis, 2);
        Assert.IsEmpty(DailyVerifier.Verify(ok, cat));

        // hamle sınırı kısaltılır
        DailyPuzzle kisa = Clone(ok);
        kisa.MoveLimit = kisa.ShortestSolution - 1;
        Assert.IsNotEmpty(DailyVerifier.Verify(kisa, cat));

        // en kısa çözüm yalan söylüyor
        DailyPuzzle yalan = Clone(ok);
        yalan.ShortestSolution += 1;
        yalan.MoveLimit += 1;
        Assert.IsTrue(DailyVerifier.Verify(yalan, cat).Any(x => x.Contains("en kısa çözüm")));

        // çözülemez: tahtada yalnızca iki taş kalır
        DailyPuzzle bos = Clone(ok);
        int birakilan = 0;
        for (int i = 0; i < 16; i++)
        {
            if (string.IsNullOrEmpty(bos.Board[i])) continue;
            if (birakilan < 2) { birakilan++; continue; }
            bos.Board[i] = "";
        }
        Assert.IsNotEmpty(DailyVerifier.Verify(bos, cat));

        // zorluk haftanın gününe bağlı değil
        DailyPuzzle zor = Clone(ok);
        zor.Difficulty = zor.Difficulty == 5 ? 1 : zor.Difficulty + 1;
        Assert.IsTrue(DailyVerifier.Verify(zor, cat).Any(x => x.Contains("zorluk")));

        // eksik tarif: gizli tarif gerekli değilse yakalanır
        DailyPuzzle mr = FindPuzzle(cat, DailyPuzzleType.MissingRecipe, 0);
        Assert.IsEmpty(DailyVerifier.Verify(mr, cat));
        DailyPuzzle gereksiz = Clone(mr);
        gereksiz.HiddenRecipeKey = "Tile_Cl_Tile_Na";
        Assert.IsTrue(DailyVerifier.Verify(gereksiz, cat).Any(x => x.Contains("GEREKLİ DEĞİL")), "gereksiz gizli tarif yakalanmalı");
    }

    [Test]
    public void Cozucu_BagimsizAlgoritmayla_AyniEnKisaCozum()
    {
        // Yinelemeli derinleşen DFS: ziyaret kümesi YOK, BFS ile ortak kod yok
        // (yalnızca kaydırma benzetimi ve katalog ortak). En kısa uzunluk aynı olmalı.
        DailyCatalog cat = Cat();
        int sinanan = 0;

        for (int i = 0; i < 400 && sinanan < 40; i++)
        {
            DailyDate d = DailyCalendar.Epoch.AddDays(i);
            DailyResult r = DailyGenerator.Generate(d, cat);
            DailyPuzzle p = r.Puzzle;
            if (p.ShortestSolution > 8) continue;

            byte[] tahta = new byte[16];
            for (int k = 0; k < 16; k++) tahta[k] = string.IsNullOrEmpty(p.Board[k]) ? (byte)0 : (byte)cat.IdOf(p.Board[k]);
            DailyGoalSpec[] hedef = p.Goals.Select(g => new DailyGoalSpec(cat.IdOf(g.Tile), g.Amount)).ToArray();

            int bulunan = -1;
            for (int derinlik = 1; derinlik <= p.ShortestSolution; derinlik++)
            {
                if (Dfs(cat, (byte[])tahta.Clone(), hedef, new int[hedef.Length], derinlik))
                {
                    bulunan = derinlik;
                    break;
                }
            }

            Assert.AreEqual(p.ShortestSolution, bulunan, $"{d}: BFS {p.ShortestSolution}, IDDFS {bulunan}");
            sinanan++;
        }

        Debug.Log($"{Tag}_IDDFS: {sinanan} bulmaca bağımsız algoritmayla sınandı, hepsi aynı");
        Assert.GreaterOrEqual(sinanan, 30);
    }

    private static bool Dfs(DailyCatalog cat, byte[] tahta, DailyGoalSpec[] hedef, int[] sayac, int kalan)
    {
        if (kalan == 0) return false;

        byte[] mark = new byte[16];
        int[] urun = new int[16];

        for (int yon = 0; yon < 4; yon++)
        {
            byte[] c = (byte[])tahta.Clone();
            int n;
            bool u;
            if (!DailyBoard.Shift(c, yon, cat, null, urun, out n, out u, mark)) continue;

            int[] s = (int[])sayac.Clone();
            for (int k = 0; k < n; k++)
            {
                for (int j = 0; j < hedef.Length; j++) if (urun[k] == hedef[j].Tile && s[j] < hedef[j].Amount) s[j]++;
            }

            bool tamam = true;
            for (int j = 0; j < hedef.Length; j++) if (s[j] < hedef[j].Amount) tamam = false;
            if (tamam) return true;

            if (Dfs(cat, c, hedef, s, kalan - 1)) return true;
        }
        return false;
    }

    // ============================================================ geliştirici paneli

    [Test]
    public void GelistiriciPaneli_TarihSec_BulmacaUret()
    {
        object[] args = { "2027-03-01", null };
        bool ok = (bool)Reflect.Call("DevPanel", "GunlukBulmaca", args);
        string rapor = (string)args[1];
        Assert.IsTrue(ok, rapor);
        StringAssert.Contains("2027-03-01", rapor);
        StringAssert.Contains("SAĞLIKLI", rapor);

        DailyPuzzle beklenen = DailyGenerator.Generate(new DailyDate(2027, 3, 1), Cat()).Puzzle;
        StringAssert.Contains(beklenen.Digest(), rapor, "panel aynı bulmacayı göstermeli");

        // geçersiz tarih: üretim yok
        object[] kotu = { "2027-02-30", null };
        Assert.IsFalse((bool)Reflect.Call("DevPanel", "GunlukBulmaca", kotu));
        StringAssert.Contains("geçersiz", (string)kotu[1]);
    }

    [Test]
    public void Uretim_CihazdaAninda_GunBasinaMilisaniyeler()
    {
        DailyCatalog cat = Cat();
        Stopwatch sw = Stopwatch.StartNew();
        long en = 0;
        for (int i = 0; i < 100; i++)
        {
            long t0 = sw.ElapsedMilliseconds;
            DailyGenerator.Generate(DailyCalendar.Epoch.AddDays(i), cat);
            en = Math.Max(en, sw.ElapsedMilliseconds - t0);
        }
        sw.Stop();
        Debug.Log($"{Tag}_SURE: 100 gün {sw.ElapsedMilliseconds} ms, en kötü gün {en} ms (Editör, Mono)");
        Assert.Less(en, 500, "tek günün üretimi yarım saniyeyi aşıyor");
    }

    // ------------------------------------------------------------- yardımcı

    private static DailyPuzzle FindPuzzle(DailyCatalog cat, DailyPuzzleType tur, int atla)
    {
        for (int i = 0; i < 400; i++)
        {
            DailyPuzzle p = DailyGenerator.Generate(DailyCalendar.Epoch.AddDays(i), cat).Puzzle;
            if (p.Type == tur && atla-- == 0) return p;
        }
        Assert.Fail("bulmaca bulunamadı: " + tur);
        return null;
    }

    private static DailyPuzzle Clone(DailyPuzzle p)
    {
        DailyPuzzle c = new DailyPuzzle();
        c.GeneratorVersion = p.GeneratorVersion;
        c.Date = p.Date;
        c.Number = p.Number;
        c.Weekday = p.Weekday;
        c.Type = p.Type;
        c.Difficulty = p.Difficulty;
        c.Board = (string[])p.Board.Clone();
        c.Goals = p.Goals.Select(g => new DailyGoalEntry { Tile = g.Tile, Amount = g.Amount }).ToList();
        c.MoveLimit = p.MoveLimit;
        c.ShortestSolution = p.ShortestSolution;
        c.Attempt = p.Attempt;
        c.HiddenRecipeKey = p.HiddenRecipeKey;
        c.Clue = p.Clue.Select(a => new DailyClueAtom { Element = a.Element, Count = a.Count }).ToList();
        c.Log = p.Log.Select(l => new DailyLogLine { A = l.A, B = l.B, Product = l.Product }).ToList();
        c.AccidentIndex = p.AccidentIndex;
        return c;
    }
}
