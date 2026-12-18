using System;
using System.Collections.Generic;
using Nexum.Daily;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// GÜNLÜK BULMACA ÖDÜLLERİ VE DONMUŞ NUMUNE ALIMI (Faz 3 / 3.4).
///
/// Ölçülen kurallar (görev metni):
///  - her tarihin ödülü BİR kez ödenir (tekrar / yeniden çözüm ödemez),
///  - arşiv (geçmiş gün) yarım XP ve 0 RP verir,
///  - saati geri alınmış oturumda ödül YOK ve defter tüketilmez,
///  - 7 / 30 / 100 gün serisi rozeti + 10 / 25 / 50 RP, "×10" rozeti 0 RP,
///  - ayın bütün günleri çözülünce "tamamlandı" işareti,
///  - Donmuş Numune: 30 RP, en fazla 2 stok, kullanım sırası (ay hakkı → stok),
///  - RP'nin ikinci defteri YOK: bakiye + harcanan = defterlerden türeyen.
///
/// Gerçek takvime bağlı test yok: her senaryo sahte saatle oynanır.
/// </summary>
public class DailyRewardTests : NexumTestBase
{
    private const string Tag = "NEXUM_DAILY_REWARD_TEST";

    private string yedek;

    [SetUp]
    public void Yedekle()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw("{\"saveVersion\":9}");
    }

    [TearDown]
    public void GeriYukle()
    {
        Reflect.SetField("DailyClock", "current", null);
        SaveService.ImportRaw(yedek);
    }

    // ---------------------------------------------------------------- yardımcı

    private static DailyDate D(int y, int m, int d) { return new DailyDate(y, m, d); }

    private static long Utc(DailyDate day) { return (long)day.UnixDays * 86400L + 12 * 3600L; }

    private static void UseClock(DailyDate local)
    {
        object saat = Activator.CreateInstance(Reflect.Type("FixedDailyClock"), local, Utc(local));
        Reflect.SetField("DailyClock", "current", saat);
    }

    private static void SetClock(DailyDate local)
    {
        object saat = Reflect.Prop("DailyClock", "Current");
        Assert.AreEqual("FixedDailyClock", saat.GetType().Name, "önce UseClock çağrılmalı");
        Reflect.Set(saat, "Local", local);
        Reflect.Set(saat, "Utc", Utc(local));
    }

    /// <summary>Saati o güne alır, bugünün bulmacasını çözer (canlı çözüm).</summary>
    private static object SolveLive(DailyDate day)
    {
        SetClock(day);
        Reflect.Call("DailyProgress", "Refresh");
        return Reflect.Call("DailyRewards", "Solved", day.ToString());
    }

    /// <summary>Saat sabit; GEÇMİŞ bir günün bulmacasını çözer (arşiv).</summary>
    private static object SolveArchive(DailyDate day)
    {
        return Reflect.Call("DailyRewards", "Solved", day.ToString());
    }

    private static bool Paid(object r) { return Reflect.Get<bool>(r, "Paid"); }
    private static int XpOf(object r) { return Reflect.Get<int>(r, "Xp"); }
    private static int RpOf(object r) { return Reflect.Get<int>(r, "Rp"); }

    private static SaveData S { get { return SaveService.Data; } }

    // ================================================================ ödül

    [Test]
    public void CanliCozum_HaftaninGunune_GoreXp_ArtiUcRp()
    {
        // Haftanın her günü: tablo ile oyunun ödediği aynı olmalı
        UseClock(D(2027, 1, 4));
        for (int i = 0; i < 7; i++)
        {
            DailyDate gun = D(2027, 1, 4 + i);
            int xp0 = S.xp, rp0 = S.researchPoints;

            object r = SolveLive(gun);

            int beklenen = DailyRewardTable.XpFor(gun.Weekday, true);
            Assert.IsTrue(Paid(r), gun.ToString());
            Assert.AreEqual(beklenen, XpOf(r), $"{gun} tablo XP'si");
            Assert.AreEqual(DailyRewardTable.LiveRp, RpOf(r));
            Assert.AreEqual(beklenen, S.xp - xp0, $"{gun} kayda yazılan XP");
            Assert.AreEqual(DailyRewardTable.LiveRp, S.researchPoints - rp0 - BadgeRpDelta(gun));
        }

        // Hafta içi/sonu basamakları gerçekten farklı (tablo ölü değil)
        Assert.AreEqual(15, DailyRewardTable.XpFor(1, true));
        Assert.AreEqual(30, DailyRewardTable.XpFor(7, true));
    }

    /// <summary>Hafta boyunca 7. günde seri rozeti RP'si de gelir; o gün payını ayır.</summary>
    private static int BadgeRpDelta(DailyDate gun)
    {
        return gun.UnixDays - D(2027, 1, 4).UnixDays == 6 ? DailyRewardTable.StreakMilestoneRp[0] : 0;
    }

    [Test]
    public void AyniGun_IkinciKezOdenmez_TekrarDeneVeYenidenCozum()
    {
        UseClock(D(2027, 1, 10));
        object ilk = SolveLive(D(2027, 1, 10));
        Assert.IsTrue(Paid(ilk));
        int xp = S.xp, rp = S.researchPoints;

        object ikinci = Reflect.Call("DailyRewards", "Solved", "2027-01-10");
        object ucuncu = Reflect.Call("DailyRewards", "Solved", "2027-01-10");

        Assert.IsFalse(Paid(ikinci), "aynı tarih ikinci kez ödenmez");
        Assert.IsFalse(Paid(ucuncu));
        Assert.AreEqual(xp, S.xp);
        Assert.AreEqual(rp, S.researchPoints);
        Assert.AreEqual(1, S.dailyRewardDays.Count);
        Assert.AreEqual("", Reflect.Call<string>("DailyRewards", "RewardText", ikinci),
                        "ödül yoksa sonuç kartında satır çıkmaz");
    }

    [Test]
    public void ArsivdenCozulenGun_SonradanBugunOlmaz_AmaOnceArsivdeOdenenBirDahaOdenmez()
    {
        UseClock(D(2027, 1, 20));
        object arsiv = SolveArchive(D(2027, 1, 10));
        Assert.IsTrue(Paid(arsiv));
        Assert.AreEqual(0, RpOf(arsiv));

        // Aynı tarih ikinci kez (arşivden) ödenmez
        Assert.IsFalse(Paid(SolveArchive(D(2027, 1, 10))));
        Assert.AreEqual(0, S.dailyRewardLiveDays.Count, "arşiv günü canlı deftere girmez");
    }

    [Test]
    public void Arsiv_YarimXp_SifirRp()
    {
        UseClock(D(2027, 1, 20));
        for (int i = 0; i < 7; i++)
        {
            DailyDate gun = D(2027, 1, 4 + i);
            int xp0 = S.xp, rp0 = S.researchPoints;

            object r = SolveArchive(gun);

            int yarim = DailyRewardTable.XpFor(gun.Weekday, false);
            Assert.AreEqual(DailyRewardTable.XpFor(gun.Weekday, true) / DailyRewardTable.ArchiveXpDivisor,
                            yarim, $"{gun} arşiv XP'si canlının yarısı");
            Assert.AreEqual(yarim, XpOf(r));
            Assert.AreEqual(0, RpOf(r), "arşiv RP vermez");
            Assert.AreEqual(yarim, S.xp - xp0);
            Assert.AreEqual(0, S.researchPoints - rp0, $"{gun} arşiv bakiyeye RP eklemez");
        }
        Assert.AreEqual(0, ResearchService.Derive(0), "arşiv defterlerden RP türetmez");
    }

    [Test]
    public void GeriAlinmisSaat_OdulYok_DefterTuketilmez_SaatDuzelinceOdenir()
    {
        UseClock(D(2027, 1, 10));
        Assert.IsTrue(Paid(SolveLive(D(2027, 1, 10))));
        int xp = S.xp, rp = S.researchPoints;

        // Saati 5 gün geri çek, "bugün" bulmacasını çöz
        SetClock(D(2027, 1, 5));
        Reflect.Call("DailyProgress", "Refresh");
        Assert.IsTrue(Reflect.Prop<bool>("DailyProgress", "ClockRolledBack"));

        object r = Reflect.Call("DailyRewards", "Solved", "2027-01-05");

        Assert.IsFalse(Paid(r), "saat geri alınmış oturumda ödül yok");
        Assert.AreEqual(xp, S.xp);
        Assert.AreEqual(rp, S.researchPoints);
        CollectionAssert.DoesNotContain(S.dailyRewardDays, "2027-01-05", "defter tüketilmemeli");
        CollectionAssert.Contains(S.dailySolvedDays, "2027-01-05", "takvim yine dolar");

        // Saat düzelince (gerçek zamana dönünce) aynı gün hâlâ ödenebilir (arşiv)
        SetClock(D(2027, 1, 12));
        Reflect.Call("DailyProgress", "Refresh");
        Assert.IsFalse(Reflect.Prop<bool>("DailyProgress", "ClockRolledBack"));
        object sonra = Reflect.Call("DailyRewards", "Solved", "2027-01-05");
        Assert.IsTrue(Paid(sonra), "dürüst oyuncu cezalanmaz");
        Assert.AreEqual(0, RpOf(sonra), "ama geçmiş gün olduğu için arşiv oranında");
    }

    [Test]
    public void GelecekGun_OdenmezVeKaydedilmez()
    {
        UseClock(D(2027, 1, 10));
        object r = Reflect.Call("DailyRewards", "Solved", "2027-01-11");
        Assert.IsFalse(Paid(r));
        Assert.AreEqual(0, S.xp);
        Assert.AreEqual(0, S.dailyRewardDays.Count);
    }

    // ================================================================ rozet

    [Test]
    public void SeriRozetleri_YediOtuzYuz_RozetVeRp()
    {
        int[] esik = DailyRewardTable.StreakMilestoneDays;
        string[] anahtar = { Badges.Streak7, Badges.Streak30, Badges.Streak100 };
        CollectionAssert.AreEqual(new[] { 7, 30, 100 }, esik);
        CollectionAssert.AreEqual(new[] { 10, 25, 50 }, DailyRewardTable.StreakMilestoneRp);

        UseClock(D(2027, 1, 1));
        int canliRp = 0;
        int rozetRp = 0;
        for (int i = 0; i < 100; i++)
        {
            DailyDate gun = D(2027, 1, 1).AddDays(i);
            object r = SolveLive(gun);
            Assert.IsTrue(Paid(r), gun.ToString());
            canliRp += DailyRewardTable.LiveRp;

            for (int k = 0; k < 3; k++)
            {
                bool bugunMu = i + 1 == esik[k];
                Assert.AreEqual(!(i + 1 < esik[k]), Badges.IsEarned(anahtar[k]),
                                $"{i + 1}. gün {anahtar[k]}");
                if (bugunMu)
                {
                    var yeni = Reflect.Get<List<string>>(r, "NewBadges");
                    CollectionAssert.Contains(yeni, anahtar[k], "rozet o çözümde bildirilir");
                    rozetRp += DailyRewardTable.StreakMilestoneRp[k];
                    Badges.Badge rozet;
                    Assert.IsTrue(Badges.TryGet(anahtar[k], out rozet));
                    StringAssert.Contains(Loc.Get(rozet.nameKey),
                                          Reflect.Call<string>("DailyRewards", "RewardText", r),
                                          "sonuç kartı yeni rozeti söyler");
                }
            }
        }

        Assert.AreEqual(100, S.streakCurrent);
        // ×10 rozeti 0 RP; 7/30/100 rozetleri 10/25/50 (genel 20 DEĞİL)
        Assert.AreEqual(canliRp + rozetRp, S.researchPoints + UpgradeService.SpentTotal());
        Assert.AreEqual(canliRp + rozetRp, ResearchService.Derive(0));
        Assert.AreEqual(10 + 25 + 50, rozetRp);
    }

    [Test]
    public void OnBulmacaRozeti_RpVermez_VeBirKezKazanilir()
    {
        UseClock(D(2027, 3, 1));
        for (int i = 0; i < 9; i++)
        {
            // Her ikinci gün: seri ilerlemesin, yalnızca çözülen gün sayısı artsın
            SolveLive(D(2027, 3, 1).AddDays(i * 2));
            Assert.IsFalse(Badges.IsEarned(Badges.DailyPuzzle10), $"{i + 1} çözümde henüz yok");
        }

        int rp0 = S.researchPoints;
        object r = SolveLive(D(2027, 3, 1).AddDays(18));
        Assert.IsTrue(Badges.IsEarned(Badges.DailyPuzzle10));
        CollectionAssert.Contains(Reflect.Get<List<string>>(r, "NewBadges"), Badges.DailyPuzzle10);
        Assert.AreEqual(rp0 + DailyRewardTable.LiveRp, S.researchPoints,
                        "×10 rozeti RP vermez; yalnızca günün 3 RP'si");

        // Bir kez: sonraki çözüm rozeti tekrar bildirmez
        object sonraki = SolveLive(D(2027, 3, 1).AddDays(20));
        Assert.AreEqual(0, Reflect.Get<List<string>>(sonraki, "NewBadges").Count);
        int say = 0;
        foreach (string b in S.badges) if (b == Badges.DailyPuzzle10) say++;
        Assert.AreEqual(1, say);
    }

    // ================================================================ ay

    [Test]
    public void AyTamamlama_ButunGunlerCozulunce_BirKezIsaretlenir_XpRpVermez()
    {
        UseClock(D(2027, 2, 10));          // Ocak tamamen geçmişte
        int gun = DailyDate.DaysInMonth(2027, 1);
        Assert.AreEqual(31, gun);

        for (int d = 1; d <= gun; d++)
        {
            object r = SolveArchive(D(2027, 1, d));
            if (d < gun)
            {
                Assert.AreEqual(0, Reflect.Get<int>(r, "MonthNumber"), $"{d}. günde ay bitmedi");
                Assert.IsFalse(Reflect.Call<bool>("DailyProgress", "IsMonthCompleted", 2027, 1));
            }
            else
            {
                Assert.AreEqual(1, Reflect.Get<int>(r, "MonthNumber"));
                Assert.AreEqual(2027, Reflect.Get<int>(r, "MonthYear"));
            }
        }

        Assert.IsTrue(Reflect.Call<bool>("DailyProgress", "IsMonthCompleted", 2027, 1));
        CollectionAssert.AreEqual(new[] { "2027-01" }, S.completedMonths);
        Assert.IsFalse(Reflect.Call<bool>("DailyProgress", "IsMonthCompleted", 2027, 2),
                       "başka ay işaretlenmez");

        // İşaretin kendisi XP/RP vermez: toplam yalnızca 31 arşiv gününün XP'si
        int beklenenXp = 0;
        for (int d = 1; d <= gun; d++) beklenenXp += DailyRewardTable.XpFor(D(2027, 1, d).Weekday, false);
        Assert.AreEqual(beklenenXp, S.xp);
        Assert.AreEqual(0, S.researchPoints);

        // Aynı ay ikinci kez işaretlenmez
        Assert.IsFalse(Reflect.Call<bool>("DailyProgress", "MarkMonthIfComplete", D(2027, 1, 31)));
        Assert.AreEqual(1, S.completedMonths.Count);
    }

    [Test]
    public void AyTamamlama_SaatGeriAlinmisken_IsaretlenmezAmaTakvimDolar_DuzelinceIsaretlenir()
    {
        UseClock(D(2027, 2, 10));
        for (int d = 1; d <= 31; d++)
            if (d != 15) SolveArchive(D(2027, 1, d));
        Assert.AreEqual(0, S.completedMonths.Count);

        // Saati geri çek (ocak hâlâ geçmişte) ve eksik günü çöz
        SetClock(D(2027, 2, 5));
        Reflect.Call("DailyProgress", "Refresh");
        Assert.IsTrue(Reflect.Prop<bool>("DailyProgress", "ClockRolledBack"));
        object r = SolveArchive(D(2027, 1, 15));

        Assert.IsFalse(Paid(r));
        Assert.AreEqual(0, Reflect.Get<int>(r, "MonthNumber"));
        Assert.AreEqual(0, S.completedMonths.Count, "geri alınmış oturumda ay işareti yazılmaz");
        CollectionAssert.Contains(S.dailySolvedDays, "2027-01-15", "takvim yine dolar");

        // Saat düzelince aynı gün ödenir ve ay işaretlenir
        SetClock(D(2027, 2, 12));
        Reflect.Call("DailyProgress", "Refresh");
        object sonra = SolveArchive(D(2027, 1, 15));
        Assert.IsTrue(Paid(sonra));
        Assert.AreEqual(1, Reflect.Get<int>(sonra, "MonthNumber"));
        CollectionAssert.AreEqual(new[] { "2027-01" }, S.completedMonths);
    }

    // ================================================================ numune

    [Test]
    public void NumuneAlimi_OtuzRp_StokTavaniIki_IadeYok()
    {
        Assert.AreEqual(30, DailyRewardTable.FreezePrice);
        Assert.AreEqual(2, DailyRewardTable.FreezeStockMax);

        S.researchPoints = 100;
        Assert.AreEqual(UpgradeService.FreezePurchaseResult.Ok, UpgradeService.TryBuyFreeze());
        Assert.AreEqual(70, ResearchService.Balance);
        Assert.AreEqual(1, UpgradeService.FreezeStock);
        Assert.AreEqual(UpgradeService.FreezePurchaseResult.Ok, UpgradeService.TryBuyFreeze());
        Assert.AreEqual(40, ResearchService.Balance);
        Assert.AreEqual(2, UpgradeService.FreezeStock);

        // Tavan: üçüncü alım REDDEDİLİR, RP harcanmaz
        Assert.AreEqual(-1, UpgradeService.FreezeNextPrice());
        Assert.AreEqual(UpgradeService.FreezePurchaseResult.StockFull, UpgradeService.TryBuyFreeze());
        Assert.AreEqual(40, ResearchService.Balance, "tavanda RP harcanmaz");
        Assert.AreEqual(2, UpgradeService.FreezeStock);
        Assert.AreEqual(2, S.freezePurchased);
        Assert.AreEqual(60, UpgradeService.SpentTotal());
    }

    [Test]
    public void NumuneAlimi_YetersizRp_Reddedilir()
    {
        S.researchPoints = DailyRewardTable.FreezePrice - 1;
        Assert.AreEqual(UpgradeService.FreezePurchaseResult.NotEnoughRp, UpgradeService.TryBuyFreeze());
        Assert.AreEqual(0, UpgradeService.FreezeStock);
        Assert.AreEqual(DailyRewardTable.FreezePrice - 1, ResearchService.Balance);
    }

    [Test]
    public void Numune_KullanimSirasi_OnceAyinHakki_SonraStok()
    {
        UseClock(D(2027, 1, 10));
        SolveLive(D(2027, 1, 10));
        S.freezeStock = 1;                              // satın alınmış bir numune

        // 11'i atla: önce AYIN bedava hakkı harcanır, stok durur
        SetClock(D(2027, 1, 12));
        Reflect.Call("DailyProgress", "Refresh");
        CollectionAssert.Contains(S.freezeUsedMonths, "2027-01");
        Assert.AreEqual(1, S.freezeStock, "ay hakkı varken stok harcanmaz");
        Assert.AreEqual(1, S.streakCurrent, "seri korundu");

        SolveLive(D(2027, 1, 12));
        Assert.AreEqual(2, S.streakCurrent);

        // 13'ü atla: bu ay hak bitti -> stoktan harcanır
        SetClock(D(2027, 1, 14));
        Reflect.Call("DailyProgress", "Refresh");
        Assert.AreEqual(0, S.freezeStock, "ikinci atlama stoktan");
        Assert.AreEqual(1, S.freezeUsedMonths.Count, "ay hakkı ikinci kez yazılmaz");
        Assert.AreEqual(2, S.streakCurrent, "seri stokla korundu");

        // 15'i de atla: ne hak ne stok -> seri biter, en uzunu kalır
        SolveLive(D(2027, 1, 14));
        SetClock(D(2027, 1, 16));
        Reflect.Call("DailyProgress", "Refresh");
        Assert.AreEqual(0, S.streakCurrent);
        Assert.AreEqual(3, S.streakLongest);
    }

    [Test]
    public void Numune_YeniAydaAyHakkiYenilenir_StokKorunur()
    {
        UseClock(D(2027, 1, 30));
        SolveLive(D(2027, 1, 30));
        S.freezeStock = 2;

        SetClock(D(2027, 2, 1));                         // 31'i atladı: ocak hakkı
        Reflect.Call("DailyProgress", "Refresh");
        Assert.AreEqual(2, S.freezeStock);
        Assert.AreEqual(1, S.streakCurrent);
        CollectionAssert.Contains(S.freezeUsedMonths, "2027-01");
    }

    [Test]
    public void Numune_BozukStok_KirpilirVeSerilesmeyeKarsiDayanikli()
    {
        SaveService.ImportRaw("{\"saveVersion\":9,\"freezeStock\":57,\"freezePurchased\":-3}");
        Assert.LessOrEqual(UpgradeService.FreezeStock, DailyRewardTable.FreezeStockMax);
        Assert.LessOrEqual(Reflect.Prop<int>("DailyProgress", "FreezeStock"), DailyRewardTable.FreezeStockMax);
        Assert.GreaterOrEqual(S.freezePurchased, 0);
    }

    // ================================================================ RP değişmezi

    [Test]
    public void RpDegismezi_BakiyePlusHarcanan_DefterlerdenTureyenEsit()
    {
        UseClock(D(2027, 1, 1));
        for (int i = 0; i < 20; i++) SolveLive(D(2027, 1, 1).AddDays(i));       // 60 + 10 (7. gün rozeti)
        SetClock(D(2027, 1, 30));
        for (int i = 0; i < 5; i++) SolveArchive(D(2027, 1, 21).AddDays(i));    // arşiv: RP yok

        Assert.AreEqual(ResearchService.Derive(0), S.researchPoints + UpgradeService.SpentTotal());

        Assert.AreEqual(UpgradeService.FreezePurchaseResult.Ok, UpgradeService.TryBuyFreeze());
        Assert.AreEqual(UpgradeService.FreezePurchaseResult.Ok, UpgradeService.TryBuyFreeze());
        Assert.AreEqual(ResearchService.Derive(0), S.researchPoints + UpgradeService.SpentTotal(),
                        "numune alımı değişmezi bozmaz");

        // Defterlerden yeniden kurulan bakiye de aynı
        int once = ResearchService.Balance;
        ResearchService.Reconcile(0);
        Assert.AreEqual(once, ResearchService.Balance, "Reconcile bakiyeyi değiştirmemeli");
    }

    // ================================================================ sonuç kartı metni

    [Test]
    public void SonucMetni_CanliXpRp_ArsivYalnizXp_OdulYoksaBos()
    {
        UseClock(D(2027, 1, 10));
        object canli = SolveLive(D(2027, 1, 10));
        string cm = Reflect.Call<string>("DailyRewards", "RewardLine", canli);
        StringAssert.Contains("+" + XpOf(canli), cm);
        StringAssert.Contains("XP", cm);
        StringAssert.Contains("+" + DailyRewardTable.LiveRp + " RP", cm);

        SetClock(D(2027, 1, 12));
        object arsiv = SolveArchive(D(2027, 1, 9));
        string am = Reflect.Call<string>("DailyRewards", "RewardLine", arsiv);
        StringAssert.Contains("+" + XpOf(arsiv), am);
        StringAssert.DoesNotContain("RP", am, "arşivde RP satırı yok");

        object tekrar = SolveArchive(D(2027, 1, 9));
        Assert.AreEqual("", Reflect.Call<string>("DailyRewards", "RewardText", tekrar));
        Debug.Log($"{Tag}: canli=\"{cm}\" arsiv=\"{am}\"");
    }

    // ================================================================ kayıt sürümü 9

    [Test]
    public void KayitGocu_Surum8_Surum9a_GeciyorVeGeriyeDonukDoldurmaYok()
    {
        SaveService.ImportRaw(
            "{\"saveVersion\":8,\"playerName\":\"Marie\",\"xp\":321,\"researchPoints\":40," +
            "\"dailySolvedDays\":[\"2027-01-10\",\"2027-01-11\"],\"streakCurrent\":2,\"streakLongest\":2," +
            "\"streakLastDay\":\"2027-01-11\"}");

        SaveData d = SaveService.Data;
        Assert.GreaterOrEqual(SaveService.CurrentVersion, 9);
        Assert.AreEqual(SaveService.CurrentVersion, d.saveVersion);
        Assert.AreEqual("Marie", d.playerName);
        Assert.AreEqual(321, d.xp);
        Assert.AreEqual(40, d.researchPoints);
        Assert.AreEqual(2, d.dailySolvedDays.Count, "v8 verisi korunur");

        Assert.IsNotNull(d.dailyRewardDays);
        Assert.IsNotNull(d.dailyRewardLiveDays);
        Assert.IsNotNull(d.completedMonths);
        Assert.AreEqual(0, d.dailyRewardDays.Count, "geçmiş çözümler geriye dönük ÖDENMEZ");
        Assert.AreEqual(0, d.dailyRewardLiveDays.Count);
        Assert.AreEqual(0, d.completedMonths.Count);
        Assert.AreEqual(0, d.freezeStock);
        Assert.AreEqual(0, d.freezePurchased);
    }

    [Test]
    public void KayitGocu_Surum9Kaydi_GidisDonus_AlanlariKoruyor()
    {
        SaveService.ImportRaw(
            "{\"saveVersion\":9,\"dailyRewardDays\":[\"2027-01-10\",\"2027-01-11\"]," +
            "\"dailyRewardLiveDays\":[\"2027-01-11\"],\"completedMonths\":[\"2027-01\"]," +
            "\"freezeStock\":2,\"freezePurchased\":3}");

        SaveData d = SaveService.Data;
        CollectionAssert.AreEqual(new[] { "2027-01-10", "2027-01-11" }, d.dailyRewardDays);
        CollectionAssert.AreEqual(new[] { "2027-01-11" }, d.dailyRewardLiveDays);
        CollectionAssert.AreEqual(new[] { "2027-01" }, d.completedMonths);
        Assert.AreEqual(2, d.freezeStock);
        Assert.AreEqual(3, d.freezePurchased);
    }
}
