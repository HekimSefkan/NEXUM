using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// VARSAYILAN OYUNCU ADI (Faz 2 / 2.3).
///
/// ================================================================
/// 1. KUSUR NEYDİ
/// ================================================================
/// Varsayılan ad "Baş Kimyager" idi — ve bu, rütbe merdiveninin 6.
/// basamağının ADI (<c>CodeStrings.Rank5</c>, 25 Kasım 2026'da onaylandı).
/// Adsız bir oyuncuda profil şeridi aynı metni ALT ALTA iki kez yazıyordu:
/// üstte "ad", altında "rütbe" (docs/device-shots/ana-menu_1080x1920.png).
/// Yeni varsayılan <b>"Gözlemci"</b>; kayıt ekranındaki "Gözlemci Kaydı
/// (İsimsiz Ağ)" metniyle de tutarlı.
///
/// ================================================================
/// 2. GÖÇ YOK — ve bu bir eksik DEĞİL, ölçülmüş bir sonuç
/// ================================================================
/// Brif "kayıtta adı 'Baş Kimyager' olarak duran ama kendisi yazmamış
/// oyuncular için göçte düzelt" diyordu. Böyle bir kayıt YOK:
/// <c>SaveData.playerName</c>'i yazan TEK yer
/// <c>RegistrationManager.SaveProfileAndLogin</c> ve oraya yalnızca
/// oyuncunun KUTUYA YAZDIĞI ad gidiyor (2–20 karakter, kırpılmış).
/// Varsayılan ad hiçbir zaman kayda yazılmaz; yalnızca <c>playerName</c>
/// BOŞKEN gösterilen bir ekran yedeğidir
/// (<c>ProfileManager.LoadProfileData</c>, <c>MenuHub.ApplyStatus</c>).
///
/// Sonuç: kaydında "Baş Kimyager" duran oyuncu onu KENDİ yazmıştır ve
/// CLAUDE.md'nin "kendi seçtiği adı asla değiştirme" kuralı gereği ona
/// dokunulmaz. Bu test iki yarıyı birlikte çivileyor:
///  - varsayılan ad hiçbir rütbe adıyla çakışmıyor (kusur kapandı),
///  - kayıtta duran ad — eski varsayılanla aynı olsa bile — yükleme,
///    onarım ve sürüm yükseltmesinden geçtikten sonra DEĞİŞMEMİŞ olur.
///
/// Üçüncü yarı yapısaldır: <c>playerName</c>'e yazan kaynak sayısı. Bir
/// gün başka bir yer varsayılanı kayda yazarsa yukarıdaki akıl yürütme
/// çöker, bu yüzden yazıcı sayısı ölçülüyor
/// (<see cref="VarsayilanAd_HicbirZaman_KaydaYazilmiyor"/>).
/// </summary>
public class ProfileNameTests : NexumTestBase
{
    private const string Tag = "NEXUM_PROFIL_AD";

    /// <summary>Düzeltmeden önceki varsayılan — çakışmanın kendisi.</summary>
    private const string EskiVarsayilan = "Baş Kimyager";

    private string yedek;

    [SetUp]
    public void TemizKayit()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    // ============================================================ kusur kapandı

    [Test]
    public void VarsayilanAd_HicbirRutbeAdiyla_Cakismiyor()
    {
        Loc.Language onceki = Loc.Current;
        List<string> cakisanlar = new List<string>();

        foreach (Loc.Language dil in new[] { Loc.Language.Turkish, Loc.Language.English })
        {
            Loc.SetLanguage(dil);

            string varsayilan = Loc.Get(CodeStrings.ProfileDefaultName);
            Assert.IsFalse(string.IsNullOrWhiteSpace(varsayilan),
                           $"[{dil}] varsayılan ad sözlükte yok");
            Assert.AreNotEqual(CodeStrings.ProfileDefaultName, varsayilan,
                               $"[{dil}] varsayılan ad çevrilmemiş (anahtar dönüyor)");

            foreach (ProgressionTable.Rank r in ProgressionTable.Ranks)
            {
                string rutbe = Loc.Get(r.nameKey);
                Debug.Log($"{Tag}: [{dil}] varsayılan \"{varsayilan}\" x rütbe \"{rutbe}\"");
                if (string.Equals(varsayilan.Trim(), rutbe.Trim(),
                                  System.StringComparison.OrdinalIgnoreCase))
                {
                    cakisanlar.Add($"[{dil}] {r.nameKey} = \"{rutbe}\"");
                }
            }
        }

        Loc.SetLanguage(onceki);
        Assert.IsEmpty(cakisanlar,
                       "varsayılan oyuncu adı bir rütbe adıyla aynı: " +
                       string.Join(" | ", cakisanlar));
    }

    /// <summary>
    /// NEGATİF KONTROLÜN KALICI HÂLİ: eski varsayılan artık kullanılmıyor.
    /// Sözlük "Baş Kimyager"e geri dönerse bu test düşer.
    /// </summary>
    [Test]
    public void EskiVarsayilan_ArtikKullanilmiyor()
    {
        Loc.Language onceki = Loc.Current;
        Loc.SetLanguage(Loc.Language.Turkish);
        string varsayilan = Loc.Get(CodeStrings.ProfileDefaultName);
        Loc.SetLanguage(onceki);

        Debug.Log($"{Tag}_VARSAYILAN: \"{varsayilan}\" (eski: \"{EskiVarsayilan}\")");
        Assert.AreNotEqual(EskiVarsayilan, varsayilan,
                           "varsayılan ad hâlâ 6. rütbenin adı");
    }

    // ============================================================ ad korunuyor

    /// <summary>
    /// Oyuncunun SEÇTİĞİ ad — eski varsayılanla birebir aynı olsa bile —
    /// yükleme / onarım / sürüm yükseltmesinden geçtikten sonra aynı kalır.
    /// Kayıt ESKİ SÜRÜMLE yazılır, böylece göç yolu gerçekten koşar.
    /// </summary>
    [Test]
    public void SecilmisAd_EskiVarsayilanla_AyniOlsaBile_Korunuyor()
    {
        foreach (string ad in new[] { EskiVarsayilan, "Gözlemci", "Marie", "Baş  Kimyager" })
        {
            SaveService.ImportRaw("{\"saveVersion\":1,\"playerName\":\"" + ad + "\"}");

            string sonra = SaveService.Data.playerName;
            Debug.Log($"{Tag}_GOC: \"{ad}\" -> \"{sonra}\" " +
                      $"(sürüm {SaveService.Data.saveVersion})");

            Assert.AreEqual(ad, sonra, $"kayıttaki ad değişti: \"{ad}\" -> \"{sonra}\"");
            Assert.IsTrue(SaveService.HasProfile, "ad dolu ama profil yok sayıldı");
        }
    }

    /// <summary>
    /// Varsayılan ad yalnızca BOŞ kayıtta görünür; kayda yazılmaz.
    /// </summary>
    [Test]
    public void VarsayilanAd_HicbirZaman_KaydaYazilmiyor()
    {
        SaveService.ImportRaw(null);

        Assert.IsFalse(SaveService.HasProfile, "boş kayıtta profil var sayıldı");
        Assert.AreEqual("", SaveService.Data.playerName,
                        "boş kayıtta playerName dolu geldi");

        // Kayıt okunduktan sonra da boş kalmalı: ekran yedeği diske sızmaz.
        SaveService.SaveNow();
        SaveService.Unload();
        Assert.AreEqual("", SaveService.Data.playerName,
                        "varsayılan ad kayda yazıldı");
    }

    /// <summary>
    /// "GÖÇ GEREKMİYOR" İDDİASININ DAYANAĞI, cümle olarak değil ölçüm olarak.
    ///
    /// İddia şu: kayıttaki ad her zaman oyuncunun yazdığı addır. Bu yalnızca
    /// <c>playerName</c>'e yazan kaynak sayısı BİR iken (kayıt ekranının
    /// giriş kutusu) doğru. Bir gün başka bir yer oraya yazarsa — özellikle
    /// varsayılanı yazarsa — "dokunma" kararı geçersiz olur ve 2.3'teki
    /// gerekçe sessizce yanlışa döner.
    ///
    /// Ölçüm KAYNAK TARAMASIYLA yapılıyor çünkü soru çalışma zamanı değil
    /// yapı sorusu: kaç yerde atama var? Kayıt katmanının kendisi
    /// (SaveService: onarım, göç, şema) hariç tutulur.
    /// </summary>
    [Test]
    public void PlayerName_TekBirYerden_Yaziliyor()
    {
#if UNITY_EDITOR
        string kok = System.IO.Path.Combine(
            System.IO.Directory.GetParent(UnityEngine.Application.dataPath).FullName,
            "Assets", "Scripts");

        List<string> yazicilar = new List<string>();

        foreach (string dosya in System.IO.Directory.GetFiles(kok, "*.cs",
                                     System.IO.SearchOption.AllDirectories))
        {
            // Kayıt katmanı kendi alanını yazar (Repair / MigrateFromLegacy):
            // soru "oyun kodu nereden yazıyor".
            if (System.IO.Path.GetFileName(dosya) == "SaveService.cs") continue;

            string[] satirlar = System.IO.File.ReadAllLines(dosya);
            for (int i = 0; i < satirlar.Length; i++)
            {
                string satir = satirlar[i];
                if (!satir.Contains(".playerName")) continue;
                if (!System.Text.RegularExpressions.Regex.IsMatch(
                        satir, @"\.playerName\s*(=[^=]|\+=)")) continue;

                yazicilar.Add($"{System.IO.Path.GetFileName(dosya)}:{i + 1} " +
                              satir.Trim());
            }
        }

        foreach (string y in yazicilar) Debug.Log($"{Tag}_YAZICI: {y}");
        Debug.Log($"{Tag}_YAZICI_SAYISI: {yazicilar.Count}");

        Assert.AreEqual(1, yazicilar.Count,
            "playerName'e yazan kaynak sayisi 1 degil; 'kayittaki ad oyuncunun " +
            "yazdigi addir' gerekcesi (ve goc yapmama karari) artik gecerli " +
            "olmayabilir: " + string.Join(" | ", yazicilar));

        Assert.IsTrue(yazicilar[0].StartsWith("RegistrationManager.cs"),
            "playerName'i yazan tek yer kayıt ekranı olmalı: " + yazicilar[0]);
#else
        Assert.Ignore("Kaynak taraması yalnızca Editor'de yapılır.");
#endif
    }
}
