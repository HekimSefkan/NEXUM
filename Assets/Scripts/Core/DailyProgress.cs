using System;
using System.Collections.Generic;
using System.Globalization;
using Nexum.Daily;

/// <summary>
/// GÜNLÜK BULMACANIN KAYIT KÖPRÜSÜ (3.3): takvim, Katalizör Serisi ve Donmuş
/// Numune. Kurallar <see cref="DailyStreak"/>'te (saf C#); bu sınıf yalnızca
/// <c>SaveData</c> ile saati (<see cref="DailyClock"/>) o kurallara bağlar.
///
/// <b>Bulmaca modu kayda YALNIZCA burası üzerinden yazar</b> ve yalnızca bu
/// sınıfın alanlarına (çözülen günler, seri, numune, görülen en ileri UTC):
/// XP, RP, tarif keşfi, <c>totalSynthesis</c> ve yıldızlar bulmaca modunda
/// değişmez (<c>PuzzleModeTests</c> kapısı). Ödüller 3.4'te.
/// </summary>
public static class DailyProgress
{
    /// <summary>Çözülen gün, seri ya da numune durumu değişti (arayüz dinler).</summary>
    public static event Action Changed;

    /// <summary>Son gözlemde saat geri alınmış mıydı? (seri bu hâlde ilerlemez)</summary>
    public static bool ClockRolledBack { get; private set; }

    public enum DayState
    {
        /// <summary>Açılamaz: gelecek tarih ya da epoch'tan önceki (bugün dışı) gün.</summary>
        Locked,

        /// <summary>Geçmişte, açılabilir ve çözülmemiş.</summary>
        Missed,

        Solved,

        /// <summary>Bugün, çözülmemiş.</summary>
        Today,

        /// <summary>Bugün, çözülmüş.</summary>
        TodaySolved,
    }

    // ------------------------------------------------------------------ kayıt

    private static StreakLedger Load()
    {
        SaveData d = SaveService.Data;
        StreakLedger l = new StreakLedger();

        l.Current = d.streakCurrent;
        l.Longest = d.streakLongest;
        l.MaxSeenUtc = d.latestUtcSeconds;
        l.FreezeNoticePending = d.freezeNoticePending == 1;
        l.FreezeStock = Math.Max(0, Math.Min(d.freezeStock, DailyRewardTable.FreezeStockMax));

        DailyDate last;
        if (DailyDate.TryParse(d.streakLastDay, out last))
        {
            l.HasLast = true;
            l.Last = last;
        }

        foreach (string s in d.dailySolvedDays)
        {
            DailyDate day;
            if (DailyDate.TryParse(s, out day)) l.Solved.Add(day.UnixDays);
        }

        foreach (string m in d.freezeUsedMonths)
        {
            int key;
            if (TryParseMonth(m, out key)) l.FreezeMonths.Add(key);
        }

        return l;
    }

    /// <summary>Defteri kayda yazar; bir şey değiştiyse true.</summary>
    private static bool Store(StreakLedger l)
    {
        SaveData d = SaveService.Data;
        bool degisti = false;

        degisti |= Set(ref d.streakCurrent, l.Current);
        degisti |= Set(ref d.streakLongest, l.Longest);
        degisti |= Set(ref d.latestUtcSeconds, l.MaxSeenUtc);
        degisti |= Set(ref d.freezeNoticePending, l.FreezeNoticePending ? 1 : 0);
        degisti |= Set(ref d.freezeStock, l.FreezeStock);

        string son = l.HasLast ? l.Last.ToString() : "";
        if (d.streakLastDay != son) { d.streakLastDay = son; degisti = true; }

        // Listeler: yalnızca EKLENEN girdiler eklenir (silme yalnızca geliştirici işlemlerinde).
        HashSet<string> mevcut = new HashSet<string>(d.dailySolvedDays);
        List<int> yeniGunler = new List<int>();
        foreach (int u in l.Solved)
        {
            if (!mevcut.Contains(DailyDate.FromUnixDays(u).ToString())) yeniGunler.Add(u);
        }
        yeniGunler.Sort();
        foreach (int u in yeniGunler)
        {
            d.dailySolvedDays.Add(DailyDate.FromUnixDays(u).ToString());
            degisti = true;
        }

        HashSet<string> varAylar = new HashSet<string>(d.freezeUsedMonths);
        List<int> yeniAylar = new List<int>();
        foreach (int k in l.FreezeMonths)
        {
            if (!varAylar.Contains(MonthText(k))) yeniAylar.Add(k);
        }
        yeniAylar.Sort();
        foreach (int k in yeniAylar)
        {
            d.freezeUsedMonths.Add(MonthText(k));
            degisti = true;
        }

        if (degisti) SaveService.MarkDirty();
        return degisti;
    }

    private static bool Set(ref int alan, int deger)
    {
        if (alan == deger) return false;
        alan = deger;
        return true;
    }

    private static bool Set(ref long alan, long deger)
    {
        if (alan == deger) return false;
        alan = deger;
        return true;
    }

    private static string MonthText(int key)
    {
        int yil = key / 12;
        int ay = key % 12 + 1;
        return yil.ToString("0000", CultureInfo.InvariantCulture) + "-" +
               ay.ToString("00", CultureInfo.InvariantCulture);
    }

    private static bool TryParseMonth(string text, out int key)
    {
        key = 0;
        if (text == null || text.Length != 7 || text[4] != '-') return false;

        DailyDate d;
        if (!DailyDate.TryParse(text + "-01", out d)) return false;

        key = DailyStreak.MonthKey(d);
        return true;
    }

    // ------------------------------------------------------------- işlemler

    /// <summary>
    /// Saati gözler, günü uzlaştırır (tek gün atlandıysa numune, daha fazlaysa
    /// kopma) ve kaydeder. Ana menü açılırken ve her çözümden önce çağrılır.
    /// </summary>
    public static DailyStreak.Observation Refresh()
    {
        StreakLedger l = Load();
        DailyDate bugun = DailyClock.LocalToday;

        bool geri = DailyStreak.Observe(l, DailyClock.UtcSeconds);
        ClockRolledBack = geri;

        StreakChange gecis = DailyStreak.Reconcile(l, bugun, geri);
        bool degisti = Store(l);

        if (gecis != StreakChange.None && degisti) RaiseChanged();
        return new DailyStreak.Observation { Change = gecis, RolledBack = geri };
    }

    /// <summary>
    /// <paramref name="day"/> günlerinin bulmacası çözüldü: takvime işlenir;
    /// seri yalnızca gün = bugün ve saat geri alınmamışsa artar.
    /// </summary>
    public static StreakChange RecordSolved(DailyDate day)
    {
        StreakLedger l = Load();

        bool geri = DailyStreak.Observe(l, DailyClock.UtcSeconds);
        ClockRolledBack = geri;

        StreakChange gecis = DailyStreak.RecordSolve(l, day, DailyClock.LocalToday, geri);

        Store(l);
        SaveService.SaveNow();
        RaiseChanged();
        return gecis;
    }

    /// <summary>"yyyy-MM-dd" metniyle (bulmaca <c>Date</c> alanı).</summary>
    public static StreakChange RecordSolved(string dateText)
    {
        DailyDate d;
        if (!DailyDate.TryParse(dateText, out d)) return StreakChange.None;
        return RecordSolved(d);
    }

    // --------------------------------------------------------------- okuma

    public static int CurrentStreak { get { return SaveService.Data.streakCurrent; } }

    public static int LongestStreak { get { return SaveService.Data.streakLongest; } }

    public static bool IsSolved(DailyDate day)
    {
        return SaveService.Data.dailySolvedDays.Contains(day.ToString());
    }

    public static bool TodaySolved { get { return IsSolved(DailyClock.LocalToday); } }

    /// <summary>Çözülen gün sayısı (ömür boyu).</summary>
    public static int SolvedCount
    {
        get { return SaveService.Data.dailySolvedDays.Count; }
    }

    /// <summary>Satın alınmış, kullanılmamış Donmuş Numune sayısı (0..2).</summary>
    public static int FreezeStock
    {
        get
        {
            return Math.Max(0, Math.Min(SaveService.Data.freezeStock, DailyRewardTable.FreezeStockMax));
        }
    }

    // ------------------------------------------------------- ay tamamlama

    private static string MonthMarkText(int year, int month)
    {
        return year.ToString("0000", CultureInfo.InvariantCulture) + "-" +
               month.ToString("00", CultureInfo.InvariantCulture);
    }

    /// <summary>Takvim ayının tüm günleri çözülmüş ve kayda "tamamlandı" yazılmış mı?</summary>
    public static bool IsMonthCompleted(int year, int month)
    {
        return SaveService.Data.completedMonths.Contains(MonthMarkText(year, month));
    }

    /// <summary>
    /// <paramref name="year"/>/<paramref name="month"/> ayının OYNANABİLİR günlerinin
    /// (epoch'tan önceki günler oynanamaz, sayılmaz; gelecek günler çözülemez) hepsi
    /// çözülmüş mü? Kayda yazmaz.
    /// </summary>
    public static bool AllDaysSolved(int year, int month)
    {
        int gun = DailyDate.DaysInMonth(year, month);
        int say = 0;
        for (int d = 1; d <= gun; d++)
        {
            DailyDate tarih = new DailyDate(year, month, d);
            if (tarih.UnixDays < DailyCalendar.Epoch.UnixDays) continue;   // oynanamaz: sayılmaz
            say++;
            if (!IsSolved(tarih)) return false;
        }
        return say > 0;
    }

    /// <summary>
    /// Çözülen günün ayı tamamlandıysa kayda "tamamlandı" yazar (bir kez);
    /// YENİ tamamlandıysa true. Yalnızca işaret: XP/RP vermez (özel
    /// ansiklopedi kartı Faz 4).
    /// </summary>
    public static bool MarkMonthIfComplete(DailyDate solvedDay)
    {
        if (IsMonthCompleted(solvedDay.Year, solvedDay.Month)) return false;
        if (!AllDaysSolved(solvedDay.Year, solvedDay.Month)) return false;

        SaveService.Data.completedMonths.Add(MonthMarkText(solvedDay.Year, solvedDay.Month));
        SaveService.SaveNow();
        RaiseChanged();
        return true;
    }

    /// <summary>Bugünün ayındaki Donmuş Numune kullanılabilir mi?</summary>
    public static bool FreezeAvailableThisMonth
    {
        get { return FreezeAvailableIn(DailyClock.LocalToday); }
    }

    public static bool FreezeAvailableIn(DailyDate anyDayOfMonth)
    {
        return !SaveService.Data.freezeUsedMonths.Contains(
            MonthText(DailyStreak.MonthKey(anyDayOfMonth)));
    }

    /// <summary>Gün açılabilir mi? (gelecek asla; epoch öncesi yalnızca bugün)</summary>
    public static bool IsPlayable(DailyDate day)
    {
        return DailyStreak.IsPlayable(day, DailyClock.LocalToday, DailyCalendar.Epoch);
    }

    public static DayState StateOf(DailyDate day)
    {
        DailyDate bugun = DailyClock.LocalToday;
        bool cozuldu = IsSolved(day);

        if (day.UnixDays == bugun.UnixDays) return cozuldu ? DayState.TodaySolved : DayState.Today;
        if (!IsPlayable(day)) return DayState.Locked;
        return cozuldu ? DayState.Solved : DayState.Missed;
    }

    /// <summary>
    /// "Donmuş Numune serini korudu" bilgisi BİR KEZ gösterilir: ilk çağrı
    /// true döner ve bekleyen bayrağı kapatır.
    /// </summary>
    public static bool ConsumeFreezeNotice()
    {
        SaveData d = SaveService.Data;
        if (d.freezeNoticePending != 1) return false;

        d.freezeNoticePending = 0;
        SaveService.SaveNow();
        return true;
    }

    // ------------------------------------------------- geliştirici paneli

    /// <summary>Seriyi sıfırlar (çözülen günler ve en uzun seri KALIR).</summary>
    public static void DevResetStreak()
    {
        SaveData d = SaveService.Data;
        d.streakCurrent = 0;
        d.streakLastDay = "";
        d.freezeNoticePending = 0;
        SaveService.SaveNow();
        RaiseChanged();
    }

    /// <summary>Bugünün ayının numune hakkını yeniler (kullanım kaydını siler).</summary>
    public static void DevRenewFreeze()
    {
        SaveData d = SaveService.Data;
        d.freezeUsedMonths.Remove(MonthText(DailyStreak.MonthKey(DailyClock.LocalToday)));
        SaveService.SaveNow();
        RaiseChanged();
    }

    private static void RaiseChanged()
    {
        if (Changed != null) Changed();
    }
}
