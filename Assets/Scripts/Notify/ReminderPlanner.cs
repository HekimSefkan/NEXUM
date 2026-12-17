using System.Collections.Generic;
using Nexum.Daily;

namespace Nexum.Notify
{
    /// <summary>Planlanan bir bildirim: hangi gün, hangi dakika, hangi metin türü.</summary>
    public struct ReminderEntry
    {
        public DailyDate Day;
        public int MinuteOfDay;

        /// <summary>0 = nötr metin; &gt;= 1 = "Serin N gün" metni.</summary>
        public int Streak;
    }

    /// <summary>
    /// SAF planlayıcı (Faz 3 / 3.5): hangi günlere bildirim konur.
    ///
    ///  - <b>Günde en fazla 1:</b> her gün için tek giriş üretilir (yapıdan gelir).
    ///  - Bugün: bugünün bulmacası çözülmüşse ya da hatırlatma saati geçmişse YOK.
    ///  - Önümüzdeki <see cref="ReminderTable.HorizonDays"/> gün (bugün dahil).
    ///  - <b>Seri metni yalnızca ilk girişte</b> ve yalnızca seri o gün hâlâ
    ///    canlıyken: bugün çözülmediyse bugünün girişi; çözüldüyse yarının girişi.
    ///    Daha ilerideki bir günde "Serin 5 gün" yazmak, oyuncu uygulamayı
    ///    açmadıkça seri bozulmuş olacağı için yanlış olurdu — o girişler nötr.
    ///  - Metin spoiler içermez (bulmaca içeriğine hiç bakılmaz).
    /// </summary>
    public static class ReminderPlanner
    {
        public static List<ReminderEntry> Plan(DailyDate today, int nowMinute, bool enabled,
                                               bool permissionGranted, int minuteOfDay,
                                               bool todaySolved, int streak)
        {
            List<ReminderEntry> list = new List<ReminderEntry>();
            if (!enabled || !permissionGranted) return list;

            int minute = ReminderTable.Snap(minuteOfDay);

            for (int offset = 0; offset < ReminderTable.HorizonDays; offset++)
            {
                if (offset == 0 && (todaySolved || minute <= nowMinute)) continue;
                list.Add(new ReminderEntry { Day = today.AddDays(offset), MinuteOfDay = minute, Streak = 0 });
            }

            if (list.Count > 0 && streak >= 1)
            {
                ReminderEntry first = list[0];
                bool streakAlive =
                    (first.Day.UnixDays == today.UnixDays && !todaySolved) ||
                    (first.Day.UnixDays == today.UnixDays + 1 && todaySolved);
                if (streakAlive)
                {
                    first.Streak = streak;
                    list[0] = first;
                }
            }

            return list;
        }
    }
}
