using System;
using Nexum.Daily;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// KATALİZÖR SERİSİ, DONMUŞ NUMUNE, SAAT SUİSTİMALİ VE KAYIT SÜRÜM 8 (Faz 3 / 3.3).
///
/// İki katman ölçülür:
///  - <b>Kural katmanı</b> (<c>DailyStreak</c>, saf C#): saat dışarıdan verilir,
///    yani her senaryo sahte saatle oynanır; gerçek takvime bağlı test yok.
///  - <b>Köprü katmanı</b> (<c>DailyProgress</c> + <c>DailyClock</c>): kayıt ve
///    saat arayüzü; sahte saat <c>DailyClock.Current</c>'e verilir.
///
/// Gerekli senaryolar (görev metni): ardışık günler, tek atlama + numune,
/// aynı ayda ikinci atlama, iki gün atlama, arşiv çözümü, geri alınmış saat,
/// saat dilimi değişimi.
/// </summary>
public class DailyStreakTests : NexumTestBase
{
    private const string Tag = "NEXUM_STREAK_TEST";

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

    private static long Utc(DailyDate day, int saat = 12)
    {
        return (long)day.UnixDays * 86400L + saat * 3600L;
    }

    /// <summary>Kural katmanında bir günü "oynar": gözle + bugünün bulmacasını çöz.</summary>
    private static StreakChange Play(StreakLedger l, DailyDate today, bool solve = true)
    {
        bool geri = DailyStreak.Observe(l, Utc(today));
        StreakChange c = DailyStreak.Reconcile(l, today, geri);
        if (solve)
        {
            StreakChange s = DailyStreak.RecordSolve(l, today, today, geri);
            if (s != StreakChange.None) return s;
        }
        return c;
    }

    private static void UseClock(DailyDate local, long utc)
    {
        object saat = Activator.CreateInstance(Reflect.Type("FixedDailyClock"), local, utc);
        Reflect.SetField("DailyClock", "current", saat);
    }

    private static void SetClock(DailyDate local, long utc)
    {
        object saat = Reflect.Prop("DailyClock", "Current");
        Assert.AreEqual("FixedDailyClock", saat.GetType().Name, "önce UseClock çağrılmalı");
        Reflect.Set(saat, "Local", local);
        Reflect.Set(saat, "Utc", utc);
    }

    private static StreakChange Solve(DailyDate puzzleDay)
    {
        return (StreakChange)Reflect.Call("DailyProgress", "RecordSolved", puzzleDay);
    }

    private static void Refresh() { Reflect.Call("DailyProgress", "Refresh"); }

    // ===================================================== kural katmanı

    [Test]
    public void ArdisikGunler_SeriArtar()
    {
        StreakLedger l = new StreakLedger();
        DailyDate g = D(2027, 1, 10);

        for (int i = 1; i <= 5; i++)
        {
            Assert.AreEqual(StreakChange.Advanced, Play(l, g.AddDays(i - 1)));
            Assert.AreEqual(i, l.Current);
        }

        Assert.AreEqual(5, l.Longest);
        Assert.AreEqual(5, l.Solved.Count);
    }

    [Test]
    public void AyniGunIkinciCozum_SeriyiIkikezArtirmaz()
    {
        StreakLedger l = new StreakLedger();
        DailyDate g = D(2027, 1, 10);

        Play(l, g);
        Assert.AreEqual(StreakChange.None, DailyStreak.RecordSolve(l, g, g, false));
        Assert.AreEqual(1, l.Current);
    }

    [Test]
    public void TekGunAtlama_NumuneVarsa_SeriKorunur_BilgiBirKezBekler()
    {
        StreakLedger l = new StreakLedger();
        Play(l, D(2027, 1, 10));
        Play(l, D(2027, 1, 11));                    // seri 2

        // 12'si atlandı, 13'ünde dönüldü
        DailyDate bugun = D(2027, 1, 13);
        bool geri = DailyStreak.Observe(l, Utc(bugun));
        Assert.AreEqual(StreakChange.FreezeUsed, DailyStreak.Reconcile(l, bugun, geri));

        Assert.AreEqual(2, l.Current, "numune seriyi korumalı");
        Assert.IsTrue(l.FreezeNoticePending, "bilgi bekliyor olmalı");
        Assert.IsFalse(DailyStreak.FreezeAvailable(l, bugun), "ocak ayının hakkı harcandı");

        // Bugünü çözünce seri KALDIĞI yerden sürer (3)
        Assert.AreEqual(StreakChange.Advanced, DailyStreak.RecordSolve(l, bugun, bugun, geri));
        Assert.AreEqual(3, l.Current);
        Assert.AreEqual(3, l.Longest);
    }

    [Test]
    public void AyIcindeIkinciAtlama_NumuneYok_SeriSifirlanir_EnUzunKalir()
    {
        StreakLedger l = new StreakLedger();
        Play(l, D(2027, 1, 3));
        Play(l, D(2027, 1, 4));
        Play(l, D(2027, 1, 5));                     // seri 3
        Play(l, D(2027, 1, 7), solve: false);       // 6'sı atlandı -> numune (ocak)
        Play(l, D(2027, 1, 7));                     // seri 4
        Assert.AreEqual(4, l.Current);

        // 8'i atlandı, 9'unda dönüldü: ocak numunesi harcanmıştı
        DailyDate bugun = D(2027, 1, 9);
        bool geri = DailyStreak.Observe(l, Utc(bugun));
        Assert.AreEqual(StreakChange.Broken, DailyStreak.Reconcile(l, bugun, geri));
        Assert.AreEqual(0, l.Current);
        Assert.AreEqual(4, l.Longest, "en uzun seri korunur");

        // Bugünü çözünce yeni seri 1'den
        DailyStreak.RecordSolve(l, bugun, bugun, geri);
        Assert.AreEqual(1, l.Current);
        Assert.AreEqual(4, l.Longest);
    }

    [Test]
    public void IkiGunAtlama_NumuneVarOlsaBile_SeriSifirlanir()
    {
        StreakLedger l = new StreakLedger();
        Play(l, D(2027, 1, 10));
        Play(l, D(2027, 1, 11));                    // seri 2

        DailyDate bugun = D(2027, 1, 14);           // 12 ve 13 atlandı
        bool geri = DailyStreak.Observe(l, Utc(bugun));
        Assert.AreEqual(StreakChange.Broken, DailyStreak.Reconcile(l, bugun, geri));
        Assert.AreEqual(0, l.Current);
        Assert.AreEqual(2, l.Longest);
        Assert.IsTrue(DailyStreak.FreezeAvailable(l, bugun), "numune BOŞA harcanmamalı");
        Assert.IsFalse(l.FreezeNoticePending);
    }

    [Test]
    public void Numune_AyBasinaBir_Birikmez()
    {
        StreakLedger l = new StreakLedger();
        Play(l, D(2027, 1, 20));
        Play(l, D(2027, 1, 22), solve: false);      // 21 atlandı: ocak numunesi
        Assert.AreEqual(1, l.FreezeMonths.Count);
        Play(l, D(2027, 1, 22));

        // Şubat: tek atlama yine korunur (ay değişti, hak yenilendi)
        Play(l, D(2027, 2, 1), solve: false);       // 23..31 atlandı -> kopar
        Assert.AreEqual(0, l.Current);

        StreakLedger m = new StreakLedger();
        Play(m, D(2027, 2, 3));
        Play(m, D(2027, 2, 5), solve: false);       // 4 atlandı: şubat numunesi
        Assert.AreEqual(StreakChange.None, Play(m, D(2027, 2, 5), solve: false));
        Play(m, D(2027, 2, 5));
        Assert.AreEqual(2, m.Current);

        // Mart: tek hak. İlk atlama korunur, aynı ayda ikincisi kopartır
        // (kullanılmayan önceki ay haklarının birikmediği de buradan görülür).
        StreakLedger n = new StreakLedger();
        Play(n, D(2027, 3, 1));
        Play(n, D(2027, 3, 3));                     // 2'si atlandı: mart numunesi
        Assert.AreEqual(1, n.FreezeMonths.Count);
        Play(n, D(2027, 3, 5));                     // 4'ü atlandı, hak yok -> kopar
        Assert.AreEqual(1, n.Current, "ikinci atlama aynı ayda korunamaz (seri 1'den yeniden)");
    }

    [Test]
    public void NumuneAyiAtlananGununAyidir_AySonuAtlamasi()
    {
        StreakLedger l = new StreakLedger();
        Play(l, D(2027, 1, 30));
        // 31'i atlandı, 1 Şubat'ta dönüldü: kapatılan gün 31 Ocak -> ocak hakkı
        DailyDate bugun = D(2027, 2, 1);
        bool geri = DailyStreak.Observe(l, Utc(bugun));
        Assert.AreEqual(StreakChange.FreezeUsed, DailyStreak.Reconcile(l, bugun, geri));
        Assert.IsTrue(l.FreezeMonths.Contains(DailyStreak.MonthKey(D(2027, 1, 31))));
        Assert.IsFalse(l.FreezeMonths.Contains(DailyStreak.MonthKey(bugun)));
    }

    [Test]
    public void Reconcile_AyniGunTekrar_BirSeyDegistirmez()
    {
        StreakLedger l = new StreakLedger();
        Play(l, D(2027, 1, 10));
        DailyDate bugun = D(2027, 1, 12);

        Assert.AreEqual(StreakChange.FreezeUsed, DailyStreak.Reconcile(l, bugun, false));
        Assert.AreEqual(StreakChange.None, DailyStreak.Reconcile(l, bugun, false));
        Assert.AreEqual(1, l.Current);
        Assert.AreEqual(1, l.FreezeMonths.Count);
    }

    [Test]
    public void ArsivCozumu_TakvimiDoldurur_SeriyiDegistirmez()
    {
        StreakLedger l = new StreakLedger();
        DailyDate bugun = D(2027, 3, 10);
        Play(l, D(2027, 3, 9));
        Play(l, bugun);                             // seri 2

        StreakChange c = DailyStreak.RecordSolve(l, D(2027, 2, 14), bugun, false);

        Assert.AreEqual(StreakChange.None, c);
        Assert.AreEqual(2, l.Current);
        Assert.AreEqual(2, l.Longest);
        Assert.IsTrue(DailyStreak.IsSolved(l, D(2027, 2, 14)), "takvim dolmalı");
        Assert.AreEqual(D(2027, 3, 10), l.Last, "son gün oynanmaz");
    }

    [Test]
    public void ArsivCozumu_SeriYokken_SeriBaslatmaz()
    {
        StreakLedger l = new StreakLedger();
        DailyStreak.RecordSolve(l, D(2027, 2, 14), D(2027, 3, 10), false);

        Assert.AreEqual(0, l.Current);
        Assert.IsFalse(l.HasLast);
        Assert.IsTrue(DailyStreak.IsSolved(l, D(2027, 2, 14)));
    }

    [Test]
    public void GeriAlinmisSaat_SeriIlerlemez_TakvimDolar_NumuneHarcanmaz()
    {
        StreakLedger l = new StreakLedger();
        Play(l, D(2027, 1, 10));                    // MaxSeenUtc = 10 Ocak 12:00
        long enIleri = l.MaxSeenUtc;

        // Saati 3 gün geri al (11 Ocak yerine 7 Ocak) ve sonra "ertesi" güne ilerlet
        DailyDate sahte = D(2027, 1, 12);           // aslında 2 gün atlanmış gibi
        long geriUtc = Utc(D(2027, 1, 7));
        bool geri = DailyStreak.Observe(l, geriUtc);

        Assert.IsTrue(geri, "1 saatten fazla geri");
        Assert.AreEqual(enIleri, l.MaxSeenUtc, "en ileri zaman geriye çekilmez");

        // Numune harcanmaz, seri kopmaz
        Assert.AreEqual(StreakChange.None, DailyStreak.Reconcile(l, sahte, geri));
        Assert.AreEqual(1, l.Current);
        Assert.AreEqual(0, l.FreezeMonths.Count);

        // Bulmaca çözülür: takvim dolar, seri ilerlemez
        Assert.AreEqual(StreakChange.None, DailyStreak.RecordSolve(l, sahte, sahte, geri));
        Assert.AreEqual(1, l.Current);
        Assert.IsTrue(DailyStreak.IsSolved(l, sahte));
    }

    [Test]
    public void GeriAlma_BirSaatPayiIcindeyse_Sayilmaz()
    {
        StreakLedger l = new StreakLedger();
        l.MaxSeenUtc = 1_000_000;

        Assert.IsFalse(DailyStreak.IsRolledBack(l, 1_000_000 - 3600), "tam 1 saat pay içinde");
        Assert.IsTrue(DailyStreak.IsRolledBack(l, 1_000_000 - 3601), "1 saat 1 sn geri");
    }

    [Test]
    public void SaatDilimiDegisimi_SeriyiBozmaz()
    {
        // Batıya yolculuk: yerel takvim günü BİR GERİ gider ama UTC ilerler.
        StreakLedger l = new StreakLedger();
        Play(l, D(2027, 1, 10));                    // yerel 10 Ocak, UTC 10 Ocak 12:00
        Play(l, D(2027, 1, 11));                    // seri 2, UTC 11 Ocak 12:00

        DailyDate yerel = D(2027, 1, 11);           // uçak: yerel gün hâlâ 11
        long utc = Utc(D(2027, 1, 12), 2);          // ama UTC ilerledi
        bool geri = DailyStreak.Observe(l, utc);

        Assert.IsFalse(geri, "UTC ilerledi: geri alma sayılmaz");
        Assert.AreEqual(StreakChange.None, DailyStreak.Reconcile(l, yerel, geri));
        Assert.AreEqual(2, l.Current);

        // Yerel gün 10'a düşse bile (yaklaşık) seri kopmaz ve bozulmaz
        DailyDate dahaGeri = D(2027, 1, 10);
        Assert.AreEqual(StreakChange.None, DailyStreak.Reconcile(l, dahaGeri, false));
        Assert.AreEqual(2, l.Current);
        Assert.AreEqual(StreakChange.None, DailyStreak.RecordSolve(l, dahaGeri, dahaGeri, false),
            "zaten işlenmiş günden geriye gidince seri artmaz");
        Assert.AreEqual(2, l.Current);

        // Ertesi gün normal sürer
        DailyDate ertesi = D(2027, 1, 12);
        Assert.AreEqual(StreakChange.Advanced, Play(l, ertesi));
        Assert.AreEqual(3, l.Current);
    }

    [Test]
    public void GelecekTarihliGun_HicbirYoldanAcilmaz_ZatenIslenmez()
    {
        DailyDate bugun = D(2027, 1, 10);
        DailyDate epoch = D(2027, 1, 1);

        Assert.IsFalse(DailyStreak.IsPlayable(bugun.AddDays(1), bugun, epoch));
        Assert.IsFalse(DailyStreak.IsPlayable(bugun.AddDays(400), bugun, epoch));
        Assert.IsTrue(DailyStreak.IsPlayable(bugun, bugun, epoch));

        StreakLedger l = new StreakLedger();
        Assert.AreEqual(StreakChange.None, DailyStreak.RecordSolve(l, bugun.AddDays(3), bugun, false));
        Assert.AreEqual(0, l.Solved.Count, "gelecek günün çözümü deftere işlenmez");
    }

    [Test]
    public void EpochKurali_GecmisGunEpochtanOnceKilitli_BugunHerZamanAcik()
    {
        DailyDate epoch = D(2027, 1, 1);

        // Bugün epoch'tan ÖNCE (3.2 davranışı): bugün oynanır, öncesi kilitli
        DailyDate once = D(2026, 12, 15);
        Assert.IsTrue(DailyStreak.IsPlayable(once, once, epoch));
        Assert.IsFalse(DailyStreak.IsPlayable(once.AddDays(-1), once, epoch));

        // Bugün epoch'tan sonra: epoch ve sonrası serbest, öncesi kilitli
        DailyDate sonra = D(2027, 2, 1);
        Assert.IsTrue(DailyStreak.IsPlayable(epoch, sonra, epoch));
        Assert.IsTrue(DailyStreak.IsPlayable(D(2027, 1, 20), sonra, epoch));
        Assert.IsFalse(DailyStreak.IsPlayable(epoch.AddDays(-1), sonra, epoch));
    }

    // ===================================================== köprü katmanı

    [Test]
    public void Kopru_ArdisikGunler_KayitaYazilir_VeYenidenYuklenince_Kalir()
    {
        UseClock(D(2027, 1, 10), Utc(D(2027, 1, 10)));
        Solve(D(2027, 1, 10));
        SetClock(D(2027, 1, 11), Utc(D(2027, 1, 11)));
        Solve(D(2027, 1, 11));

        string ham = SaveService.ExportRaw();
        SaveService.ImportRaw(ham);                 // diskten yeniden okunmuş gibi

        SaveData d = SaveService.Data;
        Assert.AreEqual(2, d.streakCurrent);
        Assert.AreEqual(2, d.streakLongest);
        Assert.AreEqual("2027-01-11", d.streakLastDay);
        CollectionAssert.AreEquivalent(new[] { "2027-01-10", "2027-01-11" }, d.dailySolvedDays);
        Assert.AreEqual(Utc(D(2027, 1, 11)), d.latestUtcSeconds);
    }

    [Test]
    public void Kopru_TekAtlama_NumuneOtomatik_BilgiBirKezGosterilir()
    {
        UseClock(D(2027, 1, 10), Utc(D(2027, 1, 10)));
        Solve(D(2027, 1, 10));

        SetClock(D(2027, 1, 12), Utc(D(2027, 1, 12)));      // 11'i atlandı
        Refresh();

        SaveData d = SaveService.Data;
        Assert.AreEqual(1, d.streakCurrent, "seri korundu");
        CollectionAssert.Contains(d.freezeUsedMonths, "2027-01");
        Assert.IsFalse((bool)Reflect.Prop("DailyProgress", "FreezeAvailableThisMonth"));

        Assert.IsTrue(Reflect.Call<bool>("DailyProgress", "ConsumeFreezeNotice"), "ilk çağrı true");
        Assert.IsFalse(Reflect.Call<bool>("DailyProgress", "ConsumeFreezeNotice"), "ikinci çağrı false");

        // Bilgi kapandıktan sonra da numune harcanmış KALIR
        Assert.IsFalse((bool)Reflect.Prop("DailyProgress", "FreezeAvailableThisMonth"));
    }

    [Test]
    public void Kopru_GeriAlinmisSaat_SeriIlerlemez_NumuneHarcanmaz_TakvimDolar()
    {
        UseClock(D(2027, 1, 10), Utc(D(2027, 1, 10)));
        Solve(D(2027, 1, 10));
        long enIleri = SaveService.Data.latestUtcSeconds;

        // Kullanıcı saati 5 gün geri çekti, sonra "bugün"ün bulmacasını çözdü
        SetClock(D(2027, 1, 5), Utc(D(2027, 1, 5)));
        Refresh();
        Assert.IsTrue((bool)Reflect.Prop("DailyProgress", "ClockRolledBack"));

        Solve(D(2027, 1, 5));

        SaveData d = SaveService.Data;
        Assert.AreEqual(1, d.streakCurrent, "seri ilerlememeli");
        Assert.AreEqual("2027-01-10", d.streakLastDay);
        Assert.AreEqual(0, d.freezeUsedMonths.Count, "numune harcanmamalı");
        CollectionAssert.Contains(d.dailySolvedDays, "2027-01-05", "takvim yine dolar");
        Assert.AreEqual(enIleri, d.latestUtcSeconds, "en ileri zaman geri çekilmez");
    }

    [Test]
    public void Kopru_GeriAlinmisSaat_Duzelince_SeriTekrarIlerler()
    {
        UseClock(D(2027, 1, 10), Utc(D(2027, 1, 10)));
        Solve(D(2027, 1, 10));

        SetClock(D(2027, 1, 5), Utc(D(2027, 1, 5)));
        Refresh();
        Assert.IsTrue((bool)Reflect.Prop("DailyProgress", "ClockRolledBack"));

        SetClock(D(2027, 1, 11), Utc(D(2027, 1, 11)));
        Solve(D(2027, 1, 11));

        Assert.IsFalse((bool)Reflect.Prop("DailyProgress", "ClockRolledBack"));
        Assert.AreEqual(2, SaveService.Data.streakCurrent);
    }

    [Test]
    public void Kopru_ArsivCozumu_SeriyiDegistirmez()
    {
        UseClock(D(2027, 3, 10), Utc(D(2027, 3, 10)));
        Solve(D(2027, 3, 10));
        Solve(D(2027, 2, 1));                       // arşiv

        SaveData d = SaveService.Data;
        Assert.AreEqual(1, d.streakCurrent);
        Assert.AreEqual("2027-03-10", d.streakLastDay);
        CollectionAssert.Contains(d.dailySolvedDays, "2027-02-01");
    }

    [Test]
    public void Kopru_GelecekGunCozumu_Islenmez()
    {
        UseClock(D(2027, 3, 10), Utc(D(2027, 3, 10)));
        Solve(D(2027, 3, 11));

        Assert.AreEqual(0, SaveService.Data.dailySolvedDays.Count);
        Assert.IsFalse((bool)Reflect.Call("DailyProgress", "IsPlayable", D(2027, 3, 11)));
    }

    [Test]
    public void Kopru_GunDurumlari()
    {
        UseClock(D(2027, 3, 10), Utc(D(2027, 3, 10)));
        Solve(D(2027, 3, 5));

        Func<DailyDate, string> durum = g => Reflect.Call("DailyProgress", "StateOf", g).ToString();

        Assert.AreEqual("Today", durum(D(2027, 3, 10)));
        Assert.AreEqual("Solved", durum(D(2027, 3, 5)));
        Assert.AreEqual("Missed", durum(D(2027, 3, 6)));
        Assert.AreEqual("Locked", durum(D(2027, 3, 11)), "gelecek");
        Assert.AreEqual("Locked", durum(D(2026, 12, 31)), "epoch öncesi");

        Solve(D(2027, 3, 10));
        Assert.AreEqual("TodaySolved", durum(D(2027, 3, 10)));
    }

    [Test]
    public void Kopru_DevHelpers_SeriSifirlar_NumuneYeniler()
    {
        UseClock(D(2027, 1, 10), Utc(D(2027, 1, 10)));
        Solve(D(2027, 1, 10));
        SetClock(D(2027, 1, 12), Utc(D(2027, 1, 12)));
        Refresh();
        Assert.IsFalse((bool)Reflect.Prop("DailyProgress", "FreezeAvailableThisMonth"));

        Reflect.Call("DailyProgress", "DevRenewFreeze");
        Assert.IsTrue((bool)Reflect.Prop("DailyProgress", "FreezeAvailableThisMonth"));

        Reflect.Call("DailyProgress", "DevResetStreak");
        Assert.AreEqual(0, SaveService.Data.streakCurrent);
        Assert.AreEqual(1, SaveService.Data.streakLongest, "en uzun seri korunur");
        Assert.AreEqual(1, SaveService.Data.dailySolvedDays.Count, "çözülen günler korunur");
    }

    // ===================================================== kayıt sürüm 8

    [Test]
    public void KayitGocu_Surum7_GuncelSurumeGeciyorVeEskiVeriKaliyor()
    {
        SaveService.ImportRaw(
            "{\"saveVersion\":7,\"playerName\":\"Marie\",\"totalSynthesis\":678," +
            "\"maxLevelUnlocked\":5,\"xp\":321,\"researchPoints\":40," +
            "\"discoveredRecipes\":[\"a\",\"b\",\"c\"],\"levelStars\":[7,3,1]}");

        SaveData d = SaveService.Data;

        Debug.Log($"{Tag}: surum={d.saveVersion} ad=\"{d.playerName}\" xp={d.xp} " +
                  $"gun={d.dailySolvedDays.Count} seri={d.streakCurrent}");

        Assert.GreaterOrEqual(SaveService.CurrentVersion, 9);
        Assert.AreEqual(SaveService.CurrentVersion, d.saveVersion);
        Assert.AreEqual("Marie", d.playerName);
        Assert.AreEqual(678, d.totalSynthesis);
        Assert.AreEqual(5, d.maxLevelUnlocked);
        Assert.AreEqual(321, d.xp);
        Assert.AreEqual(40, d.researchPoints);
        Assert.AreEqual(3, d.discoveredRecipes.Count);
        CollectionAssert.AreEqual(new[] { 7, 3, 1 }, d.levelStars);

        Assert.IsNotNull(d.dailySolvedDays);
        Assert.AreEqual(0, d.dailySolvedDays.Count, "geriye dönük doldurma YOK");
        Assert.IsNotNull(d.freezeUsedMonths);
        Assert.AreEqual(0, d.freezeUsedMonths.Count);
        Assert.AreEqual(0, d.streakCurrent);
        Assert.AreEqual(0, d.streakLongest);
        Assert.AreEqual("", d.streakLastDay);
        Assert.AreEqual(0, d.latestUtcSeconds);
        Assert.AreEqual(0, d.freezeNoticePending);
    }

    [Test]
    public void KayitGocu_Surum8Kaydi_GidisDonus_AlanlariKoruyor()
    {
        SaveService.ImportRaw(
            "{\"saveVersion\":8,\"dailySolvedDays\":[\"2027-01-10\",\"2027-01-11\"]," +
            "\"streakCurrent\":2,\"streakLongest\":9,\"streakLastDay\":\"2027-01-11\"," +
            "\"freezeUsedMonths\":[\"2027-01\"],\"latestUtcSeconds\":1800000000,\"freezeNoticePending\":1}");

        SaveData d = SaveService.Data;
        Assert.AreEqual(2, d.dailySolvedDays.Count);
        Assert.AreEqual(2, d.streakCurrent);
        Assert.AreEqual(9, d.streakLongest);
        Assert.AreEqual("2027-01-11", d.streakLastDay);
        CollectionAssert.AreEqual(new[] { "2027-01" }, d.freezeUsedMonths);
        Assert.AreEqual(1800000000L, d.latestUtcSeconds);
        Assert.AreEqual(1, d.freezeNoticePending);
    }

    [Test]
    public void KayitOnarimi_BozukSeriAlanlari_DuzeltilirCokmez()
    {
        SaveService.ImportRaw(
            "{\"saveVersion\":8,\"dailySolvedDays\":[\"2027-01-10\",\"\",\"2027-01-10\"]," +
            "\"streakCurrent\":-4,\"streakLongest\":-1,\"latestUtcSeconds\":-7,\"freezeNoticePending\":5}");

        SaveData d = SaveService.Data;
        Assert.AreEqual(0, d.streakCurrent);
        Assert.AreEqual(0, d.streakLongest);
        Assert.AreEqual(0, d.latestUtcSeconds);
        Assert.AreEqual(1, d.freezeNoticePending, "0/1 aralığına kırpılır");
        CollectionAssert.AreEqual(new[] { "2027-01-10" }, d.dailySolvedDays, "boş ve yinelenen girdi atılır");

        SaveService.ImportRaw("{\"saveVersion\":8,\"streakCurrent\":6,\"streakLongest\":2}");
        Assert.AreEqual(6, SaveService.Data.streakLongest, "en uzun seri şimdikinden küçük olamaz");
    }

    [Test]
    public void BozukTarihMetni_KoprudeYutulur_SeriCokmez()
    {
        SaveService.ImportRaw(
            "{\"saveVersion\":8,\"streakCurrent\":3,\"streakLongest\":3,\"streakLastDay\":\"yarın\"," +
            "\"dailySolvedDays\":[\"abc\",\"2027-13-40\"],\"freezeUsedMonths\":[\"zzz\"]}");

        UseClock(D(2027, 1, 10), Utc(D(2027, 1, 10)));
        Assert.DoesNotThrow(Refresh);
        Assert.DoesNotThrow(() => Solve(D(2027, 1, 10)));
    }
}
