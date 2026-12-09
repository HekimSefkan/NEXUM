/// <summary>
/// FASILLAR — bölüm haritasının başlıkları (Faz 2 / 2.5).
///
/// <b>Fasıl → bölüm eşlemesi TEK KAYNAK.</b> Harita başlığı, önizleme
/// kartı ve ileride fasıl kilidi gibi her okuyucu buradan sorar; ikinci
/// bir tablo tutulsaydı bölüm sayısı değiştiğinde ikisi sessizce
/// ayrışırdı (bir bölüm iki fasılda ya da hiçbirinde görünürdü).
///
/// <b>Aralıklar KAPALI ve ARDIŞIK:</b> her bölüm tam olarak bir fasılda.
/// Bu iddia ölçülüyor (<c>LevelMapTests.FasilEslemesi_HerBolumuTamKapsiyor</c>):
/// boşluk, örtüşme ve kapsanmayan bölüm testi düşürür. Yeni bölüm
/// eklenirse tabloya yazılmak ZORUNDA, yoksa kapı kırmızıya döner.
///
/// Metinler burada DEĞİL sözlükte (<see cref="CodeStrings"/>); tablo
/// yalnızca hangi bölümün hangi fasılda olduğunu söyler.
///
/// Fasıl adları 9 Aralık 2026'da KARARA BAĞLANDI (brif):
/// I. İlk Sentezler (1–3) · II. Oksitler ve Gazlar (4–5) ·
/// III. Karbonat Kimyası (6–7).
/// </summary>
public static class LevelChapters
{
    public class Chapter
    {
        /// <summary>Sözlük anahtarı (metin burada tutulmaz).</summary>
        public string titleKey;

        /// <summary>İlk bölümün 0 tabanlı indeksi.</summary>
        public int firstLevel;

        /// <summary>Son bölümün 0 tabanlı indeksi (DAHİL).</summary>
        public int lastLevel;

        public bool Contains(int levelIndex)
        {
            return levelIndex >= firstLevel && levelIndex <= lastLevel;
        }
    }

    /// <summary>Fasıllar, bölüm sırasıyla.</summary>
    public static readonly Chapter[] All =
    {
        new Chapter { titleKey = CodeStrings.MapChapter1, firstLevel = 0, lastLevel = 2 },
        new Chapter { titleKey = CodeStrings.MapChapter2, firstLevel = 3, lastLevel = 4 },
        new Chapter { titleKey = CodeStrings.MapChapter3, firstLevel = 5, lastLevel = 6 },
    };

    /// <summary>Bölümün fasıl indeksi; tabloda yoksa -1.</summary>
    public static int ChapterOf(int levelIndex)
    {
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].Contains(levelIndex)) return i;
        }
        return -1;
    }

    /// <summary>
    /// Fasıl bu bölümde BAŞLIYOR mu? Harita başlığı yalnızca faslın ilk
    /// düğümünün üstüne konur.
    /// </summary>
    public static int ChapterStartingAt(int levelIndex)
    {
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].firstLevel == levelIndex) return i;
        }
        return -1;
    }

    /// <summary>
    /// Tablo <paramref name="levelCount"/> bölümü eksiksiz ve örtüşmesiz
    /// kapsıyor mu? Ölçüm bunu çağırır; kurucu da buna bakar.
    /// </summary>
    public static bool Covers(int levelCount)
    {
        if (levelCount <= 0) return All.Length == 0;

        int beklenen = 0;
        foreach (Chapter c in All)
        {
            if (c.firstLevel != beklenen) return false;
            if (c.lastLevel < c.firstLevel) return false;
            beklenen = c.lastLevel + 1;
        }
        return beklenen == levelCount;
    }
}
