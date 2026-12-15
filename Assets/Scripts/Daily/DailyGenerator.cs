using System;
using System.Collections.Generic;

namespace Nexum.Daily
{
    public sealed class DailyResult
    {
        public DailyPuzzle Puzzle;
        public int[] Solution;      // en kısa çözümün yön dizisi (KAYDEDİLMEZ; ipucu/doğrulama için)
        public int Attempts;        // kaç tohum denendi (1 = ilk tohum tuttu)
        public int Nodes;           // tüm denemelerde ziyaret edilen durum sayısı (maliyet göstergesi)
    }

    /// <summary>
    /// Günlük bulmaca üreteci, sürüm 1.
    ///
    /// Tarih → FNV-1a tohum → PCG32. Aynı tarih ve aynı katalog her cihazda
    /// aynı bulmacayı verir; hiçbir yerde <c>System.Random</c>,
    /// <c>UnityEngine.Random</c>, <c>GetHashCode</c>, kayan nokta ya da saat
    /// kullanılmaz.
    ///
    /// Yöntem: hedefi seç → tarif ağacından (plan) gereken temel taşları çıkar
    /// → sabit tahtaya serpiştir (+ oyalayıcı taşlar) → BFS ile EN KISA
    /// çözümü bul → hamle sınırı = en kısa + zorluk payı. Çözülemezse ya da
    /// bantlar tutmazsa tohum+1 ile aynı gün yeniden denenir.
    /// </summary>
    public static class DailyGenerator
    {
        public static DailyResult Generate(DailyDate date, DailyCatalog catalog)
        {
            int number = DailyCalendar.PuzzleNumber(date);
            int weekday = date.Weekday;
            int difficulty = DailyTables.DifficultyFor(weekday);
            DailyPuzzleType type = DailySchedule.TypeFor(number);

            ulong baseSeed = DailyHash.Fnv1a64(date.ToString());
            int nodes = 0;

            for (int attempt = 0; attempt < DailyTables.MaxAttempts; attempt++)
            {
                ulong seed;
                unchecked { seed = baseSeed + (ulong)attempt; }
                DailyRng rng = new DailyRng(seed, (ulong)DailyTables.GeneratorVersion);

                DailyPuzzle p = new DailyPuzzle();
                p.GeneratorVersion = DailyTables.GeneratorVersion;
                p.Date = date.ToString();
                p.Number = number;
                p.Weekday = weekday;
                p.Type = type;
                p.Difficulty = difficulty;
                p.Attempt = attempt;

                int[] solution;
                if (TryBuild(catalog, rng, p, out solution, ref nodes))
                {
                    DailyResult r = new DailyResult();
                    r.Puzzle = p;
                    r.Solution = solution;
                    r.Attempts = attempt + 1;
                    r.Nodes = nodes;
                    return r;
                }
            }

            throw new InvalidOperationException("günlük bulmaca üretilemedi: " + date + " (" + DailyTables.MaxAttempts + " tohum denendi)");
        }

        // ------------------------------------------------------------ plan

        private sealed class PlanNode
        {
            public int Tile;
            public DailyRecipe Recipe;     // null = yaprak (temel element)
            public PlanNode Left;
            public PlanNode Right;
            public int Height;

            public void Leaves(List<int> into)
            {
                if (Recipe == null) { into.Add(Tile); return; }
                Left.Leaves(into);
                Right.Leaves(into);
            }

            /// <summary>Art sıralı adım listesi (alt ağaçlar önce).</summary>
            public void Steps(List<PlanNode> into)
            {
                if (Recipe == null) return;
                Left.Steps(into);
                Right.Steps(into);
                into.Add(this);
            }
        }

        private static bool CanBuild(DailyCatalog cat, int tile, bool safeOnly, int guard)
        {
            DailyTile t = cat.Tile(tile);
            if (t.IsBasic) return true;
            if (guard <= 0) return false;

            foreach (DailyRecipe r in t.producers)
            {
                if (safeOnly && !r.KnowledgeSafe) continue;
                if (CanBuild(cat, r.A, safeOnly, guard - 1) && CanBuild(cat, r.B, safeOnly, guard - 1)) return true;
            }
            return false;
        }

        private static PlanNode BuildPlan(DailyCatalog cat, int tile, DailyRng rng, bool safeOnly)
        {
            DailyTile t = cat.Tile(tile);
            PlanNode node = new PlanNode();
            node.Tile = tile;

            if (t.IsBasic) return node;

            List<DailyRecipe> aday = new List<DailyRecipe>();
            foreach (DailyRecipe r in t.producers)
            {
                if (safeOnly && !r.KnowledgeSafe) continue;
                if (CanBuild(cat, r.A, safeOnly, 6) && CanBuild(cat, r.B, safeOnly, 6)) aday.Add(r);
            }
            if (aday.Count == 0) return null;

            DailyRecipe secilen = aday[rng.NextBelow(aday.Count)];
            node.Recipe = secilen;
            node.Left = BuildPlan(cat, secilen.A, rng, safeOnly);
            node.Right = BuildPlan(cat, secilen.B, rng, safeOnly);
            if (node.Left == null || node.Right == null) return null;
            node.Height = 1 + Math.Max(node.Left.Height, node.Right.Height);
            return node;
        }

        // -------------------------------------------------------- üretim

        private static bool TryBuild(DailyCatalog cat, DailyRng rng, DailyPuzzle p, out int[] solution, ref int nodes)
        {
            solution = null;
            bool knowledge = p.IsKnowledge;
            DailyTables.GoalBand band = DailyTables.BandFor(p.Type, p.Difficulty);

            // Hedef adayları: temel olmayan, kararsız OLMAYAN taşlar (kimlik sırası), rastgele karıştırılmış.
            List<int> adaylar = new List<int>();
            foreach (DailyTile t in cat.Tiles)
            {
                if (t.IsBasic || t.Unstable) continue;
                adaylar.Add(t.Id);
            }
            rng.Shuffle(adaylar);

            List<PlanNode> planlar = new List<PlanNode>();
            List<int> hedefler = new List<int>();

            // FindTheAccident'te hedef, günlük planın düzeltilecek adımının ürünüdür.
            PlanNode kazaSurecKok = null;
            PlanNode kazaAdimi = null;
            List<PlanNode> kazaAdimlari = null;
            int kazaIndeksi = -1;
            int yanlisUrun = 0;

            foreach (int aday in adaylar)
            {
                if (hedefler.Count >= (p.Type == DailyPuzzleType.FindTheAccident ? 1 : band.Count)) break;

                PlanNode plan = BuildPlan(cat, aday, rng, knowledge);
                if (plan == null) continue;

                switch (p.Type)
                {
                    case DailyPuzzleType.FindTheAccident:
                    {
                        List<PlanNode> adimlar = new List<PlanNode>();
                        plan.Steps(adimlar);
                        if (adimlar.Count < 2) continue;

                        List<int> uygun = new List<int>();
                        for (int i = 0; i < adimlar.Count; i++)
                        {
                            int h = adimlar[i].Height;
                            if (h >= band.MinHeight && h <= band.MaxHeight) uygun.Add(i);
                        }
                        if (uygun.Count == 0) continue;

                        int j = uygun[rng.NextBelow(uygun.Count)];
                        PlanNode adim = adimlar[j];

                        // Yanlış ürün: kararsız olmayan, girdilerde BULUNMAYAN bir element içeren taş.
                        List<int> yanlislar = new List<int>();
                        foreach (DailyTile w in cat.Tiles)
                        {
                            if (w.Unstable) continue;
                            for (int e = 0; e < cat.Elements.Count; e++)
                            {
                                if (w.Atoms[e] > 0 && !cat.InputsHaveElement(adim.Recipe.A, adim.Recipe.B, e))
                                {
                                    yanlislar.Add(w.Id);
                                    break;
                                }
                            }
                        }
                        if (yanlislar.Count == 0) continue;

                        kazaSurecKok = plan;
                        kazaAdimlari = adimlar;
                        kazaAdimi = adim;
                        kazaIndeksi = j;
                        yanlisUrun = yanlislar[rng.NextBelow(yanlislar.Count)];
                        planlar.Add(adim);
                        hedefler.Add(adim.Tile);
                        break;
                    }

                    case DailyPuzzleType.FormulaRiddle:
                    {
                        if (plan.Height < band.MinHeight || plan.Height > band.MaxHeight) continue;
                        if (!CompositionUnique(cat, aday)) continue;
                        planlar.Add(plan);
                        hedefler.Add(aday);
                        break;
                    }

                    default:
                    {
                        if (plan.Height < band.MinHeight || plan.Height > band.MaxHeight) continue;
                        if (p.Type == DailyPuzzleType.MissingRecipe && PlanRecipes(plan, true).Count == 0) continue;
                        planlar.Add(plan);
                        hedefler.Add(aday);
                        break;
                    }
                }
            }

            int beklenen = p.Type == DailyPuzzleType.FindTheAccident ? 1 : band.Count;
            if (hedefler.Count != beklenen) return false;

            // --- tahta: gerekli yapraklar + oyalayıcılar
            List<int> yapraklar = new List<int>();
            HashSet<int> dahil = new HashSet<int>();
            foreach (PlanNode pl in planlar)
            {
                pl.Leaves(yapraklar);
                List<PlanNode> adimlar = new List<PlanNode>();
                pl.Steps(adimlar);
                foreach (PlanNode a in adimlar) dahil.Add(a.Tile);
            }
            foreach (int y in yapraklar) dahil.Add(y);

            List<int> oyalayicilar = PickDecoys(cat, rng, DailyTables.DecoysFor(p.Difficulty), knowledge, dahil);

            List<int> tumTaslar = new List<int>(yapraklar);
            tumTaslar.AddRange(oyalayicilar);
            if (tumTaslar.Count > 12) return false;

            int[] hucreler = new int[DailyBoard.Cells];
            for (int i = 0; i < hucreler.Length; i++) hucreler[i] = i;
            rng.Shuffle(hucreler);

            byte[] tahta = new byte[DailyBoard.Cells];
            for (int i = 0; i < tumTaslar.Count; i++) tahta[hucreler[i]] = (byte)tumTaslar[i];

            DailyGoalSpec[] hedefSpec = new DailyGoalSpec[hedefler.Count];
            for (int i = 0; i < hedefler.Count; i++) hedefSpec[i] = new DailyGoalSpec(hedefler[i], 1);

            // --- çözücü: en kısa çözüm
            int maxS = DailyTables.MaxShortestFor(p.Difficulty);
            DailySolveResult bul = DailySolver.FindShortest(cat, tahta, hedefSpec, maxS, DailyTables.SolveNodeCap, null);
            nodes += bul.Nodes;
            if (!bul.Solved || bul.Capped) return false;
            if (bul.Length < DailyTables.MinShortestFor(p.Type, p.Difficulty)) return false;

            int sinir = bul.Length + DailyTables.PadFor(p.Difficulty);

            // --- türe özgü kapılar
            if (knowledge)
            {
                DailySolveResult tara = DailySolver.ScanUnsafe(cat, tahta, hedefSpec, sinir, DailyTables.ScanNodeCap, null);
                nodes += tara.Nodes;
                if (tara.Capped || tara.UnsafeMerge) return false;
            }

            DailyRecipe gizli = null;
            if (p.Type == DailyPuzzleType.MissingRecipe)
            {
                List<DailyRecipe> secenekler = PlanRecipes(planlar[0], true);
                gizli = secenekler[rng.NextBelow(secenekler.Count)];

                // Gizli tarif GERÇEKTEN gerekli mi? Onsuz sınır içinde çözülemiyor olmalı.
                DailySolveResult onsuz = DailySolver.FindShortest(cat, tahta, hedefSpec, sinir, DailyTables.SolveNodeCap, gizli);
                nodes += onsuz.Nodes;
                if (onsuz.Solved || onsuz.Capped) return false;
            }

            // --- bulmacayı doldur
            for (int i = 0; i < DailyBoard.Cells; i++) p.Board[i] = cat.NameOf(tahta[i]);
            foreach (int h in hedefler)
            {
                DailyGoalEntry g = new DailyGoalEntry();
                g.Tile = cat.NameOf(h);
                g.Amount = 1;
                p.Goals.Add(g);
            }
            p.MoveLimit = sinir;
            p.ShortestSolution = bul.Length;

            if (p.Type == DailyPuzzleType.MissingRecipe) p.HiddenRecipeKey = gizli.Key;

            if (p.Type == DailyPuzzleType.FormulaRiddle)
            {
                DailyTile hedef = cat.Tile(hedefler[0]);
                for (int e = 0; e < cat.Elements.Count; e++)
                {
                    if (hedef.Atoms[e] <= 0) continue;
                    DailyClueAtom a = new DailyClueAtom();
                    a.Element = cat.Elements[e];
                    a.Count = hedef.Atoms[e];
                    p.Clue.Add(a);
                }
            }

            if (p.Type == DailyPuzzleType.FindTheAccident)
            {
                for (int i = 0; i < kazaAdimlari.Count; i++)
                {
                    DailyLogLine satir = new DailyLogLine();
                    satir.A = cat.NameOf(kazaAdimlari[i].Recipe.A);
                    satir.B = cat.NameOf(kazaAdimlari[i].Recipe.B);
                    satir.Product = cat.NameOf(i == kazaIndeksi ? yanlisUrun : kazaAdimlari[i].Tile);
                    p.Log.Add(satir);
                }
                p.AccidentIndex = kazaIndeksi;
            }

            solution = bul.Path;
            return true;
        }

        /// <summary>Planın kararsız tür içermeyen tarifleri (gizlenebilecekler), adım sırasıyla.</summary>
        private static List<DailyRecipe> PlanRecipes(PlanNode plan, bool stableOnly)
        {
            List<PlanNode> adimlar = new List<PlanNode>();
            plan.Steps(adimlar);
            List<DailyRecipe> sonuc = new List<DailyRecipe>();
            foreach (PlanNode a in adimlar)
            {
                if (stableOnly && a.Recipe.Unstable) continue;
                if (!sonuc.Contains(a.Recipe)) sonuc.Add(a.Recipe);
            }
            return sonuc;
        }

        /// <summary>Atom sayımı bu taşı BENZERSİZ tanımlıyor mu? (başka hiçbir taşın atom vektörü aynı değil)</summary>
        private static bool CompositionUnique(DailyCatalog cat, int tile)
        {
            int[] a = cat.Tile(tile).Atoms;
            foreach (DailyTile t in cat.Tiles)
            {
                if (t.Id == tile) continue;
                bool ayni = true;
                for (int e = 0; e < a.Length; e++)
                {
                    if (t.Atoms[e] != a[e]) { ayni = false; break; }
                }
                if (ayni) return false;
            }
            return true;
        }

        /// <summary>
        /// Oyalayıcı taşlar: temel elementler. Bilgi türlerinde bir oyalayıcı,
        /// tahtadaki hiçbir taşla "güvenli olmayan" bir tarifle birleşemez.
        /// </summary>
        private static List<int> PickDecoys(DailyCatalog cat, DailyRng rng, int count, bool safeOnly, HashSet<int> involved)
        {
            List<int> temel = new List<int>();
            foreach (DailyTile t in cat.Tiles) if (t.IsBasic) temel.Add(t.Id);

            List<int> secilen = new List<int>();
            List<int> bakilacak = new List<int>(involved);
            bakilacak.Sort();

            for (int n = 0; n < count; n++)
            {
                List<int> aday = new List<int>();
                foreach (int x in temel)
                {
                    if (safeOnly && !DecoyIsNeutral(cat, x, bakilacak, secilen)) continue;
                    aday.Add(x);
                }
                if (aday.Count == 0) break;
                secilen.Add(aday[rng.NextBelow(aday.Count)]);
            }
            return secilen;
        }

        private static bool DecoyIsNeutral(DailyCatalog cat, int x, List<int> involved, List<int> chosen)
        {
            if (!PairOk(cat, x, x)) return false;
            foreach (int t in involved) if (!PairOk(cat, x, t)) return false;
            foreach (int t in chosen) if (!PairOk(cat, x, t)) return false;
            return true;
        }

        private static bool PairOk(DailyCatalog cat, int a, int b)
        {
            DailyRecipe r = cat.RecipeFor(a, b);
            return r == null || r.KnowledgeSafe;
        }
    }
}
