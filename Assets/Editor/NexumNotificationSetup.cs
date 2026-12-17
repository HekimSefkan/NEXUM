using System.IO;
using Unity.Notifications;
using UnityEditor;
using UnityEngine;

/// <summary>
/// BİLDİRİM PAKETİ AYARLARI (Faz 3 / 3.5) — idempotent, batch'te çalışır.
///
/// <c>com.unity.mobile.notifications</c> ayarları <c>ProjectSettings/NotificationsSettings.asset</c>
/// içinde durur ve elle düzenlenmez; paketin KENDİ API'siyle yazılır:
///  - küçük bildirim ikonu: <c>nexum_notify_small</c> (beyaz, tek renk erlen siluet;
///    <c>Tools/generate_notification_icon.py</c> üretir),
///  - yeniden başlatmada yeniden planlama: AÇIK (<c>RECEIVE_BOOT_COMPLETED</c> bunun için),
///  - kesin zamanlama: KAPALI (SCHEDULE_EXACT_ALARM / USE_EXACT_ALARM YOK — bildirimler
///    hassas olmayan zamanlamayla gelir, bir hatırlatma için dakikası dakikasına gerekmez),
///  - özel etkinlik: kapalı.
///
/// Menüden: NEXUM → Bildirim Ayarlarını Uygula
/// Batch:   -executeMethod NexumNotificationSetup.Run
/// </summary>
public static class NexumNotificationSetup
{
    private const string Tag = "NEXUM_NOTIFSETUP";
    public const string IconId = "nexum_notify_small";
    public const string IconPath = "Assets/Art/Icons/Notification/nexum_notify_small.png";

    [MenuItem("NEXUM/Bildirim Ayarlarını Uygula")]
    public static void RunFromMenu() { Run(); }

    public static void Run()
    {
        int degisen = 0;

        // 1) ikon doku ayarı: okunabilir (paket ister), sıkıştırmasız, mipmap yok, kare 96
        if (!File.Exists(IconPath))
        {
            Debug.LogError($"{Tag}: ikon yok -> {IconPath} (python Tools/generate_notification_icon.py)");
            return;
        }

        TextureImporter imp = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (imp != null)
        {
            bool dirty = false;
            if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
            if (!imp.isReadable) { imp.isReadable = true; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed)
            {
                imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true;
            }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (dirty) { imp.SaveAndReimport(); degisen++; }
        }

        // 2) paket ayarları
        if (!NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart)
        {
            NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true; degisen++;
        }
        if (NotificationSettings.AndroidSettings.ExactSchedulingOption != 0)
        {
            NotificationSettings.AndroidSettings.ExactSchedulingOption = 0; degisen++;
        }
        if (NotificationSettings.AndroidSettings.UseCustomActivity)
        {
            NotificationSettings.AndroidSettings.UseCustomActivity = false; degisen++;
        }

        // 3) küçük ikon kaydı (yalnızca yoksa)
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (!IconRegistered())
        {
            NotificationSettings.AndroidSettings.AddDrawableResource(IconId, icon, NotificationIconType.Small);
            degisen++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"{Tag}: {(degisen == 0 ? "değişen yok (idempotent)" : degisen + " ayar yazıldı")}; " +
                  $"ikon={IconId} yeniden-planlama={NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart} " +
                  $"kesin-zamanlama={NotificationSettings.AndroidSettings.ExactSchedulingOption}");
    }

    private static bool IconRegistered()
    {
        // Ayar dosyası ProjectSettings/NotificationsSettings.asset: kimliği metinden ara
        // (AddDrawableResource ikinci kez çağrılırsa kopya kayıt oluşur).
        const string path = "ProjectSettings/NotificationsSettings.asset";
        if (!File.Exists(path)) return false;
        return File.ReadAllText(path).Contains(IconId);
    }
}
