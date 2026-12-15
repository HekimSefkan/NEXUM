using System;
using System.Globalization;

namespace Nexum.Daily
{
    /// <summary>
    /// Saf takvim günü (yıl-ay-gün). <c>DateTime</c> kullanılmaz: saat dilimi,
    /// yaz saati ve kültür bu türün tanımında YOK. Cihazın yerel takvim
    /// gününü okuyan tek yer oyun tarafındaki <c>DailyClock</c>'tur;
    /// üreteç yalnızca bu tipi alır.
    /// </summary>
    public struct DailyDate : IEquatable<DailyDate>
    {
        public readonly int Year;
        public readonly int Month;
        public readonly int Day;

        public const int MinYear = 1;
        public const int MaxYear = 9999;

        public DailyDate(int year, int month, int day)
        {
            if (!IsValid(year, month, day))
            {
                throw new ArgumentException("geçersiz tarih: " + year + "-" + month + "-" + day);
            }
            Year = year;
            Month = month;
            Day = day;
        }

        public static bool IsValid(int year, int month, int day)
        {
            if (year < MinYear || year > MaxYear) return false;
            if (month < 1 || month > 12) return false;
            return day >= 1 && day <= DaysInMonth(year, month);
        }

        public static bool IsLeap(int year)
        {
            return (year % 4 == 0 && year % 100 != 0) || year % 400 == 0;
        }

        public static int DaysInMonth(int year, int month)
        {
            switch (month)
            {
                case 2: return IsLeap(year) ? 29 : 28;
                case 4: case 6: case 9: case 11: return 30;
                default: return 31;
            }
        }

        /// <summary>Katı "yyyy-MM-dd" (tam 10 karakter, yalnızca ASCII rakam).</summary>
        public static bool TryParse(string text, out DailyDate date)
        {
            date = default(DailyDate);
            if (text == null || text.Length != 10 || text[4] != '-' || text[7] != '-') return false;

            int y, m, d;
            if (!Digits(text, 0, 4, out y) || !Digits(text, 5, 2, out m) || !Digits(text, 8, 2, out d)) return false;
            if (!IsValid(y, m, d)) return false;

            date = new DailyDate(y, m, d);
            return true;
        }

        private static bool Digits(string s, int start, int count, out int value)
        {
            value = 0;
            for (int i = start; i < start + count; i++)
            {
                char c = s[i];
                if (c < '0' || c > '9') return false;
                value = value * 10 + (c - '0');
            }
            return true;
        }

        /// <summary>"yyyy-MM-dd" — kültürden bağımsız (tohumun girdisi budur).</summary>
        public override string ToString()
        {
            return Year.ToString("0000", CultureInfo.InvariantCulture) + "-" +
                   Month.ToString("00", CultureInfo.InvariantCulture) + "-" +
                   Day.ToString("00", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------- gün sayısı

        /// <summary>1970-01-01'den beri gün sayısı (Hinnant, days_from_civil).</summary>
        public int UnixDays
        {
            get
            {
                int y = Year;
                int m = Month;
                y -= m <= 2 ? 1 : 0;
                int era = (y >= 0 ? y : y - 399) / 400;
                int yoe = y - era * 400;
                int doy = (153 * (m + (m > 2 ? -3 : 9)) + 2) / 5 + Day - 1;
                int doe = yoe * 365 + yoe / 4 - yoe / 100 + doy;
                return era * 146097 + doe - 719468;
            }
        }

        public static DailyDate FromUnixDays(int days)
        {
            int z = days + 719468;
            int era = (z >= 0 ? z : z - 146096) / 146097;
            int doe = z - era * 146097;
            int yoe = (doe - doe / 1460 + doe / 36524 - doe / 146096) / 365;
            int y = yoe + era * 400;
            int doy = doe - (365 * yoe + yoe / 4 - yoe / 100);
            int mp = (5 * doy + 2) / 153;
            int d = doy - (153 * mp + 2) / 5 + 1;
            int m = mp + (mp < 10 ? 3 : -9);
            if (m <= 2) y++;
            return new DailyDate(y, m, d);
        }

        public DailyDate AddDays(int n)
        {
            return FromUnixDays(UnixDays + n);
        }

        /// <summary>1 = Pazartesi … 7 = Pazar.</summary>
        public int Weekday
        {
            get
            {
                // 1970-01-01 Perşembe. Pazartesi = 0 tabanında Perşembe = 3.
                int mon0 = ((UnixDays + 3) % 7 + 7) % 7;
                return mon0 + 1;
            }
        }

        public bool Equals(DailyDate other)
        {
            return Year == other.Year && Month == other.Month && Day == other.Day;
        }

        public override bool Equals(object obj)
        {
            return obj is DailyDate && Equals((DailyDate)obj);
        }

        public override int GetHashCode()
        {
            return (Year * 16 + Month) * 32 + Day;
        }
    }

    /// <summary>Bulmaca numarası ve tek başlangıç sabiti.</summary>
    public static class DailyCalendar
    {
        /// <summary>
        /// TEK SABİT: 1 numaralı bulmacanın günü. Numara = bu günden beri
        /// geçen gün + 1; bu günden önceki tarihler 0 ve negatif numara alır
        /// (yalnızca geliştirici paneli ve testler).
        /// </summary>
        public static readonly DailyDate Epoch = new DailyDate(2027, 1, 1);

        public static int PuzzleNumber(DailyDate date)
        {
            return date.UnixDays - Epoch.UnixDays + 1;
        }
    }
}
