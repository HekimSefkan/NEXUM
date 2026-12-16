using System;
using System.Collections.Generic;
using Nexum.Daily;
using UnityEngine;

namespace Nexum.Notify
{
    /// <summary>
    /// GÜNLÜK HATIRLATMA KURALLARI (Faz 3 / 3.5) — bildirimin TEK karar yeri.
    ///
    /// Kurallar (hepsi ölçülür, <c>ReminderTests</c>):
    ///  1. <b>Günde en fazla 1</b> bildirim; her yeniden planlamada önce
    ///     <see cref="INotifier.CancelAll"/>, sonra önümüzdeki 7 gün (planlayıcı).
    ///  2. <b>Kapalıyken 0:</b> hatırlatma kapalıysa hiçbir şey planlanmaz.
    ///  3. <b>İzin yoksa 0:</b> sistem izni reddedilmişse (ya da hiç verilmemişse)
    ///     hiçbir şey planlanmaz ve izin KENDİLİĞİNDEN bir daha sorulmaz.
    ///  4. <b>Çözünce iptal:</b> bugünün bulmacası çözülünce yeniden planlama bugünü
    ///     atlar (çağıran <see cref="Replan"/>'ı çözümden sonra çağırır).
    ///  5. <b>İlk oturumda gerekçe kartı YOK</b>, ikinci ve sonrakinde bir kez var;
    ///     ŞİMDİ DEĞİL de "gösterildi" sayılır, kart bir daha kendiliğinden çıkmaz.
    ///  6. <b>İzin yalnızca oyuncunun eylemiyle istenir:</b> gerekçe kartında İZİN VER
    ///     ya da Ayarlar'da anahtarı açmak. Reddedilirse anahtar kapanır.
    ///
    /// Servis SAATİ okumaz: bugün ve şimdiki dakika parametredir (testler sahte
    /// saatle sürer; gerçek saat <c>ReminderBootstrap</c>'ten gelir). Bulmaca
    /// içeriğini hiç görmez: bildirim metni spoiler içeremez.
    /// </summary>
    public static class ReminderService
    {
        private const string Tag = "NEXUM_REMINDER";

        /// <summary>Gerçek ya da sahte uygulama. Atanmamışsa hiçbir şey planlanmaz.</summary>
        public static INotifier Notifier { get; set; }

        /// <summary>Son yeniden planlamada kaç bildirim konduğu (ekran ve testler okur).</summary>
        public static int LastScheduledCount { get; private set; }

        /// <summary>En son planlanan gün ve saat dilimi ofseti (saat değişimini yakalamak için).</summary>
        public static DailyDate LastPlannedDay { get; private set; }
        public static int LastPlannedOffsetMinutes { get; private set; }
        public static bool HasPlanned { get; private set; }

        /// <summary>Durum değişince (ekran dinler).</summary>
        public static event Action Changed;

        private static SaveData S { get { return SaveService.Data; } }

        // ------------------------------------------------------------ ayar

        public static bool Enabled { get { return S.reminderEnabled == 1; } }

        public static int Minutes { get { return ReminderTable.Snap(S.reminderMinutes); } }

        public static string TimeText { get { return ReminderTable.Format(Minutes); } }

        /// <summary>Sistem izni fiilen var mı? (İzin gerekmiyorsa her zaman.)</summary>
        public static bool PermissionGranted
        {
            get
            {
                if (Notifier == null) return false;
                return !Notifier.PermissionRequired || Notifier.Permission == PermissionState.Granted;
            }
        }

        /// <summary>Sistem izni açıkça reddedilmiş mi?</summary>
        public static bool PermissionDenied
        {
            get
            {
                if (Notifier == null || !Notifier.PermissionRequired) return false;
                return Notifier.Permission == PermissionState.Denied || S.notifPermission == 2;
            }
        }

        // ------------------------------------------------------------ oturum ve kart

        /// <summary>Uygulama açılışında BİR kez (süreç başına) çağrılır.</summary>
        public static void BeginSession()
        {
            S.sessionCount++;
            SaveService.SaveNow();
        }

        /// <summary>
        /// Gerekçe kartı gösterilmeli mi? İlk oturumda HAYIR; ikinciden itibaren,
        /// kart daha önce gösterilmediyse, hatırlatma zaten açık değilse ve izin
        /// reddedilmemişse EVET. Reddedilmişte hiç çıkmaz (yeniden soru yok).
        /// </summary>
        public static bool ShouldShowPrompt()
        {
            if (Notifier == null) return false;
            if (S.sessionCount < ReminderTable.PromptFromSession) return false;
            if (S.reminderPromptShown == 1) return false;
            if (Enabled) return false;
            if (PermissionDenied) return false;
            return true;
        }

        /// <summary>Kart ekrana geldi: bir daha kendiliğinden çıkmaz.</summary>
        public static void MarkPromptShown()
        {
            if (S.reminderPromptShown == 1) return;
            S.reminderPromptShown = 1;
            SaveService.SaveNow();
        }

        /// <summary>İZİN VER: hatırlatmayı açar ve (gerekirse) sistem iznini ister.</summary>
        public static void AcceptPrompt(DailyDate today, int nowMinute, Action<bool> done = null)
        {
            MarkPromptShown();
            SetEnabled(true, today, nowMinute, done);
        }

        /// <summary>ŞİMDİ DEĞİL: hiçbir şey açılmaz, izin istenmez.</summary>
        public static void DeclinePrompt()
        {
            MarkPromptShown();
        }

        // ------------------------------------------------------------ anahtar ve saat

        /// <summary>
        /// Anahtarı açar/kapatır. Açarken sistem izni gerekiyorsa İSTENİR (oyuncunun
        /// eylemi bu); reddedilirse anahtar kapalı kalır. <paramref name="done"/>:
        /// sonuç açık mı.
        /// </summary>
        public static void SetEnabled(bool on, DailyDate today, int nowMinute, Action<bool> done = null)
        {
            if (!on)
            {
                S.reminderEnabled = 0;
                SaveService.SaveNow();
                Replan(today, nowMinute);
                if (done != null) done(false);
                return;
            }

            if (Notifier == null)
            {
                if (done != null) done(false);
                return;
            }

            if (!Notifier.PermissionRequired || Notifier.Permission == PermissionState.Granted)
            {
                Finish(true, today, nowMinute, done);
                return;
            }

            Notifier.RequestPermission(result =>
            {
                S.notifPermission = result == PermissionState.Granted ? 1
                                  : result == PermissionState.Denied ? 2 : 0;
                Finish(result == PermissionState.Granted, today, nowMinute, done);
            });
        }

        private static void Finish(bool granted, DailyDate today, int nowMinute, Action<bool> done)
        {
            if (granted) S.notifPermission = 1;
            S.reminderEnabled = granted ? 1 : 0;
            SaveService.SaveNow();
            Replan(today, nowMinute);
            if (done != null) done(granted);
        }

        /// <summary>Hatırlatma saatini ayarlar (07:00–23:00, 30 dk adım) ve yeniden planlar.</summary>
        public static void SetMinutes(int minutes, DailyDate today, int nowMinute)
        {
            S.reminderMinutes = ReminderTable.Snap(minutes);
            SaveService.SaveNow();
            Replan(today, nowMinute);
        }

        public static void StepMinutes(int direction, DailyDate today, int nowMinute)
        {
            SetMinutes(ReminderTable.Step(S.reminderMinutes, direction), today, nowMinute);
        }

        // ------------------------------------------------------------ planlama

        /// <summary>
        /// Saat ya da gün değişti mi? (Dilim ofseti dahil: yolculukta yerel saat kayar.)
        /// </summary>
        public static bool NeedsReplan(DailyDate today, int utcOffsetMinutes)
        {
            if (!HasPlanned) return true;
            return LastPlannedDay.UnixDays != today.UnixDays || LastPlannedOffsetMinutes != utcOffsetMinutes;
        }

        /// <summary>
        /// Her şeyi iptal eder, kurallara uyan bildirimleri yeniden koyar. Çağrılar:
        /// uygulama açılışı, öne gelme, bulmaca çözümü, ayar değişimi, gün/saat
        /// değişimi. Kapalıyken ya da izin yokken yalnızca iptal eder.
        /// </summary>
        public static void Replan(DailyDate today, int nowMinute, int utcOffsetMinutes = 0)
        {
            LastScheduledCount = 0;
            LastPlannedDay = today;
            LastPlannedOffsetMinutes = utcOffsetMinutes;
            HasPlanned = true;

            if (Notifier == null) { Raise(); return; }

            Notifier.CancelAll();

            bool solved = S.dailySolvedDays != null && S.dailySolvedDays.Contains(today.ToString());
            List<ReminderEntry> plan = ReminderPlanner.Plan(today, nowMinute, Enabled, PermissionGranted,
                                                            S.reminderMinutes, solved, S.streakCurrent);

            string title = Loc.Get(CodeStrings.ReminderTitle);
            for (int i = 0; i < plan.Count; i++)
            {
                ReminderEntry e = plan[i];
                string body = e.Streak >= 1
                    ? Loc.Format(CodeStrings.ReminderBodyStreak, e.Streak)
                    : Loc.Get(CodeStrings.ReminderBodyNeutral);
                Notifier.Schedule(ReminderTable.IdBase + (int)(e.Day.UnixDays - today.UnixDays), e.Day,
                                  e.MinuteOfDay, title, body);
            }

            LastScheduledCount = plan.Count;
            Debug.Log($"{Tag}: {today} {ReminderTable.Format(nowMinute)} -> {plan.Count} bildirim " +
                      $"(açık={Enabled} izin={PermissionGranted} saat={ReminderTable.Format(Minutes)})");
            Raise();
        }

        /// <summary>Testler: durumu sıfırlar (servis statiktir).</summary>
        public static void ResetForTests()
        {
            Notifier = null;
            LastScheduledCount = 0;
            HasPlanned = false;
            LastPlannedDay = default(DailyDate);
            LastPlannedOffsetMinutes = 0;
        }

        private static void Raise()
        {
            if (Changed != null) Changed();
        }
    }
}
