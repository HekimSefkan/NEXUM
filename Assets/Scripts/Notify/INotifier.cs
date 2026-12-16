using System;
using Nexum.Daily;

namespace Nexum.Notify
{
    /// <summary>Sistem bildirim izninin durumu (Android 13+; altında hep Granted).</summary>
    public enum PermissionState
    {
        /// <summary>Hiç sorulmadı.</summary>
        Unknown = 0,

        Granted = 1,

        /// <summary>Reddedildi (ya da bildirimler uygulama için kapatılmış).</summary>
        Denied = 2
    }

    /// <summary>
    /// BİLDİRİM ARAYÜZÜ (Faz 3 / 3.5). Gerçek uygulama Unity'nin resmî paketidir
    /// (<c>AndroidNotifier</c>, yalnızca Android cihazda); testler sahte bir
    /// uygulama verir. Oyun kodu paketi DOĞRUDAN çağırmaz: kural (günde en fazla
    /// 1, kapalıyken 0, reddedilmişte 0 ...) <see cref="ReminderService"/>'te,
    /// ve ancak bu arayüz üzerinden ölçülebilir.
    ///
    /// <b>Yerel:</b> hiçbir uygulama ağa çıkmaz; bildirimler cihazda planlanır.
    /// </summary>
    public interface INotifier
    {
        /// <summary>Sistem izni gerekiyor mu? (Android 13+ = true; altında false.)</summary>
        bool PermissionRequired { get; }

        /// <summary>Sistemin bildirdiği güncel durum.</summary>
        PermissionState Permission { get; }

        /// <summary>
        /// Sistem iznini ister (diyalog açabilir). Sonuç <paramref name="done"/> ile
        /// döner; izin gerekmiyorsa hemen <see cref="PermissionState.Granted"/>.
        /// </summary>
        void RequestPermission(Action<PermissionState> done);

        /// <summary>Planlanmış TÜM bildirimleri iptal eder.</summary>
        void CancelAll();

        /// <summary>
        /// Bir bildirim planlar. <paramref name="day"/> yerel takvim günü,
        /// <paramref name="minuteOfDay"/> o günün yerel dakikası. Zamanlama
        /// HASSAS DEĞİLDİR (kesin alarm izni yok): sistem birkaç dakika kaydırabilir.
        /// </summary>
        void Schedule(int id, DailyDate day, int minuteOfDay, string title, string body);
    }
}
