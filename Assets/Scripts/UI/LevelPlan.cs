using System.Collections.Generic;

/// <summary>
/// BÖLÜMÜN GEREKTİRDİĞİ TEPKİMELER — üretim grafiğinden TÜRETİLİR
/// (Faz 2 / 2.5).
///
/// Önizleme kartı "bu bölümde neyi yapman gerekiyor" sorusuna cevap
/// veriyor ve cevap ELLE YAZILMAZ: bölümün hedefleri katalogdan okunur,
/// oradan üretim grafiğinde yukarı yürünür.
///
/// YÖNTEM:
///  1. <b>Erişilebilir küme:</b> bölümün doğma havuzundan (ağırlık &gt; 0)
///     başlanır, tarifler kapanana kadar uygulanır. Bu,
///     <c>NexumValidation.CheckLevelSolvability</c>'nin bölüm
///     çözülebilirliğini ölçtüğü kapanışın AYNISI — "bu bölümde neye
///     ulaşılabilir" sorusunun ikinci bir tanımı yazılmadı.
///  2. <b>Gerekli küme:</b> hedeflerden başlanır; gerekli her bileşik
///     için onu üreten VE girdileri erişilebilir olan HER tarif listeye
///     girer, girdileri de gerekliye eklenir.
///  3. Temel elementler tarif gerektirmez (<c>TileLevels.IsBasic</c>).
///
/// <b>Belirsizlikte HEPSİ gösterilir, hiçbiri değil.</b> Tarif defterinin
/// geriye dönük doldurması (<c>RecipeBook.ComputeBackfill</c>) bir
/// bileşiğin birden fazla üreticisi varsa HİÇBİRİNİ saymaz — çünkü orada
/// soru "oyuncu kesin yaptı mı", yani muhafazakârlık keşif VERMEMEK
/// yönünde. Burada soru farklı: "bu bölümde hangi tepkimeler işine
/// yarar". CO₂'nin iki yolu varsa ikisini de göstermek oyuncuyu
/// yanıltmaz, birini saklamak yanıltır.
///
/// <b>Keşif BOZULMAZ:</b> bu sınıf yalnızca hangi tarifler diye söyler;
/// keşfedilmemiş tarifin metnini <c>? + ? → ?</c> olarak yazmak
/// <see cref="LevelPreviewCard"/>'ın işi (tarif defteriyle aynı dil).
///
/// Sıra: ürünün üretim derinliği artan, eşitlikte katalog sırası —
/// yani oyuncunun yapacağı zincirin alttan üste sırası.
/// </summary>
public static class LevelPlan
{
    /// <summary>Bölümün bir hedefi.</summary>
    public class Goal
    {
        public string tileName;
        public string symbol;
        public UnityEngine.Sprite sprite;
        public int amount;
    }

    /// <summary>Bölümün gerektirdiği bir tepkime.</summary>
    public class Step
    {
        public string key;
        public string inputASymbol;
        public string inputBSymbol;
        public string productSymbol;

        /// <summary>Oyuncu bu tarifi keşfetti mi? (tarif defterinin kaydı)</summary>
        public bool discovered;
    }

    /// <summary>Bölümün hedefleri (adet dahil), katalog sırasıyla.</summary>
    public static List<Goal> Goals(int levelIndex)
    {
        List<Goal> sonuc = new List<Goal>();

        RecipeCatalog catalog = RecipeCatalog.Load();
        RecipeCatalog.LevelGoalInfo level = Level(catalog, levelIndex);
        if (level == null) return sonuc;

        for (int i = 0; i < level.goals.Count; i++)
        {
            string ad = level.goals[i];
            RecipeCatalog.TileInfo tile = catalog.FindTile(ad);

            sonuc.Add(new Goal
            {
                tileName = ad,
                symbol = tile != null ? tile.symbol : ad,
                sprite = tile != null ? tile.sprite : null,
                amount = i < level.goalAmounts.Count ? level.goalAmounts[i] : 0,
            });
        }

        return sonuc;
    }

    /// <summary>
    /// Bölümün gerektirdiği tepkimeler, yapılış sırasına yakın dizilmiş.
    /// </summary>
    public static List<Step> Steps(int levelIndex)
    {
        List<Step> sonuc = new List<Step>();

        RecipeCatalog catalog = RecipeCatalog.Load();
        RecipeCatalog.LevelGoalInfo level = Level(catalog, levelIndex);
        if (level == null) return sonuc;

        HashSet<string> erisilebilir = Reachable(catalog, level);

        // Hedeflerden yukarı: gerekli bileşikler ve onları üreten tarifler
        HashSet<string> islenen = new HashSet<string>();
        Queue<string> kuyruk = new Queue<string>(level.goals);
        List<RecipeCatalog.Entry> gerekli = new List<RecipeCatalog.Entry>();

        while (kuyruk.Count > 0)
        {
            string bilesik = kuyruk.Dequeue();
            if (string.IsNullOrEmpty(bilesik) || !islenen.Add(bilesik)) continue;
            if (TileLevels.IsBasic(bilesik)) continue;

            foreach (RecipeCatalog.Entry e in catalog.entries)
            {
                if (e == null || e.productName != bilesik) continue;

                // Bu bölümde girdilerine ULAŞILAMIYORSA tarif burada
                // "gerekli" değil: oyuncuya yapamayacağı bir iş gösterilmez.
                if (!erisilebilir.Contains(e.inputAName)) continue;
                if (!erisilebilir.Contains(e.inputBName)) continue;

                if (!gerekli.Contains(e)) gerekli.Add(e);
                kuyruk.Enqueue(e.inputAName);
                kuyruk.Enqueue(e.inputBName);
            }
        }

        // Katalog sırası ikincil ölçüt: List.Sort kararsız, eşit derinlikte
        // sıra koşudan koşuya değişmesin (Collection.Build ile aynı desen).
        List<int> sira = new List<int>();
        for (int i = 0; i < gerekli.Count; i++) sira.Add(i);

        sira.Sort((x, y) =>
        {
            int dx = TileLevels.Depth(gerekli[x].productName);
            int dy = TileLevels.Depth(gerekli[y].productName);
            return dx != dy ? dx.CompareTo(dy) : x.CompareTo(y);
        });

        foreach (int i in sira)
        {
            RecipeCatalog.Entry e = gerekli[i];
            sonuc.Add(new Step
            {
                key = e.key,
                inputASymbol = e.inputASymbol,
                inputBSymbol = e.inputBSymbol,
                productSymbol = e.productSymbol,
                discovered = RecipeBook.IsDiscovered(e.key),
            });
        }

        return sonuc;
    }

    /// <summary>
    /// Doğma havuzundan tariflerle ulaşılabilen her taş.
    /// <c>NexumValidation.CheckLevelSolvability</c> ile AYNI kapanış.
    /// </summary>
    private static HashSet<string> Reachable(RecipeCatalog catalog,
                                             RecipeCatalog.LevelGoalInfo level)
    {
        HashSet<string> kume = new HashSet<string>(level.spawnPool);

        bool buyudu = true;
        while (buyudu)
        {
            buyudu = false;
            foreach (RecipeCatalog.Entry e in catalog.entries)
            {
                if (e == null) continue;
                if (!kume.Contains(e.inputAName) || !kume.Contains(e.inputBName)) continue;
                if (kume.Add(e.productName)) buyudu = true;
            }
        }

        return kume;
    }

    private static RecipeCatalog.LevelGoalInfo Level(RecipeCatalog catalog, int levelIndex)
    {
        if (catalog == null || catalog.levels == null) return null;
        if (levelIndex < 0 || levelIndex >= catalog.levels.Count) return null;
        return catalog.levels[levelIndex];
    }

    /// <summary>Bölümün adı (katalogdan); yoksa boş.</summary>
    public static string LevelName(int levelIndex)
    {
        RecipeCatalog.LevelGoalInfo level = Level(RecipeCatalog.Load(), levelIndex);
        return level != null && level.levelName != null ? level.levelName.Trim() : string.Empty;
    }
}
