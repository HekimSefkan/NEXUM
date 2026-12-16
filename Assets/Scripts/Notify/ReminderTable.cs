namespace Nexum.Notify
{
    /// <summary>
    /// Hatırlatma sabitleri — TEK kaynak (Faz 3 / 3.5). Saat aralığı kayıt
    /// onarımında (<c>SaveService.ReminderMinMinutes</c>) yinelenir; ikisinin aynı
    /// olduğunu bir test ölçer.
    /// </summary>
    public static class ReminderTable
    {
        /// <summary>En erken saat: 07:00.</summary>
        public const int MinMinutes = 7 * 60;

        /// <summary>En geç saat: 23:00.</summary>
        public const int MaxMinutes = 23 * 60;

        /// <summary>Saat seçimi 30 dakika adımlı.</summary>
        public const int StepMinutes = 30;

        /// <summary>Varsayılan: 20:00.</summary>
        public const int DefaultMinutes = 20 * 60;

        /// <summary>Her açılışta önümüzdeki bu kadar gün yeniden planlanır (bugün dahil).</summary>
        public const int HorizonDays = 7;

        /// <summary>Gerekçe kartı bu oturumdan itibaren gösterilir (ilk oturumda ASLA).</summary>
        public const int PromptFromSession = 2;

        /// <summary>Bildirim kimlikleri bu tabandan başlar (gün ofseti eklenir).</summary>
        public const int IdBase = 4200;

        public const string ChannelId = "nexum_daily_reminder";

        public static int Snap(int minutes)
        {
            int m = minutes;
            if (m < MinMinutes) m = MinMinutes;
            if (m > MaxMinutes) m = MaxMinutes;
            return MinMinutes + ((m - MinMinutes + StepMinutes / 2) / StepMinutes) * StepMinutes;
        }

        /// <summary>Bir adım ileri/geri; sınırda durur (sarmaz).</summary>
        public static int Step(int minutes, int direction)
        {
            int m = Snap(minutes) + (direction >= 0 ? StepMinutes : -StepMinutes);
            if (m < MinMinutes) m = MinMinutes;
            if (m > MaxMinutes) m = MaxMinutes;
            return m;
        }

        /// <summary>"20:00".</summary>
        public static string Format(int minutes)
        {
            return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
        }
    }
}
