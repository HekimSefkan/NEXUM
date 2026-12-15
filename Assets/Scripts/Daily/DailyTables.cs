using System;

namespace Nexum.Daily
{
    /// <summary>
    /// Günlük bulmacanın TÜM ayar tabloları, tek yerde. Bir değer değişirse
    /// bulmacalar değişir: altın dosya düşer ve <see cref="GeneratorVersion"/>
    /// artırılır (eski sürümün davranışı, sürüm numarasıyla birlikte, depoda
    /// kalır — bkz. docs/DAILY_PUZZLE.md).
    /// </summary>
    public static class DailyTables
    {
        public const int GeneratorVersion = 1;

        /// <summary>Bir günün üretimi en çok bu kadar tohum dener (tohum, tohum+1, …).</summary>
        public const int MaxAttempts = 200;

        /// <summary>Arama düğüm sınırı (zaman değil: cihazdan bağımsız, tekrarlanabilir).</summary>
        public const int SolveNodeCap = 120000;
        public const int ScanNodeCap = 300000;

        /// <summary>Haftanın günü (1 = Pzt … 7 = Paz) → zorluk (1 kolay … 5 zor).</summary>
        private static readonly int[] DifficultyByWeekday = { 1, 2, 2, 3, 4, 4, 5 };

        /// <summary>Hamle sınırı payı: sınır = en kısa çözüm + pay. İndeks = zorluk.</summary>
        private static readonly int[] MovePad = { 0, 6, 5, 4, 3, 2 };

        /// <summary>Tahtadaki oyalayıcı (hedefe katkısız) taş sayısı. İndeks = zorluk.</summary>
        private static readonly int[] Decoys = { 0, 1, 1, 2, 3, 4 };

        /// <summary>
        /// İzin verilen en kısa çözüm aralığı (hamle). İndeks: [tür][zorluk].
        /// Alt sınır, kolay günlerde hedefi tek adımlık (iki taşlık) olan
        /// türlerde (TargetSynthesis, FormulaRiddle, FindTheAccident) daha
        /// düşük: orada oyalayıcı taş artırmak bilgiyi değil yalnızca
        /// kaydırmayı zorlaştırır. Derin hedefli türlerde (MissingRecipe,
        /// Chain) 3'ten başlar.
        /// </summary>
        private static readonly int[][] MinShortest =
        {
            new[] { 0, 2, 3, 5, 6, 7 },   // TargetSynthesis
            new[] { 0, 3, 4, 5, 6, 7 },   // MissingRecipe
            new[] { 0, 2, 3, 5, 6, 7 },   // FormulaRiddle
            new[] { 0, 2, 3, 5, 6, 7 },   // FindTheAccident
            new[] { 0, 3, 4, 5, 6, 7 },   // Chain
        };

        private static readonly int[] MaxShortest = { 0, 9, 10, 11, 12, 14 };

        public static int DifficultyFor(int weekday)
        {
            if (weekday < 1 || weekday > 7) throw new ArgumentOutOfRangeException("weekday");
            return DifficultyByWeekday[weekday - 1];
        }

        public static int PadFor(int difficulty) { return MovePad[difficulty]; }
        public static int DecoysFor(int difficulty) { return Decoys[difficulty]; }
        public static int MinShortestFor(DailyPuzzleType type, int difficulty)
        {
            return MinShortest[(int)type][difficulty];
        }

        public static int MaxShortestFor(int difficulty) { return MaxShortest[difficulty]; }

        /// <summary>
        /// Hedefin plan yüksekliği aralığı (taşın temel elementlerden kaç kat
        /// derin üretildiği) ve hedef sayısı. İndeks: [tür, zorluk].
        /// </summary>
        public struct GoalBand
        {
            public int MinHeight;
            public int MaxHeight;
            public int Count;

            public GoalBand(int min, int max, int count)
            {
                MinHeight = min;
                MaxHeight = max;
                Count = count;
            }
        }

        private static readonly GoalBand[][] Bands =
        {
            // TargetSynthesis
            new[] { default(GoalBand), new GoalBand(1, 1, 1), new GoalBand(1, 2, 1), new GoalBand(2, 2, 1), new GoalBand(1, 2, 2), new GoalBand(2, 3, 2) },
            // MissingRecipe
            new[] { default(GoalBand), new GoalBand(2, 2, 1), new GoalBand(2, 2, 1), new GoalBand(2, 3, 1), new GoalBand(2, 3, 1), new GoalBand(3, 3, 1) },
            // FormulaRiddle
            new[] { default(GoalBand), new GoalBand(1, 1, 1), new GoalBand(1, 2, 1), new GoalBand(2, 2, 1), new GoalBand(2, 3, 1), new GoalBand(3, 3, 1) },
            // FindTheAccident (yükseklik: düzeltilecek adımın ürünü)
            new[] { default(GoalBand), new GoalBand(1, 1, 1), new GoalBand(1, 2, 1), new GoalBand(2, 2, 1), new GoalBand(2, 3, 1), new GoalBand(2, 3, 1) },
            // Chain
            new[] { default(GoalBand), new GoalBand(3, 3, 1), new GoalBand(3, 3, 1), new GoalBand(3, 3, 1), new GoalBand(3, 3, 1), new GoalBand(3, 3, 1) },
        };

        public static GoalBand BandFor(DailyPuzzleType type, int difficulty)
        {
            return Bands[(int)type][difficulty];
        }
    }

    /// <summary>Hangi gün hangi tür: dengeli, deterministik.</summary>
    public static class DailySchedule
    {
        public const int TypeCount = 5;

        /// <summary>
        /// Numaralar 5'erli bloklara bölünür; her blok beş türün bir
        /// permütasyonudur (tür dağılımı dengeli: hiçbir tür 9 günden uzun
        /// aralıkla gelmez). Blok permütasyonu blok numarasının FNV-1a
        /// karmasıyla karılır. Ardışık iki blokta bir türün arka arkaya iki
        /// gün gelmesi, ikinci bloğun ilk iki öğesi değiştirilerek engellenir.
        /// </summary>
        public static DailyPuzzleType TypeFor(int number)
        {
            int block = FloorDiv(number, TypeCount);
            int pos = number - block * TypeCount;

            int[] perm = Permutation(block);
            int[] prev = Permutation(block - 1);
            if (perm[0] == prev[TypeCount - 1])
            {
                int tmp = perm[0];
                perm[0] = perm[1];
                perm[1] = tmp;
            }
            return (DailyPuzzleType)perm[pos];
        }

        private static int[] Permutation(int block)
        {
            int[] p = { 0, 1, 2, 3, 4 };
            DailyRng rng = new DailyRng(DailyHash.Fnv1a64("types|" + block.ToString(System.Globalization.CultureInfo.InvariantCulture)), 7UL);
            rng.Shuffle(p);
            return p;
        }

        private static int FloorDiv(int a, int b)
        {
            int q = a / b;
            return (a % b != 0 && ((a < 0) != (b < 0))) ? q - 1 : q;
        }
    }
}
