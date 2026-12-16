using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Geri tuşu davranışını tuşa basmadan doğrular: BackButtonHandler.HandleBackPress()
// karar mantığının tamamını içerdiği için test onu çağırır.
public class BackButtonTests
{
    private const string Tag = "NEXUM_BACK_TEST";

    private MethodInfo handleBackPress;
    private MethodInfo resetExitWindow;
    private MonoBehaviour menu;

    private bool Back()
    {
        return (bool)handleBackPress.Invoke(null, null);
    }

    private void Call(MonoBehaviour target, string method)
    {
        MethodInfo m = target.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance);
        Assert.IsNotNull(m, method + " yok");
        m.Invoke(target, null);
    }

    /// <summary>Argümanlı çağrı (ör. TapLevel(0)).</summary>
    private void Call(MonoBehaviour target, string method, params object[] args)
    {
        System.Type[] tipler = args.Select(a => a.GetType()).ToArray();
        MethodInfo m = target.GetType().GetMethod(method,
            BindingFlags.Public | BindingFlags.Instance, null, tipler, null);
        Assert.IsNotNull(m, method + " yok");
        m.Invoke(target, args);
    }

    private object Prop(MonoBehaviour target, string name)
    {
        PropertyInfo p = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        Assert.IsNotNull(p, name + " yok");
        return p.GetValue(target);
    }

    private string savedName;
    private bool hadName;
    private string yedek;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();

        // Kayıt ekranı açıkken geri tuşu bilerek yutuluyor (kaydı iptal etmesin diye).
        // Bu testler "kayıtlı oyuncu" durumunu ölçtüğü için kaydı önceden kuruyoruz.
        hadName = SaveService.HasProfile;
        savedName = SaveService.Data.playerName;
        SaveService.Data.playerName = "Test Kimyager";
        SaveService.Data.avatarIndex = 0;

        // 2.1: BEKLEYEN BİR RÜTBE KUTLAMASI VARSA ana menüde panel açılır ve
        // geri tuşu ÖNCE onu kapatır (doğru davranış: RankUpPanel zincirin en
        // üstünde). Bu testler panel kapatmayı ölçüyor, kutlamayı değil;
        // önkoşul belirli yapılıyor. Kutlamanın kendi ölçümü
        // ProgressionWiringTests içinde.
        ProgressionService.MarkCelebrationShown();
        // 3.5: ikinci oturumda ana menü SAKİNKEN hatırlatma gerekçe kartı kendiliğinden açılır ve geri tuşu
        // ÖNCE onu kapatır (doğru davranış). Düzenleyicideki kalıcı kayıt oturum sayısını biriktirdiği için bu
        // testler kartın açılıp açılmamasına BAĞLI kalmamalı; önkoşul belirli yapılır. Kartın kendi ölçümü
        // ReminderTests içinde.
        SaveService.Data.reminderPromptShown = 1;

        System.Type type = System.AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => a.GetTypes())
            .FirstOrDefault(t => t.FullName == "Nexum.Core.BackButtonHandler");
        Assert.IsNotNull(type, "BackButtonHandler tipi yok");

        handleBackPress = type.GetMethod("HandleBackPress", BindingFlags.Public | BindingFlags.Static);
        resetExitWindow = type.GetMethod("ResetExitWindow", BindingFlags.Public | BindingFlags.Static);
        Assert.IsNotNull(handleBackPress, "HandleBackPress yok");

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(1f);

        menu = Object.FindObjectsOfType<MonoBehaviour>().FirstOrDefault(m => m.GetType().Name == "MainMenuManager");
        Assert.IsNotNull(menu, "MainMenuManager yok");
        resetExitWindow.Invoke(null, null);
    }

    [TearDown]
    public void TearDown()
    {
        // Kaydın TAMAMI geri yüklenir: SetUp kutlama bayrağını da yazıyor.
        if (!string.IsNullOrEmpty(yedek))
        {
            SaveService.ImportRaw(yedek);
            return;
        }

        SaveService.Data.playerName = hadName ? savedName : "";
        SaveService.SaveNow();
    }

    [UnityTest]
    public IEnumerator AcikPanelGeriTusuylaKapanir()
    {
        Call(menu, "OpenSettingsPanel");
        yield return new WaitForSeconds(1f);
        Assert.IsFalse((bool)Prop(menu, "IsAtMainMenuRoot"), "Ayarlar paneli açılmadı");

        bool quit = Back();
        yield return new WaitForSeconds(1f);

        Debug.Log($"{Tag}: ayarlar acik -> geri -> kokte={Prop(menu, "IsAtMainMenuRoot")} cikis={quit}");
        Assert.IsFalse(quit, "Panel kapanırken çıkış istenmemeli");
        Assert.IsTrue((bool)Prop(menu, "IsAtMainMenuRoot"), "Geri tuşu paneli kapatmadı");
    }

    /// <summary>
    /// 2.4: VİTRİNDEN GERİ, PROFİLE DÖNER — ana menüye değil. Vitrine
    /// profilden giriliyor; kökü göstermek oyuncuyu geldiği yerden
    /// koparırdı. Panel zincirine eklenmeyen her yeni panel bu testte
    /// düşer (vitrin açıkken geri tuşu "çıkmak için tekrar bas"a düşerdi).
    /// </summary>
    [UnityTest]
    public IEnumerator VitrindenGeri_ProfileDoner()
    {
        Call(menu, "OpenProfile");
        yield return new WaitForSeconds(1f);

        Call(menu, "OpenMyLab");
        yield return new WaitForSeconds(1f);
        Assert.IsTrue((bool)Prop(menu, "IsMyLabOpen"), "vitrin açılmadı");

        bool quit = Back();
        yield return new WaitForSeconds(1f);

        object aktif = menu.GetType()
            .GetField("currentPanel", BindingFlags.NonPublic | BindingFlags.Instance)
            ?.GetValue(menu);
        object profil = menu.GetType()
            .GetField("profilePanel", BindingFlags.Public | BindingFlags.Instance)
            ?.GetValue(menu);

        Debug.Log($"{Tag}: vitrin acik -> geri -> panel={(aktif as GameObject)?.name} cikis={quit}");

        Assert.IsFalse(quit, "panel kapanırken çıkış istenmemeli");
        Assert.IsFalse((bool)Prop(menu, "IsMyLabOpen"), "geri tuşu vitrini kapatmadı");
        Assert.IsFalse((bool)Prop(menu, "IsAtMainMenuRoot"),
            "geri tuşu vitrinden ana menü köküne attı (profile dönmeliydi)");
        Assert.AreSame(profil, aktif, "vitrinden geri profili açmadı");
    }

    /// <summary>
    /// 2.5: ÖNİZLEME KARTINDAN GERİ, HARİTADA KALIR. Kart haritanın
    /// ÜSTÜNDE açılıyor ve bir panel değil (sahne de yüklemiyor), yani
    /// MainMenuManager'ın panel zincirinde yok; zincire eklenmezse geri
    /// tuşu kartı atlayıp haritayı kapatırdı — oyuncu kapattığını
    /// sandığı şeyden fazlasını kaybederdi.
    /// </summary>
    [UnityTest]
    public IEnumerator OnizlemeKartindanGeri_HaritadaKalir()
    {
        Call(menu, "OpenLevelSelection");
        yield return new WaitForSeconds(1f);

        MonoBehaviour harita = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "LevelMapPanel");
        Assert.IsNotNull(harita, "LevelMapPanel yok");

        Call(harita, "TapLevel", 0);
        yield return null;
        Assert.IsTrue((bool)Prop(harita, "IsPreviewOpen"), "önizleme kartı açılmadı");

        bool quit = Back();
        yield return new WaitForSeconds(1f);

        Debug.Log($"{Tag}: onizleme acik -> geri -> kart={Prop(harita, "IsPreviewOpen")} " +
                  $"kokte={Prop(menu, "IsAtMainMenuRoot")} cikis={quit}");

        Assert.IsFalse(quit, "kart kapanırken çıkış istenmemeli");
        Assert.IsFalse((bool)Prop(harita, "IsPreviewOpen"), "geri tuşu kartı kapatmadı");
        Assert.IsFalse((bool)Prop(menu, "IsAtMainMenuRoot"),
            "geri tuşu kartla birlikte haritayı da kapattı");

        // İkinci basış haritayı kapatır (zincir doğru sırada).
        quit = Back();
        yield return new WaitForSeconds(1f);
        Assert.IsFalse(quit, "harita kapanırken çıkış istenmemeli");
        Assert.IsTrue((bool)Prop(menu, "IsAtMainMenuRoot"), "ikinci geri haritayı kapatmadı");
    }

    [UnityTest]
    public IEnumerator GecisSirasindaGeriTusuYokSayilir()
    {
        Call(menu, "OpenEncyclopedia");
        yield return null;   // tween başladı, bitmedi

        Assert.IsTrue((bool)Prop(menu, "IsSwitching"), "IsSwitching bayrağı kalkmadı");
        bool quit = Back();
        Debug.Log($"{Tag}: gecis sirasinda geri -> cikis={quit} (yok sayilmali)");
        Assert.IsFalse(quit, "Geçiş sırasında çıkış istenmemeli");

        yield return new WaitForSeconds(1.2f);
        Assert.IsFalse((bool)Prop(menu, "IsSwitching"), "Geçiş bitince bayrak sıfırlanmalı");

        Call(menu, "BackToMainMenu");
        yield return new WaitForSeconds(1f);
    }

    // HB: boş isimle giriş denendiğinde uyarı isim alanına yazılır, e-posta alanı temiz kalır
    [UnityTest]
    public IEnumerator BosIsimUyarisiKendiAlaninaYazilir()
    {
        MonoBehaviour reg = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m.GetType().Name == "RegistrationManager");
        Assert.IsNotNull(reg, "RegistrationManager yok");

        object nameWarn = reg.GetType().GetField("nameWarningText", BindingFlags.Public | BindingFlags.Instance)
            ?.GetValue(reg);
        object emailWarn = reg.GetType().GetField("emailWarningText", BindingFlags.Public | BindingFlags.Instance)
            ?.GetValue(reg);
        Assert.IsNotNull(nameWarn, "nameWarningText sahnede bağlı değil");
        Assert.IsNotNull(emailWarn, "emailWarningText sahnede bağlı değil");

        // İsim kutusunu boşalt ve girişi dene
        object nameField = reg.GetType().GetField("nameInputField", BindingFlags.Public | BindingFlags.Instance)
            .GetValue(reg);
        nameField.GetType().GetProperty("text").SetValue(nameField, "   ");

        PropertyInfo textProp = nameWarn.GetType().GetProperty("text");
        textProp.SetValue(nameWarn, "");
        textProp.SetValue(emailWarn, "");

        reg.GetType().GetMethod("SaveProfileAndLogin", BindingFlags.Public | BindingFlags.Instance)
            .Invoke(reg, null);
        yield return null;

        string nameText = (string)textProp.GetValue(nameWarn);
        string emailText = (string)textProp.GetValue(emailWarn);
        Debug.Log($"{Tag}: bos isim -> nameWarningText=\"{nameText}\" emailWarningText=\"{emailText}\"");

        Assert.IsNotEmpty(nameText, "İsim uyarısı kendi alanına yazılmadı");
        Assert.IsEmpty(emailText, "E-posta alanı isim hatasıyla kirlenmemeli");
    }

    /// <summary>
    /// 2.6: DONANIM ONAY KARTINDAN GERİ, KARTI KAPATIR VE HİÇBİR ŞEY HARCAMAZ.
    /// Kart Laboratuvarım'ın İÇİNDE açılan bir modal; zincire eklenmezse geri
    /// tuşu kartı atlayıp vitrini (ve profili) kapatırdı.
    /// </summary>
    [UnityTest]
    public IEnumerator DonanimOnayKartindanGeri_KartiKapatirHarcamaz()
    {
        SaveService.Data.researchPoints = 500;

        Call(menu, "OpenProfile");
        yield return new WaitForSeconds(1f);
        Call(menu, "OpenMyLab");
        yield return new WaitForSeconds(1f);
        Assert.IsTrue((bool)Prop(menu, "IsMyLabOpen"), "vitrin açılmadı");

        MonoBehaviour donanim = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "LabEquipmentSection");
        Assert.IsNotNull(donanim, "LabEquipmentSection yok");

        donanim.GetType().GetMethod("RequestPurchase").Invoke(donanim, new object[] { 0 });
        Assert.IsTrue((bool)Prop(donanim, "IsConfirmOpen"), "onay kartı açılmadı");

        bool quit = Back();
        yield return null;

        Assert.IsFalse(quit);
        Assert.IsFalse((bool)Prop(donanim, "IsConfirmOpen"), "geri tuşu kartı kapatmadı");
        Assert.IsTrue((bool)Prop(menu, "IsMyLabOpen"), "kart açıkken geri vitrini de kapattı");
        Assert.AreEqual(500, SaveService.Data.researchPoints, "geri tuşu puan harcadı");
        Assert.AreEqual(0, SaveService.Data.upgradeTiers.Count == 0 ? 0 : SaveService.Data.upgradeTiers[0],
                        "geri tuşu yükseltme verdi");
    }

    [UnityTest]
    public IEnumerator KokteCiftBasisCikisIster()
    {
        Assert.IsTrue((bool)Prop(menu, "IsAtMainMenuRoot"), "Test ana menü kökünde başlamalı");
        resetExitWindow.Invoke(null, null);

        bool first = Back();
        bool second = Back();

        Debug.Log($"{Tag}: kokte ilk basis cikis={first}, ikinci basis cikis={second}");
        Assert.IsFalse(first, "İlk basış uygulamayı kapatmamalı");
        Assert.IsTrue(second, "İkinci basış çıkış istemeli");

        yield return null;
    }
}
