using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

// 3.6: ortak test kurulumunun KENDİ ölçümü (bkz. TestSaveIsolation.cs).
public class TestSaveIsolationTests : NexumTestBase
{
    [Test]
    public void HerTest_TemizGeciciKayitlaBasliyor()
    {
        // BeginTest, bu testin SetUp'ından önce çalıştı: kayıt anahtarı yok, ilk erişimde varsayılan doğar.
        Assert.AreEqual("", SaveService.ExportRaw(), "test temiz kayıtla başlamadı");
        Assert.AreEqual("", SaveService.Data.playerName);
        Assert.AreEqual(0, SaveService.Data.sessionCount, "oturum sayısı önceki testlerden/gerçek kayıttan taşınmış");
        Assert.AreEqual(0, SaveService.Data.reminderPromptShown, "'gösterildi' bayrağı önceki testlerden taşınmış");
    }

    [Test]
    public void TestinYazdigi_BirSonrakiTesteSizmiyor_Bir()
    {
        SaveService.Data.playerName = "IZOLASYON_TESTI_A";
        SaveService.Data.sessionCount = 7;
        SaveService.SaveNow();
        Assert.AreNotEqual("", SaveService.ExportRaw());
    }

    [Test]
    public void TestinYazdigi_BirSonrakiTesteSizmiyor_Iki()
    {
        // Bir önceki testin yazdığı (isim, oturum sayısı) burada GÖRÜNMEMELİ — hangi sırayla koşarlarsa koşsunlar
        // bu testin başında kayıt temizdir.
        Assert.AreEqual("", SaveService.Data.playerName);
        Assert.AreEqual(0, SaveService.Data.sessionCount);
    }

    [Test]
    public void GercekKayit_TestinKirlettigiKayittan_AynenGeriGelir()
    {
        string gercek = TestSaveIsolation.RealSave;
        Assert.IsNotNull(gercek, "gerçek kayıt alınmadı (BeginTest çalışmadı)");

        // Testin kirlettiği kayıt: gerçekten FARKLI olmalı (yoksa ölçüm bir şey kanıtlamaz).
        SaveService.Data.playerName = "IZOLASYON_TESTI_KIRLI";
        SaveService.Data.sessionCount = 99;
        SaveService.SaveNow();
        string kirli = SaveService.ExportRaw();
        Assert.AreNotEqual(gercek, kirli, "kirli kayıt gerçekle aynı: ölçüm bir şey kanıtlamıyor");

        // Koşu sonu davranışı: gerçek kayıt BİREBİR geri gelir, kirli kayıttan iz kalmaz.
        TestSaveIsolation.Restore();
        Assert.AreEqual(gercek, SaveService.ExportRaw(), "gerçek kayıt birebir geri yazılmadı");
        StringAssert.DoesNotContain("IZOLASYON_TESTI_KIRLI", SaveService.ExportRaw());

        // Koşu sürüyor: sonraki testler için yeniden al ve temizle.
        TestSaveIsolation.BeginTest();
        Assert.AreEqual(gercek, TestSaveIsolation.RealSave, "yeniden alınan gerçek kayıt değişmiş");
    }

    // Taban sınıfı unutulan fixture'lar bu testte yakalanır (yeni test sınıfı eklenince kendiliğinden kapsanır).
    [Test]
    public void HerFixture_OrtakTabandanTuruyor()
    {
        var disarida = typeof(TestSaveIsolationTests).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && !t.IsNested)
            .Where(t => t.GetMethods().Any(m => m.GetCustomAttributes(typeof(NUnit.Framework.TestAttribute), true).Length > 0 ||
                                                m.GetCustomAttributes(typeof(UnityEngine.TestTools.UnityTestAttribute), true).Length > 0 ||
                                                m.GetCustomAttributes(typeof(NUnit.Framework.TestCaseAttribute), true).Length > 0))
            .Where(t => !typeof(NexumTestBase).IsAssignableFrom(t))
            .Select(t => t.Name).ToList();
        Assert.IsEmpty(disarida, "NexumTestBase'ten türemeyen test sınıfı (temiz geçici kayıt kurulmaz): " + string.Join(", ", disarida));
    }
}
