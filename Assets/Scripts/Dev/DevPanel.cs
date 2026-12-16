#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Text;
using Nexum.Daily;
using Nexum.Notify;
using UnityEngine;

/// <summary>
/// GELİŞTİRİCİ PANELİ (2.3 eki) — cihazda ilerlemeyi elle ayarlamak için.
///
/// <b>Neden var.</b> XP, rütbe, yıldız ve rozet ekranlarını cihazda görmek
/// için oyunu baştan oynamak gerekiyordu: Nobel Adayı rütbesi 4000 XP, yani
/// bugünkü içeriğin tamamı. "Rozet duvarı dolu hâlde nasıl duruyor" sorusu
/// bir saatlik oyun demekti. Panel kaydı ayarlar, oyunu oynar gibi yapmaz.
///
/// <b>YAYINDA YOK.</b> Dosyanın tamamı
/// <c>#if UNITY_EDITOR || DEVELOPMENT_BUILD</c> içinde. Yayın paketi
/// Development Build KAPALI alındığı için ikisi de tanımsızdır ve sınıf
/// derlenmez. Bu iddia APK açmadan ölçülüyor: <see cref="NexumTestGates"/>
/// player derlemesinin tanımlı sembollerini okuyor, <c>NexumValidation.Run</c>
/// de onu çağırıyor — sembol açıkken FAIL.
///
/// <b>SAHNEYE EKLENMEZ.</b> <c>BackButtonHandler</c> / <c>AppBootstrap</c>
/// kalıbı: <c>RuntimeInitializeOnLoadMethod</c> ile gizli kalıcı bir obje
/// kurulur ve arayüz IMGUI ile çizilir. Gerekçe teknik: sahneye obje
/// koymak ya da bir kurucu yazmak, scripti derlenmeyen yayın sürümünde
/// <b>missing script</b> taşıyan bir sahne bırakırdı (validator da FAIL
/// verirdi). Kayıtlı sahnede panelden hiçbir iz yok.
///
/// <b>AÇILIŞ: logoya 5 kez dokunma</b> (3 saniye içinde). Logo iki sahnede
/// de <c>Logo</c> adında; dokunuş onun rect'inin içinde sayılır, yani oyun
/// içi bir butona basmak sayacı ilerletmez. Sayaç pencere dolunca sıfırlanır.
///
/// <b>ÇİFTLİK VE ÖMÜR BOYU SAYAÇLARI DELMEZ.</b> Panel YALNIZCA şu alanları
/// yazar: <c>xp</c>, <c>unlockedLevel</c> / <c>maxLevelUnlocked</c>,
/// <c>levelStars[i]</c>, <c>badges</c>. Dokunmadıkları ve NEDEN:
///   - <c>levelXpGranted</c> / <c>quizXpAwarded</c> / <c>quizXpPaid</c>:
///     çiftlik defterleri. Panel XP'yi doğrudan yazdığı için defterler
///     olduğu gibi kalır — yani panelle 4000 XP'ye çıkmak, aynı bölümü
///     tekrar bitirince XP kazanılmasını SAĞLAMAZ.
///   - <c>totalSynthesis</c> / <c>totalAccidents</c> / <c>quizCorrect</c> /
///     <c>quizAttempts</c> / <c>discoveredRecipes</c>: ömür boyu sayaçlar,
///     yalnızca kesinleşmiş eylemle artar (CLAUDE.md kuralı).
///   - Rozet verme <see cref="Badges.TryEarn"/> üzerinden: <c>available</c>
///     bayrağı kapalı rozet panelden de kazanılamaz, yoksa oyunun
///     üretemeyeceği bir kayıt doğardı.
/// "Kaydı sıfırla" <see cref="SaveService.ResetAll"/> çağırır — paneldeki
/// tek yıkıcı düğme, iki adımlı onayla.
///
/// Kullanım notu: <c>docs/STATUS.md</c>.
/// </summary>
public static class DevPanel
{
    public const string Tag = "NEXUM_DEVPANEL";

    /// <summary>Paneli açan dokunuş sayısı ve penceresi.</summary>
    private const int GerekenDokunus = 5;
    private const float DokunusPenceresi = 3f;

    /// <summary>IMGUI mantıksal genişliği; ölçek ekran genişliğinden gelir.</summary>
    private const float MantiksalGenislik = 540f;

    public static bool Acik { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Install()
    {
        GameObject host = new GameObject("DevPanel")
        {
            hideFlags = HideFlags.HideAndDontSave
        };
        host.AddComponent<Runner>();
        Object.DontDestroyOnLoad(host);
        Debug.Log($"{Tag}: kuruldu (logoya {GerekenDokunus} kez dokun)");
    }

    public static void Ac()
    {
        Acik = true;
        Debug.Log($"{Tag}: açıldı");
    }

    public static void Kapat()
    {
        Acik = false;
        SaveService.Flush();
    }

    // ============================================ KAYIT YAZMA (TEK NOKTA)
    // Arayüzden AYRI duruyorlar ki ölçülebilsinler: PlayMode testi IMGUI
    // çizmeden bunları çağırıp "hangi alanlar değişti" sorusunu sorabiliyor
    // (DevPanelTests). Arayüzün içine gömülü bir yazma, "çiftlik defterine
    // dokunmuyor" iddiasını kanıtlanamaz bırakırdı.

    /// <summary>
    /// XP'yi DOĞRUDAN yazar. Çiftlik defterlerine (<c>levelXpGranted</c>,
    /// <c>quizXpAwarded</c>, <c>quizXpPaid</c>) DOKUNMAZ: kazanma yolları
    /// taklit edilmez, yalnızca sayı ayarlanır. Bu yüzden panelle 4000 XP'ye
    /// çıkmak, aynı bölümü tekrar bitirince XP kazandırmaz.
    /// </summary>
    public static void XpYaz(int xp)
    {
        SaveService.Data.xp = Mathf.Max(0, xp);
        Yaz();
        Debug.Log($"{Tag}: xp={SaveService.Data.xp} rütbe={ProgressionService.RankIndex + 1}");
    }

    /// <summary>
    /// Araştırma Puanı BAKİYESİNİ doğrudan yazar (2.6). Defterlere ve
    /// alınmış basamaklara DOKUNMAZ; bu yüzden panelle yazılan bakiye
    /// "bakiye + harcanan = defterlerden türeyen" değişmezini bilerek
    /// bozar — cihazda donanım ekranını denemek için. Değişmezi geri
    /// kurmak için <see cref="RpDefterdenKur"/>.
    /// </summary>
    public static void RpYaz(int rp)
    {
        SaveService.Data.researchPoints = Mathf.Max(0, rp);
        Yaz();
        Debug.Log($"{Tag}: rp={SaveService.Data.researchPoints}");
    }

    /// <summary>Bakiyeyi defterlerden yeniden kurar (türev − harcanan).</summary>
    public static void RpDefterdenKur()
    {
        int bakiye = ResearchService.Reconcile(ProgressionBootstrap.RecipeCount());
        Yaz();
        Debug.Log($"{Tag}: rp defterden kuruldu -> {bakiye}");
    }

    /// <summary>
    /// Alınmış tüm yükseltmeleri sıfırlar ve bakiyeyi defterlerden yeniden
    /// kurar (iade DEĞİL: oyunda iade yok, bu yalnızca geliştirici aracı).
    /// </summary>
    public static void YukseltmeleriSifirla()
    {
        UpgradeService.ResetAll(ProgressionBootstrap.RecipeCount());
        Yaz();
        Debug.Log($"{Tag}: yukseltmeler sifirlandi, rp={ResearchService.Balance}");
    }

    /// <summary>Kaç bölüm açık olacak (1..bölüm sayısı).</summary>
    public static void BolumAc(int acikSayisi)
    {
        SaveService.Data.maxLevelUnlocked = acikSayisi;
        SaveService.Data.unlockedLevel = acikSayisi - 1;
        Yaz();

        // Sınıra kırpma TEK YERDE: StatsIntegrity. Panel kendi kırpma
        // kuralını yazmaz, yoksa aynı kuralın iki kaynağı olur.
        int onarilan = StatsIntegrity.Repair();
        if (onarilan > 0) SaveService.Flush();

        Debug.Log($"{Tag}: açık bölüm={SaveService.Data.maxLevelUnlocked} " +
                  $"(onarılan {onarilan})");
    }

    /// <summary>
    /// Bölümün yıldız maskesini yazar. <c>StarService.Record</c> maskeyi
    /// yalnızca OR ile biriktirir (kazanılmış yıldız düşmez) — panelin bit
    /// KALDIRABİLMESİ gerektiği için listeye doğrudan yazılır.
    /// </summary>
    public static void YildizMaskesi(int bolum, int maske)
    {
        if (bolum < 0) return;

        List<int> liste = SaveService.Data.levelStars;
        while (liste.Count <= bolum) liste.Add(0);
        liste[bolum] = StarRules.Sanitize(maske);
        Yaz();
        Debug.Log($"{Tag}: bölüm {bolum + 1} yıldız maskesi={liste[bolum]}");
    }

    /// <summary>
    /// Bölümün EN İYİ HAMLE sayısını yazar. <c>StarService.Record</c> bu
    /// değeri yalnızca MIN ile günceller (daha kötü sonuç iyiyi
    /// bozmaz) — panelin istediği değeri yazabilmesi gerektiği için
    /// listeye doğrudan yazılıyor, <see cref="YildizMaskesi"/>'ndeki
    /// aynı gerekçe.
    ///
    /// 0 yazmak "hiç bitirilmemiş" demektir (harita düğümü en iyi hamle
    /// satırını gizler).
    /// </summary>
    public static void EnIyiHamle(int bolum, int hamle)
    {
        if (bolum < 0) return;

        List<int> liste = SaveService.Data.levelBestMoves;
        while (liste.Count <= bolum) liste.Add(0);
        liste[bolum] = Mathf.Max(0, hamle);
        Yaz();
        Debug.Log($"{Tag}: bölüm {bolum + 1} en iyi hamle={liste[bolum]}");
    }

    /// <summary>
    /// BÖLÜM HARİTASI HAZIR DURUMLARI (2.5). Harita üç farklı oyuncuda
    /// farklı görünüyor; cihaz render'ları ve elle bakmak için o
    /// durumları tek dokunuşla kurar.
    ///
    ///   0 YENİ      : hiçbir bölüm bitmemiş, yalnızca 1. bölüm açık
    ///   1 ORTA      : ilk üç bölüm bitmiş (yıldızlar eksik), 4. açık
    ///   2 BİTMİŞ    : hepsi bitmiş, yıldızlar EKSİK (kahraman kart
    ///                 "yıldızları tamamla" diyor)
    ///   3 ÜÇ YILDIZ : hepsi ★★★ (kahraman kart haritayı açıyor)
    ///
    /// Hamle sayıları sınırdan TÜRETİLİYOR, elle yazılmıyor: sınır
    /// değişince hazır durum da birlikte değişir.
    /// </summary>
    public static void HaritaDurumu(int hangi)
    {
        int bolumSayisi = StatsIntegrity.LevelCount();
        if (bolumSayisi <= 0) return;

        int biten;
        switch (hangi)
        {
            case 0: biten = 0; break;
            case 1: biten = Mathf.Min(3, bolumSayisi); break;
            default: biten = bolumSayisi; break;
        }

        BolumAc(Mathf.Clamp(biten + 1, 1, bolumSayisi));

        for (int i = 0; i < bolumSayisi; i++)
        {
            if (i >= biten)
            {
                YildizMaskesi(i, 0);
                EnIyiHamle(i, 0);
                continue;
            }

            int sinir = StarRules.MoveLimit(i);

            if (hangi >= 3)
            {
                YildizMaskesi(i, StarRules.All);
                EnIyiHamle(i, Mathf.Max(1, sinir - 4));
                continue;
            }

            // Eksik yıldız deseni bölüme göre dönüyor: haritada bir
            // yıldızlı, iki yıldızlı ve üç yıldızlı düğüm aynı ekranda
            // görünsün (render'ın işi).
            int desen = i % 3;
            int maske = StarRules.Complete;
            if (desen >= 1) maske |= StarRules.UnderMoveLimit;
            if (desen >= 2) maske |= StarRules.NoHelp;

            YildizMaskesi(i, maske);
            EnIyiHamle(i, StarRules.Has(maske, StarRules.UnderMoveLimit)
                          ? Mathf.Max(1, sinir - 4)
                          : sinir + 6);
        }

        Debug.Log($"{Tag}: harita durumu={hangi} biten={biten}/{bolumSayisi}");
    }

    /// <summary>
    /// Rozeti verir / geri alır. VERME <see cref="Badges.TryEarn"/>
    /// üzerinden: <c>available</c> bayrağı kapalı rozet panelden de
    /// kazanılamaz, yoksa oyunun üretemeyeceği bir kayıt doğardı.
    /// </summary>
    public static void RozetAyarla(string anahtar, bool kazanildi)
    {
        if (string.IsNullOrEmpty(anahtar)) return;

        if (kazanildi) Badges.TryEarn(anahtar);
        else SaveService.Data.badges.Remove(anahtar);

        Yaz();
        Debug.Log($"{Tag}: rozet {anahtar} -> {Badges.IsEarned(anahtar)}");
    }

    /// <summary>
    /// LABORATUVARIM: katalogdaki her tarifi keşfedilmiş yapar (vitrin
    /// dolar). Yeni keşif sayısını döndürür.
    ///
    /// <b>XP'YE VE ÇİFTLİK DEFTERLERİNE DOKUNMAZ.</b> Tarif XP'si keşfin
    /// KENDİSİNDEN değil, <c>GridManager</c>'ın birleşme yolundaki ayrı
    /// <c>ProgressionService.AwardRecipeDiscovery</c> çağrısından geliyor;
    /// <c>RecipeBook.Discover</c> yalnızca defteri yazar ve olayını duyurur
    /// (üretimde o olayın abonesi yok). Geriye dönük XP hesabı tarif
    /// SAYISINI okur ama kendi bayrağıyla bir kez koşmuş olur.
    ///
    /// Defteri yazan TEK KAPI yine <c>RecipeBook.Discover</c>: panel
    /// <c>discoveredRecipes</c> listesine elle dokunmaz, yoksa keşif
    /// kuralının (yineleme yok, olay bir kez) ikinci bir kaynağı olurdu.
    /// Bu, panelin yazdığı tek ömür boyu kayıttır ve bilerek: vitrini
    /// cihazda dolu görmek bugün oyunun tamamını oynamak demek.
    /// </summary>
    public static int TumBilesikleriKesfet()
    {
        RecipeCatalog catalog = RecipeCatalog.Load();
        if (catalog == null) return 0;

        int yeni = 0;
        foreach (RecipeCatalog.Entry e in catalog.entries)
        {
            if (RecipeBook.Discover(e.key)) yeni++;
        }

        Yaz();
        Debug.Log($"{Tag}: {yeni} yeni tarif kesfedildi -> " +
                  $"defter {RecipeBook.DiscoveredCount}/{RecipeBook.TotalCount}, " +
                  $"vitrin {Collection.ProducedCount}/{Collection.TotalCount}");
        return yeni;
    }

    /// <summary>
    /// LABORATUVARIM: "görüldü" kaydını siler, yani yeni şişe animasyonu
    /// bütün dolu şişeler için tekrar oynar. ÜRETİM KAYDINA DOKUNMAZ —
    /// hangi bileşiğin üretildiğini tarif defteri söylüyor ve o yerinde
    /// kalır (<c>Collection.ResetSeen</c>).
    /// </summary>
    public static void GorulduKaydiniSifirla()
    {
        Collection.ResetSeen();
        Yaz();
        Debug.Log($"{Tag}: goruldu kaydi sifirlandi -> " +
                  $"{Collection.ProducedCount} sise yeniden oynayacak");
    }

    /// <summary>Rütbe kutlaması bir daha gösterilsin.</summary>
    public static void KutlamayiSifirla()
    {
        SaveService.Data.rankCelebrated = 0;
        Yaz();
    }

    /// <summary>Paneldeki tek yıkıcı işlem; arayüzde iki adımlı onay var.</summary>
    public static void KaydiSifirla()
    {
        SaveService.ResetAll();
        SaveService.Flush();
        Debug.Log($"{Tag}: kayıt sıfırlandı");
    }

    // ============================================== GÜNLÜK BULMACA (3.1)
    // Kayda YAZMAZ: yalnızca seçilen tarihin bulmacasını tarihten üretir ve
    // yazıya döker. Arayüzden ayrı duruyor ki PlayMode testi çağırabilsin.

    /// <summary>
    /// "yyyy-aa-gg" tarihinin bulmacasını üretir, doğrulayıcıdan geçirir ve
    /// okunur metne çevirir. Geçersiz tarihte false döner (üretim yapılmaz).
    /// </summary>
    public static bool GunlukBulmaca(string tarih, out string rapor)
    {
        DailyDate d;
        if (!DailyDate.TryParse(tarih == null ? null : tarih.Trim(), out d))
        {
            rapor = "tarih geçersiz — yyyy-aa-gg bekleniyor";
            return false;
        }

        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        DailyResult r = DailyService.Generate(d);
        sw.Stop();

        List<string> sorun = DailyVerifier.Verify(r.Puzzle, DailyService.Catalog());
        rapor = GunlukBulmacaMetni(r, sw.ElapsedMilliseconds, sorun);
        Debug.Log($"{Tag}: günlük bulmaca {r.Puzzle.Summary()} özet={r.Puzzle.Digest()} " +
                  $"deneme={r.Attempts} süre={sw.ElapsedMilliseconds}ms sorun={sorun.Count}");
        return true;
    }

    // ---- Bulmaca ekranları (3.2): hub kartı 3.3'te açılacak; ekranlara
    // YALNIZCA buradan girilir. Bulmaca modu kayda hiçbir şey yazmaz.

    // Izgarasız tür Game sahnesindeyken istenirse ana menü yüklenir ve panel
    // sahne gelince açılır (panel yalnızca MainMenu'de kurulu).
    // ------------------------------------------------- SAHTE SAAT (3.3)

    /// <summary>
    /// Sahte saatin gerçek saate göre kaydırması, GÜN olarak. 0 = gerçek saat.
    /// Yalnızca bu panel yazar; <see cref="DailyClock.Current"/> kaydırmalı bir
    /// saate çevrilir, <b>kayda hiçbir şey yazılmaz</b> (seri/numune mantığı
    /// gerçek kuralla çalışır: geri kaydırma <c>MaxSeenUtc</c> korumasına takılır).
    /// </summary>
    public static int SaatKaydirmaGunu { get; private set; }

    /// <summary>Saati <paramref name="gun"/> gün kaydırır (göreli).</summary>
    public static void SaatiGunKaydir(int gun)
    {
        SaatKaydirmaGunu += gun;
        SaatiUygula();
    }

    /// <summary>Saati <paramref name="ay"/> ay kaydırır; gün ayın uzunluğuna kırpılır (31 Ocak + 1 ay = 28/29 Şubat).</summary>
    public static void SaatiAyKaydir(int ay)
    {
        DailyDate bugun = DailyClock.LocalToday;
        int toplam = bugun.Year * 12 + (bugun.Month - 1) + ay;
        int yil = toplam / 12;
        int ayNo = toplam % 12 + 1;
        int gun = Mathf.Min(bugun.Day, DailyDate.DaysInMonth(yil, ayNo));

        DailyDate hedef = new DailyDate(yil, ayNo, gun);
        SaatKaydirmaGunu += hedef.UnixDays - bugun.UnixDays;
        SaatiUygula();
    }

    /// <summary>Gerçek saate dön.</summary>
    public static void SaatiGercegeDondur()
    {
        SaatKaydirmaGunu = 0;
        SaatiUygula();
    }

    private static void SaatiUygula()
    {
        IDailyClock sistem = new SystemDailyClock();
        DailyClock.Current = SaatKaydirmaGunu == 0 ? sistem : new ShiftedDailyClock(sistem, SaatKaydirmaGunu);

        // Gün değişti: seri ve numune GERÇEK kuralla uzlaştırılır
        DailyProgress.Refresh();
        Debug.Log($"{Tag}: sahte saat bugün={DailyClock.LocalToday} kaydırma={SaatKaydirmaGunu} gün");
    }

    /// <summary>Seriyi sıfırlar (çözülen günler ve en uzun seri KALIR).</summary>
    public static void SeriyiSifirla()
    {
        DailyProgress.DevResetStreak();
        Debug.Log($"{Tag}: seri sıfırlandı");
    }

    /// <summary>Bugünün ayının Donmuş Numune hakkını yeniler.</summary>
    public static void NumuneyiYenile()
    {
        DailyProgress.DevRenewFreeze();
        Debug.Log($"{Tag}: numune hakkı yenilendi ({DailyClock.LocalToday})");
    }

    /// <summary>Son hatırlatma testinin sonucu (panel gösterir).</summary>
    public static string HatirlatmaRaporu = "";

    /// <summary>
    /// Cihazda deneme (3.5): bir dakika sonra TEK bir test bildirimi planlar. İzin
    /// gerekiyorsa ve verilmemişse önce sistem iznini ister (geliştirici bunu kendisi
    /// başlattı). Gerçek planı DEĞİŞTİRMEZ: bir sonraki yeniden planlama (uygulamaya
    /// dönünce) normal planı yeniden kurar, test bildirimi yine de zaten planlıdır.
    /// </summary>
    public static void TestBildirimiPlanla()
    {
        INotifier n = ReminderService.Notifier;
        if (n == null) { HatirlatmaRaporu = "bildirimci yok"; return; }

        if (n.PermissionRequired && n.Permission != PermissionState.Granted)
        {
            HatirlatmaRaporu = "izin isteniyor...";
            n.RequestPermission(sonuc =>
            {
                if (sonuc == PermissionState.Granted) TestBildirimiKoy(n);
                else HatirlatmaRaporu = "izin verilmedi: test bildirimi planlanmadı";
            });
            return;
        }
        TestBildirimiKoy(n);
    }

    private static void TestBildirimiKoy(INotifier n)
    {
        System.DateTime t = System.DateTime.Now.AddMinutes(1);
        n.Schedule(ReminderTable.IdBase + 90, new DailyDate(t.Year, t.Month, t.Day), t.Hour * 60 + t.Minute,
                   Loc.Get(CodeStrings.ReminderTitle), Loc.Get(CodeStrings.ReminderBodyNeutral));
        HatirlatmaRaporu = $"test bildirimi {t.Hour:00}:{t.Minute:00} için planlandı";
        Debug.Log($"{Tag}: {HatirlatmaRaporu}");
    }

    /// <summary>Gerekçe kartını yeniden denemek için: oturum 2, kart "gösterilmedi", izin sorulmadı.</summary>
    public static void GerekceKartiniSifirla()
    {
        SaveData d = SaveService.Data;
        d.sessionCount = ReminderTable.PromptFromSession;
        d.reminderPromptShown = 0;
        d.reminderEnabled = 0;
        d.notifPermission = 0;
        SaveService.SaveNow();
        ReminderBootstrap.Replan();
        HatirlatmaRaporu = "gerekçe kartı sıfırlandı (ana menüye dönünce çıkar)";
        Debug.Log($"{Tag}: {HatirlatmaRaporu}");
    }

    private static DailyPuzzle bekleyenBulmaca;

    /// <summary>
    /// Seçilen tarihin bulmacasını OYNANIR hâlde açar: ızgara türü Game
    /// sahnesini bulmaca modunda yükler, ızgarasız tür MainMenu'deki paneli açar.
    /// </summary>
    public static bool BulmacaAc(string tarih, out string mesaj)
    {
        DailyDate d;
        if (!DailyDate.TryParse(tarih == null ? null : tarih.Trim(), out d))
        {
            mesaj = "tarih geçersiz — yyyy-aa-gg bekleniyor";
            return false;
        }

        DailyPuzzle p = DailyService.Generate(d).Puzzle;
        mesaj = p.Summary();

        if (PuzzleMode.IsGridType(p.Type))
        {
            bekleyenBulmaca = null;
            return PuzzleMode.Launch(p);
        }

        PuzzlePanel panel = PuzzlePanel.Instance;
        if (panel != null) return panel.Open(p);

        // Game sahnesindeyiz: menüye git, panel orada açılsın
        bekleyenBulmaca = p;
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        mesaj += "  (ana menü yükleniyor)";
        return true;
    }

    /// <summary>
    /// Verilen tarihten SONRAKİ, istenen türdeki ilk günü bulur (en çok 60 gün
    /// ileri). Bulamazsa tarihi olduğu gibi döndürür.
    /// </summary>
    public static string BulmacaTuruBul(string tarih, DailyPuzzleType tur)
    {
        DailyDate d;
        if (!DailyDate.TryParse(tarih == null ? null : tarih.Trim(), out d)) d = DailyService.Today();

        for (int i = 1; i <= 60; i++)
        {
            DailyDate aday = d.AddDays(i);
            if (DailyService.Generate(aday).Puzzle.Type == tur) return aday.ToString();
        }
        return d.ToString();
    }

    private static string GunlukBulmacaMetni(DailyResult r, long ms, List<string> sorun)
    {
        DailyPuzzle p = r.Puzzle;
        DailyCatalog cat = DailyService.Catalog();
        StringBuilder sb = new StringBuilder();

        sb.AppendLine($"{p.Summary()}  (hafta günü {p.Weekday})");
        sb.AppendLine($"özet {p.Digest()}  deneme {r.Attempts}  üretim {ms} ms  " +
                      $"sürüm {p.GeneratorVersion}  katalog {cat.Fingerprint}");

        for (int satir = 0; satir < 4; satir++)
        {
            for (int sutun = 0; sutun < 4; sutun++)
            {
                string ad = p.Board[satir * 4 + sutun];
                string kisa = string.IsNullOrEmpty(ad) ? "." : ad.Replace("Tile_", "");
                sb.Append(kisa.PadRight(5));
            }
            sb.AppendLine();
        }

        foreach (DailyGoalEntry g in p.Goals) sb.AppendLine($"hedef: {g.Tile.Replace("Tile_", "")} x{g.Amount}");

        List<string> yonler = new List<string>();
        foreach (int y in r.Solution) yonler.Add(DailyBoard.DirectionName(y));
        sb.AppendLine("çözüm (yalnızca geliştirici): " + string.Join(" ", yonler));

        if (!string.IsNullOrEmpty(p.HiddenRecipeKey)) sb.AppendLine("gizli tarif: " + p.HiddenRecipeKey);

        if (p.Clue.Count > 0)
        {
            List<string> atom = new List<string>();
            foreach (DailyClueAtom a in p.Clue) atom.Add(a.Element + a.Count);
            sb.AppendLine("ipucu (atom sayımı): " + string.Join(" ", atom));
        }

        for (int i = 0; i < p.Log.Count; i++)
        {
            DailyLogLine l = p.Log[i];
            sb.AppendLine($"kayıt {i + 1}: {l.A.Replace("Tile_", "")} + {l.B.Replace("Tile_", "")} -> " +
                          $"{l.Product.Replace("Tile_", "")}{(i == p.AccidentIndex ? "   <- KAZA" : "")}");
        }

        sb.AppendLine(sorun.Count == 0 ? "doğrulayıcı: SAĞLIKLI" : "doğrulayıcı: " + string.Join(" | ", sorun));
        return sb.ToString();
    }

    // ================================================== AÇILIŞ HAREKETİ
    // Sayma mantığı Input'tan AYRI duruyor ki ölçülebilsin: testin dokunuş
    // taklidi etmesi gerekmiyor, sayaca zaman verip sonucu okuyor
    // (DevPanelTests). "Beş kez dokun" gibi bir hareket ölçülmezse, pencere
    // ya da eşik bir refactor'da sessizce kayar ve panel cihazda açılmaz —
    // açılmadığı da hiçbir yerde görünmez.

    private static int dokunus;
    private static float ilkDokunus;

    /// <summary>
    /// Logonun İÇİNDE bir dokunuş oldu. Eşiğe ulaşıldıysa true döner ve
    /// sayaç sıfırlanır. Pencere dolmuşsa sayma baştan başlar.
    /// </summary>
    public static bool DokunusuIsle(float simdi)
    {
        if (dokunus > 0 && simdi - ilkDokunus > DokunusPenceresi) dokunus = 0;
        if (dokunus == 0) ilkDokunus = simdi;

        dokunus++;
        if (dokunus < GerekenDokunus) return false;

        dokunus = 0;
        return true;
    }

    /// <summary>Sayacı sıfırlar (test kurulumu ve sahne geçişi).</summary>
    public static void HareketiSifirla()
    {
        dokunus = 0;
        ilkDokunus = 0f;
    }

    /// <summary>Tek yazma noktası: kayıt diske iner.</summary>
    private static void Yaz()
    {
        SaveService.MarkDirty();
        SaveService.Flush();
    }

    // ==================================================== DOKUNUŞ VE ÇİZİM

    private class Runner : MonoBehaviour
    {
        private RectTransform logo;

        // panel durumu
        private Vector2 kaydirma;
        private string xpKutusu = "";
        private string rpKutusu = "";
        private string gunlukTarih = "";
        private string gunlukRapor = "";
        private bool sifirlamaOnayi;

        private void Update()
        {
            // Game'den ana menüye yönlendirilen ızgarasız bulmaca: panel gelince aç
            if (bekleyenBulmaca != null && PuzzlePanel.Instance != null)
            {
                DailyPuzzle p = bekleyenBulmaca;
                bekleyenBulmaca = null;
                PuzzlePanel.Instance.Open(p);
            }

            if (!Input.GetMouseButtonDown(0)) return;

            if (logo == null) logo = LogoyuBul();
            if (logo == null) return;

            if (!RectTransformUtility.RectangleContainsScreenPoint(
                    logo, Input.mousePosition, LogoKamerasi(logo))) return;

            if (!DokunusuIsle(Time.unscaledTime)) return;

            if (Acik) Kapat(); else Ac();
        }

        /// <summary>Logo iki sahnede de <c>Logo</c> adında; sahne değişince yeniden bulunur.</summary>
        private static RectTransform LogoyuBul()
        {
            GameObject go = GameObject.Find("Logo");
            return go != null ? go.transform as RectTransform : null;
        }

        /// <summary>Overlay canvas'ta kamera NULL geçilmeli; değilse canvas'ın kamerası.</summary>
        private static Camera LogoKamerasi(RectTransform rect)
        {
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        private void OnGUI()
        {
            if (!Acik) return;

            float olcek = Screen.width / MantiksalGenislik;
            Matrix4x4 eski = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(olcek, olcek, 1f));

            float h = Screen.height / olcek;
            GUI.Box(new Rect(0f, 0f, MantiksalGenislik, h), "");
            GUILayout.BeginArea(new Rect(8f, 8f, MantiksalGenislik - 16f, h - 16f));
            kaydirma = GUILayout.BeginScrollView(kaydirma);

            Baslik();
            XpBolumu();
            RpBolumu();
            BolumBolumu();
            HaritaBolumu();
            YildizBolumu();
            RozetBolumu();
            LabBolumu();
            GunlukBolumu();
            SifirlaBolumu();

            GUILayout.Space(12f);
            if (GUILayout.Button("KAPAT", GUILayout.Height(40f))) Kapat();
            GUILayout.Space(24f);

            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.matrix = eski;
        }

        // ---------------------------------------------------------------- bölümler

        private static void Baslik()
        {
            GUILayout.Label("GELİŞTİRİCİ PANELİ — yayın sürümünde yok");
            // Malzeme (bronz/gümüş/altın) BİLEREK yazılmıyor:
            // ProgressionService'in malzeme özelliğinin tek okuyucusu
            // RankDisplay olmak zorunda (RankSingleSourceTests) — bu
            // yorumda adı bile yazılmıyor, tarama metin üzerinden
            // çalışıyor. Panelin bilgi satırı
            // o kuralı delmeye değmez; çerçeve zaten kimlik kartında
            // görünüyor, panel de rütbe NUMARASINI söylüyor.
            GUILayout.Label($"XP {ProgressionService.Xp}   " +
                            $"rütbe {ProgressionService.RankIndex + 1}/" +
                            $"{ProgressionTable.Ranks.Length}   " +
                            $"yıldız {StarService.TotalStars}   " +
                            $"rozet {Badges.EarnedCount}/{Badges.AvailableCount}");
            Cizgi();
        }

        private void XpBolumu()
        {
            GUILayout.Label("XP VE RÜTBE");

            GUILayout.BeginHorizontal();
            xpKutusu = GUILayout.TextField(xpKutusu, GUILayout.Width(120f));
            if (GUILayout.Button("yaz", GUILayout.Width(60f)))
            {
                int n;
                if (int.TryParse(xpKutusu, out n)) DevPanel.XpYaz(n);
            }
            if (GUILayout.Button("-100", GUILayout.Width(70f)))
                DevPanel.XpYaz(ProgressionService.Xp - 100);
            if (GUILayout.Button("+100", GUILayout.Width(70f)))
                DevPanel.XpYaz(ProgressionService.Xp + 100);
            GUILayout.EndHorizontal();

            // Rütbe eşikleri: tabloya göre, elle yazılmış sayı yok.
            GUILayout.BeginHorizontal();
            for (int i = 0; i < ProgressionTable.Ranks.Length; i++)
            {
                ProgressionTable.Rank r = ProgressionTable.Ranks[i];
                if (GUILayout.Button($"R{i + 1}\n{r.threshold}", GUILayout.Height(44f)))
                    DevPanel.XpYaz(r.threshold);
            }
            GUILayout.EndHorizontal();

            GUILayout.Label($"kutlama bekliyor: {ProgressionService.CelebrationPending} " +
                            $"(kutlanan {ProgressionService.CelebratedRank + 1})");
            if (GUILayout.Button("kutlamayı tekrar göster (rankCelebrated = 0)"))
                DevPanel.KutlamayiSifirla();
            Cizgi();
        }

        private void RpBolumu()
        {
            GUILayout.Label($"ARAŞTIRMA PUANI  bakiye {ResearchService.Balance}   " +
                            $"harcanan {UpgradeService.SpentTotal()}   " +
                            $"türev {ResearchService.Derive(ProgressionBootstrap.RecipeCount())}");

            GUILayout.BeginHorizontal();
            rpKutusu = GUILayout.TextField(rpKutusu, GUILayout.Width(120f));
            if (GUILayout.Button("yaz", GUILayout.Width(60f)))
            {
                int n;
                if (int.TryParse(rpKutusu, out n)) DevPanel.RpYaz(n);
            }
            if (GUILayout.Button("-100", GUILayout.Width(70f)))
                DevPanel.RpYaz(ResearchService.Balance - 100);
            if (GUILayout.Button("+100", GUILayout.Width(70f)))
                DevPanel.RpYaz(ResearchService.Balance + 100);
            GUILayout.EndHorizontal();

            if (GUILayout.Button("yükseltmeleri sıfırla (bakiye defterden kurulur)", GUILayout.Height(44f)))
                DevPanel.YukseltmeleriSifirla();
            if (GUILayout.Button("bakiyeyi defterlerden yeniden kur", GUILayout.Height(44f)))
                DevPanel.RpDefterdenKur();
            Cizgi();
        }

        private static void BolumBolumu()
        {
            int bolumSayisi = StatsIntegrity.LevelCount();
            GUILayout.Label($"AÇIK BÖLÜM (oyunda {bolumSayisi} bölüm var)");

            GUILayout.BeginHorizontal();
            for (int i = 0; i < bolumSayisi; i++)
            {
                bool secili = SaveService.Data.maxLevelUnlocked >= i + 1;
                if (GUILayout.Button((i + 1) + (secili ? "*" : ""), GUILayout.Height(40f)))
                    DevPanel.BolumAc(i + 1);
            }
            GUILayout.EndHorizontal();

            GUILayout.Label($"unlockedLevel={SaveService.Data.unlockedLevel}  " +
                            $"maxLevelUnlocked={SaveService.Data.maxLevelUnlocked}");
            Cizgi();
        }

        private static void HaritaBolumu()
        {
            GUILayout.Label("BÖLÜM HARİTASI (hazır durumlar: açık bölüm + yıldız + en iyi hamle)");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("YENİ", GUILayout.Height(36f))) DevPanel.HaritaDurumu(0);
            if (GUILayout.Button("ORTA", GUILayout.Height(36f))) DevPanel.HaritaDurumu(1);
            if (GUILayout.Button("BİTMİŞ", GUILayout.Height(36f))) DevPanel.HaritaDurumu(2);
            if (GUILayout.Button("★★★", GUILayout.Height(36f))) DevPanel.HaritaDurumu(3);
            GUILayout.EndHorizontal();

            GUILayout.Label($"sıradaki bölüm={LevelProgress.NextLevelIndex + 1}  " +
                            $"hepsi bitti={LevelProgress.AllCompleted}  " +
                            $"hepsi ★★★={LevelProgress.AllThreeStars}");
            Cizgi();
        }

        private static void YildizBolumu()
        {
            int bolumSayisi = StatsIntegrity.LevelCount();
            GUILayout.Label("YILDIZLAR (bit maskesi: 1 bitir · 2 hamle sınırı · 3 yardımsız)");

            for (int i = 0; i < bolumSayisi; i++)
            {
                int maske = StarService.StarsFor(i);

                GUILayout.BeginHorizontal();
                GUILayout.Label($"B{i + 1}", GUILayout.Width(40f));

                for (int yuva = 0; yuva < StarRules.Count; yuva++)
                {
                    int bit = StarRules.StarAt(yuva);
                    bool vardi = StarRules.Has(maske, bit);
                    bool var = GUILayout.Toggle(vardi, (yuva + 1).ToString(),
                                                GUILayout.Width(44f));
                    if (var != vardi) DevPanel.YildizMaskesi(i, var ? (maske | bit) : (maske & ~bit));
                }

                GUILayout.Label($"= {StarRules.CountOf(maske)}  " +
                                $"sınır {StarRules.MoveLimit(i)} hamle");
                GUILayout.EndHorizontal();
            }
            Cizgi();
        }

        private static void RozetBolumu()
        {
            GUILayout.Label("ROZETLER");

            foreach (Badges.Badge b in Badges.All)
            {
                bool kazanildi = Badges.IsEarned(b.key);

                GUILayout.BeginHorizontal();
                if (!b.available)
                {
                    // available=false olan rozet PANELDEN DE verilemez:
                    // oyunun üretemeyeceği bir kayıt doğardı (BadgeTable
                    // kuralı). Yalnızca gösterilir.
                    GUILayout.Label($"[{b.phase}] {b.key} — verisi yok");
                    GUILayout.EndHorizontal();
                    continue;
                }

                bool yeni = GUILayout.Toggle(kazanildi, b.key);
                GUILayout.EndHorizontal();

                if (yeni == kazanildi) continue;

                DevPanel.RozetAyarla(b.key, yeni);
            }
            Cizgi();
        }

        private static void LabBolumu()
        {
            GUILayout.Label($"LABORATUVARIM (vitrin {Collection.ProducedCount}/" +
                            $"{Collection.TotalCount}, " +
                            $"gösterilmiş {SaveService.Data.seenCompounds.Count})");

            if (GUILayout.Button("tüm bileşikleri keşfet", GUILayout.Height(44f)))
                DevPanel.TumBilesikleriKesfet();

            if (GUILayout.Button("görüldü bilgisini sıfırla (animasyon tekrar oynar)",
                                 GUILayout.Height(44f)))
                DevPanel.GorulduKaydiniSifirla();

            Cizgi();
        }

        private void GunlukBolumu()
        {
            SaatBolumu();
            HatirlatmaBolumu();

            GUILayout.Label("GÜNLÜK BULMACA (tarih seç → o günün bulmacasını üret; kayda YAZMAZ)");

            if (string.IsNullOrEmpty(gunlukTarih)) gunlukTarih = DailyService.Today().ToString();

            GUILayout.BeginHorizontal();
            gunlukTarih = GUILayout.TextField(gunlukTarih, GUILayout.Width(150f));
            if (GUILayout.Button("bugün", GUILayout.Width(70f))) gunlukTarih = DailyService.Today().ToString();
            if (GUILayout.Button("-1", GUILayout.Width(50f))) gunlukTarih = GunBaska(gunlukTarih, -1);
            if (GUILayout.Button("+1", GUILayout.Width(50f))) gunlukTarih = GunBaska(gunlukTarih, 1);
            if (GUILayout.Button("ÜRET", GUILayout.Width(90f), GUILayout.Height(30f)))
            {
                string rapor;
                DevPanel.GunlukBulmaca(gunlukTarih, out rapor);
                gunlukRapor = rapor;
            }
            GUILayout.EndHorizontal();

            // 3.2: bulmaca EKRANLARI. Önce türe git, sonra AÇ.
            GUILayout.Label("BULMACA EKRANI (3.2): seçili günden sonraki ilk … gününe git, sonra AÇ");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Hedefli", GUILayout.Height(34f))) gunlukTarih = DevPanel.BulmacaTuruBul(gunlukTarih, DailyPuzzleType.TargetSynthesis);
            if (GUILayout.Button("Eksik", GUILayout.Height(34f))) gunlukTarih = DevPanel.BulmacaTuruBul(gunlukTarih, DailyPuzzleType.MissingRecipe);
            if (GUILayout.Button("Zincir", GUILayout.Height(34f))) gunlukTarih = DevPanel.BulmacaTuruBul(gunlukTarih, DailyPuzzleType.Chain);
            if (GUILayout.Button("Formül", GUILayout.Height(34f))) gunlukTarih = DevPanel.BulmacaTuruBul(gunlukTarih, DailyPuzzleType.FormulaRiddle);
            if (GUILayout.Button("Kaza", GUILayout.Height(34f))) gunlukTarih = DevPanel.BulmacaTuruBul(gunlukTarih, DailyPuzzleType.FindTheAccident);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("BUGÜNÜN BULMACASINI AÇ", GUILayout.Height(44f)))
            {
                gunlukTarih = DailyService.Today().ToString();
                string mesaj;
                DevPanel.BulmacaAc(gunlukTarih, out mesaj);
                gunlukRapor = mesaj;
                Kapat();
            }
            if (GUILayout.Button("SEÇİLİ GÜNÜ AÇ", GUILayout.Height(44f)))
            {
                string mesaj;
                if (DevPanel.BulmacaAc(gunlukTarih, out mesaj)) Kapat();
                gunlukRapor = mesaj;
            }
            GUILayout.EndHorizontal();

            if (gunlukRapor.Length > 0) GUILayout.TextArea(gunlukRapor);
            Cizgi();
        }

        private static void SaatBolumu()
        {
            GUILayout.Label($"SAHTE SAAT  bugün={DailyClock.LocalToday}  kaydırma={DevPanel.SaatKaydirmaGunu:+#;-#;0} gün");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-1 ay", GUILayout.Height(36f))) DevPanel.SaatiAyKaydir(-1);
            if (GUILayout.Button("-1 gün", GUILayout.Height(36f))) DevPanel.SaatiGunKaydir(-1);
            if (GUILayout.Button("gerçek", GUILayout.Height(36f))) DevPanel.SaatiGercegeDondur();
            if (GUILayout.Button("+1 gün", GUILayout.Height(36f))) DevPanel.SaatiGunKaydir(1);
            if (GUILayout.Button("+1 ay", GUILayout.Height(36f))) DevPanel.SaatiAyKaydir(1);
            GUILayout.EndHorizontal();

            GUILayout.Label($"seri={DailyProgress.CurrentStreak}  en uzun={DailyProgress.LongestStreak}  " +
                            $"çözülen={DailyProgress.SolvedCount}  numune bu ay=" +
                            (DailyProgress.FreezeAvailableThisMonth ? "hazır" : "kullanıldı") +
                            (DailyProgress.ClockRolledBack ? "  [SAAT GERİ: seri ilerlemez]" : ""));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("seriyi sıfırla", GUILayout.Height(36f))) DevPanel.SeriyiSifirla();
            if (GUILayout.Button("numuneyi yenile", GUILayout.Height(36f))) DevPanel.NumuneyiYenile();
            GUILayout.EndHorizontal();
            Cizgi();
        }

        private static void HatirlatmaBolumu()
        {
            GUILayout.Label($"HATIRLATMA  açık={ReminderService.Enabled}  saat={ReminderService.TimeText}  " +
                            $"izin={ReminderService.PermissionGranted}  planlı={ReminderService.LastScheduledCount}  " +
                            $"oturum={SaveService.Data.sessionCount}");
            if (GUILayout.Button("1 dakika sonra test bildirimi", GUILayout.Height(44f))) DevPanel.TestBildirimiPlanla();
            if (GUILayout.Button("gerekçe kartını sıfırla (oturum 2)", GUILayout.Height(36f))) DevPanel.GerekceKartiniSifirla();
            if (DevPanel.HatirlatmaRaporu.Length > 0) GUILayout.Label(DevPanel.HatirlatmaRaporu);
            Cizgi();
        }

        private static string GunBaska(string tarih, int gun)
        {
            DailyDate d;
            if (!DailyDate.TryParse(tarih == null ? null : tarih.Trim(), out d)) d = DailyService.Today();
            return d.AddDays(gun).ToString();
        }

        private void SifirlaBolumu()
        {
            GUILayout.Label("KAYIT");

            if (!sifirlamaOnayi)
            {
                if (GUILayout.Button("KAYDI SIFIRLA...", GUILayout.Height(44f)))
                    sifirlamaOnayi = true;
                return;
            }

            GUILayout.Label("Her şey silinir: profil, ilerleme, yıldız, rozet, ayar.");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("EVET, SİL", GUILayout.Height(44f)))
            {
                sifirlamaOnayi = false;
                DevPanel.KaydiSifirla();
            }
            if (GUILayout.Button("vazgeç", GUILayout.Height(44f))) sifirlamaOnayi = false;
            GUILayout.EndHorizontal();
        }

        // ---------------------------------------------------------------- yardımcı

        private static void Cizgi()
        {
            GUILayout.Space(6f);
            GUILayout.Box("", GUILayout.Height(2f));
            GUILayout.Space(6f);
        }
    }
}
#endif
