using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ANDROID MANİFEST İZİN KAPISI (Faz 3 / 3.5).
///
/// Uygulama ağa çıkmaz ve yalnızca üç izin ister; bu kapı o listeyi ZORLAR:
/// manifest izinleri bir BEYAZ LİSTEyle karşılaştırılır, listede olmayan her
/// izin <b>FAIL</b> verir (<c>NexumValidation.Run</c> içinde).
///
/// Neden iki katman:
///  1. <b>Kaynak taraması</b> (her validator koşusunda, build gerekmez): proje
///     manifesti (<c>Assets/Plugins/Android/AndroidManifest.xml</c>), <c>Assets</c> ve
///     paket önbelleğindeki .aar / .androidlib / AndroidManifest.xml dosyaları,
///     bildirim paketinin ayarlarından TÜRETİLEN izinler (paket izinleri kodla
///     ekliyor, statik dosyada görünmezler) ve <c>forceInternetPermission</c>.
///  2. <b>Gerçek paket</b> (<c>NexumBuild</c>): üretilen APK'nın birleşmiş manifestinden
///     <c>aapt2 dump permissions</c> okunur ve aynı listeyle karşılaştırılır. Kaynak
///     taraması "bilinen kaynakları" görür; bir bağımlılığın dolaylı eklediği izni yalnızca
///     birleşmiş manifest yakalar.
///
/// Yeni bir izin gerçekten gerekiyorsa tek yer <see cref="Allowed"/> — bilerek,
/// gerekçesiyle (CLAUDE.md "Gizlilik ve veri") ve gizlilik politikası güncellenerek.
/// </summary>
public static class NexumManifestGate
{
    public const string Tag = "NEXUM_MANIFEST";

    /// <summary>Beyaz liste. Başka hiçbir izin kabul edilmez.</summary>
    public static readonly string[] Allowed =
    {
        "android.permission.VIBRATE",                    // geri tuşu çıkış ipucu titreşimi
        "android.permission.POST_NOTIFICATIONS",         // günlük hatırlatma (Android 13+ çalışma zamanı izni)
        "android.permission.RECEIVE_BOOT_COMPLETED",     // yeniden başlatmada hatırlatmayı yeniden planlama
    };

    /// <summary>
    /// androidx'in her uygulamaya eklediği, uygulamanın KENDİ paket adına bağlı iç izin
    /// (<c>&lt;paket&gt;.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION</c>): dışarıya bir yetki
    /// açmaz, yalnızca uygulamanın kendi alıcılarını korur.
    /// </summary>
    private const string OwnInternalSuffix = ".DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION";

    private static readonly Regex UsesPermission = new Regex(
        "<uses-permission(?:-sdk-\\d+)?\\s[^>]*?android:name\\s*=\\s*\"([^\"]+)\"", RegexOptions.Singleline);

    public static bool IsAllowed(string permission, string applicationId)
    {
        if (Array.IndexOf(Allowed, permission) >= 0) return true;
        return !string.IsNullOrEmpty(applicationId) && permission == applicationId + OwnInternalSuffix;
    }

    /// <summary>İzin adlarını bir manifest metninden çıkarır.</summary>
    public static List<string> ParsePermissions(string manifestXml)
    {
        List<string> list = new List<string>();
        if (string.IsNullOrEmpty(manifestXml)) return list;
        foreach (Match m in UsesPermission.Matches(manifestXml)) list.Add(m.Groups[1].Value);
        return list;
    }

    /// <summary>
    /// Kaynak taraması: (izin, kaynak) çiftleri. Kaynak, raporda neyin izin eklediğini gösterir.
    /// </summary>
    public static List<KeyValuePair<string, string>> CollectSources()
    {
        List<KeyValuePair<string, string>> all = new List<KeyValuePair<string, string>>();
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        // 1) proje manifesti ve Assets altındaki her AndroidManifest.xml / .aar
        ScanFolder(Path.Combine(root, "Assets"), root, all);

        // 2) kurulu paketler (önbellek) — yalnızca manifest.json'daki paketler zaten orada
        ScanFolder(Path.Combine(root, "Library", "PackageCache"), root, all);
        ScanFolder(Path.Combine(root, "Packages"), root, all);

        // 3) bildirim paketinin ayarlarından türeyen izinler (kodla eklenirler)
        AddNotificationDerived(all);

        // 4) Unity'nin açıkça eklediği
        if (PlayerSettings.Android.forceInternetPermission)
            all.Add(new KeyValuePair<string, string>("android.permission.INTERNET",
                "PlayerSettings.Android.forceInternetPermission"));

        return all;
    }

    private static void ScanFolder(string folder, string root, List<KeyValuePair<string, string>> all)
    {
        if (!Directory.Exists(folder)) return;

        foreach (string file in Directory.GetFiles(folder, "AndroidManifest.xml", SearchOption.AllDirectories))
        {
            string kaynak = Rel(file, root);
            // paket kaynağındaki test/örnek manifestleri uygulamaya girmez
            if (kaynak.Replace('\\', '/').Contains("/Tests/") || kaynak.Replace('\\', '/').Contains("/Samples")) continue;
            foreach (string p in ParsePermissions(File.ReadAllText(file)))
                all.Add(new KeyValuePair<string, string>(p, kaynak));
        }

        foreach (string aar in Directory.GetFiles(folder, "*.aar", SearchOption.AllDirectories))
        {
            try
            {
                using (ZipArchive zip = ZipFile.OpenRead(aar))
                {
                    ZipArchiveEntry e = zip.GetEntry("AndroidManifest.xml");
                    if (e == null) continue;
                    using (StreamReader r = new StreamReader(e.Open()))
                    {
                        foreach (string p in ParsePermissions(r.ReadToEnd()))
                            all.Add(new KeyValuePair<string, string>(p, Rel(aar, root)));
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"{Tag}: {aar} okunamadı: {ex.Message}");
            }
        }
    }

    private static void AddNotificationDerived(List<KeyValuePair<string, string>> all)
    {
        const string src = "com.unity.mobile.notifications (ayarlardan türetilen)";
        all.Add(new KeyValuePair<string, string>("android.permission.POST_NOTIFICATIONS", src));

        if (Unity.Notifications.NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart)
            all.Add(new KeyValuePair<string, string>("android.permission.RECEIVE_BOOT_COMPLETED", src));

        Unity.Notifications.AndroidExactSchedulingOption exact =
            Unity.Notifications.NotificationSettings.AndroidSettings.ExactSchedulingOption;
        if ((exact & Unity.Notifications.AndroidExactSchedulingOption.AddScheduleExactPermission) != 0)
            all.Add(new KeyValuePair<string, string>("android.permission.SCHEDULE_EXACT_ALARM", src));
        if ((exact & Unity.Notifications.AndroidExactSchedulingOption.AddUseExactAlarmPermission) != 0)
            all.Add(new KeyValuePair<string, string>("android.permission.USE_EXACT_ALARM", src));
        if ((exact & Unity.Notifications.AndroidExactSchedulingOption.AddRequestIgnoreBatteryOptimizationsPermission) != 0)
            all.Add(new KeyValuePair<string, string>("android.permission.REQUEST_IGNORE_BATTERY_OPTIMIZATIONS", src));
        if ((exact & Unity.Notifications.AndroidExactSchedulingOption.ExactWhenAvailable) != 0)
            all.Add(new KeyValuePair<string, string>("(kesin zamanlama açık)", src));
    }

    /// <summary>NexumValidation.Run: listede olmayan her izin FAIL.</summary>
    public static void Denetle(List<string> problems, List<string> dokum)
    {
        string appId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
        List<KeyValuePair<string, string>> kaynaklar = CollectSources();

        HashSet<string> gorulen = new HashSet<string>();
        foreach (KeyValuePair<string, string> kv in kaynaklar)
        {
            if (gorulen.Add(kv.Key + "|" + kv.Value))
                dokum.Add($"izin {kv.Key} <- {kv.Value}");

            if (!IsAllowed(kv.Key, appId))
                problems.Add($"Manifest izni beyaz listede değil: {kv.Key} <- {kv.Value}");
        }

        dokum.Add($"beyaz liste: {string.Join(", ", Allowed)}");
    }

    /// <summary>Üretilen APK/AAB için: aapt2 çıktısındaki izin adları beyaz listeyle karşılaştırılır.</summary>
    public static void DenetleOutput(string permissionDump, string applicationId, List<string> problems)
    {
        foreach (string p in ParseAapt2Permissions(permissionDump))
        {
            if (!IsAllowed(p, applicationId)) problems.Add($"Birleşmiş manifestte beyaz listede olmayan izin: {p}");
        }
    }

    /// <summary><c>aapt2 dump permissions</c> satırları: "uses-permission: name='android.permission.X'".</summary>
    public static List<string> ParseAapt2Permissions(string dump)
    {
        List<string> list = new List<string>();
        if (string.IsNullOrEmpty(dump)) return list;
        foreach (Match m in Regex.Matches(dump, "uses-permission(?:-sdk-\\d+)?: name='([^']+)'")) list.Add(m.Groups[1].Value);
        return list;
    }

    /// <summary>
    /// Üretilmiş bir APK'nın <c>aapt2 dump permissions</c> çıktısı (AYNEN döner) ve beyaz liste
    /// denetimi (<paramref name="problems"/>'e yazılır). AAB'yi aapt2 okumaz; imzalı AAB'den APK
    /// çıkarılarak ya da APK build'iyle denetlenir.
    /// </summary>
    public static string DumpPermissions(string apkPath, List<string> problems)
    {
        string aapt2 = FindAapt2();
        if (aapt2 == null)
        {
            problems.Add("aapt2 bulunamadı; birleşmiş manifest denetlenemedi");
            return string.Empty;
        }

        System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(aapt2,
            "dump permissions \"" + Path.GetFullPath(apkPath) + "\"")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        string dump;
        using (System.Diagnostics.Process proc = System.Diagnostics.Process.Start(psi))
        {
            dump = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit();
        }

        DenetleOutput(dump, PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android), problems);
        return dump;
    }

    private static string FindAapt2()
    {
        string root = Path.Combine(EditorApplication.applicationContentsPath,
            "PlaybackEngines/AndroidPlayer/SDK/build-tools");
        if (!Directory.Exists(root)) return null;
        foreach (string dir in Directory.GetDirectories(root).OrderByDescending(d => d))
        {
            string exe = Path.Combine(dir, "aapt2.exe");
            if (File.Exists(exe)) return exe;
        }
        return null;
    }

    private static string Rel(string path, string root)
    {
        string full = Path.GetFullPath(path);
        return full.StartsWith(root) ? full.Substring(root.Length).TrimStart('\\', '/').Replace('\\', '/') : full;
    }

    // ---------------------------------------------------------------- menü / batch

    /// <summary>İmzalı yayın APK'sını Editor'de seçip denetler (yayın listesi 1.6'daki adım).</summary>
    [MenuItem("NEXUM/APK Manifest İzinlerini Denetle")]
    public static void CheckApkFromMenu()
    {
        string apk = EditorUtility.OpenFilePanel("Denetlenecek APK", "Builds", "apk");
        if (string.IsNullOrEmpty(apk)) return;

        List<string> problems = new List<string>();
        string dump = DumpPermissions(apk, problems);
        foreach (string s in dump.Split('\n')) if (s.Trim().Length > 0) Debug.Log($"{Tag}_APK: {s.TrimEnd()}");
        foreach (string p in problems) Debug.LogError($"{Tag}_FAIL: {p}");
        Debug.Log($"{Tag}: APK {(problems.Count == 0 ? "OK" : "FAIL")} ({problems.Count} sorun)");
    }

    [MenuItem("NEXUM/Manifest İzinlerini Denetle")]
    public static void RunFromMenu()
    {
        List<string> problems = new List<string>();
        List<string> dokum = new List<string>();
        Denetle(problems, dokum);
        foreach (string s in dokum) Debug.Log($"{Tag}_SATIR: {s}");
        foreach (string p in problems) Debug.LogError($"{Tag}_FAIL: {p}");
        Debug.Log($"{Tag}: {(problems.Count == 0 ? "OK" : "FAIL")} ({problems.Count} sorun)");
    }
}
