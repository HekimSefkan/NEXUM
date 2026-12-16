using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyunun TÜM kalıcı verisi. Şemalı ve sürümlü tek kayıt.
///
/// Yeni alan eklerken: alanı buraya ekle, varsayılanını yaz, gerekiyorsa
/// <see cref="SaveService.CurrentVersion"/> değerini artırıp göç adımını
/// <see cref="SaveService.Upgrade"/> içine koy.
/// </summary>
[Serializable]
public class SaveData
{
    public int saveVersion;

    // --- Kimlik -----------------------------------------------------------
    public string playerName = "";
    public string playerEmail = "";
    public string nexumId = "";
    public int avatarIndex;

    // --- Oturum seçimi ----------------------------------------------------
    public int selectedLevel;
    public int gameMode;              // 0 Normal, 1 Sınav, 2 Serbest

    // --- İlerleme ---------------------------------------------------------
    public int unlockedLevel;
    public int maxLevelUnlocked;
    public List<int> tutorialReadLevels = new List<int>();   // deney föyü okunmuş bölümler

    // --- Tarif defteri ----------------------------------------------------
    [Tooltip("Keşfedilen tarifler (RecipeCatalog anahtarı: \"Tile_H_Tile_O\")")]
    public List<string> discoveredRecipes = new List<string>();
    public int recipeBackfillDone;   // geriye dönük doldurma bir kez çalışır

    // --- Quiz öğrenme (1.5) ----------------------------------------------
    [Tooltip("Yanlış cevaplanan soruların asset adları (\"Soru_7\"). Sonraki " +
             "quizlerde önceliklidir; doğru cevaplanınca havuzdan çıkar.")]
    public List<string> quizWrongPool = new List<string>();

    [Tooltip("En son sorulan sorunun asset adı; aynı soru üst üste sorulmaz.")]
    public string quizLastAsked = "";

    // --- İlerleme: XP, rütbe, rozet (Faz 2 / 2.1) ------------------------
    [Tooltip("Toplam deneyim puanı. KAZANILAN puandan beslenir, kalan skordan değil.")]
    public int xp;

    [Tooltip("Bölüm başına bugüne kadar ÖDENEN XP (çiftlik koruması). " +
             "İndeks = bölüm indeksi.")]
    public List<int> levelXpGranted = new List<int>();

    [Tooltip("XP ödemiş quiz sorularının asset adları. Bir soru ömründe bir kez öder.")]
    public List<string> quizXpAwarded = new List<string>();

    [Tooltip("Ödenmiş quiz ödülü sayısı. Soru adı kaydedilmemiş eski kayıtların " +
             "geriye dönük hesabı bu sayacı doldurur; toplam ödül banka boyutunu aşamaz.")]
    public int quizXpPaid;

    [Tooltip("Kazanılan rozet anahtarları (Badges tablosu).")]
    public List<string> badges = new List<string>();

    [Tooltip("Kutlaması GÖSTERİLMİŞ en yüksek rütbe indeksi. Kutlama bir kez çıkar.")]
    public int rankCelebrated;

    [Tooltip("XP'nin geriye dönük hesabı bir kez çalışır.")]
    public int xpBackfillDone;

    // --- Yıldızlar (Faz 2 / 2.2) -----------------------------------------
    [Tooltip("Bölüm başına KAZANILMIŞ yıldızların bit maskesi (StarRules). " +
             "İndeks = bölüm indeksi. Birikir: kazanılan yıldız geri alınmaz.")]
    public List<int> levelStars = new List<int>();

    [Tooltip("Bölüm başına EN İYİ hamle sayısı; 0 = hiç bitirilmedi.")]
    public List<int> levelBestMoves = new List<int>();

    [Tooltip("Yıldızların geriye dönük hesabı bir kez çalışır.")]
    public int starBackfillDone;

    // --- Laboratuvarım: "görüldü" kaydı (Faz 2 / 2.4) --------------------
    [Tooltip("Yerine oturma animasyonu OYNATILMIŞ bileşik taşları " +
             "(\"Tile_H2O\"). ÜRETİM KAYDI DEĞİLDİR: bir bileşiğin " +
             "üretilip üretilmediğini yalnızca discoveredRecipes söyler. " +
             "Buradaki ad \"bu şişenin gelişi bir kez gösterildi\" demektir; " +
             "silinirse animasyon tekrar oynar, başka hiçbir şey değişmez.")]
    public List<string> seenCompounds = new List<string>();

    [Tooltip("Görüldü kaydının geriye dönük doldurması bir kez çalışır.")]
    public int seenBackfillDone;

    // --- Araştırma Puanı (Faz 2 / 2.6) -----------------------------------
    [Tooltip("Araştırma Puanı BAKİYESİ (harcanabilir). Kazanç kaynakları XP ile " +
             "AYNI olaylar ve AYNI defterlerdir (ResearchService); burada ikinci bir " +
             "çiftlik defteri YOKTUR. Bakiye + harcananlar, defterlerden türetilen " +
             "toplam kazanca eşit olmak zorundadır (ResearchTests).")]
    public int researchPoints;

    [Tooltip("Araştırma Puanı'nın geriye dönük hesabı bir kez çalışır.")]
    public int rpBackfillDone;

    [Tooltip("Satın alınmış yükseltme basamakları. İndeks = UpgradeTable.All sırası " +
             "(yalnızca SONA eklenir). 0 = hiç alınmadı. İADE YOKTUR.")]
    public List<int> upgradeTiers = new List<int>();

    // --- Günlük bulmaca (Faz 3 / 3.3) ------------------------------------
    // Bulmacanın KENDİSİ kaydedilmez (tarihten üretilir); burada yalnızca
    // takvimin ve serinin muhasebesi durur. Bulmaca modu kayda YALNIZCA bu
    // alanlardan yazar — XP, RP, keşif, totalSynthesis ve yıldızlara dokunmaz.
    [Tooltip("Çözülen bulmaca günleri (YEREL takvim günü, \"yyyy-MM-dd\"). Arşivden " +
             "çözülen geçmiş gün de buraya girer: takvimi doldurur, seriyi ETKİLEMEZ.")]
    public List<string> dailySolvedDays = new List<string>();

    [Tooltip("Katalizör Serisi: şu anki üst üste gün sayısı. Yalnızca o günün " +
             "bulmacasını o gün çözmek artırır.")]
    public int streakCurrent;

    [Tooltip("Ulaşılmış en uzun seri. Seri sıfırlanınca KORUNUR.")]
    public int streakLongest;

    [Tooltip("Serinin son işlediği gün (yerel, \"yyyy-MM-dd\"; boş = hiç başlamadı). " +
             "Donmuş Numune bir günü kapatırsa o gün buraya yazılır.")]
    public string streakLastDay = "";

    [Tooltip("Donmuş Numune'nin kullanıldığı aylar (\"yyyy-MM\"). Her takvim ayı 1 hak, " +
             "birikmez; ay, ATLANAN günün ayıdır.")]
    public List<string> freezeUsedMonths = new List<string>();

    [Tooltip("Görülen en ileri UTC zamanı (Unix saniye). Saat geri alınırsa " +
             "(1 saatten fazla) seri ilerlemez ve numune harcanmaz.")]
    public long latestUtcSeconds;

    [Tooltip("Numune serini korudu ve bilgi henüz gösterilmedi (1 = bekliyor).")]
    public int freezeNoticePending;

    // --- Günlük ödüller ve numune stoğu (Faz 3 / 3.4) --------------------
    // XP ve RP'nin İKİNCİ defteri YOK: ödenen XP zaten `xp`te; RP, bu
    // listelerden TÜRETİLİR (ResearchService.Derive). Bulmaca modu kayda
    // 3.4'ten itibaren yalnızca bu listelere + xp/researchPoints/badges'a
    // yazar (PuzzleModeTests izolasyon maskesi).
    [Tooltip("Ödülü ödenmiş bulmaca günleri (\"yyyy-MM-dd\"), canlı ya da arşiv. Her " +
             "tarihin ödülü BİR KEZ verilir; tekrar dene ya da yeniden çözüm ödemez.")]
    public List<string> dailyRewardDays = new List<string>();

    [Tooltip("dailyRewardDays'in alt kümesi: o gün BUGÜNÜN bulmacası olarak çözülüp " +
             "tam ödül (XP + RP) alanlar. RP buradan türetilir; arşivde RP yok.")]
    public List<string> dailyRewardLiveDays = new List<string>();

    [Tooltip("Tüm günleri çözülmüş takvim ayları (\"yyyy-MM\"). Yalnızca işaret: " +
             "XP/RP yok (özel ansiklopedi kartı Faz 4).")]
    public List<string> completedMonths = new List<string>();

    [Tooltip("Satın alınmış, henüz kullanılmamış Donmuş Numune (0..2).")]
    public int freezeStock;

    [Tooltip("Ömür boyu satın alınan Donmuş Numune sayısı. HARCANAN RP buradan " +
             "türetilir (fiyat x adet); iade yoktur.")]
    public int freezePurchased;

    // --- Günlük hatırlatma (Faz 3 / 3.5) ----------------------------------
    // Bildirimler yalnızca CİHAZDA planlanır (yerel); hiçbir veri dışarı çıkmaz.
    // Hatırlatma KAPALI başlar: oyuncu gerekçe kartında "İZİN VER" der ya da
    // Ayarlar'dan açar. Bulmaca modu bu alanlara yazmaz (ayar, bulmaca verisi değil).
    [Tooltip("Uygulama açılış sayısı (süreç başına bir). Gerekçe kartı ilk oturumda " +
             "GÖSTERİLMEZ, ikinci ve sonraki oturumlarda gösterilir.")]
    public int sessionCount;

    [Tooltip("Günlük hatırlatma açık mı (0 = kapalı, VARSAYILAN; 1 = açık).")]
    public int reminderEnabled;

    [Tooltip("Hatırlatma saati, gece yarısından itibaren dakika. 07:00-23:00 arası, " +
             "30 dakika adımlı; varsayılan 20:00 = 1200.")]
    public int reminderMinutes = 1200;

    [Tooltip("Sistem bildirim izninin SON BİLİNEN sonucu: 0 = hiç sorulmadı, " +
             "1 = verildi, 2 = reddedildi. Reddedilince izin kendiliğinden bir daha sorulmaz.")]
    public int notifPermission;

    [Tooltip("Gerekçe kartı gösterildi mi (1 = evet; ŞİMDİ DEĞİL de sayılır, kart " +
             "bir daha kendiliğinden çıkmaz).")]
    public int reminderPromptShown;

    // --- İstatistik -------------------------------------------------------
    // totalScore 2.6'da KALDIRILDI: hiçbir ekranda gösterilmiyordu, hiçbir
    // şey harcamıyordu ve anlamı yanlıştı (KALAN skorların toplamı). Yerini
    // Araştırma Puanı aldı. Eski kayıttaki alan JsonUtility tarafından
    // yok sayılır ve bir sonraki yazışta düşer.
    public int totalSynthesis;
    public int totalAccidents;
    public int quizCorrect;
    public int quizAttempts;

    // --- Ayarlar ----------------------------------------------------------
    public int language = -1;         // -1 = henüz seçilmedi (cihaz dilinden türetilir)
    public int showReactionEquations = 1;   // her birleşmede tepkime denklemi (varsayılan AÇIK)
    public int musicOn = 1;
    public int sfxOn = 1;
    public int mentorHintsOn = 1;
    public int flashcardsOn = 1;

    // ======================================================================
    // İLERİDE EKLENECEK ALANLAR (Faz 2+). Şema hazır olsun diye burada
    // listeleniyor; eklendiklerinde CurrentVersion artırılıp Upgrade'e
    // karşılık gelen adım yazılacak.
    //
    // (gün serisi ve çözülen gün listesi 3.3'te EKLENDİ: streakCurrent,
    //  dailySolvedDays ...)
    // public List<string> discoveredRecipes;      // keşfedilen tarifler
    // (collection alanı 2.4'te REDDEDİLDİ: koleksiyon ikinci bir üretim
    //  kaydı tutmaz, discoveredRecipes'ten türetilir — bkz. Collection)
    // public List<string> encyclopediaRead;       // okunmuş ansiklopedi kartları
    // ======================================================================
}

/// <summary>
/// Kalıcı kaydın tek sahibi. Projede <c>PlayerPrefs</c> yalnızca burada kullanılır
/// (kural validator tarafından denetlenir).
///
/// - Veri tek bir JSON anahtarında (<see cref="SaveKey"/>) tutulur.
/// - Her değişiklikte diske yazılmaz; <see cref="MarkDirty"/> ile işaretlenir,
///   <see cref="Flush"/> uygulama duraklayınca / kapanınca / sahne değişince yazar.
/// - Veri bozuksa uygulama çökmez: varsayılana dönülür ve hangi alanın
///   onarıldığı loglanır.
/// </summary>
public static class SaveService
{
    public const string SaveKey = "NEXUM_SAVE";
    public const int CurrentVersion = 10;
    private const string Tag = "NEXUM_SAVE";

    /// <summary>Ad listelerinde kabul edilen en fazla girdi (bozuk veri koruması).</summary>
    private const int NameListMax = 256;

    /// <summary>Sayı listelerinde kabul edilen en fazla girdi (bozuk veri koruması).</summary>
    private const int IntListMax = 64;

    /// <summary>
    /// Çözülen gün listesinin sınırı (bozuk veri koruması): on yıl. Liste
    /// ömür boyu BÜYÜR (günde en çok bir girdi), bu yüzden ad listelerinin
    /// 256'lık sınırı burada işe yaramaz.
    /// </summary>
    private const int DailyListMax = 3700;

    /// <summary>
    /// Hatırlatma saati sınırları (gece yarısından dakika): 07:00-23:00, 30 dk adım.
    /// Asıl tablo <c>ReminderTable</c>'da; kayıt onarımı için burada yinelenir
    /// (bu derleme ona bağlanamaz) ve bir test ikisinin aynı olduğunu ölçer.
    /// </summary>
    public const int ReminderMinMinutes = 420;
    public const int ReminderMaxMinutes = 1380;
    public const int ReminderStepMinutes = 30;

    /// <summary>Donmuş Numune ay listesi sınırı: on yıl, ayda bir.</summary>
    private const int FreezeListMax = 120;

    /// <summary>
    /// Numune stoğu için akıl dışı değer sınırı (bozuk veri). Gerçek tavan
    /// (2) <c>DailyRewardTable.FreezeStockMax</c>'ta; bu derleme onu
    /// bilmez, servis okurken kırpar.
    /// </summary>
    private const int FreezeStockRepairMax = 99;

    /// <summary>
    /// <c>rankCelebrated</c> için akıl dışı değer sınırı. Gerçek sınır rütbe
    /// tablosunun boyu, ama o tablo başka bir derlemede; burada yalnızca
    /// bozuk veri kırpılır.
    /// </summary>
    private const int RankCelebratedMax = 31;

    private static SaveData data;
    private static bool dirty;

    /// <summary>Kayıt verisi. İlk erişimde diskten yüklenir (gerekirse göç eder).</summary>
    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static bool IsDirty { get { return dirty; } }

    /// <summary>Veri değişti; bir sonraki <see cref="Flush"/> diske yazacak.</summary>
    public static void MarkDirty()
    {
        dirty = true;
    }

    /// <summary>Kirliyse diske yazar. Duraklama, çıkış ve sahne geçişinde çağrılır.</summary>
    public static void Flush()
    {
        if (!dirty || data == null) return;

        try
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            dirty = false;
        }
        catch (Exception e)
        {
            Debug.LogError($"{Tag}: kayıt yazılamadı: {e.Message}");
        }
    }

    /// <summary>Değiştir + hemen yaz (kritik anlar için).</summary>
    public static void SaveNow()
    {
        MarkDirty();
        Flush();
    }

    // ---------------------------------------------------------------- yükleme

    public static void Load()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");

        if (string.IsNullOrEmpty(json))
        {
            // Yeni şema yok: eski anahtarlardan göç et (yoksa temiz başlangıç)
            data = MigrateFromLegacy();
            data.saveVersion = CurrentVersion;
            SaveNow();
            return;
        }

        try
        {
            data = JsonUtility.FromJson<SaveData>(json);
        }
        catch (Exception e)
        {
            Debug.LogError($"{Tag}: kayıt çözümlenemedi ({e.Message}); varsayılana dönülüyor");
            data = null;
        }

        if (data == null)
        {
            Debug.LogError($"{Tag}: kayıt boş çözümlendi; varsayılana dönülüyor");
            data = new SaveData { saveVersion = CurrentVersion };
            SaveNow();
            return;
        }

        int repaired = Repair(data);
        int upgraded = Upgrade(data);

        if (repaired > 0 || upgraded > 0) SaveNow();
    }

    // --------------------------------------------------------- ham erişim (test)
    // Kalıcı depolama TEK KAPIDAN geçer: PlayerPrefs yalnızca bu dosyada
    // kullanılır (NexumValidation bunu zorunlu kılar). Göç testlerinin eski
    // sürüm kaydı yazması ve testin kendi yedeğini alması gerektiği için ham
    // okuma/yazma da buradan sunulur; oyun kodu bunları ÇAĞIRMAZ.

    // YAYINA GİRMEZ: bu iki üye yalnızca EDİTÖRDE derlenir. Oyuncunun
    // elindeki pakette kayıt dosyasını ham hâliyle okuyup yazan bir kapı
    // BULUNMAZ — testlerin kolaylığı, yayındaki saldırı yüzeyine
    // dönüşmemeli.
    //
    // Neden yalnızca UNITY_EDITOR: UNITY_INCLUDE_TESTS bu projenin PLAYER
    // derlemelerinde de TANIMLI (ölçüldü, NexumTestGates). Onu kapı
    // sembolü saymak koruma görüntüsü verip hiçbir şeyi kapatmazdı.
    // PlayMode testleri editörde koştuğu için UNITY_EDITOR testlere yetiyor.
#if UNITY_EDITOR

    /// <summary>Diskteki ham JSON (yedekleme için). Kayıt yoksa boş dizi.</summary>
    public static string ExportRaw()
    {
        return PlayerPrefs.GetString(SaveKey, "");
    }

    /// <summary>
    /// Ham JSON'u diske yazar ve bellekteki kaydı boşaltır; boş/null verilirse
    /// kayıt anahtarı silinir. Bir sonraki <see cref="Data"/> erişimi göçü
    /// yeniden çalıştırır.
    /// </summary>
    public static void ImportRaw(string json)
    {
        if (string.IsNullOrEmpty(json)) PlayerPrefs.DeleteKey(SaveKey);
        else PlayerPrefs.SetString(SaveKey, json);

        PlayerPrefs.Save();
        Unload();
    }

#endif   // UNITY_EDITOR

    /// <summary>Test ve "ilerlemeyi sıfırla" için: bellekteki kaydı unut.</summary>
    public static void Unload()
    {
        data = null;
        dirty = false;
    }

    /// <summary>Tüm ilerlemeyi siler (Ayarlar → İlerlemeyi Sıfırla).</summary>
    public static void ResetAll()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        data = new SaveData { saveVersion = CurrentVersion };
        SaveNow();
    }

    // ------------------------------------------------------------ dayanıklılık

    /// <summary>Bozuk/eksik alanları varsayılana çeker; onarılan alan sayısını döndürür.</summary>
    private static int Repair(SaveData d)
    {
        int repaired = 0;

        if (d.playerName == null) { d.playerName = ""; Log("playerName"); repaired++; }
        if (d.playerEmail == null) { d.playerEmail = ""; Log("playerEmail"); repaired++; }
        if (d.nexumId == null) { d.nexumId = ""; Log("nexumId"); repaired++; }
        if (d.tutorialReadLevels == null) { d.tutorialReadLevels = new List<int>(); Log("tutorialReadLevels"); repaired++; }
        if (d.discoveredRecipes == null) { d.discoveredRecipes = new List<string>(); Log("discoveredRecipes"); repaired++; }
        if (d.quizLastAsked == null) { d.quizLastAsked = ""; Log("quizLastAsked"); repaired++; }
        repaired += RepairNameList(ref d.quizWrongPool, "quizWrongPool");
        repaired += RepairNameList(ref d.quizXpAwarded, "quizXpAwarded");
        repaired += RepairNameList(ref d.badges, "badges");
        repaired += RepairNameList(ref d.seenCompounds, "seenCompounds");
        repaired += RepairIntList(ref d.levelXpGranted, "levelXpGranted");
        repaired += RepairIntList(ref d.levelStars, "levelStars");
        repaired += RepairIntList(ref d.levelBestMoves, "levelBestMoves");
        repaired += RepairIntList(ref d.upgradeTiers, "upgradeTiers");
        repaired += RepairNameList(ref d.dailySolvedDays, "dailySolvedDays", DailyListMax);
        repaired += RepairNameList(ref d.freezeUsedMonths, "freezeUsedMonths", FreezeListMax);
        repaired += RepairNameList(ref d.dailyRewardDays, "dailyRewardDays", DailyListMax);
        repaired += RepairNameList(ref d.dailyRewardLiveDays, "dailyRewardLiveDays", DailyListMax);
        repaired += RepairNameList(ref d.completedMonths, "completedMonths", FreezeListMax);
        repaired += ClampRange(ref d.freezeStock, 0, FreezeStockRepairMax, "freezeStock");
        repaired += ClampMin(ref d.freezePurchased, 0, "freezePurchased");
        if (d.streakLastDay == null) { d.streakLastDay = ""; Log("streakLastDay"); repaired++; }
        repaired += ClampMin(ref d.streakCurrent, 0, "streakCurrent");
        repaired += ClampMin(ref d.streakLongest, 0, "streakLongest");
        repaired += ClampRange(ref d.freezeNoticePending, 0, 1, "freezeNoticePending");
        repaired += ClampMin(ref d.sessionCount, 0, "sessionCount");
        repaired += ClampRange(ref d.reminderEnabled, 0, 1, "reminderEnabled");
        repaired += ClampRange(ref d.notifPermission, 0, 2, "notifPermission");
        repaired += ClampRange(ref d.reminderPromptShown, 0, 1, "reminderPromptShown");
        repaired += ClampRange(ref d.reminderMinutes, ReminderMinMinutes, ReminderMaxMinutes, "reminderMinutes");
        if (d.reminderMinutes % ReminderStepMinutes != 0)
        {
            Log("reminderMinutes adımı = " + d.reminderMinutes);
            d.reminderMinutes -= d.reminderMinutes % ReminderStepMinutes;
            repaired++;
        }
        if (d.latestUtcSeconds < 0) { Log("latestUtcSeconds = " + d.latestUtcSeconds); d.latestUtcSeconds = 0; repaired++; }
        if (d.streakLongest < d.streakCurrent)
        {
            Log($"streakLongest ({d.streakLongest}) < streakCurrent ({d.streakCurrent})");
            d.streakLongest = d.streakCurrent;
            repaired++;
        }

        repaired += ClampMin(ref d.avatarIndex, 0, "avatarIndex");
        repaired += ClampMin(ref d.selectedLevel, 0, "selectedLevel");
        repaired += ClampRange(ref d.gameMode, 0, 2, "gameMode");
        repaired += ClampMin(ref d.unlockedLevel, 0, "unlockedLevel");
        repaired += ClampMin(ref d.maxLevelUnlocked, 0, "maxLevelUnlocked");
        repaired += ClampMin(ref d.xp, 0, "xp");
        repaired += ClampMin(ref d.quizXpPaid, 0, "quizXpPaid");
        // Rütbe tablosu Nexum.Progression içinde ve bu derleme onu GÖRMEZ
        // (kayıt katmanı hiçbir şeye bağlı değil). Burada yalnızca akıl dışı
        // değer kırpılır; gerçek tabloya kırpma ProgressionService.CelebratedRank
        // içinde yapılır.
        repaired += ClampRange(ref d.rankCelebrated, 0, RankCelebratedMax, "rankCelebrated");
        repaired += ClampRange(ref d.xpBackfillDone, 0, 1, "xpBackfillDone");
        repaired += ClampRange(ref d.starBackfillDone, 0, 1, "starBackfillDone");
        repaired += ClampRange(ref d.seenBackfillDone, 0, 1, "seenBackfillDone");
        repaired += RepairStarMasks(d);
        repaired += ClampMin(ref d.researchPoints, 0, "researchPoints");
        repaired += ClampRange(ref d.rpBackfillDone, 0, 1, "rpBackfillDone");
        repaired += ClampMin(ref d.totalSynthesis, 0, "totalSynthesis");
        repaired += ClampMin(ref d.totalAccidents, 0, "totalAccidents");
        repaired += ClampMin(ref d.quizCorrect, 0, "quizCorrect");
        repaired += ClampMin(ref d.quizAttempts, 0, "quizAttempts");
        repaired += ClampRange(ref d.language, -1, 1, "language");
        repaired += ClampRange(ref d.showReactionEquations, 0, 1, "showReactionEquations");
        repaired += ClampRange(ref d.recipeBackfillDone, 0, 1, "recipeBackfillDone");
        repaired += ClampRange(ref d.musicOn, 0, 1, "musicOn");
        repaired += ClampRange(ref d.sfxOn, 0, 1, "sfxOn");
        repaired += ClampRange(ref d.mentorHintsOn, 0, 1, "mentorHintsOn");
        repaired += ClampRange(ref d.flashcardsOn, 0, 1, "flashcardsOn");

        if (d.quizCorrect > d.quizAttempts)
        {
            Log($"quizCorrect ({d.quizCorrect}) > quizAttempts ({d.quizAttempts})");
            d.quizAttempts = d.quizCorrect;
            repaired++;
        }

        return repaired;
    }

    /// <summary>
    /// Ad listesi onarımı: null, boş girdi, yineleme ve akıl dışı uzunluk.
    /// Havuz bir KÜME gibi davranır (aynı soru iki kez durmaz); üst sınır
    /// yalnızca bozuk veriye karşı korumadır — gerçek sınır banka boyutudur
    /// ve bankada olmayan adlar <c>QuizSelector</c> ilk kullanımda ayıklar.
    /// </summary>
    private static int RepairNameList(ref List<string> list, string field)
    {
        return RepairNameList(ref list, field, NameListMax);
    }

    private static int RepairNameList(ref List<string> list, string field, int max)
    {
        if (list == null)
        {
            list = new List<string>();
            Log(field);
            return 1;
        }

        int before = list.Count;
        HashSet<string> seen = new HashSet<string>();
        List<string> temiz = new List<string>(before);

        foreach (string s in list)
        {
            if (string.IsNullOrWhiteSpace(s)) continue;
            if (!seen.Add(s)) continue;
            temiz.Add(s);
            if (temiz.Count >= max) break;
        }

        if (temiz.Count == before) return 0;

        Log($"{field} ({before} -> {temiz.Count})");
        list = temiz;
        return 1;
    }

    /// <summary>
    /// Sayı listesi onarımı: null, negatif girdi ve akıl dışı uzunluk.
    ///
    /// <c>levelXpGranted</c> indeksle anlam taşıyor (indeks = bölüm), bu
    /// yüzden girdi ATILMAZ — negatif değer 0'a çekilir, liste yalnızca
    /// uzunluk sınırından kesilir. Girdi atmak bütün bölümleri kaydırırdı.
    /// </summary>
    private static int RepairIntList(ref List<int> list, string field)
    {
        if (list == null)
        {
            list = new List<int>();
            Log(field);
            return 1;
        }

        bool degisti = false;

        if (list.Count > IntListMax)
        {
            Log($"{field} ({list.Count} -> {IntListMax})");
            list.RemoveRange(IntListMax, list.Count - IntListMax);
            degisti = true;
        }

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] >= 0) continue;
            Log($"{field}[{i}] = {list[i]}");
            list[i] = 0;
            degisti = true;
        }

        return degisti ? 1 : 0;
    }

    /// <summary>
    /// Yıldız maskelerinde tanımsız bit bırakmaz. Maske üç bitlik
    /// (<c>StarRules.All</c> = 7) ama o tablo başka bir derlemede;
    /// burada sayı olarak kırpılır, anlamı <c>StarRules.Sanitize</c>
    /// okuma tarafında bir kez daha uygular.
    /// </summary>
    private static int RepairStarMasks(SaveData d)
    {
        if (d.levelStars == null) return 0;

        const int tumBitler = 7;      // StarRules.All
        int onarilan = 0;

        for (int i = 0; i < d.levelStars.Count; i++)
        {
            int temiz = d.levelStars[i] & tumBitler;
            if (temiz == d.levelStars[i]) continue;

            Log($"levelStars[{i}] = {d.levelStars[i]}");
            d.levelStars[i] = temiz;
            onarilan++;
        }

        return onarilan > 0 ? 1 : 0;
    }

    private static int ClampMin(ref int value, int min, string field)
    {
        if (value >= min) return 0;
        Log($"{field} = {value}");
        value = min;
        return 1;
    }

    private static int ClampRange(ref int value, int min, int max, string field)
    {
        if (value >= min && value <= max) return 0;
        Log($"{field} = {value}");
        value = Mathf.Clamp(value, min, max);
        return 1;
    }

    private static void Log(string field)
    {
        Debug.LogWarning($"{Tag}: bozuk alan onarıldı -> {field}");
    }

    // -------------------------------------------------------------------- göç

    /// <summary>Şema sürümü eskiyse yükseltir; yapılan adım sayısını döndürür.</summary>
    private static int Upgrade(SaveData d)
    {
        int steps = 0;

        // Sürüm 0 (damgasız): şema sürümü eklenmeden önce yazılmış kayıt
        if (d.saveVersion < 1)
        {
            d.saveVersion = 1;
            steps++;
        }

        // Sürüm 2: tarif defteri eklendi. Eski kayıtta defter yok; geriye dönük
        // doldurma RecipeBook.RunBackfillOnce ile yapılır (tarif tablosu bu
        // assembly'den görünmediği için burada yalnızca bayrak kurulur).
        if (d.saveVersion < 2)
        {
            if (d.discoveredRecipes == null) d.discoveredRecipes = new List<string>();
            d.recipeBackfillDone = 0;     // ilk fırsatta doldurulsun
            d.saveVersion = 2;
            steps++;
        }

        // Sürüm 3: quiz öğrenme (yanlış cevap havuzu). Eski kayıtta havuz yok;
        // GERİYE DÖNÜK DOLDURMA YAPILMAZ — hangi soruların yanlış cevaplandığı
        // kaydedilmemişti, uydurmak oyuncuya yanlış soru önceliği verirdi.
        // Boş havuz "henüz yanlış yok" ile aynı davranır: düz rastgele seçim.
        if (d.saveVersion < 3)
        {
            if (d.quizWrongPool == null) d.quizWrongPool = new List<string>();
            if (d.quizLastAsked == null) d.quizLastAsked = "";
            d.saveVersion = 3;
            steps++;
        }

        // Sürüm 4: XP, rütbe ve rozet (Faz 2 / 2.1). Eski kayıtta bu alanlar
        // yok. GERİYE DÖNÜK HESAP BURADA YAPILMAZ: XP tablosu ve rütbe
        // eşikleri Nexum.Progression içinde ve kayıt katmanı hiçbir derlemeye
        // bağlı değil (tarif defterinde de aynı desen kullanıldı). Burada
        // yalnızca bayrak kurulur; hesabı ProgressionService.RunBackfillOnce
        // yapar ve ProgressionBootstrap ilk sahne yüklenmeden önce çağırır.
        if (d.saveVersion < 4)
        {
            if (d.levelXpGranted == null) d.levelXpGranted = new List<int>();
            if (d.quizXpAwarded == null) d.quizXpAwarded = new List<string>();
            if (d.badges == null) d.badges = new List<string>();
            d.xpBackfillDone = 0;     // ilk fırsatta hesaplansın
            d.saveVersion = 4;
            steps++;
        }

        // Sürüm 5: üç yıldız (Faz 2 / 2.2). Eski kayıtta yıldız yok.
        // GERİYE DÖNÜK HESAP BURADA YAPILMAZ: yıldız tablosu ve XP
        // miktarı Nexum.Progression içinde, kayıt katmanı hiçbir
        // derlemeye bağlı değil (tarif defteri ve XP ile aynı desen).
        // Hesabı StarService.RunBackfillOnce yapar; ProgressionBootstrap
        // sırayı kurar.
        if (d.saveVersion < 5)
        {
            if (d.levelStars == null) d.levelStars = new List<int>();
            if (d.levelBestMoves == null) d.levelBestMoves = new List<int>();
            d.starBackfillDone = 0;     // ilk fırsatta hesaplansın
            d.saveVersion = 5;
            steps++;
        }

        // Sürüm 6: Laboratuvarım'ın "görüldü" kaydı (Faz 2 / 2.4). Eski
        // kayıtta yok. GÖÇTE MEVCUT KEŞİFLERİN HEPSİ GÖRÜLDÜ SAYILIR —
        // yoksa panel ilk açılışta 18 şişeyi birden oynatırdı (animasyon
        // yağmuru). Hangi taşların üretildiğini bu derleme BİLMEZ (katalog
        // Assembly-CSharp'ta), bu yüzden burada yalnızca bayrak kurulur;
        // anlık görüntüyü Collection.RunSeenBackfillOnce alır ve
        // ProgressionBootstrap onu defter doldurmasından SONRA çağırır.
        if (d.saveVersion < 6)
        {
            if (d.seenCompounds == null) d.seenCompounds = new List<string>();
            d.seenBackfillDone = 0;     // ilk fırsatta anlık görüntü alınsın
            d.saveVersion = 6;
            steps++;
        }

        // Sürüm 7: Araştırma Puanı ve yükseltmeler (Faz 2 / 2.6). Eski kayıtta
        // bakiye ve basamak listesi yok. GERİYE DÖNÜK HESAP BURADA YAPILMAZ:
        // kazanç tabloları Nexum.Progression'da, kayıt katmanı hiçbir
        // derlemeye bağlı değil (XP, yıldız ve tarif defteriyle aynı desen).
        // Bakiyeyi ResearchService.RunBackfillOnce KAYITLI DEFTERLERDEN
        // (bölüm XP defteri, keşif kümesi, quiz sayacı, yıldız maskeleri,
        // rozetler) türetir; ProgressionBootstrap sırayı kurar. Uydurulan
        // hiçbir şey yok: defterde olmayan, bakiyeye de girmez.
        // totalScore bu adımda terk edilir (alan kalktı).
        if (d.saveVersion < 7)
        {
            if (d.upgradeTiers == null) d.upgradeTiers = new List<int>();
            d.rpBackfillDone = 0;     // ilk fırsatta hesaplansın
            d.saveVersion = 7;
            steps++;
        }

        // Sürüm 8: günlük bulmaca takvimi ve Katalizör Serisi (Faz 3 / 3.3).
        // Eski kayıtta çözülen gün, seri ve numune kaydı yok. GERİYE DÖNÜK
        // DOLDURMA YOK ve bu bilerek: bulmaca bu sürümden ÖNCE ekranlara
        // bağlı değildi (yalnızca geliştirici paneli), yani hiçbir oyuncunun
        // gerçek bir geçmişi yok; uydurmak seri rozetini sahte yapardı.
        // Boş liste "henüz çözülmedi" ile aynı davranır.
        if (d.saveVersion < 8)
        {
            if (d.dailySolvedDays == null) d.dailySolvedDays = new List<string>();
            if (d.freezeUsedMonths == null) d.freezeUsedMonths = new List<string>();
            if (d.streakLastDay == null) d.streakLastDay = "";
            d.saveVersion = 8;
            steps++;
        }

        // Sürüm 9: günlük ödüller, ay tamamlama, numune stoğu (Faz 3 / 3.4).
        // GERİYE DÖNÜK ÖDÜL YOK ve bu bilerek: sürüm 8'in çözülen günleri
        // gerçek bir geçmiş değil (3.3 birleşmedi, günlük bulmaca yalnızca
        // geliştirici paneliyle oynanıyordu); onlara ödül uydurmak, ödül
        // defterini sahte günlerle doldururdu. Boş listeler "henüz ödül
        // alınmadı" demektir. Kayıtlı günlerin AY TAMAMLAMASI da yazılmaz:
        // işaret yalnızca bir çözümde değerlendirilir.
        if (d.saveVersion < 9)
        {
            if (d.dailyRewardDays == null) d.dailyRewardDays = new List<string>();
            if (d.dailyRewardLiveDays == null) d.dailyRewardLiveDays = new List<string>();
            if (d.completedMonths == null) d.completedMonths = new List<string>();
            d.saveVersion = 9;
            steps++;
        }

        // 9 -> 10 (3.5): hatırlatma alanları. Geriye dönük doldurulacak bir şey
        // YOK: hatırlatma kapalı, oturum sayacı 0'dan başlar (güncellemeden sonraki
        // ilk açılış "ilk oturum" sayılır ve gerekçe kartı göstermez), izin hiç
        // sorulmadı. JsonUtility eski kayıtta eksik int alanlara 0 yazar, ama
        // reminderMinutes'in varsayılanı 1200: sınır dışı 0 gelirse onarım 420'ye
        // çeker, o yüzden burada açıkça varsayılana alınır.
        if (d.saveVersion < 10)
        {
            if (d.reminderMinutes < ReminderMinMinutes || d.reminderMinutes > ReminderMaxMinutes)
                d.reminderMinutes = 1200;
            d.saveVersion = 10;
            steps++;
        }

        return steps;
    }

    // Eski (şemasız) PlayerPrefs anahtarları. Bir sürüm boyunca SİLİNMEZ:
    // oyuncu eski sürüme dönerse verisi yerinde kalsın.
    private const string LegacyPlayerName = "PlayerName";
    private const string LegacyPlayerEmail = "PlayerEmail";
    private const string LegacyNexumId = "NexumID";
    private const string LegacyAvatarIndex = "PlayerAvatarIndex";
    private const string LegacySelectedLevel = "SelectedLevel";
    private const string LegacyGameMode = "SelectedGameMode";
    private const string LegacyUnlockedLevel = "UnlockedLevel";
    private const string LegacyMaxLevelUnlocked = "MaxLevelUnlocked";
    private const string LegacyTotalSynthesis = "TotalSynthesis";
    private const string LegacyTotalAccidents = "TotalAccidents";
    private const string LegacyQuizCorrect = "QuizCorrect";
    private const string LegacyQuizAttempts = "QuizAttempts";
    private const string LegacyMusicOn = "MusicOn";
    private const string LegacySfxOn = "SfxOn";
    private const string LegacyMentorHintsOn = "MentorHintsOn";
    private const string LegacyFlashcardsOn = "FlashcardsOn";
    private const string LegacyTutorialPrefix = "TutorialRead_Level_";
    private const int LegacyTutorialScan = 32;   // bölüm sayısından bol fazlası

    private static SaveData MigrateFromLegacy()
    {
        SaveData d = new SaveData();

        if (!PlayerPrefs.HasKey(LegacyPlayerName) && !PlayerPrefs.HasKey(LegacyTotalSynthesis))
        {
            Debug.Log($"{Tag}: eski kayıt yok, temiz başlangıç");
            return d;
        }

        d.playerName = PlayerPrefs.GetString(LegacyPlayerName, d.playerName);
        d.playerEmail = PlayerPrefs.GetString(LegacyPlayerEmail, d.playerEmail);
        d.nexumId = PlayerPrefs.GetString(LegacyNexumId, d.nexumId);
        d.avatarIndex = PlayerPrefs.GetInt(LegacyAvatarIndex, d.avatarIndex);

        d.selectedLevel = PlayerPrefs.GetInt(LegacySelectedLevel, d.selectedLevel);
        d.gameMode = PlayerPrefs.GetInt(LegacyGameMode, d.gameMode);

        d.unlockedLevel = PlayerPrefs.GetInt(LegacyUnlockedLevel, d.unlockedLevel);
        d.maxLevelUnlocked = PlayerPrefs.GetInt(LegacyMaxLevelUnlocked, d.maxLevelUnlocked);

        d.totalSynthesis = PlayerPrefs.GetInt(LegacyTotalSynthesis, d.totalSynthesis);
        d.totalAccidents = PlayerPrefs.GetInt(LegacyTotalAccidents, d.totalAccidents);
        d.quizCorrect = PlayerPrefs.GetInt(LegacyQuizCorrect, d.quizCorrect);
        d.quizAttempts = PlayerPrefs.GetInt(LegacyQuizAttempts, d.quizAttempts);

        d.musicOn = PlayerPrefs.GetInt(LegacyMusicOn, d.musicOn);
        d.sfxOn = PlayerPrefs.GetInt(LegacySfxOn, d.sfxOn);
        d.mentorHintsOn = PlayerPrefs.GetInt(LegacyMentorHintsOn, d.mentorHintsOn);
        d.flashcardsOn = PlayerPrefs.GetInt(LegacyFlashcardsOn, d.flashcardsOn);

        for (int i = 0; i < LegacyTutorialScan; i++)
        {
            if (PlayerPrefs.GetInt(LegacyTutorialPrefix + i, 0) == 1) d.tutorialReadLevels.Add(i);
        }

        Repair(d);
        Debug.Log($"{Tag}: eski kayıt göç ettirildi (oyuncu=\"{d.playerName}\", " +
                  $"sentez={d.totalSynthesis}, açılan bölüm={d.unlockedLevel}, " +
                  $"okunmuş föy={d.tutorialReadLevels.Count})");
        return d;
    }

    // --------------------------------------------------------------- kolaylık

    public static bool IsTutorialRead(int levelIndex)
    {
        return Data.tutorialReadLevels.Contains(levelIndex);
    }

    public static void SetTutorialRead(int levelIndex)
    {
        if (Data.tutorialReadLevels.Contains(levelIndex)) return;
        Data.tutorialReadLevels.Add(levelIndex);
        MarkDirty();
    }

    public static bool HasProfile
    {
        get { return !string.IsNullOrEmpty(Data.playerName); }
    }
}
