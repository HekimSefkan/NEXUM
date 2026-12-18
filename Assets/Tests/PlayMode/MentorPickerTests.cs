using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// MENTOR SEÇİCİ (Faz 2 / 2.3).
///
/// Mentor kayıt ekranında bir kez seçiliyordu ve ömür boyu
/// değiştirilemiyordu. 2.3 bunu değiştirilebilir yaptı; ölçülenler:
///
///  1. <b>VERİ TEK KAYNAK.</b> Seçicinin yuva sayısı ve portreleri
///     <c>RegistrationManager</c> tablosundan geliyor. Kopyalanmış bir
///     mentor listesi olsaydı tabloya mentor eklendiğinde seçici eskide
///     kalırdı — ve bu SESSİZ olurdu.
///  2. <b>SEÇİM KAYDA YAZILIYOR ve her yer tazeleniyor:</b> kimlik
///     kartının mentor satırı, profilin mentor bölümü, ana menü avatarı.
///  3. <b>Panel kapalı başlıyor</b> ve geri tuşu önce onu kapatıyor
///     (iç içe panel zinciri).
/// </summary>
public class MentorPickerTests : NexumTestBase
{
    private const string Tag = "NEXUM_MENTOR_SECICI_TEST";

    private string yedek;
    private MonoBehaviour picker;
    private MonoBehaviour view;
    private MonoBehaviour menu;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();

        // GERİ TUŞU ZİNCİRİNİN ÜSTÜNÜ BOŞALT. Bu sınıf ana menünün İÇ
        // İÇE PANEL sırasını ölçüyor; zincirde ondan ÖNCE gelen iki
        // ekran var ve ikisinin önceliği de doğru:
        //
        //  - Rütbe kutlaması: kayıtta kutlanmamış rütbe varsa MainMenu
        //    açılırken RankUpPanel en üste geliyor ve geri basışını o
        //    yutuyor (HandleRankUp). 2.3'te ÖLÇÜLDÜ: tanı log'u
        //    "RankUpPanel IsOpen=True" derken seçici kapanmıyordu.
        //  - Kayıt ekranı: profilsiz kayıtta MainMenu, RegistrationPanel
        //    açık başlıyor (RegistrationManager.Start) ve HandleRegistration
        //    basışı yutuyor. Bu makinede kayıt doluydu, yani ölçülmedi;
        //    temiz kayıtla koşulduğunda düşmesin diye kapatılıyor.
        if (!SaveService.HasProfile) SaveService.Data.playerName = "Olcum";
        SaveService.Data.rankCelebrated = ProgressionTable.Ranks.Length - 1;

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.6f);

        picker = Bul("MentorPicker");
        view = Bul("ProfileView");
        menu = Bul("MainMenuManager");

        Assert.IsNotNull(picker, "MentorPicker yok (ProfileBuilder koşturuldu mu?)");
        Assert.IsNotNull(view, "ProfileView yok");
        Assert.IsNotNull(menu, "MainMenuManager yok");
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    [Test]
    public void Panel_KapaliBasliyor()
    {
        GameObject panel = (GameObject)Reflect.Get(picker, "panel");
        Assert.IsNotNull(panel, "panel bağlı değil");
        Assert.IsFalse(panel.activeSelf, "mentor seçici açık başlıyor");
    }

    /// <summary>
    /// Yuva sayısı kayıt ekranının tablosuyla aynı; portreler de oradan.
    /// </summary>
    [UnityTest]
    public IEnumerator Yuvalar_KayitEkraninTablosundanGeliyor()
    {
        object kaynak = Reflect.Get(picker, "source");
        Assert.IsNotNull(kaynak, "mentor kaynağı bağlı değil");

        System.Array portreler = (System.Array)Reflect.Get(kaynak, "avatarSprites");
        System.Array yuvalar = (System.Array)Reflect.Get(picker, "slots");

        Assert.AreEqual(portreler.Length, yuvalar.Length,
            "yuva sayısı mentor tablosuyla tutmuyor");

        Reflect.Call(picker, "Open");
        yield return null;

        for (int i = 0; i < yuvalar.Length; i++)
        {
            object slot = yuvalar.GetValue(i);
            Image portre = (Image)Reflect.Get(slot, "portrait");
            Sprite beklenen = (Sprite)portreler.GetValue(i);

            Assert.AreEqual(beklenen, portre.sprite,
                $"{i}. yuvanın portresi tablodakiyle aynı değil");
        }

        Debug.Log($"{Tag}: {yuvalar.Length} mentor yuvası, portreler tablodan");

        Reflect.Call(picker, "Close");
        yield return null;
    }

    /// <summary>
    /// Seçim kayda yazılıyor, onay halkası taşınıyor ve profil
    /// tazeleniyor. Ad hiçbir yere KOPYALANMIYOR: üç gösterim de aynı
    /// tablodan okuyor.
    /// </summary>
    [UnityTest]
    public IEnumerator Secim_KaydaYaziliyorVeProfilTazeleniyor()
    {
        object kaynak = Reflect.Get(picker, "source");
        System.Array tablo = (System.Array)Reflect.Get(kaynak, "mentors");
        Assert.Greater(tablo.Length, 1, "ölçüm için en az iki mentor gerekli");

        SaveService.Data.avatarIndex = 0;
        Reflect.Call(menu, "OpenProfile");
        yield return new WaitForSeconds(0.9f);

        Reflect.Call(picker, "Open");
        yield return null;

        int hedef = tablo.Length - 1;
        Reflect.Call(picker, "Sec", hedef);
        yield return null;

        string beklenenAd = Reflect.Get(tablo.GetValue(hedef), "mentorName") as string;

        TMP_Text bolumAdi = (TMP_Text)Reflect.Get(view, "mentorNameText");
        TMP_Text kartSatiri = (TMP_Text)Reflect.Get(view, "cardMentorText");
        Image bolumPortre = (Image)Reflect.Get(view, "mentorPortrait");

        Debug.Log($"{Tag}_SECIM: kayıt={SaveService.Data.avatarIndex} " +
                  $"bölüm=\"{bolumAdi.text}\" kart=\"{kartSatiri.text}\"");

        Assert.AreEqual(hedef, SaveService.Data.avatarIndex, "seçim kayda yazılmadı");
        Assert.AreEqual(beklenenAd, bolumAdi.text, "mentor bölümü tazelenmedi");
        StringAssert.Contains(beklenenAd, kartSatiri.text, "kimlik kartı satırı tazelenmedi");
        Assert.IsNotNull(bolumPortre.sprite, "mentor portresi boş");

        GameObject panel = (GameObject)Reflect.Get(picker, "panel");
        Assert.IsFalse(panel.activeSelf, "seçimden sonra panel kapanmadı");

        // Onay halkası yeni mentorda, eskisinde değil.
        System.Array yuvalar = (System.Array)Reflect.Get(picker, "slots");
        GameObject eski = (GameObject)Reflect.Get(yuvalar.GetValue(0), "highlight");
        GameObject yeni = (GameObject)Reflect.Get(yuvalar.GetValue(hedef), "highlight");

        Assert.IsFalse(eski.activeSelf, "eski mentorda onay halkası kaldı");
        Assert.IsTrue(yeni.activeSelf, "yeni mentorda onay halkası yok");
    }

    /// <summary>
    /// Tablo dışı bir indeks SESSİZCE geçmiyor: kayıt bozulmuyor ve hata
    /// loglanıyor. (Yuva sayısı tabloyla tutmazsa fark edilsin.)
    /// </summary>
    [UnityTest]
    public IEnumerator TabloDisiIndeks_KaydiBozmuyor()
    {
        SaveService.Data.avatarIndex = 2;

        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("tabloda olmayan"));
        Reflect.Call(picker, "Sec", 99);
        yield return null;

        Assert.AreEqual(2, SaveService.Data.avatarIndex, "geçersiz seçim kaydı değiştirdi");
    }

    /// <summary>
    /// Geri tuşu önce seçiciyi kapatıyor: iç içe panelde en üstteki
    /// kapanır (CLAUDE.md geri tuşu zinciri).
    /// </summary>
    [UnityTest]
    public IEnumerator GeriTusu_OnceSeciciyiKapatiyor()
    {
        Reflect.Call(menu, "OpenProfile");
        yield return new WaitForSeconds(0.9f);

        Reflect.Call(picker, "Open");
        yield return null;

        GameObject panel = (GameObject)Reflect.Get(picker, "panel");
        Assert.IsTrue(panel.activeSelf, "seçici açılmadı");

        object handled = Reflect.Call("Nexum.Core.BackButtonHandler", "HandleBackPress");
        yield return null;

        Debug.Log($"{Tag}_GERI: panel açık mı = {panel.activeSelf}, sonuç = {handled}");

        Assert.IsFalse(panel.activeSelf, "geri tuşu seçiciyi kapatmadı");
        Assert.IsTrue(LayoutCheck.Find("SafeAreaRoot/ProfilePanel").gameObject.activeSelf,
            "geri tuşu profili de kapattı: zincir sırası yanlış");
    }

    private static MonoBehaviour Bul(string tip)
    {
        return Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == tip);
    }
}
