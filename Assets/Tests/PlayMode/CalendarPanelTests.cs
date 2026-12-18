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
/// Günlük bulmaca takvimi (3.3): gün DURUMLARI ve AY GEZİNMESİ.
///
/// Saat <c>FixedDailyClock</c> ile sabitlenir; gerçek saate hiçbir şey bağlı değil.
/// Bugün 3.1 epoch'undan (2027-01-01) ÖNCE olabilir, bu yüzden iki kol ölçülür:
/// epoch sonrası (geçmiş gezilir) ve epoch öncesi (yalnızca bugünün ayı).
///
/// Neyi koruyor:
///  1. <b>Beş durum ekranda ayrışıyor</b>: çözülmüş, kaçırılmış, bugün,
///     bugün çözülmüş, kilitli — sprite, halka, kilit simgesi VE sayı rengi.
///  2. <b>Ay gezinmesi sınırlı</b>: alt sınır epoch ayı, üst sınır bugünün ayı;
///     sınırda düğme pasif ve basmak ayı değiştirmez.
///  3. <b>Dokunma</b>: kilitli gün mesaj yazar, bulmacayı AÇMAZ; açık gün açar;
///     panel açmak sahne yüklemez.
///  4. <b>Çözülmüş gün kayıttan</b> gelir (ikinci kayıt yok).
/// </summary>
public class CalendarPanelTests : NexumTestBase
{
    private string yedek;
    private MonoBehaviour menu;
    private MonoBehaviour panel;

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
        ProgressionService.MarkCelebrationShown();

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.5f);

        menu = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .First(m => m != null && m.GetType().Name == "MainMenuManager");
        panel = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .First(m => m != null && m.GetType().Name == "CalendarPanel");
    }

    [TearDown]
    public void TearDown()
    {
        Reflect.SetField("DailyClock", "current", null);
        Loc.SetLanguage(Loc.Language.Turkish);
        SaveService.ImportRaw(yedek);
    }

    // ------------------------------------------------------------ yardımcılar

    private IEnumerator OpenAt(Nexum.Daily.DailyDate today)
    {
        UseClock(today);
        Reflect.Call(menu, "OpenCalendar");
        yield return new WaitForSeconds(0.8f);
        Assert.IsTrue((bool)Reflect.Get(menu, "IsCalendarOpen"), "takvim açılmadı");
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "panel açmak sahne yüklemez");
    }

    private Array Cells() { return (Array)Reflect.Get(panel, "cells"); }

    private T F<T>(object o, string alan) where T : class { return Reflect.Get<T>(o, alan); }

    /// <summary>Gösterilen aydaki gün hücresi (ay dışındakiler gizli).</summary>
    private object CellOf(int day)
    {
        foreach (object c in Cells())
        {
            Graphic face = F<Graphic>(c, "face");
            TextMeshProUGUI number = F<TextMeshProUGUI>(c, "number");
            if (face != null && face.enabled && number != null && number.enabled && number.text == day.ToString())
                return c;
        }
        Assert.Fail("hücre yok: gün " + day);
        return null;
    }

    private int VisibleDayCount()
    {
        return Cells().Cast<object>().Count(c => F<Graphic>(c, "face").enabled);
    }

    private Sprite Face(object cell) { return F<Image>(cell, "face").sprite; }
    private bool Ring(object cell) { return F<Graphic>(cell, "ring").enabled; }
    private bool Lock(object cell) { return F<Graphic>(cell, "lockIcon").enabled; }
    private Color NumberColor(object cell) { return F<TextMeshProUGUI>(cell, "number").color; }

    private Sprite Sp(string alan) { return F<Sprite>(panel, alan); }

    private int ViewMonth { get { return (int)Reflect.Get(panel, "ViewMonth"); } }
    private int ViewYear { get { return (int)Reflect.Get(panel, "ViewYear"); } }

    private bool Interactable(string alan) { return F<Button>(panel, alan).interactable; }

    private void Tap(int day)
    {
        CellOf(day);   // görünür mü
        foreach (object c in Cells())
        {
            TextMeshProUGUI n = F<TextMeshProUGUI>(c, "number");
            if (n != null && n.enabled && n.text == day.ToString() && F<Graphic>(c, "face").enabled)
            {
                F<Button>(c, "button").onClick.Invoke();
                return;
            }
        }
    }

    // ------------------------------------------------------------------ testler

    [UnityTest]
    public IEnumerator BesDurum_EkrandaAyrisiyor()
    {
        Nexum.Daily.DailyDate bugun = D(2027, 2, 10);
        UseClock(bugun);

        // kayıt: 5 Ocak (arşiv) çözüldü; 6 Ocak kaçırıldı; bugün henüz çözülmedi
        Reflect.Call("DailyProgress", "RecordSolved", D(2027, 1, 5));

        yield return OpenAt(bugun);
        Assert.AreEqual(2, ViewMonth);
        Assert.AreEqual(2027, ViewYear);

        // Şubat 2027: bugün = 10 (çözülmemiş), 11+ kilitli, 1..9 kaçırılmış
        object bugunHucre = CellOf(10);
        Assert.AreSame(Sp("openSprite"), Face(bugunHucre), "bugün: boş çerçeve");
        Assert.IsTrue(Ring(bugunHucre), "bugün: halka");
        Assert.IsFalse(Lock(bugunHucre));

        object kacirilan = CellOf(9);
        Assert.AreSame(Sp("openSprite"), Face(kacirilan), "kaçırılmış: boş çerçeve");
        Assert.IsFalse(Ring(kacirilan));
        Assert.IsFalse(Lock(kacirilan));

        object kilitli = CellOf(11);
        Assert.AreSame(Sp("lockedSprite"), Face(kilitli), "gelecek: kilit çerçevesi");
        Assert.IsTrue(Lock(kilitli), "gelecek: kilit simgesi");
        Assert.IsFalse(Ring(kilitli));

        // bugün ve kilitli sayı rengi farklı; kaçırılmış ≠ bugün
        Assert.AreNotEqual(NumberColor(kacirilan), NumberColor(bugunHucre), "bugünün sayısı ayrışmalı");
        Assert.AreNotEqual(NumberColor(kacirilan), NumberColor(kilitli), "kilitli sayı sönük olmalı");

        // Ocak 2027'ye git: 5 Ocak çözülmüş (onay), 6 Ocak kaçırılmış
        Reflect.Call(panel, "PreviousMonth");
        yield return null;
        Assert.AreEqual(1, ViewMonth);
        object cozulmus = CellOf(5);
        Assert.AreSame(Sp("doneSprite"), Face(cozulmus), "çözülmüş: onay çerçevesi");
        Assert.IsFalse(Ring(cozulmus));
        Assert.IsFalse(Lock(cozulmus));
        Assert.AreSame(Sp("openSprite"), Face(CellOf(6)), "çözülmemiş geçmiş gün boş");

        // Bugünü çöz: bugün hücresi çözülmüş + halka
        Reflect.Call(panel, "NextMonth");
        yield return null;
        Reflect.Call("DailyProgress", "RecordSolved", bugun);
        yield return null;
        object cozulmusBugun = CellOf(10);
        Assert.AreSame(Sp("doneSprite"), Face(cozulmusBugun), "bugün çözülünce onay");
        Assert.IsTrue(Ring(cozulmusBugun), "bugün çözülse de halka kalır");
    }

    [UnityTest]
    public IEnumerator CozulenGun_KayittanGelir_IkinciKayitYok()
    {
        Nexum.Daily.DailyDate bugun = D(2027, 3, 20);
        UseClock(bugun);
        Reflect.Call("DailyProgress", "RecordSolved", D(2027, 3, 3));
        Reflect.Call("DailyProgress", "RecordSolved", D(2027, 3, 4));

        yield return OpenAt(bugun);

        Assert.AreSame(Sp("doneSprite"), Face(CellOf(3)));
        Assert.AreSame(Sp("doneSprite"), Face(CellOf(4)));
        Assert.AreSame(Sp("openSprite"), Face(CellOf(5)));

        // Özet satırı kayıttaki sayıyı yazar
        Assert.AreEqual(Loc.Format(CodeStrings.CalendarSolvedCount, 2),
            F<TextMeshProUGUI>(panel, "solvedText").text);
    }

    [UnityTest]
    public IEnumerator AyGezinmesi_EpochVeBugunlukArasinda_SinirdaPasif()
    {
        Nexum.Daily.DailyDate bugun = D(2027, 3, 15);
        yield return OpenAt(bugun);

        Assert.AreEqual(3, ViewMonth);
        Assert.IsTrue(Interactable("prevButton"));
        Assert.IsFalse(Interactable("nextButton"), "bugünün ayı: ileri pasif");
        Assert.AreEqual(31, VisibleDayCount(), "Mart 31 gün");

        Reflect.Call(panel, "NextMonth");           // sınırda: değişmez
        yield return null;
        Assert.AreEqual(3, ViewMonth);

        Reflect.Call(panel, "PreviousMonth");
        yield return null;
        Assert.AreEqual(2, ViewMonth);
        Assert.AreEqual(28, VisibleDayCount(), "Şubat 2027 28 gün");
        Assert.IsTrue(Interactable("nextButton"));

        Reflect.Call(panel, "PreviousMonth");
        yield return null;
        Assert.AreEqual(1, ViewMonth);
        Assert.AreEqual(2027, ViewYear);
        Assert.AreEqual(31, VisibleDayCount());
        Assert.IsFalse(Interactable("prevButton"), "epoch ayı: geri pasif");

        Reflect.Call(panel, "PreviousMonth");       // epoch'un altına inilmez
        yield return null;
        Assert.AreEqual(1, ViewMonth);
        Assert.AreEqual(2027, ViewYear);

        // Ocak 2027'de epoch öncesi gün YOK (31 Aralık görünmez); ay yeniden açılınca bugüne dönülür
        Reflect.Call(menu, "GoBack");
        yield return new WaitForSeconds(0.8f);
        Reflect.Call(menu, "OpenCalendar");
        yield return new WaitForSeconds(0.8f);
        Assert.AreEqual(3, ViewMonth, "panel her açılışta bugünün ayına döner");
    }

    [UnityTest]
    public IEnumerator AyGezinmesi_YilSiniriniAsar()
    {
        Nexum.Daily.DailyDate bugun = D(2028, 2, 5);
        yield return OpenAt(bugun);

        Assert.AreEqual(2028, ViewYear);
        Assert.AreEqual(2, ViewMonth);
        Assert.AreEqual(29, VisibleDayCount(), "Şubat 2028 artık yıl: 29 gün");

        Reflect.Call(panel, "PreviousMonth");
        yield return null;
        Assert.AreEqual(2028, ViewYear);
        Assert.AreEqual(1, ViewMonth);
        Reflect.Call(panel, "PreviousMonth");
        yield return null;
        Assert.AreEqual(2027, ViewYear, "ocaktan geriye gidince önceki yıl");
        Assert.AreEqual(12, ViewMonth);
    }

    [UnityTest]
    public IEnumerator EpochOncesi_YalnizBugununAyi_GecmisKilitli_BugunAcik()
    {
        Nexum.Daily.DailyDate bugun = D(2026, 12, 15);
        yield return OpenAt(bugun);

        Assert.AreEqual(12, ViewMonth);
        Assert.AreEqual(2026, ViewYear);
        Assert.IsFalse(Interactable("prevButton"), "epoch öncesi: geri pasif");
        Assert.IsFalse(Interactable("nextButton"), "epoch öncesi: ileri pasif");

        object dun = CellOf(14);
        Assert.AreSame(Sp("lockedSprite"), Face(dun), "epoch öncesi geçmiş kilitli (3.2 davranışı)");
        Assert.IsTrue(Lock(dun));

        object bugunH = CellOf(15);
        Assert.IsTrue(Ring(bugunH));
        Assert.AreSame(Sp("openSprite"), Face(bugunH), "bugün açık");
        Assert.IsFalse(Lock(bugunH));
    }

    [UnityTest]
    public IEnumerator Dokunma_KilitliGunMesajYazar_BulmacayiAcmaz()
    {
        Nexum.Daily.DailyDate bugun = D(2027, 2, 10);
        yield return OpenAt(bugun);

        var puzzlePanel = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .First(m => m.GetType().Name == "PuzzlePanel");
        TextMeshProUGUI mesaj = F<TextMeshProUGUI>(panel, "messageText");
        Assert.IsTrue(string.IsNullOrEmpty(mesaj.text), "açılışta mesaj boş");

        Tap(20);   // gelecek
        yield return null;
        Assert.AreEqual(Loc.Get(CodeStrings.CalendarDayLocked), mesaj.text, "kilitli gün nedenini yazar");
        Assert.IsFalse(puzzlePanel.gameObject.activeSelf, "kilitli gün bulmaca açmaz");
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);

        // ay değişince mesaj temizlenir
        Reflect.Call(panel, "PreviousMonth");
        yield return null;
        Assert.IsTrue(string.IsNullOrEmpty(mesaj.text), "ay değişince mesaj silinir");
    }

    [UnityTest]
    public IEnumerator Dokunma_AcikGunBulmacayiAcar_PanelSahneYuklemez()
    {
        // ızgarasız türde bir gün bul (panel MainMenu'de açılır, sahne yüklenmez)
        Nexum.Daily.DailyDate g = default(Nexum.Daily.DailyDate);
        bool bulundu = false;
        for (int i = 0; i < 200 && !bulundu; i++)
        {
            Nexum.Daily.DailyDate aday = D(2027, 1, 1).AddDays(i);
            object tur = Reflect.Call<Nexum.Daily.DailyPuzzle>("DailyLauncher", "PuzzleFor", aday).Type;
            if (!Reflect.Call<bool>("PuzzleMode", "IsGridType", tur)) { g = aday; bulundu = true; }
        }
        Assert.IsTrue(bulundu, "ızgarasız gün bulunamadı");

        yield return OpenAt(g);

        var puzzlePanel = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .First(m => m.GetType().Name == "PuzzlePanel");
        Assert.IsFalse(puzzlePanel.gameObject.activeSelf);

        Tap(g.Day);
        yield return null;
        Assert.IsTrue(puzzlePanel.gameObject.activeSelf, "bugünün hücresi bulmacayı açmalı");
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "panel açmak sahne yüklemez");
        Reflect.Call(puzzlePanel, "Close");
    }

    [UnityTest]
    public IEnumerator AyAdi_DilleDegisir_YilYazilir()
    {
        Nexum.Daily.DailyDate bugun = D(2027, 3, 15);
        yield return OpenAt(bugun);

        TextMeshProUGUI ay = F<TextMeshProUGUI>(panel, "monthText");

        Loc.SetLanguage(Loc.Language.Turkish);
        yield return null;
        string tr = ay.text;
        StringAssert.Contains("2027", tr);

        Loc.SetLanguage(Loc.Language.English);
        yield return null;
        string en = ay.text;
        StringAssert.Contains("2027", en);
        Assert.AreNotEqual(tr, en, "ay adı dille değişmeli");
        StringAssert.Contains("March", en);
    }

    [UnityTest]
    public IEnumerator OzetSatirlari_SeriVeNumune_KayittanGelir()
    {
        Nexum.Daily.DailyDate bugun = D(2027, 3, 20);
        UseClock(bugun.AddDays(-2));
        Reflect.Call("DailyProgress", "RecordSolved", bugun.AddDays(-2));
        UseClock(bugun.AddDays(-1));
        Reflect.Call("DailyProgress", "RecordSolved", bugun.AddDays(-1));

        yield return OpenAt(bugun.AddDays(-1));

        Assert.AreEqual(Loc.Format(CodeStrings.DailyStreakDays, 2), F<TextMeshProUGUI>(panel, "streakText").text);
        Assert.AreEqual(Loc.Format(CodeStrings.CalendarLongest, 2), F<TextMeshProUGUI>(panel, "longestText").text);
        Assert.AreEqual(Loc.Get(CodeStrings.CalendarFreezeReady), F<TextMeshProUGUI>(panel, "freezeText").text,
            "Numune hakkı bu ay kullanılabilir");
    }
}
