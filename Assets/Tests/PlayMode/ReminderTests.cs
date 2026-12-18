using System;
using System.Collections.Generic;
using System.Linq;
using Nexum.Daily;
using Nexum.Notify;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// GÜNLÜK HATIRLATMA (Faz 3 / 3.5) — sahte bildirimci ve sahte saatle.
///
/// Ölçülen kurallar (görev metni):
///  - günde EN FAZLA 1 bildirim (her yeniden planlamada, her saatte),
///  - bugünün bulmacası çözülünce bugünün bildirimi İPTAL,
///  - kapalıyken 0,
///  - reddedilmiş izinde 0 ve izin KENDİLİĞİNDEN yeniden sorulmaz,
///  - ilk oturumda gerekçe kartı yok, ikincide var,
///  - saat/gün/dilim değişince yeniden planlama,
///  - kayıt göçü 9 → 10 ve saat sınırlarının iki yerde aynı olması,
///  - metin spoiler içermez, alev emojisi yok (tr + en).
///
/// Gerçek takvime ya da gerçek bildirim sistemine bağlı test yok.
/// </summary>
public class ReminderTests : NexumTestBase
{
    private const string Tag = "NEXUM_REMINDER_TEST";

    // ---------------------------------------------------------------- sahte bildirimci

    private sealed class Fake : INotifier
    {
        public struct Item { public int Id; public DailyDate Day; public int Minute; public string Title; public string Body; }

        public bool Required = true;
        public PermissionState State = PermissionState.Unknown;
        public PermissionState NextResponse = PermissionState.Granted;
        public int RequestCount;
        public int CancelCount;
        public readonly List<Item> Active = new List<Item>();

        public bool PermissionRequired { get { return Required; } }
        public PermissionState Permission { get { return State; } }

        public void RequestPermission(Action<PermissionState> done)
        {
            RequestCount++;
            State = NextResponse;
            if (done != null) done(NextResponse);
        }

        public void CancelAll() { CancelCount++; Active.Clear(); }

        public void Schedule(int id, DailyDate day, int minuteOfDay, string title, string body)
        {
            Active.Add(new Item { Id = id, Day = day, Minute = minuteOfDay, Title = title, Body = body });
        }

        public int CountOn(DailyDate day) { return Active.Count(a => a.Day.UnixDays == day.UnixDays); }
    }

    private string yedek;
    private Fake fake;
    private INotifier eskiBildirimci;

    [SetUp]
    public void Hazirla()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw("{\"saveVersion\":10}");
        eskiBildirimci = ReminderService.Notifier;
        fake = new Fake();
        ReminderService.Notifier = fake;
        Loc.SetLanguage(Loc.Language.Turkish);
    }

    [TearDown]
    public void Temizle()
    {
        ReminderService.Notifier = eskiBildirimci;
        Reflect.SetField("DailyClock", "current", null);
        SaveService.ImportRaw(yedek);
    }

    private static DailyDate D(int y, int m, int d) { return new DailyDate(y, m, d); }

    private static SaveData S { get { return SaveService.Data; } }

    private static void Ac(int dakika = 1200)
    {
        S.reminderEnabled = 1;
        S.reminderMinutes = dakika;
    }

    private static void Cozuldu(DailyDate gun)
    {
        if (!S.dailySolvedDays.Contains(gun.ToString())) S.dailySolvedDays.Add(gun.ToString());
    }

    // ---------------------------------------------------------------- günde en fazla 1

    [Test]
    public void GundeEnFazlaBir_HerSaatteVeHerYenidenPlanlamada()
    {
        fake.State = PermissionState.Granted;
        Ac(1200);
        DailyDate bugun = D(2027, 3, 10);

        int en = 0;
        for (int dk = 0; dk < 24 * 60; dk += 37)
        {
            // bugün çözülmüş / çözülmemiş iki durumda da; her çağrı birikmeden temiz kurulur
            for (int cozulmus = 0; cozulmus < 2; cozulmus++)
            {
                S.dailySolvedDays.Clear();
                if (cozulmus == 1) Cozuldu(bugun);
                ReminderService.Replan(bugun, dk);
                ReminderService.Replan(bugun, dk);   // iki kez üst üste: bildirim ikilenmez

                Assert.LessOrEqual(fake.Active.Count, ReminderTable.HorizonDays, "ufuk aşıldı");
                for (int g = 0; g < ReminderTable.HorizonDays + 2; g++)
                {
                    Assert.LessOrEqual(fake.CountOn(bugun.AddDays(g)), 1, $"{bugun.AddDays(g)} gününde birden çok bildirim (dk {dk})");
                }
                foreach (Fake.Item i in fake.Active)
                {
                    Assert.GreaterOrEqual(i.Day.UnixDays, bugun.UnixDays);
                    Assert.Less(i.Day.UnixDays, bugun.UnixDays + ReminderTable.HorizonDays, "7 günden ileri");
                }
                en = Math.Max(en, fake.Active.Count);
            }
        }
        Assert.AreEqual(ReminderTable.HorizonDays, en, "bugün dahil 7 gün planlanmalıydı");
        Debug.Log($"{Tag}_GUNDE1: en çok {en} bildirim, hiçbir günde ikisi yok");
    }

    [Test]
    public void Bugun_SaatGectiyseYok_GecmediyseVar()
    {
        fake.State = PermissionState.Granted;
        Ac(1200);   // 20:00
        DailyDate bugun = D(2027, 3, 10);

        ReminderService.Replan(bugun, 19 * 60);
        Assert.AreEqual(1, fake.CountOn(bugun), "saat gelmedi: bugün planlı");

        ReminderService.Replan(bugun, 20 * 60);
        Assert.AreEqual(0, fake.CountOn(bugun), "saat geldi: bugün planlanmaz (geçmişe bildirim konmaz)");
        Assert.AreEqual(1, fake.CountOn(bugun.AddDays(1)));
    }

    // ---------------------------------------------------------------- çözünce iptal

    [Test]
    public void CozunceBugunununBildirimiIptal_Servis()
    {
        fake.State = PermissionState.Granted;
        Ac(1200);
        DailyDate bugun = D(2027, 3, 10);

        ReminderService.Replan(bugun, 8 * 60);
        Assert.AreEqual(1, fake.CountOn(bugun), "çözmeden önce bugün planlıydı");

        Cozuldu(bugun);
        ReminderService.Replan(bugun, 8 * 60);
        Assert.AreEqual(0, fake.CountOn(bugun), "çözünce bugünün bildirimi iptal olmalı");
        Assert.AreEqual(1, fake.CountOn(bugun.AddDays(1)), "yarın yine planlı");
    }

    [Test]
    public void CozunceBugunununBildirimiIptal_GercekCozumYolu()
    {
        // Gerçek çözüm yolu (DailyRewards.Solved → DailyProgress.Changed → yaşam döngüsü
        // yeniden planlar). Kablo kopuksa servis testi yeşil kalırdı, bu düşer.
        DailyDate bugun = D(2027, 3, 10);
        int ofset = ReminderBootstrap_OfsetDakika();

        // Yerel saat 00:30: hatırlatma saati kesin gelmemiş, bugün planlı olmalı
        long utc = (long)bugun.UnixDays * 86400L - ofset * 60L + 30 * 60L;
        object saat = Activator.CreateInstance(Reflect.Type("FixedDailyClock"), bugun, utc);
        Reflect.SetField("DailyClock", "current", saat);

        fake.State = PermissionState.Granted;
        Ac(1200);
        Reflect.Call("ReminderBootstrap", "Replan");
        Assert.AreEqual(1, fake.CountOn(bugun), "çözmeden önce bugün planlı olmalı (saat 00:30)");

        Reflect.Call("DailyRewards", "Solved", bugun.ToString());

        Assert.AreEqual(0, fake.CountOn(bugun), "bulmaca çözülünce bugünün bildirimi iptal edilmedi");
        Assert.AreEqual(1, fake.CountOn(bugun.AddDays(1)), "yarının bildirimi durmalı");
    }

    private static int ReminderBootstrap_OfsetDakika()
    {
        return Reflect.Call<int>("ReminderBootstrap", "UtcOffsetMinutes");
    }

    // ---------------------------------------------------------------- kapalıyken 0

    [Test]
    public void Kapaliyken_HicBildirimPlanlanmaz()
    {
        fake.State = PermissionState.Granted;
        S.reminderEnabled = 0;
        DailyDate bugun = D(2027, 3, 10);

        for (int dk = 0; dk < 24 * 60; dk += 90) ReminderService.Replan(bugun, dk);
        Assert.AreEqual(0, fake.Active.Count, "kapalıyken bildirim var");

        // Açıkken planlı, kapatınca hepsi iptal
        Ac(1200);
        ReminderService.Replan(bugun, 60);
        Assert.Greater(fake.Active.Count, 0);
        ReminderService.SetEnabled(false, bugun, 60);
        Assert.AreEqual(0, fake.Active.Count, "kapatınca planlı bildirimler silinmedi");
        Assert.AreEqual(0, S.reminderEnabled);
    }

    // ---------------------------------------------------------------- izin

    [Test]
    public void ReddedilmisIzin_HicBildirimYok_VeYenidenSoruYok()
    {
        fake.State = PermissionState.Denied;
        S.notifPermission = 2;
        Ac(1200);   // kayıtta açık ama sistem izni yok
        DailyDate bugun = D(2027, 3, 10);

        for (int i = 0; i < 4; i++) ReminderService.BeginSession();
        for (int dk = 0; dk < 24 * 60; dk += 120) ReminderService.Replan(bugun, dk);

        Assert.AreEqual(0, fake.Active.Count, "reddedilmiş izinde bildirim planlandı");
        Assert.IsFalse(ReminderService.ShouldShowPrompt(), "reddedilmişte gerekçe kartı yeniden çıktı");
        Assert.AreEqual(0, fake.RequestCount, "izin KENDİLİĞİNDEN yeniden soruldu");
    }

    [Test]
    public void Reddedilmis_YalnizcaAyarlardanAcilinca_TekrarIstenir()
    {
        fake.State = PermissionState.Denied;
        S.notifPermission = 2;
        DailyDate bugun = D(2027, 3, 10);
        Assert.AreEqual(0, fake.RequestCount);

        // oyuncu Ayarlar'da anahtarı açıyor: yeniden istenir; bu kez veriyor
        fake.NextResponse = PermissionState.Granted;
        bool sonuc = false;
        ReminderService.SetEnabled(true, bugun, 60, ok => sonuc = ok);

        Assert.AreEqual(1, fake.RequestCount, "Ayarlar'dan açınca izin istenmeliydi");
        Assert.IsTrue(sonuc);
        Assert.AreEqual(1, S.reminderEnabled);
        Assert.Greater(fake.Active.Count, 0, "izin verilince plan kurulmalı");
    }

    [Test]
    public void IzinReddedilirse_AnahtarKapaliKalir_VeBildirimYok()
    {
        fake.NextResponse = PermissionState.Denied;
        DailyDate bugun = D(2027, 3, 10);

        bool sonuc = true;
        ReminderService.SetEnabled(true, bugun, 60, ok => sonuc = ok);

        Assert.IsFalse(sonuc);
        Assert.AreEqual(0, S.reminderEnabled, "reddedilince anahtar açık kalmamalı");
        Assert.AreEqual(2, S.notifPermission, "red hatırlanmalı");
        Assert.AreEqual(0, fake.Active.Count);
        Assert.IsFalse(ReminderService.ShouldShowPrompt());
    }

    [Test]
    public void Android13Alti_SistemIzniGerekmez()
    {
        fake.Required = false;
        fake.State = PermissionState.Unknown;
        DailyDate bugun = D(2027, 3, 10);

        ReminderService.SetEnabled(true, bugun, 60);

        Assert.AreEqual(0, fake.RequestCount, "izin gerekmeyen sürümde sistem izni istendi");
        Assert.AreEqual(1, S.reminderEnabled);
        Assert.Greater(fake.Active.Count, 0);
    }

    // ---------------------------------------------------------------- gerekçe kartı

    [Test]
    public void IlkOturumdaGerekceKartiYok_IkincideVar()
    {
        fake.State = PermissionState.Unknown;
        Assert.AreEqual(0, S.sessionCount);

        ReminderService.BeginSession();
        Assert.AreEqual(1, S.sessionCount);
        Assert.IsFalse(ReminderService.ShouldShowPrompt(), "İLK oturumda gerekçe kartı çıktı");

        ReminderService.BeginSession();
        Assert.IsTrue(ReminderService.ShouldShowPrompt(), "ikinci oturumda gerekçe kartı çıkmalıydı");

        // bir kez gösterilince bir daha kendiliğinden çıkmaz
        ReminderService.MarkPromptShown();
        Assert.IsFalse(ReminderService.ShouldShowPrompt());
        ReminderService.BeginSession();
        Assert.IsFalse(ReminderService.ShouldShowPrompt(), "kart ikinci kez çıktı");
    }

    [Test]
    public void SimdiDegil_HicbirSeyAcmaz_IzinIstemez()
    {
        fake.State = PermissionState.Unknown;
        ReminderService.BeginSession();
        ReminderService.BeginSession();

        ReminderService.DeclinePrompt();

        Assert.AreEqual(0, fake.RequestCount);
        Assert.AreEqual(0, S.reminderEnabled);
        Assert.AreEqual(0, fake.Active.Count);
        Assert.IsFalse(ReminderService.ShouldShowPrompt());
    }

    [Test]
    public void IzinVer_AcarVeIzinIster()
    {
        fake.State = PermissionState.Unknown;
        fake.NextResponse = PermissionState.Granted;
        ReminderService.BeginSession();
        ReminderService.BeginSession();

        ReminderService.AcceptPrompt(D(2027, 3, 10), 60);

        Assert.AreEqual(1, fake.RequestCount);
        Assert.AreEqual(1, S.reminderEnabled);
        Assert.AreEqual(1, S.reminderPromptShown);
        Assert.Greater(fake.Active.Count, 0);
    }

    [Test]
    public void KartGosterilinceGosterildiIsaretlenir_HemenHerYol()
    {
        // Kartın açılması "gösterildi" yazar: kartı geri tuşuyla, ŞİMDİ DEĞİL'le ya da
        // uygulamayı öldürerek kapatsa da bir daha kendiliğinden çıkmaz.
        fake.State = PermissionState.Unknown;
        ReminderService.BeginSession();
        ReminderService.BeginSession();
        Assert.IsTrue(ReminderService.ShouldShowPrompt());

        ReminderService.MarkPromptShown();   // ReminderPrompt.Open'ın ilk işi

        SaveService.ImportRaw(SaveService.ExportRaw());   // "uygulama yeniden başladı"
        Assert.IsFalse(ReminderService.ShouldShowPrompt());
    }

    // ---------------------------------------------------------------- saat değişimi

    [Test]
    public void SaatGunVeDilimDegisince_YenidenPlanlanir()
    {
        fake.State = PermissionState.Granted;
        Ac(1200);
        ReminderService.ResetForTests();
        ReminderService.Notifier = fake;
        DailyDate g1 = D(2027, 3, 10);

        Assert.IsTrue(ReminderService.NeedsReplan(g1, 180), "hiç planlanmadıysa gerekli");
        ReminderService.Replan(g1, 8 * 60, 180);
        Assert.IsFalse(ReminderService.NeedsReplan(g1, 180), "aynı gün ve dilimde gerekmez");
        Assert.IsTrue(ReminderService.NeedsReplan(g1.AddDays(1), 180), "gün değişti");
        Assert.IsTrue(ReminderService.NeedsReplan(g1, 240), "dilim değişti (yolculuk)");

        // gün değişince plan yeni günden başlar
        ReminderService.Replan(g1.AddDays(3), 8 * 60, 180);
        Assert.AreEqual(0, fake.CountOn(g1), "eski gün planda kalmamalı");
        Assert.AreEqual(1, fake.CountOn(g1.AddDays(3)));
        Assert.AreEqual(1, fake.CountOn(g1.AddDays(9)));
        Assert.AreEqual(0, fake.CountOn(g1.AddDays(10)), "ufuk yeni günden 7 gün");
    }

    [Test]
    public void SahteSaatKayinca_YaşamDongusuYenidenPlanlar()
    {
        DailyDate g1 = D(2027, 3, 10);
        int ofset = ReminderBootstrap_OfsetDakika();
        object saat = Activator.CreateInstance(Reflect.Type("FixedDailyClock"), g1,
                                               (long)g1.UnixDays * 86400L - ofset * 60L + 30 * 60L);
        Reflect.SetField("DailyClock", "current", saat);

        fake.State = PermissionState.Granted;
        Ac(1200);
        Reflect.Call("ReminderBootstrap", "Replan");
        Assert.AreEqual(1, fake.CountOn(g1));

        DailyDate g2 = g1.AddDays(4);
        Reflect.Set(saat, "Local", g2);
        Reflect.Set(saat, "Utc", (long)g2.UnixDays * 86400L - ofset * 60L + 30 * 60L);
        Reflect.Call("ReminderBootstrap", "Replan");

        Assert.AreEqual(0, fake.CountOn(g1));
        Assert.AreEqual(1, fake.CountOn(g2));
        Assert.IsFalse(ReminderService.NeedsReplan(g2, ofset));
    }

    // ---------------------------------------------------------------- saat seçimi

    [Test]
    public void SaatSecimi_07ile23Arasi_OtuzDakikaAdimli()
    {
        Assert.AreEqual(7 * 60, ReminderTable.MinMinutes);
        Assert.AreEqual(23 * 60, ReminderTable.MaxMinutes);
        Assert.AreEqual(30, ReminderTable.StepMinutes);
        Assert.AreEqual(20 * 60, ReminderTable.DefaultMinutes);
        Assert.AreEqual(20 * 60, S.reminderMinutes, "varsayılan 20:00 olmalı");

        // 33 adım (07:00..23:00 dâhil), hepsi 30'un katı
        int sayi = 0;
        for (int m = ReminderTable.MinMinutes; m <= ReminderTable.MaxMinutes; m += ReminderTable.StepMinutes) sayi++;
        Assert.AreEqual(33, sayi);

        Assert.AreEqual(ReminderTable.MinMinutes, ReminderTable.Step(ReminderTable.MinMinutes, -1), "alt sınırda durur");
        Assert.AreEqual(ReminderTable.MaxMinutes, ReminderTable.Step(ReminderTable.MaxMinutes, 1), "üst sınırda durur");
        Assert.AreEqual(20 * 60 + 30, ReminderTable.Step(20 * 60, 1));
        Assert.AreEqual(19 * 60 + 30, ReminderTable.Step(20 * 60, -1));
        Assert.AreEqual(7 * 60, ReminderTable.Snap(0));
        Assert.AreEqual(23 * 60, ReminderTable.Snap(24 * 60));
        Assert.AreEqual("07:00", ReminderTable.Format(420));
        Assert.AreEqual("20:30", ReminderTable.Format(1230));
    }

    [Test]
    public void SaatDegisince_YenidenPlanlanir_VeKaydedilir()
    {
        fake.State = PermissionState.Granted;
        Ac(1200);
        DailyDate bugun = D(2027, 3, 10);
        ReminderService.Replan(bugun, 60);
        Assert.AreEqual(1200, fake.Active[0].Minute);

        ReminderService.StepMinutes(1, bugun, 60);

        Assert.AreEqual(1230, S.reminderMinutes);
        Assert.IsTrue(fake.Active.All(a => a.Minute == 1230), "yeni saat bildirimlere yansımadı");
    }

    // ---------------------------------------------------------------- kayıt

    [Test]
    public void Kayit_Surum10_EskiKayitGocuVeSinirlar()
    {
        Assert.AreEqual(10, SaveService.CurrentVersion);

        // sürüm 9'dan göç: hatırlatma KAPALI, oturum 0, izin sorulmadı, varsayılan saat
        SaveService.ImportRaw("{\"saveVersion\":9,\"streakCurrent\":3,\"streakLongest\":5}");
        SaveData d = SaveService.Data;
        Assert.AreEqual(10, d.saveVersion);
        Assert.AreEqual(0, d.reminderEnabled);
        Assert.AreEqual(0, d.sessionCount);
        Assert.AreEqual(0, d.notifPermission);
        Assert.AreEqual(0, d.reminderPromptShown);
        Assert.AreEqual(1200, d.reminderMinutes);
        Assert.AreEqual(3, d.streakCurrent, "göç eski veriye dokunmamalı");

        // saat sınırları iki yerde aynı
        Assert.AreEqual(ReminderTable.MinMinutes, SaveService.ReminderMinMinutes);
        Assert.AreEqual(ReminderTable.MaxMinutes, SaveService.ReminderMaxMinutes);
        Assert.AreEqual(ReminderTable.StepMinutes, SaveService.ReminderStepMinutes);

        // bozuk değerler onarılır
        SaveService.ImportRaw("{\"saveVersion\":10,\"reminderMinutes\":9999,\"notifPermission\":7," +
                              "\"reminderEnabled\":5,\"sessionCount\":-4,\"reminderPromptShown\":2}");
        d = SaveService.Data;
        Assert.AreEqual(ReminderTable.MaxMinutes, d.reminderMinutes);
        Assert.AreEqual(2, d.notifPermission);
        Assert.AreEqual(1, d.reminderEnabled);
        Assert.AreEqual(0, d.sessionCount);
        Assert.AreEqual(1, d.reminderPromptShown);

        SaveService.ImportRaw("{\"saveVersion\":10,\"reminderMinutes\":1234}");
        Assert.AreEqual(1230, SaveService.Data.reminderMinutes, "30 dakika adımına çekilmedi");
    }

    // ---------------------------------------------------------------- metin

    [Test]
    public void Metin_SeriyeGore_SpoilerYok_TrVeEn_AlevEmojisiYok()
    {
        fake.State = PermissionState.Granted;
        Ac(1200);
        DailyDate bugun = D(2027, 3, 10);

        foreach (Loc.Language dil in new[] { Loc.Language.Turkish, Loc.Language.English })
        {
            Loc.SetLanguage(dil);

            // seri 0 → nötr
            S.streakCurrent = 0;
            ReminderService.Replan(bugun, 60);
            string notr = fake.Active[0].Body;
            Assert.IsFalse(notr.Any(char.IsDigit), $"{dil}: seri yokken metinde sayı var: {notr}");

            // seri 5, bugün çözülmedi → ilk bildirim (bugün) seri metni
            S.streakCurrent = 5;
            ReminderService.Replan(bugun, 60);
            Assert.AreEqual(bugun.UnixDays, fake.Active[0].Day.UnixDays);
            Assert.IsTrue(fake.Active[0].Body.Contains("5"), $"{dil}: seri metni 5'i yazmıyor: {fake.Active[0].Body}");
            Assert.AreNotEqual(notr, fake.Active[0].Body);

            // ilerideki günler seri iddia etmez (oyuncu açmazsa seri bozulmuş olur)
            for (int i = 1; i < fake.Active.Count; i++)
                Assert.AreEqual(notr, fake.Active[i].Body, $"{dil}: ileri günde seri metni");

            // bugün çözüldü → seri metni YARININ bildiriminde
            Cozuldu(bugun);
            ReminderService.Replan(bugun, 60);
            Assert.AreEqual(bugun.AddDays(1).UnixDays, fake.Active[0].Day.UnixDays);
            Assert.IsTrue(fake.Active[0].Body.Contains("5"));
            S.dailySolvedDays.Clear();

            foreach (Fake.Item it in fake.Active)
            {
                AssertMetinTemiz(it.Title, dil);
                AssertMetinTemiz(it.Body, dil);
            }
        }
    }

    private static void AssertMetinTemiz(string metin, Loc.Language dil)
    {
        Assert.IsFalse(string.IsNullOrWhiteSpace(metin));
        foreach (char c in metin)
        {
            Assert.IsFalse(char.IsSurrogate(c), $"{dil}: emoji (vekil çift) var: {metin}");
            Assert.IsFalse(c >= '←' && c <= '⯿', $"{dil}: sembol/emoji bloğu karakteri var: {metin}");
        }
    }

    [Test]
    public void Metinler_TrVeEnFarkli_EmojiOyunIciSozluktePYok()
    {
        string[] anahtarlar =
        {
            CodeStrings.ReminderTitle, CodeStrings.ReminderBodyNeutral, CodeStrings.ReminderBodyStreak,
            CodeStrings.ReminderEntryLabel, CodeStrings.ReminderPanelTitle, CodeStrings.ReminderToggleLabel,
            CodeStrings.ReminderTimeLabel, CodeStrings.ReminderStateOff, CodeStrings.ReminderDeniedHint,
            CodeStrings.ReminderNote, CodeStrings.ReminderPromptTitle, CodeStrings.ReminderPromptBody,
            CodeStrings.ReminderPromptAllow, CodeStrings.ReminderPromptLater, CodeStrings.ShareDailyMoves,
            CodeStrings.ShareDailyStreak, CodeStrings.ShareCopied,
        };

        foreach (string k in anahtarlar)
        {
            Loc.SetLanguage(Loc.Language.Turkish);
            string tr = Loc.Get(k);
            Loc.SetLanguage(Loc.Language.English);
            string en = Loc.Get(k);
            Loc.SetLanguage(Loc.Language.Turkish);

            Assert.IsFalse(string.IsNullOrWhiteSpace(tr), k);
            Assert.IsFalse(string.IsNullOrWhiteSpace(en), k);
            Assert.AreNotEqual(tr, en, $"{k}: İngilizce çevrilmemiş ({tr})");
            AssertMetinTemiz(tr, Loc.Language.Turkish);
            AssertMetinTemiz(en, Loc.Language.English);
        }
    }

    // ---------------------------------------------------------------- planlayıcı (saf)

    [Test]
    public void Planlayici_UfukYediGun_KapaliVeIzinsizBos()
    {
        DailyDate bugun = D(2027, 3, 10);
        Assert.AreEqual(7, ReminderPlanner.Plan(bugun, 0, true, true, 1200, false, 0).Count);
        Assert.AreEqual(6, ReminderPlanner.Plan(bugun, 0, true, true, 1200, true, 0).Count, "bugün çözüldü");
        Assert.AreEqual(0, ReminderPlanner.Plan(bugun, 0, false, true, 1200, false, 0).Count, "kapalı");
        Assert.AreEqual(0, ReminderPlanner.Plan(bugun, 0, true, false, 1200, false, 0).Count, "izin yok");
    }

    [Test]
    public void Planlayici_SeriMetniYalnizcaIlkGiristeVeYalnizcaCanliyken()
    {
        DailyDate bugun = D(2027, 3, 10);

        List<ReminderEntry> a = ReminderPlanner.Plan(bugun, 0, true, true, 1200, false, 5);
        Assert.AreEqual(5, a[0].Streak, "bugün çözülmedi: bugünün girişi seri taşır");
        Assert.AreEqual(0, a.Skip(1).Sum(e => e.Streak));

        List<ReminderEntry> b = ReminderPlanner.Plan(bugun, 0, true, true, 1200, true, 5);
        Assert.AreEqual(bugun.AddDays(1).UnixDays, b[0].Day.UnixDays);
        Assert.AreEqual(5, b[0].Streak, "bugün çözüldü: yarının girişi seri taşır");

        // bugünün saati geçti ve çözülmedi: yarınki giriş serinin canlı günü DEĞİL
        List<ReminderEntry> c = ReminderPlanner.Plan(bugun, 21 * 60, true, true, 1200, false, 5);
        Assert.AreEqual(bugun.AddDays(1).UnixDays, c[0].Day.UnixDays);
        Assert.AreEqual(0, c[0].Streak, "serisi tehlikede olanın bildirimi seri iddia etmemeli");
    }
}
