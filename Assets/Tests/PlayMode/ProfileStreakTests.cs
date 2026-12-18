using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// Gün serisi: hub rozeti ve profildeki SON 30 GÜN takvimi (3.3).
///
///  1. <b>Bayrak açık</b> ve iki yüzey de görünür (<c>HubFeatures.Streak</c>).
///  2. <b>Aynı kayıt:</b> rozet, özet ve ızgara <c>DailyProgress</c>'ten okur;
///     ikinci bir seri kaydı yok.
///  3. <b>Boş durum:</b> hiç bulmaca çözülmediyse özet gizli, "seri henüz
///     başlamadı" görünür, 30 hücrenin hiçbiri çözülmüş renkte değil.
///  4. <b>Dolu durum:</b> çözülen günler başarı renginde, bugün altın;
///     son hücre HER ZAMAN bugündür.
/// </summary>
public class ProfileStreakTests : NexumTestBase
{
    private string yedek;
    private MonoBehaviour view;
    private MonoBehaviour hub;

    private static Nexum.Daily.DailyDate D(int y, int m, int d) { return new Nexum.Daily.DailyDate(y, m, d); }

    private static void UseClock(Nexum.Daily.DailyDate local)
    {
        long utc = (long)local.UnixDays * 86400L + 43200L;
        object saat = Activator.CreateInstance(Reflect.Type("FixedDailyClock"), local, utc);
        Reflect.SetField("DailyClock", "current", saat);
    }

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw("{\"saveVersion\":8,\"playerName\":\"Test Kimyager\",\"avatarIndex\":0}");
        SaveService.Data.xpBackfillDone = 1;
        SaveService.Data.starBackfillDone = 1;
        ProgressionService.MarkCelebrationShown();

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.6f);

        view = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .First(m => m != null && m.GetType().Name == "ProfileView");
        hub = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .First(m => m != null && m.GetType().Name == "MenuHub");

        // Profil paneli ana menüde kapalı açılır; abonelikler OnEnable'da. Gerçek açılış gibi aç.
        view.gameObject.SetActive(true);
        yield return null;
    }

    [TearDown]
    public void TearDown()
    {
        Reflect.SetField("DailyClock", "current", null);
        Reflect.Call("HubFeatures", "Varsayilana");
        Loc.SetLanguage(Loc.Language.Turkish);
        SaveService.ImportRaw(yedek);
    }

    private Image[] Days() { return (Image[])Reflect.Get(view, "streakDays"); }
    private TextMeshProUGUI Summary() { return Reflect.Get<TextMeshProUGUI>(view, "streakSummaryText"); }
    private GameObject Empty() { return Reflect.Get<GameObject>(view, "streakEmptyState"); }
    private GameObject Section() { return Reflect.Get<GameObject>(view, "streakSection"); }

    /// <summary>Palet rolü (NexumTheme oyun derlemesinde; yansımayla okunur).</summary>
    private Color Role(string ad)
    {
        object palette = Reflect.Get(Reflect.Get(view, "theme"), "palette");
        return (Color)Reflect.Get(palette, ad);
    }

    private static bool Same(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a) < 0.01f; }

    // ------------------------------------------------------------------ testler

    [UnityTest]
    public IEnumerator Bayrak_Acik_IkiYuzeyGorunur()
    {
        Assert.IsTrue((bool)Reflect.Prop("HubFeatures", "Streak"), "HubFeatures.Streak açık olmalı (3.3)");

        Reflect.Call(hub, "Apply");
        yield return null;
        Assert.IsTrue(Reflect.Get<GameObject>(hub, "streakBadge").activeSelf, "hub rozeti görünmeli");
        Assert.IsTrue(Section().activeSelf, "profil seri bölümü görünmeli");
        Assert.AreEqual(30, Days().Length, "otuz gün hücresi");
        Assert.IsTrue(Days().All(d => d != null), "hücre bağları dolu");
    }

    [UnityTest]
    public IEnumerator BosDurum_OzetGizli_BosMetinGorunur_HicbirHucreCozulmusDegil()
    {
        UseClock(D(2027, 3, 10));
        Reflect.Call(view, "Apply");
        yield return null;

        Assert.IsTrue(Empty().activeSelf, "boş durum görünmeli");
        Assert.IsFalse(Summary().gameObject.activeSelf, "özet gizli olmalı");

        Color success = Role("success");
        Color warning = Role("warning");
        foreach (Image d in Days())
        {
            Assert.IsFalse(Same(d.color, success), d.name + ": boş durumda çözülmüş renkte");
            Assert.IsFalse(Same(d.color, warning), d.name + ": boş durumda bugün-çözülmüş renkte");
        }

        // Boş durum metni dile göre değişir ve boş değildir
        TextMeshProUGUI emptyText = Empty().GetComponentInChildren<TextMeshProUGUI>(true)
                                    ?? Empty().GetComponent<TextMeshProUGUI>();
        Loc.SetLanguage(Loc.Language.English);
        yield return null;
        Assert.AreEqual(Loc.Get(CodeStrings.ProfileStreakEmpty), emptyText.text);
        Assert.AreEqual("No streak yet", emptyText.text);
    }

    [UnityTest]
    public IEnumerator DoluDurum_OzetVeIzgara_AyniKayittan()
    {
        Nexum.Daily.DailyDate bugun = D(2027, 3, 10);

        // 3 günlük seri (8, 9, 10 Mart) + arşivden 1 Mart
        for (int i = 2; i >= 0; i--)
        {
            UseClock(bugun.AddDays(-i));
            Reflect.Call("DailyProgress", "RecordSolved", bugun.AddDays(-i));
        }
        Reflect.Call("DailyProgress", "RecordSolved", D(2027, 3, 1));

        Reflect.Call(view, "Apply");
        yield return null;

        Assert.IsFalse(Empty().activeSelf, "veri varken boş durum gizli");
        Assert.IsTrue(Summary().gameObject.activeSelf, "özet görünmeli");
        Assert.AreEqual(Loc.Format(CodeStrings.ProfileStreakSummary, 3, 3), Summary().text);

        Image[] days = Days();
        Assert.IsTrue(Same(days[29].color, Role("warning")), "son hücre = bugün (çözülmüş: altın)");
        Assert.IsTrue(Same(days[28].color, Role("success")), "dün çözüldü");
        Assert.IsTrue(Same(days[27].color, Role("success")), "evvelsi gün çözüldü");
        Assert.IsFalse(Same(days[26].color, Role("success")), "7 Mart çözülmedi");

        // 1 Mart = bugün − 9 → hücre 29 − 9 = 20 (arşiv çözümü de takvimde)
        Assert.IsTrue(Same(days[20].color, Role("success")), "arşivden çözülen gün de görünür");
        Assert.IsFalse(Same(days[21].color, Role("success")));

        // Özet dille değişir
        Loc.SetLanguage(Loc.Language.English);
        yield return null;
        Assert.AreEqual("Current streak: 3, longest: 3", Summary().text);
    }

    [UnityTest]
    public IEnumerator BugunCozulmedi_SonHucreYariSaydamAltin()
    {
        Nexum.Daily.DailyDate bugun = D(2027, 3, 10);
        UseClock(bugun.AddDays(-1));
        Reflect.Call("DailyProgress", "RecordSolved", bugun.AddDays(-1));
        UseClock(bugun);

        Reflect.Call(view, "Apply");
        yield return null;

        Color son = Days()[29].color;
        Assert.AreEqual(Role("warning").r, son.r, 0.01f);
        Assert.Less(son.a, 1f, "çözülmemiş bugün yarı saydam");
        Assert.Greater(son.a, 0.3f, "ama okunur");
        Assert.IsTrue(Same(Days()[28].color, Role("success")), "dün çözülmüş");
    }

    [UnityTest]
    public IEnumerator HubRozeti_KayittakiSeriyiYazar()
    {
        Nexum.Daily.DailyDate bugun = D(2027, 3, 10);
        UseClock(bugun);
        Reflect.Call(hub, "Apply");
        yield return null;
        TextMeshProUGUI rozet = Reflect.Get<TextMeshProUGUI>(hub, "streakBadgeText");
        Assert.AreEqual(Loc.Format(CodeStrings.HubStreakBadge, 0), rozet.text, "seri yokken 0");

        Reflect.Call("DailyProgress", "RecordSolved", bugun);
        Reflect.Call(hub, "Apply");
        yield return null;
        Assert.AreEqual(Loc.Format(CodeStrings.HubStreakBadge, 1), rozet.text);
    }
}
