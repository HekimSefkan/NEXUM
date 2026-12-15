using Nexum.Daily;

/// <summary>
/// TAKVİM ÇİZELGESİ (3.3) — saf hesap: bir ayın 6×7'lik ızgaradaki yeri ve
/// gezinme sınırları. Ekran yok, kayıt yok, saat yok (bugün parametre gelir).
///
/// Hafta PAZARTESİ başlar (Türkçe takvim dili; İngilizce arayüzde de aynı
/// düzen: tek bir hafta düzeni, iki dilde de aynı ızgara).
/// </summary>
public static class CalendarModel
{
    public const int Columns = 7;
    public const int Rows = 6;
    public const int CellCount = Columns * Rows;

    /// <summary>1 Ocak 1970 PERŞEMBE: pazartesi=0 sayımıyla 3.</summary>
    private const int UnixEpochWeekday = 3;

    /// <summary>Günün haftadaki yeri: pazartesi 0 … pazar 6.</summary>
    public static int WeekdayIndex(DailyDate d)
    {
        int w = (d.UnixDays + UnixEpochWeekday) % 7;
        if (w < 0) w += 7;
        return w;
    }

    /// <summary>
    /// Ayın ızgaradaki hücresi (0..41) için gün; ayın dışındaki hücre için
    /// <c>false</c>. Ilk gün ayın ilk haftasının doğru sütununa oturur.
    /// </summary>
    public static bool TryGetDay(int year, int month, int cell, out DailyDate day)
    {
        day = default(DailyDate);
        if (cell < 0 || cell >= CellCount) return false;

        DailyDate first = new DailyDate(year, month, 1);
        int offset = cell - WeekdayIndex(first);
        if (offset < 0 || offset >= DailyDate.DaysInMonth(year, month)) return false;

        day = new DailyDate(year, month, offset + 1);
        return true;
    }

    /// <summary>Ayın ilk hücresinin sütunu (0..6).</summary>
    public static int LeadingBlanks(int year, int month)
    {
        return WeekdayIndex(new DailyDate(year, month, 1));
    }

    // ------------------------------------------------------------ gezinme

    /// <summary>
    /// Gezilebilecek ilk ay (yıl*12+ay-1). Alt sınır günlük bulmacanın ilk
    /// günü (3.1 epoch'u). Bugün epoch'tan ÖNCEYSE (yayın öncesi) epoch'a
    /// gidilemez: yalnızca bugünün ayı gösterilir (3.2 davranışı).
    /// </summary>
    public static int MinMonthKey(DailyDate today, DailyDate epoch)
    {
        return DailyStreak.MonthKey(today.UnixDays < epoch.UnixDays ? today : epoch);
    }

    /// <summary>Gezilebilecek son ay: bugünün ayı (gelecek aylara gidilmez).</summary>
    public static int MaxMonthKey(DailyDate today)
    {
        return DailyStreak.MonthKey(today);
    }

    public static int YearOf(int monthKey) { return monthKey / 12; }

    public static int MonthOf(int monthKey) { return monthKey % 12 + 1; }

    public static bool CanGoPrevious(int viewKey, DailyDate today, DailyDate epoch)
    {
        return viewKey > MinMonthKey(today, epoch);
    }

    public static bool CanGoNext(int viewKey, DailyDate today)
    {
        return viewKey < MaxMonthKey(today);
    }
}
