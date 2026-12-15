using System;
using Nexum.Daily;

/// <summary>
/// GÜNLÜK BULMACANIN SAAT ARAYÜZÜ (3.3): oyunun "şimdi" bilgisi TEK kapıdan
/// gelir. Takvim günü (yerel) ve UTC saniyesi iki ayrı okuma:
///
///  - <b>Gün hesabı yerel tarihle</b> yapılır (oyuncunun gün sınırı kendi
///    gece yarısıdır),
///  - <b>geri alma kontrolü UTC ile</b> yapılır (saat dilimi değişimi UTC'yi
///    geri götürmez, yani yolculuk cezalandırılmaz).
///
/// Cihaz saatini okuyan TEK sınıf budur (<see cref="SystemDailyClock"/>);
/// testler ve geliştirici paneli <see cref="Current"/>'i değiştirir. Üreteç
/// derlemesi (<c>Nexum.Daily</c>) saat okuyamaz; ona yalnızca bu sınıfın
/// verdiği <see cref="DailyDate"/> gider.
/// </summary>
public interface IDailyClock
{
    /// <summary>Cihazın yerel takvim günü.</summary>
    DailyDate LocalToday { get; }

    /// <summary>Unix saniyesi (UTC).</summary>
    long UtcSeconds { get; }
}

public sealed class SystemDailyClock : IDailyClock
{
    private static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public DailyDate LocalToday
    {
        get
        {
            DateTime now = DateTime.Now;
            return new DailyDate(now.Year, now.Month, now.Day);
        }
    }

    public long UtcSeconds
    {
        get { return (long)(DateTime.UtcNow - UnixEpoch).TotalSeconds; }
    }
}

/// <summary>
/// Sahte saat: bir taban saati gün kadar kaydırır (geliştirici paneli "tarih
/// kaydır"). Yerel gün ve UTC AYNI miktarda ilerler: gerçek hayatta
/// ertesi güne geçmek bu demek.
/// </summary>
public sealed class ShiftedDailyClock : IDailyClock
{
    private readonly IDailyClock baseClock;
    private readonly int dayOffset;

    public ShiftedDailyClock(IDailyClock baseClock, int dayOffset)
    {
        this.baseClock = baseClock;
        this.dayOffset = dayOffset;
    }

    public int DayOffset { get { return dayOffset; } }

    public DailyDate LocalToday { get { return baseClock.LocalToday.AddDays(dayOffset); } }

    public long UtcSeconds { get { return baseClock.UtcSeconds + (long)dayOffset * 86400L; } }
}

/// <summary>Elle kurulan saat: testler yerel gün ile UTC'yi AYRI ayrı verir.</summary>
public sealed class FixedDailyClock : IDailyClock
{
    public DailyDate Local;
    public long Utc;

    public FixedDailyClock(DailyDate local, long utc)
    {
        Local = local;
        Utc = utc;
    }

    public DailyDate LocalToday { get { return Local; } }

    public long UtcSeconds { get { return Utc; } }
}

public static class DailyClock
{
    private static IDailyClock current;

    /// <summary>Etkin saat. Atanmamışsa sistem saati. Yalnızca test ve geliştirici paneli atar.</summary>
    public static IDailyClock Current
    {
        get
        {
            if (current == null) current = new SystemDailyClock();
            return current;
        }
        set { current = value; }
    }

    public static void UseSystem()
    {
        current = new SystemDailyClock();
    }

    public static DailyDate LocalToday { get { return Current.LocalToday; } }

    public static long UtcSeconds { get { return Current.UtcSeconds; } }
}
