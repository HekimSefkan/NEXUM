/// <summary>
/// GÜNLÜK BULMACA ÖDÜL TABLOSU — tek kaynak (Faz 3 / 3.4).
///
/// Bu derleme (<c>Nexum.Progression</c>) takvim türlerini (<c>Nexum.Daily</c>)
/// BİLMEZ: haftanın günü ve "bugün mü" bilgisi parametre olarak gelir
/// (<c>DailyRewards</c> köprüsü). <c>Tools/sim_daily.py</c> bu dosyayı
/// düzenli ifadeyle okur: <c>const int</c> ve <c>int[]</c> bildirimleri bu
/// biçimde kalmak zorundadır.
///
/// ================================================================
/// KURALLAR (3.4 brifi; sayılar simülasyonla ayarlandı)
/// ================================================================
///  1. <b>Bugünün bulmacası</b> o gün çözülünce: haftanın gününe göre XP
///     (<see cref="LiveXpByWeekday"/>) + <see cref="LiveRp"/> RP.
///  2. <b>Arşivden geçmiş gün</b>: XP'nin yarısı, RP YOK (arşiv sınırsız,
///     RP çiftliği olmasın).
///  3. <b>Her tarihin ödülü bir kez</b> verilir (kayıt defteri
///     <c>dailyRewardDays</c>); tekrar dene ya da yeniden çözüm ödemez.
///  4. <b>Saat geri alınmış</b> oturumda ödül verilmez ve tarih defteri
///     TÜKETİLMEZ (saat düzelince aynı gün hâlâ ödenebilir).
///  5. <b>Seri kilometre taşları</b> (7 / 30 / 100 gün): mevcut rozet + RP
///     (<see cref="StreakMilestoneRp"/>). RP, rozet defterinden türetilir
///     (ikinci defter yok); rozet bu rozetler için GENEL 20 RP'yi
///     ÖDEMEZ — kilometre taşı tutarı bunun yerine geçer.
///  6. <b>Günlük Bulmaca x10</b> rozeti: 10 gün çözülünce; RP vermez
///     (<see cref="SolvedBadgeRp"/> = 0, ölçüm: 30 günde günlük RP
///     yükseltme listesinin %25'ini geçmemeli).
///  7. <b>Ay tamamlama</b> yalnızca işarettir (XP/RP yok); özel ansiklopedi
///     kartı Faz 4'te.
///  8. <b>Donmuş Numune</b> satın alma: <see cref="FreezePrice"/> RP, en
///     fazla <see cref="FreezeStockMax"/> adet stok. Kullanım sırası: önce
///     ayın bedava hakkı, sonra satın alınan. İADE YOK.
///
/// Ölçüm hedefleri ve sonuçları: <c>docs/DAILY_PUZZLE.md</c> §14,
/// <c>docs/daily_rewards_sim.md</c>.
/// </summary>
public static class DailyRewardTable
{
    // ===================================================== XP / RP

    /// <summary>
    /// Bugünün bulmacasının XP'si; indeks = haftanın günü − 1
    /// (0 = Pzt … 6 = Paz). Zorluk haftanın gününe bağlı (1 … 5), ödül de.
    /// </summary>
    public static readonly int[] LiveXpByWeekday = { 15, 15, 20, 20, 25, 25, 30 };

    /// <summary>Arşivden çözümde XP = canlı XP / bu (tam sayı bölmesi).</summary>
    public const int ArchiveXpDivisor = 2;

    /// <summary>Bugünün bulmacası: gün başına RP.</summary>
    public const int LiveRp = 3;

    /// <summary>Arşivden çözüm: RP (bilerek 0).</summary>
    public const int ArchiveRp = 0;

    // ===================================================== SERİ KİLOMETRE TAŞLARI

    /// <summary>Seri günleri; rozetlerle (Streak7 / 30 / 100) aynı sırada.</summary>
    public static readonly int[] StreakMilestoneDays = { 7, 30, 100 };

    /// <summary>Kilometre taşı rozetinin RP'si; <see cref="StreakMilestoneDays"/> ile aynı sırada.</summary>
    public static readonly int[] StreakMilestoneRp = { 10, 25, 50 };

    /// <summary>"Günlük Bulmaca x10" rozeti için çözülmüş gün sayısı.</summary>
    public const int SolvedBadgeTarget = 10;

    /// <summary>"Günlük Bulmaca x10" rozetinin RP'si (bilerek 0, bkz. yukarı 6).</summary>
    public const int SolvedBadgeRp = 0;

    // ===================================================== DONMUŞ NUMUNE

    /// <summary>Satın alınan bir Donmuş Numune'nin fiyatı (RP).</summary>
    public const int FreezePrice = 30;

    /// <summary>En fazla stoklanabilen satın alınmış numune.</summary>
    public const int FreezeStockMax = 2;

    // ===================================================== HESAPLAR

    /// <summary>
    /// O günün XP ödülü. <paramref name="weekday"/> 1 = Pzt … 7 = Paz
    /// (<c>DailyDate.Weekday</c>); aralık dışı değer en yakın uca kırpılır.
    /// </summary>
    public static int XpFor(int weekday, bool live)
    {
        int i = weekday - 1;
        if (i < 0) i = 0;
        if (i >= LiveXpByWeekday.Length) i = LiveXpByWeekday.Length - 1;

        int xp = LiveXpByWeekday[i];
        return live ? xp : xp / ArchiveXpDivisor;
    }

    public static int RpFor(bool live)
    {
        return live ? LiveRp : ArchiveRp;
    }

    /// <summary>Seri rozetinin kilometre taşı RP'si; seri rozeti değilse -1.</summary>
    public static int MilestoneRp(string badgeKey)
    {
        if (badgeKey == Badges.Streak7) return StreakMilestoneRp[0];
        if (badgeKey == Badges.Streak30) return StreakMilestoneRp[1];
        if (badgeKey == Badges.Streak100) return StreakMilestoneRp[2];
        return -1;
    }

    /// <summary>Günlük bulmacaya bağlı rozet mi? (RP'si genel 20 değil, bu tablodan.)</summary>
    public static bool IsDailyBadge(string badgeKey)
    {
        return MilestoneRp(badgeKey) >= 0 || badgeKey == Badges.DailyPuzzle10;
    }
}
