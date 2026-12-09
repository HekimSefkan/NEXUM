using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 21 tarifin ve bölüm hedeflerinin sahne dışından okunabilen kopyası.
///
/// Neden gerekli: tarifler <c>GridManager.recipes</c> içinde, yani YALNIZCA
/// Game sahnesinde. Tarif defteri ana menüde de açılıyor ve geriye dönük
/// doldurma oyun sahnesine girilmeden çalışabilmeli. Bu asset Editor tarafında
/// Game sahnesinden üretilir (<c>NexumRecipeCatalog</c>) ve çalışma zamanında
/// Resources'tan okunur.
/// </summary>
public class RecipeCatalog : ScriptableObject
{
    public const string ResourcePath = "RecipeCatalog";

    [System.Serializable]
    public class Entry
    {
        [Tooltip("Kalıcı kimlik: iki girdinin alfabetik sırayla birleşimi (GridManager.GetMergeKey ile aynı)")]
        public string key;

        public string inputAName;      // Tile_H
        public string inputBName;      // Tile_O
        public string productName;     // Tile_H2O

        public string inputASymbol;    // H
        public string inputBSymbol;    // O
        public string productSymbol;   // H<sub>2</sub>O

        [Tooltip("Keşfedilen tarife dokununca açılacak ansiklopedi kartı")]
        public ElementData productData;
    }

    /// <summary>
    /// Oyundaki HER tas: temel elementler ve bilesikler. Seviye/derinlik
    /// turetimi (<see cref="TileLevels"/>) ve ad -> ElementData eslemesi
    /// buradan okunur.
    /// </summary>
    [System.Serializable]
    public class TileInfo
    {
        public string name;            // Tile_H2O
        public string symbol;          // H<sub>2</sub>O
        public ElementData data;

        /// <summary>
        /// KARARSIZ ARA ÜRÜN: oyunda tutulabilen bir taş, gerçek hayatta
        /// yalnızca çok kısa süre var olabilen bir tür (NH, C<sub>2</sub>,
        /// Fe<sub>2</sub>). Vitrinde mühürlü ampul görünümüne ve kendi
        /// etiketine düşer.
        ///
        /// TEK BAYRAK: "hangi taşlar kararsız" sorusunun cevabı
        /// <c>NexumRecipeCatalog.KararsizAraUrunler</c> tablosunda yazılı ve
        /// buraya pişirilir. Panel ikinci bir liste tutmaz — tutsaydı tarif
        /// tablosu değişince ikisi sessizce ayrışırdı.
        /// </summary>
        [Tooltip("Kararsız ara ürün (gerçek hayatta şişede saklanamaz).")]
        public bool unstable;

        /// <summary>
        /// Taşın KENDİ görseli: prefab'ın kök Image'ındaki sprite (2.5).
        ///
        /// Neden katalogda: bölüm haritasının önizleme kartı hedefi
        /// "kendi taş görseliyle" gösteriyor ve kart ANA MENÜDE açılıyor —
        /// taş prefab'ları ise yalnızca Game sahnesinden erişilebilir
        /// (<c>GridManager.recipes</c>). Sonuç kartı aynı görseli oyun
        /// içinde prefab'ın Image'ından okuyor; ikisi de AYNI sprite,
        /// çünkü bu alan oradan pişiriliyor (<c>NexumRecipeCatalog</c>).
        /// </summary>
        [Tooltip("Taş prefab'ının kök Image sprite'ı (önizleme kartı için).")]
        public Sprite sprite;
    }

    [System.Serializable]
    public class LevelGoalInfo
    {
        public string levelName;
        public List<string> spawnPool = new List<string>();   // Tile_* adları (ağırlık > 0)
        public List<string> goals = new List<string>();       // Tile_* adları

        /// <summary>
        /// Hedef adetleri, <see cref="goals"/> ile AYNI SIRADA (2.5).
        /// Önizleme kartı "x3" yazabilsin diye; sayı uydurulmaz,
        /// <c>LevelGoal.targetAmount</c>'tan pişirilir.
        /// </summary>
        public List<int> goalAmounts = new List<int>();
    }

    public List<Entry> entries = new List<Entry>();
    public List<LevelGoalInfo> levels = new List<LevelGoalInfo>();

    [Tooltip("Oyundaki tüm taşlar (temel element + bileşik).")]
    public List<TileInfo> tiles = new List<TileInfo>();

    /// <summary>
    /// Quiz bankasındaki soru sayısı (2.1). Banka <c>UIManager.allQuizzes</c>
    /// içinde, yani YALNIZCA Game sahnesinde; XP'nin geriye dönük hesabı ise
    /// ilk sahne yüklenmeden önce koşuyor. Sayı buraya kopyalanıyor ki hesap
    /// bankanın gerçek boyunu bilsin — ikinci bir sabit yazılmasın.
    /// </summary>
    [Tooltip("Quiz bankasındaki soru sayısı (UIManager.allQuizzes).")]
    public int quizCount;

    private static RecipeCatalog cached;

    public static RecipeCatalog Load()
    {
        if (cached == null) cached = Resources.Load<RecipeCatalog>(ResourcePath);
        if (cached == null)
        {
            Debug.LogError($"RecipeCatalog: Resources/{ResourcePath} bulunamadı " +
                           "(NEXUM -> Tarif Kataloğunu Kur)");
        }
        return cached;
    }

    /// <summary>Test için önbelleği boşaltır.</summary>
    public static void ClearCache()
    {
        cached = null;
    }

    public TileInfo FindTile(string tileName)
    {
        if (string.IsNullOrEmpty(tileName)) return null;
        string ad = tileName.Replace("(Clone)", "");
        foreach (TileInfo t in tiles)
        {
            if (t.name == ad) return t;
        }
        return null;
    }

    public TileInfo FindTileByData(ElementData data)
    {
        if (data == null) return null;
        foreach (TileInfo t in tiles)
        {
            if (t.data == data) return t;
        }
        return null;
    }

    public Entry Find(string key)
    {
        foreach (Entry e in entries)
        {
            if (e.key == key) return e;
        }
        return null;
    }

    /// <summary>GridManager.GetMergeKey ile AYNI kural: alfabetik sırayla "A_B".</summary>
    public static string MakeKey(string nameA, string nameB)
    {
        string a = nameA.Replace("(Clone)", "");
        string b = nameB.Replace("(Clone)", "");
        return string.Compare(a, b) < 0 ? a + "_" + b : b + "_" + a;
    }
}
