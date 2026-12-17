using System.Text;

namespace Nexum.Daily
{
    /// <summary>
    /// PAYLAŞIM METNİ (Faz 3 / 3.5) — SAF fonksiyon: aynı girdi, aynı metin.
    ///
    /// <code>
    /// NEXUM #12 · Hedefli sentez
    /// 🟦🟦🟦🟦⬜⬜ ✅ 4/6 hamle        (ızgaralı türler)
    /// ❌❌✅                          (ızgarasız türler)
    /// 2027-01-12 · ⚗️ Seri 5         (seri yalnızca ≥ 2 ise)
    /// </code>
    ///
    /// <b>SIZINTI YOK — bu sınıfın tek kuralı budur.</b> Bulmacanın içeriği
    /// (element, formül, ürün adı, tarif, cevap) metne ASLA girmez: fonksiyon
    /// <see cref="DailyPuzzle"/>'dan yalnızca numarayı, tarihi ve hamle sınırını
    /// okur. Tür adı, "hamle"/"seri" sözcükleri ve emoji dışında hiçbir metin
    /// yoktur; mağaza bağlantısı da yok (Faz 7).
    ///
    /// <b>Emoji yalnızca paylaşılan metinde</b> bulunur; oyunda hiçbir ekran
    /// göstermez (Oxanium atlasında emoji glifi yok, ve olmasın).
    ///
    /// Yerelleştirme bu derlemenin işi değil (motora ve sözlüğe bağlı değil):
    /// tür adı ve iki sözcük çağıran tarafından hazır verilir.
    /// </summary>
    public static class DailyShare
    {
        public const string Brand = "NEXUM";
        public const string Used = "\U0001F7E6";       // 🟦 kullanılan hamle
        public const string Unused = "⬜";         // ⬜ kullanılmayan hamle
        public const string Wrong = "❌";          // ❌ yanlış deneme
        public const string Right = "✅";          // ✅ çözüm
        public const string Flask = "⚗️";    // ⚗️ seri
        public const string Dot = " · ";

        /// <summary>Seri satırı en az bu uzunlukta bir seride yazılır.</summary>
        public const int MinStreakShown = 2;

        /// <summary>Tahta karesi sayısının üst sınırı (bozuk sınır korumasi; gerçek sınırlar çok altında).</summary>
        public const int MaxSquares = 40;

        /// <summary>Paylaşım metninin çağıran tarafından verilen, yerelleştirilmiş parçaları.</summary>
        public struct Words
        {
            /// <summary>Tür adı: "Hedefli sentez".</summary>
            public string TypeName;

            /// <summary>"hamle" / "moves".</summary>
            public string MovesWord;

            /// <summary>"Seri" / "Streak".</summary>
            public string StreakWord;
        }

        /// <summary>Çözümün oyun içi sonucu.</summary>
        public struct Outcome
        {
            /// <summary>Çözüm anındaki deneme için kullanılan hamle (yalnızca ızgaralı türler).</summary>
            public int MovesUsed;

            /// <summary>Çözülene kadar yapılan YANLIŞ deneme (yalnızca ızgarasız türler).</summary>
            public int WrongAttempts;

            /// <summary>Paylaşım anındaki güncel seri.</summary>
            public int Streak;
        }

        /// <summary>Izgaralı tür mü (hamle satırı) yoksa ızgarasız mı (deneme satırı)?</summary>
        public static bool IsGridType(DailyPuzzleType type)
        {
            return type == DailyPuzzleType.TargetSynthesis
                || type == DailyPuzzleType.MissingRecipe
                || type == DailyPuzzleType.Chain;
        }

        public static string Compose(DailyPuzzle puzzle, Outcome outcome, Words words)
        {
            if (puzzle == null) return string.Empty;

            StringBuilder sb = new StringBuilder();

            // Satır 1: marka, numara, tür. Numara = epoch'tan bu yana gün + 1.
            sb.Append(Brand).Append(" #").Append(puzzle.Number).Append(Dot).Append(words.TypeName);

            // Satır 2
            sb.Append('\n');
            if (IsGridType(puzzle.Type))
            {
                int limit = Clamp(puzzle.MoveLimit, 1, MaxSquares);
                int used = Clamp(outcome.MovesUsed, 0, limit);
                for (int i = 0; i < limit; i++) sb.Append(i < used ? Used : Unused);
                sb.Append(' ').Append(Right).Append(' ')
                  .Append(outcome.MovesUsed).Append('/').Append(puzzle.MoveLimit)
                  .Append(' ').Append(words.MovesWord);
            }
            else
            {
                int wrong = Clamp(outcome.WrongAttempts, 0, MaxSquares);
                for (int i = 0; i < wrong; i++) sb.Append(Wrong);
                sb.Append(Right);
            }

            // Satır 3: tarih (+ seri ≥ 2)
            sb.Append('\n').Append(puzzle.Date);
            if (outcome.Streak >= MinStreakShown)
            {
                sb.Append(Dot).Append(Flask).Append(' ').Append(words.StreakWord)
                  .Append(' ').Append(outcome.Streak);
            }

            return sb.ToString();
        }

        private static int Clamp(int v, int min, int max)
        {
            return v < min ? min : (v > max ? max : v);
        }
    }
}
