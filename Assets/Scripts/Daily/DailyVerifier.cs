using System.Collections.Generic;
using System.Globalization;

namespace Nexum.Daily
{
    /// <summary>
    /// Bir bulmacayı YALNIZCA kendi alanlarından ve katalogdan yeniden sınar.
    /// Üretecin iç durumuna (plan, tohum, aday listesi) bakmaz: "bu veri bir
    /// bulmaca olarak sağlıklı mı?" sorusunun cevabıdır. Doğrulayıcı ve
    /// üreteç aynı kodu paylaşmaz; paylaştıkları yalnızca kaydırma
    /// benzetimi (<see cref="DailyBoard"/>) ve katalogdur — benzetimin
    /// kendisi gerçek oyunla <c>DailyParityTests</c> ile eşlenir.
    /// </summary>
    public static class DailyVerifier
    {
        /// <summary>Boş liste = sağlıklı. Her madde bir ihlali söyler.</summary>
        public static List<string> Verify(DailyPuzzle p, DailyCatalog cat)
        {
            List<string> hata = new List<string>();

            // --- takvim ve tür
            DailyDate tarih;
            if (!DailyDate.TryParse(p.Date, out tarih))
            {
                hata.Add("tarih ayrıştırılamadı: " + p.Date);
                return hata;
            }
            if (p.GeneratorVersion != DailyTables.GeneratorVersion) hata.Add("üreteç sürümü " + p.GeneratorVersion + " desteklenmiyor");
            if (p.Number != DailyCalendar.PuzzleNumber(tarih)) hata.Add("numara tarihle uyuşmuyor");
            if (p.Weekday != tarih.Weekday) hata.Add("haftanın günü tarihle uyuşmuyor");
            if (p.Difficulty != DailyTables.DifficultyFor(tarih.Weekday)) hata.Add("zorluk haftanın gününe bağlı değil");
            if (p.Type != DailySchedule.TypeFor(p.Number)) hata.Add("tür takvimle uyuşmuyor");

            // --- tahta
            byte[] tahta = new byte[DailyBoard.Cells];
            int taskSayisi = 0;
            if (p.Board == null || p.Board.Length != DailyBoard.Cells)
            {
                hata.Add("tahta 16 hücre değil");
                return hata;
            }
            for (int i = 0; i < DailyBoard.Cells; i++)
            {
                if (string.IsNullOrEmpty(p.Board[i])) continue;
                int id;
                if (!cat.TryIdOf(p.Board[i], out id)) { hata.Add("tahtada katalogda olmayan taş: " + p.Board[i]); continue; }
                tahta[i] = (byte)id;
                taskSayisi++;
                if (p.IsKnowledge && cat.Tile(id).Unstable) hata.Add("bilgi türünde kararsız taş tahtada: " + p.Board[i]);
            }
            if (taskSayisi < 2) hata.Add("tahtada en az iki taş olmalı");
            if (hata.Count > 0) return hata;

            // --- hedefler
            if (p.Goals.Count < 1 || p.Goals.Count > 6) hata.Add("hedef sayısı geçersiz");
            DailyGoalSpec[] hedef = new DailyGoalSpec[p.Goals.Count];
            for (int i = 0; i < p.Goals.Count; i++)
            {
                int id;
                if (!cat.TryIdOf(p.Goals[i].Tile, out id)) { hata.Add("hedef katalogda yok: " + p.Goals[i].Tile); continue; }
                DailyTile t = cat.Tile(id);
                if (t.IsBasic) hata.Add("hedef temel element olamaz: " + t.Name);
                if (t.Unstable) hata.Add("hedef kararsız ara ürün olamaz: " + t.Name);
                if (p.Goals[i].Amount < 1 || p.Goals[i].Amount > 7) hata.Add("hedef adedi 1..7 değil: " + t.Name);
                hedef[i] = new DailyGoalSpec(id, p.Goals[i].Amount);
            }
            if (hata.Count > 0) return hata;

            // --- çözülebilirlik ve hamle sınırı
            if (p.MoveLimit != p.ShortestSolution + DailyTables.PadFor(p.Difficulty))
            {
                hata.Add("hamle sınırı = en kısa + pay değil (" + p.MoveLimit + " ≠ " + p.ShortestSolution + "+" + DailyTables.PadFor(p.Difficulty) + ")");
            }

            DailySolveResult bul = DailySolver.FindShortest(cat, tahta, hedef, p.MoveLimit, DailyTables.SolveNodeCap * 4, null);
            if (bul.Capped) hata.Add("çözücü düğüm sınırına takıldı: sonuç kesin değil");
            else if (!bul.Solved) hata.Add("hamle sınırı içinde ÇÖZÜLEMİYOR");
            else
            {
                if (bul.Length != p.ShortestSolution) hata.Add("en kısa çözüm " + bul.Length + ", bulmaca " + p.ShortestSolution + " diyor");
                string replayHata = Replay(cat, tahta, hedef, bul.Path);
                if (replayHata != null) hata.Add("çözüm yeniden oynatılamadı: " + replayHata);
            }

            // --- türe özgü kurallar
            if (p.IsKnowledge)
            {
                DailySolveResult tara = DailySolver.ScanUnsafe(cat, tahta, hedef, p.MoveLimit, DailyTables.ScanNodeCap * 4, null);
                if (tara.Capped) hata.Add("bilgi taraması düğüm sınırına takıldı");
                if (tara.UnsafeMerge) hata.Add("bilgi türünde kararsız/korunumsuz bir tarif tetiklenebiliyor");
            }

            switch (p.Type)
            {
                case DailyPuzzleType.MissingRecipe: VerifyMissing(p, cat, tahta, hedef, hata); break;
                case DailyPuzzleType.FormulaRiddle: VerifyRiddle(p, cat, hedef, hata); break;
                case DailyPuzzleType.FindTheAccident: VerifyAccident(p, cat, hedef, hata); break;
            }

            return hata;
        }

        private static void VerifyMissing(DailyPuzzle p, DailyCatalog cat, byte[] tahta, DailyGoalSpec[] hedef, List<string> hata)
        {
            DailyRecipe gizli = cat.RecipeByKey(p.HiddenRecipeKey);
            if (gizli == null) { hata.Add("gizli tarif katalogda yok: " + p.HiddenRecipeKey); return; }
            if (gizli.Unstable) hata.Add("gizli tarif kararsız tür içeriyor");

            DailySolveResult onsuz = DailySolver.FindShortest(cat, tahta, hedef, p.MoveLimit, DailyTables.SolveNodeCap * 4, gizli);
            if (onsuz.Capped) hata.Add("gizli tarif sınaması düğüm sınırına takıldı");
            else if (onsuz.Solved) hata.Add("gizli tarif GEREKLİ DEĞİL (onsuz da çözülüyor)");
        }

        private static void VerifyRiddle(DailyPuzzle p, DailyCatalog cat, DailyGoalSpec[] hedef, List<string> hata)
        {
            if (hedef.Length != 1) { hata.Add("formül bilmecesinin tek hedefi olmalı"); return; }

            DailyTile t = cat.Tile(hedef[0].Tile);
            int[] beklenen = t.Atoms;

            int[] verilen = new int[cat.Elements.Count];
            foreach (DailyClueAtom a in p.Clue)
            {
                int e = cat.Elements.IndexOf(a.Element);
                if (e < 0) { hata.Add("ipucunda katalogda olmayan element: " + a.Element); return; }
                verilen[e] += a.Count;
            }
            for (int e = 0; e < verilen.Length; e++)
            {
                if (verilen[e] != beklenen[e]) { hata.Add("ipucu hedefin atom sayımıyla uyuşmuyor"); return; }
            }

            foreach (DailyTile d in cat.Tiles)
            {
                if (d.Id == t.Id) continue;
                bool ayni = true;
                for (int e = 0; e < beklenen.Length; e++) if (d.Atoms[e] != beklenen[e]) { ayni = false; break; }
                if (ayni) hata.Add("ipucu benzersiz değil: " + d.Name + " aynı atom sayımına sahip");
            }
        }

        private static void VerifyAccident(DailyPuzzle p, DailyCatalog cat, DailyGoalSpec[] hedef, List<string> hata)
        {
            if (hedef.Length != 1) { hata.Add("kaza bulmacasının tek hedefi olmalı"); return; }
            if (p.Log.Count < 2) { hata.Add("deney kaydı en az iki satır olmalı"); return; }
            if (p.AccidentIndex < 0 || p.AccidentIndex >= p.Log.Count) { hata.Add("kaza satırı aralık dışı"); return; }

            for (int i = 0; i < p.Log.Count; i++)
            {
                DailyLogLine satir = p.Log[i];
                int a, b, gosterilen;
                if (!cat.TryIdOf(satir.A, out a) || !cat.TryIdOf(satir.B, out b) || !cat.TryIdOf(satir.Product, out gosterilen))
                {
                    hata.Add("kayıt satırı " + i + ": katalogda olmayan taş");
                    continue;
                }

                DailyRecipe gercek = cat.RecipeFor(a, b);
                if (gercek == null) { hata.Add("kayıt satırı " + i + ": girdi çiftinin tarifi yok"); continue; }
                if (!gercek.KnowledgeSafe) hata.Add("kayıt satırı " + i + ": tarif bilgi için güvenli değil (" + gercek.Key + ")");

                if (i != p.AccidentIndex)
                {
                    if (gercek.Product != gosterilen) hata.Add("kayıt satırı " + i + ": doğru satır yanlış ürün gösteriyor");
                    continue;
                }

                // KAZA satırı: gösterilen ürün imkânsız (girdilerde olmayan element içeriyor)
                if (gercek.Product == gosterilen) hata.Add("kaza satırı aslında doğru");
                if (cat.Tile(gosterilen).Unstable) hata.Add("kaza satırının yanlış ürünü kararsız tür");

                bool imkansiz = false;
                for (int e = 0; e < cat.Elements.Count; e++)
                {
                    if (cat.Tile(gosterilen).Atoms[e] > 0 && !cat.InputsHaveElement(a, b, e)) imkansiz = true;
                }
                if (!imkansiz) hata.Add("kaza satırının ürünü imkânsız değil (tüm elementleri girdilerde var)");

                if (hedef[0].Tile != gercek.Product) hata.Add("hedef, kaza satırının DOĞRU ürünü değil");
            }
        }

        /// <summary>Çözümü kaydırma benzetimiyle yeniden oynatır; hedefe tam sonda varılmalı.</summary>
        public static string Replay(DailyCatalog cat, byte[] board, DailyGoalSpec[] goals, int[] path)
        {
            byte[] c = (byte[])board.Clone();
            byte[] mark = new byte[DailyBoard.Cells];
            int[] urun = new int[DailyBoard.Cells];
            int[] sayac = new int[goals.Length];

            for (int adim = 0; adim < path.Length; adim++)
            {
                int n;
                bool unsafeMerge;
                if (!DailyBoard.Shift(c, path[adim], cat, null, urun, out n, out unsafeMerge, mark))
                {
                    return "adım " + (adim + 1) + " tahtayı değiştirmiyor";
                }
                for (int k = 0; k < n; k++)
                {
                    for (int j = 0; j < goals.Length; j++) if (urun[k] == goals[j].Tile) sayac[j]++;
                }

                bool hepsi = true;
                for (int j = 0; j < goals.Length; j++) if (sayac[j] < goals[j].Amount) hepsi = false;
                if (hepsi && adim != path.Length - 1) return "hedefe erken varıldı (adım " + (adim + 1) + ")";
                if (!hepsi && adim == path.Length - 1) return "son adımda hedefe varılamadı";
            }
            return null;
        }
    }
}
