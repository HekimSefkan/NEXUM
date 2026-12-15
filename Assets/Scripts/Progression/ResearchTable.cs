/// <summary>
/// ARAŞTIRMA PUANI (RP) KAZANÇ TABLOSU — tek kaynak (Faz 2 / 2.6).
///
/// RP, XP ile AYNI olayları sayar ve AYNI çiftlik korumalarını kullanır
/// (<c>ProgressionService</c> deseni). <b>İkinci bir defter yazılmaz:</b> her
/// kaynağın "bugüne kadar ödenen" bilgisi zaten XP'nin defterlerinde duruyor
/// (bölüm XP defteri, keşif kümesi, quiz sayacı, yıldız maskeleri, rozet
/// listesi). RP o defterlerden TÜRETİLİR (<see cref="ResearchService.Derive"/>),
/// canlı ödeme de aynı olayın içinde yapılır; ikisinin eşitliği
/// <c>ResearchTests</c> ile ölçülür.
///
/// ================================================================
/// KAYNAKLAR
/// ================================================================
///   | kaynak             | RP              | defter (XP ile ortak)         |
///   |--------------------|-----------------|-------------------------------|
///   | bölüm ilk tamamlama| 15              | levelXpGranted[i] (en iyi)    |
///   | kazanılan puan payı| kazanılan / 25  | aynı defter, TAVANLI (aşağı)  |
///   | yeni tarif keşfi   | 8               | discoveredRecipes             |
///   | quiz ilk doğru     | 3               | quizXpPaid                    |
///   | yeni yıldız        | 3               | levelStars maskesi            |
///   | rozet              | 20 (günlük rozetler: aşağı) | badges                |
///   | günlük bulmaca     | 3 (yalnız CANLI gün; 3.4) | dailyRewardLiveDays     |
///   | seri 7/30/100 rozeti | 10 / 25 / 50 (genel 20'nin YERİNE) | badges        |
///   | ansiklopedi okuma  | 2 (Faz 4, KAPALI)  | —                          |
///
/// <b>Günlük kaynaklar SONLU arz tavanına GİRMEZ</b> (yenilenebilir kaynak);
/// bkz. <see cref="SupplyCeiling"/>. Günlük bulmaca RP'sinin üst sınırı ve
/// yükseltme listesine oranı <c>Tools/sim_daily.py</c> ile ölçüldü
/// (<c>docs/daily_rewards_sim.md</c>).
///
/// <b>Puan payı bölüm başına TAVANLIDIR.</b> XP'de tavan yok ve kazanılan
/// puan bir bölümde sınırsız büyüyebiliyor (ölçüm: L6'da 810 puan, kazanan
/// ortalaması 298). "En iyi sonuç" defteriyle birleşince RP'nin arz tavanı
/// TANIMSIZ olurdu ve "liste arza sığar" kararı (4.3) ölçülemezdi. Tavan,
/// referans botun KAZANAN oyun ortalamasının /25'idir
/// (<see cref="MeasuredLevelScores"/>); bölümün XP'si bundan ETKİLENMEZ.
///
/// <b>Sınav modunda</b> puan x2 olduğu için tavana daha çabuk varılır,
/// ama tavanı aşılamaz — arz tavanı iki modda da aynıdır.
///
/// ÖLÇÜM: Tools/sim_xp.py (400 oyun, referans bot). Değerler değişirse araç
/// yeniden koşturulur, <c>docs/ECONOMY_PROPOSAL.md</c> güncellenir ve
/// <c>ResearchTests</c> (tavan = ölçülen /25) yeşil kalmalıdır.
/// </summary>
public static class ResearchTable
{
    // ===================================================== MİKTARLAR

    /// <summary>Bir bölümün İLK tamamlanması.</summary>
    public const int LevelClearRp = 15;

    /// <summary>
    /// Kazanılan puan payı: <c>kazanılan / 25</c>. Bölüm XP'sinin puan payı
    /// <c>kazanılan / 5</c> olduğu için ledger'dan <c>(xp - LevelClearXp) / 5</c>
    /// olarak okunur; tam sayı bölmesi iki yoldan da AYNI sonucu verir
    /// (floor(floor(a/5)/5) = floor(a/25)).
    /// </summary>
    public const int XpPerScoreRp = 5;

    /// <summary>Defterde İLK KEZ görülen tarif.</summary>
    public const int RecipeRp = 8;

    /// <summary>Bir sorunun İLK doğru cevabı (soru başına ömründe bir kez).</summary>
    public const int QuizRp = 3;

    /// <summary>YENİ kazanılan yıldız başına (en iyi sonuç maskesiyle bir kez).</summary>
    public const int StarRp = 3;

    /// <summary>Kazanılabilir rozet başına (bir kez).</summary>
    public const int BadgeRp = 20;

    // --- Kapalı kaynaklar: tablo hazır, bayrak kapalı (ResearchSources) ---

    // Günlük bulmaca RP'si (3.4) ayrı tabloda: DailyRewardTable.LiveRp (gün
    // başına 3, arşivde 0) ve seri kilometre taşları (7/30/100 gün -> 10/25/50).

    /// <summary>Ansiklopedi kartı okuma (Faz 4). Kart başına, bir kez.</summary>
    public const int EncyclopediaRp = 2;

    // ===================================================== TAVANLAR

    /// <summary>
    /// Bölüm başına KAZANAN oyunun ortalama kazanılan puanı
    /// (Tools/sim_xp.py, 400 oyun, derinlik-2 REFERANS BOT; 14 Aralık 2026).
    /// <c>RankTableTests.BolumPuani</c> ile AYNI dizi — iki ölçüm ayrışmasın
    /// diye <c>ResearchTests</c> eşitliği ölçer.
    /// </summary>
    public static readonly int[] MeasuredLevelScores = { 57, 56, 82, 281, 209, 298, 389 };

    /// <summary>
    /// Bölüm başına puan payı TAVANI = <c>MeasuredLevelScores[i] / 25</c>.
    /// Elle yazılmış bir sayı DEĞİL: <c>ResearchTests</c> iki diziyi
    /// karşılaştırır.
    /// </summary>
    public static readonly int[] ScoreRpCaps = { 2, 2, 3, 11, 8, 11, 15 };

    /// <summary>
    /// Bölümün XP defterindeki değerden RP karşılığı. Defterde 0 ya da
    /// <c>LevelClearXp</c>'in altı "bu bölüm hiç bitmedi" demek, 0 RP.
    /// </summary>
    public static int LevelRp(int levelIndex, int xpGranted)
    {
        if (xpGranted < ProgressionTable.LevelClearXp) return 0;

        int payXp = xpGranted - ProgressionTable.LevelClearXp;
        int pay = payXp / XpPerScoreRp;
        int cap = ScoreCap(levelIndex);
        if (pay > cap) pay = cap;
        return LevelClearRp + pay;
    }

    /// <summary>
    /// Bir rozetin RP'si. Genel tutar <see cref="BadgeRp"/> (20); GÜNLÜK
    /// bulmacaya bağlı rozetlerin (seri 7/30/100, x10) tutarı
    /// <c>DailyRewardTable</c>'dan gelir ve genel 20'nin YERİNE geçer —
    /// üstüne eklenmez. Defter hâlâ rozet listesidir (ikinci defter yok).
    /// </summary>
    public static int BadgeRpFor(string badgeKey)
    {
        int ms = DailyRewardTable.MilestoneRp(badgeKey);
        if (ms >= 0) return ms;
        if (badgeKey == Badges.DailyPuzzle10) return DailyRewardTable.SolvedBadgeRp;
        return BadgeRp;
    }

    /// <summary>Bölümün puan payı tavanı; tabloda olmayan bölümde 0.</summary>
    public static int ScoreCap(int levelIndex)
    {
        if (levelIndex < 0 || levelIndex >= ScoreRpCaps.Length) return 0;
        return ScoreRpCaps[levelIndex];
    }

    /// <summary>
    /// Bugünkü içeriğin ARZ TAVANI: her sonlu kaynaktan alınabilecek toplam.
    /// Yükseltme listesi bunun %90–%100'ü olmak zorundadır
    /// (<c>ResearchTests.ListeArzaSigiyor</c>).
    ///
    /// <b>Günlük bulmaca BU TAVANA GİRMEZ</b> (3.4): günlük RP YENİLENEBİLİR
    /// bir kaynaktır (gün başına, sınırsız süre); tavan yalnızca SONLU
    /// kaynakları sayar. <paramref name="availableBadgeCount"/> bu yüzden
    /// <c>Badges.FiniteAvailableCount</c>'tur (günlük rozetler hariç).
    /// </summary>
    public static int SupplyCeiling(int levelCount, int recipeCount, int quizCount,
                                    int availableBadgeCount)
    {
        int bolum = levelCount * LevelClearRp;

        int pay = 0;
        for (int i = 0; i < levelCount; i++) pay += ScoreCap(i);

        int tarif = recipeCount * RecipeRp;
        int quiz = quizCount * QuizRp;
        int yildiz = levelCount * StarRules.Count * StarRp;
        int rozet = availableBadgeCount * BadgeRp;

        return bolum + pay + tarif + quiz + yildiz + rozet;
    }
}

/// <summary>
/// RP KAYNAKLARININ "UYGULANDI MI" BAYRAKLARI — tek kaynak.
///
/// <see cref="XpSources"/> ile aynı yaklaşım: kaynağın miktarı
/// <see cref="ResearchTable"/>'da TANIMLI, ama bayrağı kapalıysa
/// <c>ResearchService</c> o kaynaktan RP VERMEZ. Bir kaynak hem XP hem RP
/// bayrağının açık olmasını ister: ikisi aynı olayın içinde ödendiği için
/// XP kapalıyken RP'nin açık kalması mümkün değildir.
/// </summary>
public static class ResearchSources
{
    public static bool LevelComplete { get; set; }
    public static bool RecipeDiscovery { get; set; }
    public static bool QuizCorrect { get; set; }
    public static bool Stars { get; set; }
    public static bool Badges { get; set; }

    /// <summary>Günlük bulmaca (Faz 3).</summary>
    public static bool DailyPuzzle { get; set; }

    /// <summary>Ansiklopedi kartı okuma (Faz 4).</summary>
    public static bool EncyclopediaRead { get; set; }

    static ResearchSources()
    {
        Varsayilana();
    }

    /// <summary>Bugün yayına giren hâl.</summary>
    public static void Varsayilana()
    {
        LevelComplete = true;
        RecipeDiscovery = true;
        QuizCorrect = true;
        Stars = true;
        Badges = true;
        DailyPuzzle = true;        // 3.4 UYGULANDI (DailyRewardTable)
        EncyclopediaRead = false;  // Faz 4
    }

    /// <summary>TEST İÇİN: kapalı kaynakların da ölçülebilmesi için hepsini açar.</summary>
    public static void TumunuAc()
    {
        LevelComplete = true;
        RecipeDiscovery = true;
        QuizCorrect = true;
        Stars = true;
        Badges = true;
        DailyPuzzle = true;
        EncyclopediaRead = true;
    }
}
