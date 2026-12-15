using System;
using System.Collections.Generic;

namespace Nexum.Daily
{
    /// <summary>
    /// Izgarasız bilgi türlerinin (Formül bilmecesi, Kazayı bul) SEÇENEKLERİ.
    /// Bulmacanın kendisi üreteçten gelir; seçenekler ondan DETERMİNİSTİK
    /// türetilir (özetten tohum, kendi PCG32'si), yani aynı bulmaca her
    /// cihazda aynı seçenekleri aynı sırada gösterir. Üretecin çıktısına
    /// (özet, altın dosya) DOKUNMAZ.
    ///
    /// Yalnızca katalogdaki maddeler: hiçbir formül, tarif ya da element uydurulmaz.
    /// </summary>
    public static class DailyChoices
    {
        /// <summary>Formül bilmecesinde gösterilen seçenek sayısı (1 doğru + 3 çeldirici).</summary>
        public const int FormulaOptionCount = 4;

        /// <summary>
        /// Formül bilmecesi: cevap + çeldiriciler, karılmış sırada. Çeldiriciler
        /// KARARLI bileşiklerdir ve atom sayımı ipucundan FARKLIDIR: ipucunu
        /// doğru okuyan oyuncu için tek seçenek uyar (bulmaca ipucuyla çözülebilir).
        /// </summary>
        public static string[] FormulaOptions(DailyPuzzle p, DailyCatalog cat, out int correctIndex)
        {
            if (p.Goals.Count != 1) throw new ArgumentException("formül bilmecesinin tek hedefi olmalı");

            string answer = p.Goals[0].Tile;
            int answerId = cat.IdOf(answer);
            int[] answerAtoms = cat.Tile(answerId).Atoms;

            List<string> pool = new List<string>();
            foreach (DailyTile t in cat.Tiles)
            {
                if (t.Unstable || t.IsBasic || t.Name == answer) continue;
                if (SameAtoms(t.Atoms, answerAtoms)) continue;
                pool.Add(t.Name);
            }
            pool.Sort(StringComparer.Ordinal);

            DailyRng rng = new DailyRng(DailyHash.Fnv1a64("choices|" + p.Digest()), (ulong)DailyTables.GeneratorVersion);
            rng.Shuffle(pool);

            int distractors = FormulaOptionCount - 1;
            if (pool.Count < distractors) throw new InvalidOperationException("çeldirici yetersiz: " + pool.Count);

            List<string> options = new List<string>();
            options.Add(answer);
            for (int i = 0; i < distractors; i++) options.Add(pool[i]);
            rng.Shuffle(options);

            correctIndex = options.IndexOf(answer);
            return options.ToArray();
        }

        /// <summary>
        /// Kazayı bul: hatalı satırın GÖSTERİLEN ürününde bulunup girdilerde
        /// bulunmayan element (korunum ihlali). Bulunamazsa boş dizge.
        /// </summary>
        public static string MissingElement(DailyPuzzle p, DailyCatalog cat)
        {
            if (p.AccidentIndex < 0 || p.AccidentIndex >= p.Log.Count) return "";

            DailyLogLine line = p.Log[p.AccidentIndex];
            int a = cat.IdOf(line.A);
            int b = cat.IdOf(line.B);
            int shown = cat.IdOf(line.Product);

            int[] atoms = cat.Tile(shown).Atoms;
            for (int e = 0; e < atoms.Length; e++)
            {
                if (atoms[e] > 0 && !cat.InputsHaveElement(a, b, e)) return cat.Elements[e];
            }
            return "";
        }

        /// <summary>Kazayı bul: hatalı satırın GERÇEK (katalogdaki) ürünü.</summary>
        public static string TrueProduct(DailyPuzzle p, DailyCatalog cat)
        {
            if (p.AccidentIndex < 0 || p.AccidentIndex >= p.Log.Count) return "";

            DailyLogLine line = p.Log[p.AccidentIndex];
            DailyRecipe r = cat.RecipeFor(cat.IdOf(line.A), cat.IdOf(line.B));
            return r == null ? "" : cat.NameOf(r.Product);
        }

        private static bool SameAtoms(int[] a, int[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
