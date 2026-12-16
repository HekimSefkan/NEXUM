using System;
using System.Collections;
using Nexum.Daily;
using Nexum.Notify;
using UnityEngine;

/// <summary>
/// HATIRLATMA YAŞAM DÖNGÜSÜ (Faz 3 / 3.5) — sahneye eklenmez; kalıcı gizli
/// obje olarak kurulur (<c>BackButtonHandler</c> ile aynı desen).
///
///  - Açılışta (süreç başına BİR kez): bildirimciyi seçer, oturum sayacını
///    artırır, önümüzdeki 7 günü yeniden planlar.
///  - Uygulama öne gelince, bulmaca çözülünce (<c>DailyProgress.Changed</c>) ve
///    gün/dilim değişince yeniden planlar.
///  - "Şimdi"yi YALNIZCA <see cref="DailyClock"/>'tan okur (gün: yerel gün,
///    dakika: UTC saniyesi + cihaz dilimi ofseti), yani sahte saatle sürülebilir.
/// </summary>
public static class ReminderBootstrap
{
    private const float CheckIntervalSeconds = 20f;

    private static Host host;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (host != null) return;

        GameObject go = new GameObject("ReminderLifecycle") { hideFlags = HideFlags.HideAndDontSave };
        host = go.AddComponent<Host>();
        UnityEngine.Object.DontDestroyOnLoad(go);

        ReminderService.Notifier = MakeNotifier(host);
        ReminderService.BeginSession();
        Replan();
    }

    private static INotifier MakeNotifier(Host h)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return new AndroidNotifier(h.StartCoroutine);
#else
        return new LogNotifier();
#endif
    }

    /// <summary>Cihaz dilimi ofseti (dakika). Yolculukta yerel saat kayınca değişir.</summary>
    public static int UtcOffsetMinutes()
    {
        return (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;
    }

    /// <summary>Saat kapısındaki UTC saniyesi + dilim ofseti = yerel günün dakikası.</summary>
    public static int NowMinuteOfDay()
    {
        long local = DailyClock.UtcSeconds + UtcOffsetMinutes() * 60L;
        long inDay = ((local % 86400L) + 86400L) % 86400L;
        return (int)(inDay / 60L);
    }

    /// <summary>Şimdiki saat kapısıyla yeniden planlar (ayar/çözüm/öne gelme).</summary>
    public static void Replan()
    {
        ReminderService.Replan(DailyClock.LocalToday, NowMinuteOfDay(), UtcOffsetMinutes());
    }

    /// <summary>Ayar ekranları için: kapısı açık olan tek yol.</summary>
    public static void SetEnabled(bool on, Action<bool> done = null)
    {
        ReminderService.SetEnabled(on, DailyClock.LocalToday, NowMinuteOfDay(), done);
    }

    public static void StepMinutes(int direction)
    {
        ReminderService.StepMinutes(direction, DailyClock.LocalToday, NowMinuteOfDay());
    }

    public static void AcceptPrompt(Action<bool> done = null)
    {
        ReminderService.AcceptPrompt(DailyClock.LocalToday, NowMinuteOfDay(), done);
    }

    private sealed class Host : MonoBehaviour
    {
        private float nextCheck;

        private void OnEnable() { DailyProgress.Changed += OnDailyChanged; }

        private void OnDisable() { DailyProgress.Changed -= OnDailyChanged; }

        private void OnDailyChanged() { Replan(); }

        private void OnApplicationFocus(bool focus)
        {
            if (focus) Replan();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckIntervalSeconds;

            // Gün ya da dilim değiştiyse (gece yarısı, saat ayarı, yolculuk) yeniden planla.
            if (ReminderService.NeedsReplan(DailyClock.LocalToday, UtcOffsetMinutes())) Replan();
        }
    }
}
