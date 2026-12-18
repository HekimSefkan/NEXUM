using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Nexum.Daily;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// GÜNLÜK PAYLAŞIM METNİ (Faz 3 / 3.5).
///
/// Ölçülen kurallar (görev metni):
///  - biçim: satır 1 "NEXUM #N · tür", satır 2 hamle/deneme, satır 3 tarih (+ seri ≥ 2),
///  - N = epoch'tan bu yana gün + 1,
///  - <b>SIZINTI YOK:</b> o bulmacanın çözümündeki element, formül ve ürün adlarından
///    HİÇBİRİ metinde geçmez — beş türün hepsinde, 60 altın tarihte, iki dilde,
///  - emoji yalnızca paylaşılan metinde (oyun içi sözlükte yok).
/// </summary>
public class DailyShareTests : NexumTestBase
{
    private const string Tag = "NEXUM_SHARE_TEST";

    private string yedek;

    [SetUp]
    public void Hazirla()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw("{\"saveVersion\":10}");
        Loc.SetLanguage(Loc.Language.Turkish);
    }

    [TearDown]
    public void Temizle()
    {
        Loc.SetLanguage(Loc.Language.Turkish);
        SaveService.ImportRaw(yedek);
    }

    private static DailyCatalog Cat()
    {
        return Reflect.Call<DailyCatalog>("DailyService", "Catalog");
    }

    private static DailyShare.Words Words()
    {
        return new DailyShare.Words
        {
            TypeName = "Hedefli sentez",
            MovesWord = "hamle",
            StreakWord = "Seri",
        };
    }

    private static DailyPuzzle Sahte(DailyPuzzleType tur, int limit = 6, int numara = 12, string tarih = "2027-01-12")
    {
        return new DailyPuzzle { Type = tur, MoveLimit = limit, Number = numara, Date = tarih };
    }

    // ---------------------------------------------------------------- biçim

    [Test]
    public void Bicim_IzgaraliTur_UcSatir()
    {
        DailyPuzzle p = Sahte(DailyPuzzleType.TargetSynthesis, 6);
        string t = DailyShare.Compose(p, new DailyShare.Outcome { MovesUsed = 4, Streak = 5 }, Words());

        string[] satir = t.Split('\n');
        Assert.AreEqual(3, satir.Length, t);
        Assert.AreEqual("NEXUM #12 · Hedefli sentez", satir[0]);
        Assert.AreEqual("\U0001F7E6\U0001F7E6\U0001F7E6\U0001F7E6⬜⬜ ✅ 4/6 hamle", satir[1]);
        Assert.AreEqual("2027-01-12 · ⚗️ Seri 5", satir[2]);
    }

    [Test]
    public void Bicim_IzgarasizTur_YanlislarCarpiSonDenemeTik()
    {
        DailyPuzzle p = Sahte(DailyPuzzleType.FormulaRiddle);
        string[] satir = DailyShare.Compose(p, new DailyShare.Outcome { WrongAttempts = 2, Streak = 0 }, Words()).Split('\n');
        Assert.AreEqual("❌❌✅", satir[1]);

        satir = DailyShare.Compose(p, new DailyShare.Outcome { WrongAttempts = 0 }, Words()).Split('\n');
        Assert.AreEqual("✅", satir[1], "ilk denemede çözüm: yalnızca tik");
    }

    [Test]
    public void Bicim_SeriSatiriYalnizcaIkiVeUstu()
    {
        DailyPuzzle p = Sahte(DailyPuzzleType.Chain);
        foreach (int seri in new[] { 0, 1 })
        {
            string[] s = DailyShare.Compose(p, new DailyShare.Outcome { MovesUsed = 3, Streak = seri }, Words()).Split('\n');
            Assert.AreEqual("2027-01-12", s[2], $"seri {seri}: yalnızca tarih olmalı");
        }
        string[] iki = DailyShare.Compose(p, new DailyShare.Outcome { MovesUsed = 3, Streak = 2 }, Words()).Split('\n');
        Assert.IsTrue(iki[2].EndsWith("Seri 2"), iki[2]);
    }

    [Test]
    public void Numara_EpochtanBuyanaGunArtiBir()
    {
        // Epoch günü 1. bulmaca; numara üreteçten gelir ve metinde AYNEN yazılır.
        DailyPuzzle p = DailyService_Generate(DailyCalendar.Epoch.AddDays(41));
        Assert.AreEqual(42, p.Number);
        string t = DailyShare.Compose(p, new DailyShare.Outcome { MovesUsed = 1 }, Words());
        Assert.IsTrue(t.StartsWith("NEXUM #42 · "), t);
    }

    private static DailyPuzzle DailyService_Generate(DailyDate d)
    {
        return DailyGenerator.Generate(d, Cat()).Puzzle;
    }

    // ---------------------------------------------------------------- SIZINTI YOK

    private static readonly Regex Etiket = new Regex("<[^>]+>");

    private static string Duz(string s)
    {
        return Etiket.Replace(s ?? "", "").Replace(" ", "");
    }

    /// <summary>Bulmacanın içeriğinden çıkarılabilecek her anahtar: element, formül, ürün adı.</summary>
    private static HashSet<string> Yasaklilar(DailyPuzzle p, DailyCatalog cat)
    {
        HashSet<string> kume = new HashSet<string>();

        Action<string> tasEkle = ad =>
        {
            if (string.IsNullOrEmpty(ad)) return;
            int id;
            if (!cat.TryIdOf(ad, out id)) { kume.Add(ad); return; }
            DailyTile t = cat.Tile(id);
            kume.Add(ad);
            kume.Add(ad.StartsWith("Tile_") ? ad.Substring(5) : ad);
            kume.Add(Duz(t.Symbol));
            kume.Add(t.Symbol ?? "");
            if (!string.IsNullOrEmpty(t.DisplayName)) kume.Add(t.DisplayName);
        };

        foreach (string b in p.Board) tasEkle(b);
        foreach (DailyGoalEntry g in p.Goals) tasEkle(g.Tile);
        foreach (DailyLogLine l in p.Log) { tasEkle(l.A); tasEkle(l.B); tasEkle(l.Product); }
        foreach (DailyClueAtom a in p.Clue) kume.Add(a.Element);

        if (!string.IsNullOrEmpty(p.HiddenRecipeKey))
        {
            kume.Add(p.HiddenRecipeKey);
            DailyRecipe r = cat.RecipeByKey(p.HiddenRecipeKey);
            if (r != null)
            {
                tasEkle(cat.NameOf(r.A));
                tasEkle(cat.NameOf(r.B));
                tasEkle(cat.NameOf(r.Product));
            }
        }

        // Tüm katalogun element sembolleri (tek harfliler dahil) ve tüm formüller
        foreach (string e in cat.Elements) kume.Add(e);
        foreach (DailyTile t in cat.Tiles) { kume.Add(Duz(t.Symbol)); kume.Add(t.Name.StartsWith("Tile_") ? t.Name.Substring(5) : t.Name); }

        kume.RemoveWhere(string.IsNullOrWhiteSpace);
        return kume;
    }

    private static bool TamSozcukGeciyor(string metin, string anahtar)
    {
        // "N" NEXUM'un içinde geçmez; yalnızca harf/rakamla çevrilmemiş tam sözcük sayılır
        string desen = @"(?<![\p{L}\p{N}])" + Regex.Escape(anahtar) + @"(?![\p{L}\p{N}])";
        return Regex.IsMatch(metin, desen);
    }

    [Test]
    public void SizintiYok_BesTur_AltmisAltinTarih_IkiDil()
    {
        DailyCatalog cat = Cat();
        List<DailyDate> gunler = DailyGolden.Dates();
        Assert.AreEqual(DailyGolden.ExpectedCount, gunler.Count);

        HashSet<DailyPuzzleType> turler = new HashSet<DailyPuzzleType>();
        int kontrol = 0;

        foreach (Loc.Language dil in new[] { Loc.Language.Turkish, Loc.Language.English })
        {
            Loc.SetLanguage(dil);

            foreach (DailyDate gun in gunler)
            {
                DailyPuzzle p = DailyGenerator.Generate(gun, cat).Puzzle;
                turler.Add(p.Type);

                // gerçek yerelleştirilmiş sözcüklerle, gerçek köprüyle (DailyShareActions)
                bool izgara = DailyShare.IsGridType(p.Type);
                string metin = Reflect.Call<string>("DailyShareActions", "BuildText", p,
                                                    izgara ? Math.Max(1, p.MoveLimit - 1) : 0,
                                                    izgara ? 0 : 2);

                Assert.IsFalse(string.IsNullOrEmpty(metin), p.Date);
                foreach (string yasak in Yasaklilar(p, cat))
                {
                    Assert.IsFalse(TamSozcukGeciyor(metin, yasak),
                        $"{dil} {p.Date} {p.Type}: paylaşım metni '{yasak}' içeriyor:\n{metin}");
                }
                kontrol++;
            }
        }

        Assert.AreEqual(5, turler.Count, "altın tarihler beş türün hepsini kapsamalı: " + string.Join(",", turler));
        Debug.Log($"{Tag}_SIZINTI: {kontrol} (tarih x dil) metin, {turler.Count} tür, sızıntı yok");
    }

    [Test]
    public void SizintiYok_MetinYalnizcaSayiTarihVeSabitSozcuk()
    {
        // Aynı numara + tarih + hamle için TÜM türlerde metnin yapısı sabit: bulmaca
        // içeriğine bağlı değişken parça yok (tür adı hariç).
        DailyCatalog cat = Cat();
        DailyDate gun = DailyGolden.Dates()[0];
        DailyPuzzle p = DailyGenerator.Generate(gun, cat).Puzzle;
        DailyShare.Outcome o = new DailyShare.Outcome { MovesUsed = 2, WrongAttempts = 1, Streak = 3 };

        string a = DailyShare.Compose(p, o, Words());
        p.Goals.Clear(); p.Log.Clear(); p.Clue.Clear(); p.HiddenRecipeKey = "";
        for (int i = 0; i < p.Board.Length; i++) p.Board[i] = "";
        string b = DailyShare.Compose(p, o, Words());

        Assert.AreEqual(a, b, "metin bulmacanın içeriğine bağlı: içerik silinince değişti");
    }

    // ---------------------------------------------------------------- emoji yalnızca paylaşılan metinde

    [Test]
    public void Emoji_YalnizcaPaylasilanMetinde_OyunIciSozlukteYok()
    {
        // Oxanium atlasında emoji glifi yok ve olmamalı: oyun içinde hiçbir sözlük metni emoji taşımaz.
        int tarandi = 0;
        foreach (Loc.Language dil in new[] { Loc.Language.Turkish, Loc.Language.English })
        {
            Loc.SetLanguage(dil);
            foreach (string anahtar in Loc.Keys.ToList())
            {
                string v = Loc.Get(anahtar);
                tarandi++;
                foreach (char c in v)
                {
                    Assert.IsFalse(char.IsSurrogate(c), $"{dil} {anahtar}: emoji (vekil çift) var");
                    Assert.IsFalse(c == '✅' || c == '❌' || c == '⬜' || c == '⚗',
                                   $"{dil} {anahtar}: paylaşım emojisi oyun içi sözlükte");
                }
            }
        }
        Debug.Log($"{Tag}_EMOJI: {tarandi} sözlük girdisi tarandı, emoji yok");
    }
}
