using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 3.6 — ORTAK TEST KURULUMU: her PlayMode testi, düzenleyicideki GERÇEK kayda dokunmadan, geçici ve
// TEMİZ bir kayıtla başlar.
//
// Neden: testler düzenleyicinin kalıcı kaydını (PlayerPrefs) paylaşıyordu. Kayıt oturumdan oturuma
// birikiyor (oturum sayısı, "gösterildi" bayrakları, rütbe kutlaması); 3.5'te ikinci oturumda açılan
// hatırlatma kartı geri tuşu testlerini düşürdü ve çare olarak her testin başına "kart gösterildi"
// önkoşulu yazıldı. Önkoşul sorunu değil belirtiyi gideriyordu — test, çalıştığı makinenin geçmişine
// bağlıydı. Şimdi her test aynı temiz kayıttan başlar, o önkoşullar GEREKSİZ ve kaldırıldı.
//
// Düzen:
//  * NexumTestBase: her fixture bu taban sınıftan türer; [UnitySetUp] her testten ÖNCE geçici temiz kayıt
//    yazar. (NUnit ITestAction + assembly/sınıf özniteliği denendi: Unity'nin PlayMode çalıştırıcısı onları
//    ÇAĞIRMIYOR — ölçüldü; bu yüzden taban sınıf.) Türetmeyi bir tarama testi zorunlu kılar
//    (TestSaveIsolationTests.HerFixture_OrtakTabandanTuruyor): yeni test sınıfı eklenirse kendiliğinden yakalanır.
//  * Gerçek kayıt ilk testte bir kez alınır, hem bellekte hem Library/ altındaki yedek dosyada tutulur;
//    koşu bitince (SetUpFixture) AYNEN geri yazılır. Koşu ortasında düzenleyici ölürse yedek dosya
//    "bekliyor" işaretli kalır ve bir sonraki koşu gerçek kaydı oradan kurtarır.
//  * Testlerin kendi SetUp'ları (ExportRaw/ImportRaw yedeği) çalışmaya devam eder: onlar artık temiz
//    geçici kaydı yedekler, gerçeği DEĞİL.

/// <summary>
/// Tüm PlayMode fixture'larının ortak tabanı: her testten önce, düzenleyicinin gerçek kaydına dokunmadan,
/// temiz geçici kayıt. Türetilmiş sınıfın kendi [UnitySetUp]/[SetUp]'ı bundan SONRA çalışır.
/// </summary>
public abstract class NexumTestBase
{
    [UnitySetUp]
    public IEnumerator NexumCleanSaveSetUp()
    {
        TestSaveIsolation.BeginTest();
        yield return null;
    }
}

/// <summary>Koşu bitince gerçek kaydı geri yazar ve bitişte tutarlılığı doğrular.</summary>
[SetUpFixture]
public class TestSaveIsolationFixture
{
    [OneTimeTearDown]
    public void RestoreRealSave()
    {
        string beklenen = TestSaveIsolation.RealSave;
        TestSaveIsolation.Restore();
        if (beklenen != null)
        {
            Assert.AreEqual(beklenen, SaveService.ExportRaw(),
                "Koşu bitti ama düzenleyicinin gerçek kaydı geri yazılmadı ya da değişti");
        }
    }
}

public static class TestSaveIsolation
{
    [Serializable]
    private class Backup
    {
        public bool pending;
        public bool hadSave;
        public string save;
    }

    private static string real;
    private static bool captured;

    /// <summary>İlk testten önce alınan GERÇEK kayıt (yoksa boş dize). Alınmadıysa null.</summary>
    public static string RealSave { get { return captured ? (real ?? "") : null; } }

    private static string BackupPath
    {
        get { return Path.Combine(Application.dataPath, "..", "Library", "NexumTestSaveBackup.json"); }
    }

    /// <summary>Her testten önce: gerçek kaydı (bir kez) al, yerine temiz geçici kayıt koy.</summary>
    public static void BeginTest()
    {
        Capture();
        SaveService.ImportRaw(null);
    }

    public static void Capture()
    {
        if (captured) return;

        // Önceki koşu ortasında ölmüşse gerçek kayıt yedek dosyada bekliyordur: onu esas al.
        Backup onceki = ReadBackup();
        if (onceki != null && onceki.pending)
        {
            real = onceki.hadSave ? onceki.save : "";
            Debug.LogWarning("NEXUM_TESTKAYDI: önceki koşu yarım kalmış; gerçek kayıt yedek dosyadan kurtarıldı");
        }
        else
        {
            real = SaveService.ExportRaw();
            WriteBackup(new Backup { pending = true, hadSave = !string.IsNullOrEmpty(real), save = real });
        }

        captured = true;
    }

    /// <summary>Gerçek kaydı AYNEN geri yazar ve yedeği "bitti" işaretler.</summary>
    public static void Restore()
    {
        if (!captured) return;

        SaveService.ImportRaw(string.IsNullOrEmpty(real) ? null : real);
        WriteBackup(new Backup { pending = false, hadSave = !string.IsNullOrEmpty(real), save = real });
        captured = false;
    }

    private static Backup ReadBackup()
    {
        try
        {
            string p = BackupPath;
            return File.Exists(p) ? JsonUtility.FromJson<Backup>(File.ReadAllText(p)) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void WriteBackup(Backup b)
    {
        try
        {
            File.WriteAllText(BackupPath, JsonUtility.ToJson(b));
        }
        catch (Exception e)
        {
            Debug.LogWarning("NEXUM_TESTKAYDI: yedek dosya yazılamadı: " + e.Message);
        }
    }
}
