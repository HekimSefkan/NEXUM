using System;
using System.Collections;
using Nexum.Daily;
using Nexum.Notify;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

/// <summary>
/// GERÇEK BİLDİRİMCİ (Faz 3 / 3.5): Unity'nin resmî <c>com.unity.mobile.notifications</c>
/// paketi. <b>Yalnızca Android cihazda</b> paketi çağırır; editörde ve başka
/// platformlarda <see cref="LogNotifier"/> kullanılır (hiçbir şey planlanmaz,
/// yalnızca loglanır). Kuralların hiçbiri burada değildir — <c>ReminderService</c>.
///
/// <b>Yerel:</b> bildirimler cihazın alarm sisteminde planlanır; ağ çağrısı yok.
/// <b>Hassas olmayan zamanlama:</b> kesin alarm izni (SCHEDULE_EXACT_ALARM /
/// USE_EXACT_ALARM) YOK; sistem bildirimi birkaç dakika kaydırabilir.
/// </summary>
public sealed class AndroidNotifier : INotifier
{
    public const string SmallIconId = "nexum_notify_small";

    private const int ApiPostNotifications = 33;

    private readonly Func<IEnumerator, Coroutine> runner;
    private readonly bool permissionRequired;

#if UNITY_ANDROID && !UNITY_EDITOR
    public AndroidNotifier(Func<IEnumerator, Coroutine> coroutineRunner)
    {
        runner = coroutineRunner;
        permissionRequired = SdkInt() >= ApiPostNotifications;

        AndroidNotificationCenter.Initialize();
        AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
        {
            Id = ReminderTable.ChannelId,
            Name = Loc.Get(CodeStrings.ReminderChannelName),
            Description = Loc.Get(CodeStrings.ReminderChannelDesc),
            Importance = Importance.Default,
        });
    }

    private static int SdkInt()
    {
        using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
        {
            return version.GetStatic<int>("SDK_INT");
        }
    }

    private static PermissionState Map(PermissionStatus status)
    {
        switch (status)
        {
            case PermissionStatus.Allowed: return PermissionState.Granted;
            case PermissionStatus.NotRequested:
            case PermissionStatus.RequestPending: return PermissionState.Unknown;
            default: return PermissionState.Denied;
        }
    }

    public bool PermissionRequired { get { return permissionRequired; } }

    public PermissionState Permission { get { return Map(AndroidNotificationCenter.UserPermissionToPost); } }

    public void RequestPermission(Action<PermissionState> done)
    {
        if (!permissionRequired) { if (done != null) done(PermissionState.Granted); return; }
        runner(Request(done));
    }

    private static IEnumerator Request(Action<PermissionState> done)
    {
        PermissionRequest request = new PermissionRequest();
        while (request.Status == PermissionStatus.RequestPending) yield return null;
        if (done != null) done(Map(request.Status));
    }

    public void CancelAll()
    {
        AndroidNotificationCenter.CancelAllScheduledNotifications();
    }

    public void Schedule(int id, DailyDate day, int minuteOfDay, string title, string body)
    {
        AndroidNotification n = new AndroidNotification
        {
            Title = title,
            Text = body,
            SmallIcon = SmallIconId,
            FireTime = new DateTime(day.Year, day.Month, day.Day, minuteOfDay / 60, minuteOfDay % 60, 0,
                                    DateTimeKind.Local),
            ShouldAutoCancel = true,
        };
        AndroidNotificationCenter.SendNotificationWithExplicitID(n, ReminderTable.ChannelId, id);
    }
#else
    // Android dışında bu sınıf KURULMAZ (ReminderBootstrap LogNotifier seçer);
    // arayüz derlensin diye boş gövdeler.
    public AndroidNotifier(Func<IEnumerator, Coroutine> coroutineRunner)
    {
        runner = coroutineRunner;
        permissionRequired = false;
    }

    public bool PermissionRequired { get { return permissionRequired; } }
    public PermissionState Permission { get { return PermissionState.Granted; } }
    public void RequestPermission(Action<PermissionState> done) { if (done != null) done(PermissionState.Granted); }
    public void CancelAll() { }
    public void Schedule(int id, DailyDate day, int minuteOfDay, string title, string body) { }
#endif
}

/// <summary>
/// Editör ve masaüstü bildirimcisi: hiçbir şey planlamaz, yalnızca loglar.
/// İzin gerekmez (hep verilmiş sayılır) — geliştirici panelinden akış denenebilir.
/// </summary>
public sealed class LogNotifier : INotifier
{
    public bool PermissionRequired { get { return false; } }
    public PermissionState Permission { get { return PermissionState.Granted; } }

    public void RequestPermission(Action<PermissionState> done)
    {
        if (done != null) done(PermissionState.Granted);
    }

    public void CancelAll()
    {
        Debug.Log("NEXUM_REMINDER_LOG: tüm bildirimler iptal");
    }

    public void Schedule(int id, DailyDate day, int minuteOfDay, string title, string body)
    {
        Debug.Log($"NEXUM_REMINDER_LOG: #{id} {day} {ReminderTable.Format(minuteOfDay)} | {title} | {body}");
    }
}
