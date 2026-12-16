using System.Collections.Generic;

namespace Nexum.Daily
{
    /// <summary>
    /// KATALİZÖR SERİSİ muhasebesi (Faz 3 / 3.3) — SAF C#: saat, kayıt ve
    /// motor yok. Her işlev girdi olarak o anın yerel gününü ve UTC saniyesini
    /// ALIR; saati okuyan tek yer oyun tarafındaki <c>DailyClock</c>'tur.
    ///
    /// <b>Kurallar</b>
    ///  1. Seriyi YALNIZCA o günün bulmacasını o gün çözmek artırır. Arşivden
    ///     geçmiş gün çözmek takvimi doldurur, seriyi etkilemez.
    ///  2. Tek gün atlanırsa ve ATLANAN günün ayındaki Donmuş Numune
    ///     kullanılmamışsa numune OTOMATİK kullanılır, seri korunur; ay hakkı
    ///     kullanılmışsa SATIN ALINMIŞ stok varsa o harcanır (3.4). İki veya
    ///     daha fazla gün atlanırsa ya da numune yoksa seri 0 olur; en uzun
    ///     seri korunur.
    ///  3. Donmuş Numune: her takvim ayı 1 hak, birikmez. Hakkın ayı, ATLANAN
    ///     günün ayıdır (ayın son günü atlanıp ertesi ayın ilk günü dönülürse
    ///     önceki ayın hakkı harcanır — numune o günü kapatıyor).
    ///  4. Saat suistimali: saat, görülen en ileri UTC zamanından 1 saatten
    ///     fazla gerideyse seri ilerlemez ve numune harcanmaz (bulmaca
    ///     oynanır, takvim dolar). Gün hesabı YEREL tarihle, geri alma kontrolü
    ///     UTC ile yapılır: saat dilimi değişimi (yolculuk) cezalandırılmaz.
    ///  5. Hiç serisi olmayan oyuncuda numune BOŞA harcanmaz.
    ///
    /// Kaynak taraması (<c>DailySourceGuard</c>) bu dosyayı da denetler: tarih
    /// türü, kayan nokta ve zaman API'si yok.
    /// </summary>
    public sealed class StreakLedger
    {
        public int Current;
        public int Longest;

        public bool HasLast;
        public DailyDate Last;

        /// <summary>Görülen en ileri UTC (Unix saniye).</summary>
        public long MaxSeenUtc;

        /// <summary>Numune serini korudu, oyuncuya bilgi henüz gösterilmedi.</summary>
        public bool FreezeNoticePending;

        /// <summary>Çözülen günler (<see cref="DailyDate.UnixDays"/>).</summary>
        public readonly HashSet<int> Solved = new HashSet<int>();

        /// <summary>Numunenin kullanıldığı aylar (<see cref="DailyStreak.MonthKey"/>).</summary>
        public readonly HashSet<int> FreezeMonths = new HashSet<int>();

        /// <summary>
        /// SATIN ALINMIŞ, kullanılmamış numune sayısı (3.4). Ayın bedava hakkı
        /// (<see cref="FreezeMonths"/>) bundan ÖNCE kullanılır.
        /// </summary>
        public int FreezeStock;

        /// <summary>Son uzlaştırmada numune STOKTAN mı harcandı? (arayüz bilgisi)</summary>
        public bool LastFreezeFromStock;
    }

    /// <summary>Bir işlemin seri üzerindeki etkisi.</summary>
    public enum StreakChange
    {
        /// <summary>Seri değişmedi.</summary>
        None = 0,

        /// <summary>Bugünün bulmacası çözüldü: seri bir arttı (ya da 1'den başladı).</summary>
        Advanced = 1,

        /// <summary>Tek gün atlandı, Donmuş Numune kullanıldı, seri korundu.</summary>
        FreezeUsed = 2,

        /// <summary>Seri koptu (sıfırlandı).</summary>
        Broken = 3,
    }

    public static class DailyStreak
    {
        /// <summary>Saat gözleminin sonucu: seride ne oldu, saat geri alınmış mıydı.</summary>
        public struct Observation
        {
            public StreakChange Change;
            public bool RolledBack;
        }

        /// <summary>Saatin geri alındığına karar vermeden önce tanınan pay (saniye): 1 saat.</summary>
        public const long RollbackToleranceSeconds = 3600;

        // ---------------------------------------------------------------- saat

        /// <summary>Saat, görülen en ileri UTC'den 1 saatten fazla geride mi?</summary>
        public static bool IsRolledBack(StreakLedger l, long utcSeconds)
        {
            return utcSeconds < l.MaxSeenUtc - RollbackToleranceSeconds;
        }

        /// <summary>
        /// Saati gözler: geri alınmışsa true döner ve en ileri zaman DEĞİŞMEZ
        /// (saat yetişene kadar kilit sürer); değilse en ileri zaman ilerler.
        /// </summary>
        public static bool Observe(StreakLedger l, long utcSeconds)
        {
            if (IsRolledBack(l, utcSeconds)) return true;
            if (utcSeconds > l.MaxSeenUtc) l.MaxSeenUtc = utcSeconds;
            return false;
        }

        // --------------------------------------------------------------- numune

        /// <summary>Ay anahtarı: yıl*12 + (ay-1).</summary>
        public static int MonthKey(DailyDate d)
        {
            return d.Year * 12 + (d.Month - 1);
        }

        public static bool FreezeAvailable(StreakLedger l, DailyDate day)
        {
            return !l.FreezeMonths.Contains(MonthKey(day));
        }

        // ------------------------------------------------------------- uzlaştırma

        /// <summary>
        /// Gün değişince seriyi günceller: tek gün atlandıysa numune devreye
        /// girer, iki gün ve fazlası seriyi koparır. Saat geri alınmışsa HİÇBİR
        /// ŞEY yapmaz. Çağrı güvenle tekrarlanabilir (aynı gün ikinci kez bir
        /// şey değiştirmez).
        /// </summary>
        public static StreakChange Reconcile(StreakLedger l, DailyDate today, bool rolledBack)
        {
            if (rolledBack) return StreakChange.None;
            if (!l.HasLast || l.Current <= 0) return StreakChange.None;

            int gap = today.UnixDays - l.Last.UnixDays;
            if (gap <= 1) return StreakChange.None;

            if (gap == 2)
            {
                DailyDate missed = l.Last.AddDays(1);
                int key = MonthKey(missed);

                // Kullanım sırası (3.4): ÖNCE ayın bedava hakkı, SONRA satın alınan.
                // Satın alınan, bedava hak varken harcanmaz.
                if (!l.FreezeMonths.Contains(key))
                {
                    l.FreezeMonths.Add(key);
                    l.LastFreezeFromStock = false;
                    l.Last = missed;                // numune o günü kapattı
                    l.FreezeNoticePending = true;
                    return StreakChange.FreezeUsed;
                }

                if (l.FreezeStock > 0)
                {
                    l.FreezeStock--;
                    l.LastFreezeFromStock = true;
                    l.Last = missed;
                    l.FreezeNoticePending = true;
                    return StreakChange.FreezeUsed;
                }
            }

            l.Current = 0;                          // Longest korunur
            return StreakChange.Broken;
        }

        // ------------------------------------------------------------------ çözüm

        /// <summary>
        /// Bir günün bulmacası çözüldü. Gün her durumda takvime işlenir;
        /// seriyi YALNIZCA şu koşulların hepsi artırır: gün = bugün, saat
        /// geri alınmamış. Gelecek tarihli gün hiç işlenmez.
        /// </summary>
        public static StreakChange RecordSolve(StreakLedger l, DailyDate puzzleDay, DailyDate today,
                                               bool rolledBack)
        {
            if (puzzleDay.UnixDays > today.UnixDays) return StreakChange.None;   // gelecek: açılamaz

            l.Solved.Add(puzzleDay.UnixDays);

            if (rolledBack) return StreakChange.None;
            if (puzzleDay.UnixDays != today.UnixDays) return StreakChange.None;  // arşiv: seri etkilenmez

            StreakChange gecis = Reconcile(l, today, false);

            // Bugün zaten işlenmişse (ya da yolculukla yerel tarih geri gittiyse) değişmez.
            if (l.HasLast && l.Last.UnixDays >= today.UnixDays) return gecis;

            bool ardisik = l.HasLast && l.Current > 0 && today.UnixDays - l.Last.UnixDays == 1;
            l.Current = ardisik ? l.Current + 1 : 1;
            l.Last = today;
            l.HasLast = true;
            if (l.Current > l.Longest) l.Longest = l.Current;
            return StreakChange.Advanced;
        }

        // -------------------------------------------------------------- görünüm

        /// <summary>Gün açılabilir mi? Gelecek asla; epoch'tan önceki günler yalnızca "bugün" ise.</summary>
        public static bool IsPlayable(DailyDate day, DailyDate today, DailyDate epoch)
        {
            if (day.UnixDays > today.UnixDays) return false;
            if (day.UnixDays == today.UnixDays) return true;
            return day.UnixDays >= epoch.UnixDays;
        }

        public static bool IsSolved(StreakLedger l, DailyDate day)
        {
            return l.Solved.Contains(day.UnixDays);
        }
    }
}
