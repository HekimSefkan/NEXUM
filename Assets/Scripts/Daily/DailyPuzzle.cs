using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Nexum.Daily
{
    /// <summary>
    /// Beş bulmaca türü. SIRA DEĞİŞMEZ: sayısal değer altın dosyanın ve
    /// tür takviminin parçasıdır (yeni tür SONA eklenir, üreteç sürümü artar).
    /// </summary>
    public enum DailyPuzzleType
    {
        /// <summary>Hedef bileşik(ler) açıkça verilir; sabit tahtada üret.</summary>
        TargetSynthesis = 0,

        /// <summary>Tarif listesinden bir tarif GİZLİ; çözüm o tarife muhtaçtır.</summary>
        MissingRecipe = 1,

        /// <summary>Hedef adıyla değil atom sayımıyla anlatılır (BİLGİ türü).</summary>
        FormulaRiddle = 2,

        /// <summary>Deney kaydında bir satırın ürünü imkânsız; doğrusunu üret (BİLGİ türü).</summary>
        FindTheAccident = 3,

        /// <summary>Üç ve daha derin basamaklı bir zinciri tek hedef olarak kur.</summary>
        Chain = 4
    }

    public sealed class DailyGoalEntry
    {
        public string Tile;     // Tile_H2O
        public int Amount;
    }

    public sealed class DailyClueAtom
    {
        public string Element;  // "H"
        public int Count;       // 2
    }

    public sealed class DailyLogLine
    {
        public string A;
        public string B;
        public string Product;  // GÖSTERİLEN ürün (kaza satırında yanlış olan)
    }

    /// <summary>
    /// Bir günün bulmacası. KAYDEDİLMEZ: tarihten üretilir. Alanların hepsi
    /// düz veridir; gösterim (denklem, ad, metin) bu şemayı okuyan arayüzün işidir.
    /// </summary>
    public sealed class DailyPuzzle
    {
        public int GeneratorVersion;
        public string Date;                    // yyyy-MM-dd (yerel takvim günü)
        public int Number;                     // Epoch'tan beri gün + 1
        public int Weekday;                    // 1 = Pzt … 7 = Paz
        public DailyPuzzleType Type;
        public int Difficulty;                 // 1..5, YALNIZCA haftanın gününe bağlı

        public string[] Board = new string[DailyBoard.Cells];   // "" = boş hücre
        public List<DailyGoalEntry> Goals = new List<DailyGoalEntry>();
        public int MoveLimit;
        public int ShortestSolution;           // çözücünün BULDUĞU en kısa çözüm
        public int Attempt;                    // tohum+Attempt ile üretildi (0 = ilk deneme)

        // --- türe özgü yük (kullanılmayanlar boş kalır)
        public string HiddenRecipeKey = "";                    // MissingRecipe
        public List<DailyClueAtom> Clue = new List<DailyClueAtom>();   // FormulaRiddle
        public List<DailyLogLine> Log = new List<DailyLogLine>();      // FindTheAccident
        public int AccidentIndex = -1;                         // FindTheAccident (0 tabanlı)

        public DailyPuzzle()
        {
            for (int i = 0; i < Board.Length; i++) Board[i] = "";
        }

        /// <summary>Bilgi türü mü? (kararsız tür ve atom korunumu kuralları geçerli)</summary>
        public bool IsKnowledge
        {
            get { return Type == DailyPuzzleType.FormulaRiddle || Type == DailyPuzzleType.FindTheAccident; }
        }

        /// <summary>
        /// Kurallı, kültürden bağımsız metin. Özet (Digest) bunun karmasıdır;
        /// BİR ALAN EKLENİRSE altın dosya değişir ve üreteç sürümü artar.
        /// </summary>
        public string Canonical()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("v=").Append(I(GeneratorVersion)).Append('\n');
            sb.Append("date=").Append(Date).Append('\n');
            sb.Append("number=").Append(I(Number)).Append('\n');
            sb.Append("weekday=").Append(I(Weekday)).Append('\n');
            sb.Append("type=").Append(I((int)Type)).Append('\n');
            sb.Append("difficulty=").Append(I(Difficulty)).Append('\n');
            sb.Append("attempt=").Append(I(Attempt)).Append('\n');
            sb.Append("board=");
            for (int i = 0; i < Board.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(string.IsNullOrEmpty(Board[i]) ? "." : Board[i]);
            }
            sb.Append('\n');
            sb.Append("goals=");
            for (int i = 0; i < Goals.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Goals[i].Tile).Append('x').Append(I(Goals[i].Amount));
            }
            sb.Append('\n');
            sb.Append("limit=").Append(I(MoveLimit)).Append('\n');
            sb.Append("shortest=").Append(I(ShortestSolution)).Append('\n');
            sb.Append("hidden=").Append(HiddenRecipeKey).Append('\n');
            sb.Append("clue=");
            for (int i = 0; i < Clue.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Clue[i].Element).Append(':').Append(I(Clue[i].Count));
            }
            sb.Append('\n');
            sb.Append("log=");
            for (int i = 0; i < Log.Count; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(Log[i].A).Append('+').Append(Log[i].B).Append('>').Append(Log[i].Product);
            }
            sb.Append('\n');
            sb.Append("accident=").Append(I(AccidentIndex)).Append('\n');
            return sb.ToString();
        }

        public string Digest()
        {
            return DailyHash.Hex(DailyHash.Fnv1a64(Canonical()));
        }

        /// <summary>Tek satır özet: tür, zorluk, en kısa/sınır (rapor ve geliştirici paneli için).</summary>
        public string Summary()
        {
            return "#" + I(Number) + " " + Date + " " + Type + " d" + I(Difficulty) +
                   " S=" + I(ShortestSolution) + " L=" + I(MoveLimit);
        }

        private static string I(int v)
        {
            return v.ToString(CultureInfo.InvariantCulture);
        }
    }
}
