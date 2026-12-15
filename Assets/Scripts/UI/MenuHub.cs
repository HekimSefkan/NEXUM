using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ana menü hub'ını görünürlük bayraklarına ve GERÇEK KAYDA göre kurar (1.7).
///
/// İki iş yapar, üçüncüsünü yapmaz:
///  1. <b>Görünürlük.</b> Her giriş <see cref="HubFeatures"/>'a bakar.
///     Uygulanmamış giriş kapatılır; bütün çocukları kapalı olan satır da
///     kapatılır, böylece düzende boşluk kalmaz ve satırlar yeniden akar.
///  2. <b>Durum satırları.</b> "Bölüm 5 · kaldığın yerden", "5 / 7 açık",
///     "10 / 21 tepkime" — hepsi kayıttan okunur. <b>Sahte değer yok:</b>
///     verisi olmayan alan (rütbe, XP, seri) gösterilmez, uydurulmaz.
///  3. Panel AÇMAZ. Butonların OnClick bağları sahnede duruyor ve
///     DEĞİŞMEDİ; hub yalnızca neyin görüneceğine ve ne yazacağına karar
///     verir. Böylece "her giriş eskisiyle aynı hedefi çağırıyor" sözü
///     kodla değil, sahnedeki bağın kendisiyle korunuyor.
/// </summary>
public class MenuHub : MonoBehaviour
{
    [Header("Profil şeridi")]
    public TextMeshProUGUI playerNameText;
    [Tooltip("Rütbe + XP (Faz 2): HubFeatures.RankAndXp ile yönetilir.")]
    public GameObject rankXpGroup;

    [Tooltip("Rütbe adı (2.1). Metin sözlükten, rütbe ProgressionService'ten.")]
    public TextMeshProUGUI rankText;

    [Tooltip("XP çubuğunun DOLAN parçası (Image.Type.Filled, yatay).")]
    public Image xpFill;
    [Tooltip("Gün serisi rozeti (Faz 3): HubFeatures.Streak ile yönetilir.")]
    public GameObject streakBadge;

    [Tooltip("Rozetin metni: şu anki seri (3.3).")]
    public TextMeshProUGUI streakBadgeText;

    [Tooltip("Araştırma Puanı bakiye çipi (2.6). Bakiye ResearchService'ten.")]
    public TextMeshProUGUI researchPointsText;

    [Header("Kahraman kart")]
    [Tooltip("Kartın büyük etiketinin sözlük bağı. Metni LocalizedText " +
             "yazar (tek yazıcı), ANAHTARI bu script seçer: her bölüm üç " +
             "yıldızlı olduğunda kart bölüm başlatmaz, haritayı açar ve " +
             "etiket onu söyler.")]
    public LocalizedText heroLabel;

    public TextMeshProUGUI heroStatusText;
    [Tooltip("3 yıldız (2.2): HubFeatures.Stars ile yönetilir.")]
    public GameObject heroStars;

    [Tooltip("Kahraman karttaki üç yuva, soldan sağa (StarRules bit sırası).")]
    public Image[] heroStarImages;

    [Tooltip("Kazanılmış yıldız görseli.")]
    public Sprite starFullSprite;

    [Tooltip("Kazanılmamış yıldız görseli.")]
    public Sprite starEmptySprite;

    [Header("İkili kart")]
    public GameObject levelSelectCard;
    public TextMeshProUGUI levelSelectStatusText;
    [Tooltip("Günlük bulmaca (Faz 3): HubFeatures.DailyPuzzle ile yönetilir. " +
             "Kendi satırında, TAM GENİŞLİK (3.3).")]
    public GameObject dailyPuzzleCard;

    [Tooltip("Bugünün bulmaca türü (3.3).")]
    public TextMeshProUGUI dailyTypeText;

    [Tooltip("\"Bugün çözülmedi / çözüldü\" (3.3).")]
    public TextMeshProUGUI dailyStatusText;

    [Tooltip("\"3 gün seri\" ya da \"Seriye başla\" (3.3).")]
    public TextMeshProUGUI dailyStreakText;

    [Tooltip("\"Donmuş Numune serini korudu\" bilgisi; tür ve durum satırlarının YERİNE gösterilir.")]
    public TextMeshProUGUI dailyNoticeText;

    [Header("Mod satırı (Faz 5)")]
    public GameObject modeRow;
    public GameObject boilingPointCard;
    public GameObject endlessLabCard;
    public GameObject weeklyExperimentCard;

    [Header("Bilgi satırı")]
    public GameObject recipeBookCard;
    public TextMeshProUGUI recipeBookStatusText;

    [Tooltip("\"Laboratuvarım\" kartı (2.4): HubFeatures.Lab ile yönetilir.")]
    public GameObject myLabCard;

    [Tooltip("Laboratuvarım kartının alt satırı (\"8 / 18 bileşik\").")]
    public TextMeshProUGUI myLabStatusText;

    [Tooltip("Laboratuvarım kartının satırı; kart gizlenince satır da kapanır.")]
    public GameObject labRow;

    [Header("İkon şeridi")]
    public GameObject mentorButton;
    public Image soundIconImage;
    public Sprite soundOnSprite;
    public Sprite soundOffSprite;

    /// <summary>
    /// "Donmuş Numune serini korudu" bilgisi bu hub açıkken gösteriliyor mu?
    /// Bilgi BİR KEZ gösterilir: kayıttaki bekleyen bayrak ilk <see cref="Apply"/>'da
    /// tüketilir, hub kapanınca ekrandan da düşer.
    /// </summary>
    public bool FreezeNoticeVisible { get; private set; }

    private void OnEnable()
    {
        Apply();
    }

    private void OnDisable()
    {
        FreezeNoticeVisible = false;
    }

    /// <summary>
    /// Kartın OYNA düğmesi: bugünün bulmacasını açar. Izgara türleri Game
    /// sahnesini yükler (bulmaca modu), ızgarasız türler PuzzlePanel'i açar
    /// (sahne yüklenmez). Sahne yükleyen metot: <c>NexumValidation.SceneLoadMethods</c>.
    /// </summary>
    public void PlayDaily()
    {
        DailyLauncher.OpenToday();
    }

    /// <summary>Görünürlük + durum satırları. Panel açıldığında çalışır.</summary>
    public void Apply()
    {
        ApplyVisibility();
        ApplyStatus();
        RefreshSoundIcon();
        TryCelebrate();
    }

    // ------------------------------------------------------------ görünürlük

    private void ApplyVisibility()
    {
        Set(heroStars, HubFeatures.Stars);
        Set(rankXpGroup, HubFeatures.RankAndXp);
        Set(streakBadge, HubFeatures.Streak);
        Set(dailyPuzzleCard, HubFeatures.DailyPuzzle);
        Set(boilingPointCard, HubFeatures.BoilingPoint);
        Set(endlessLabCard, HubFeatures.EndlessLab);
        Set(weeklyExperimentCard, HubFeatures.WeeklyExperiment);
        Set(mentorButton, HubFeatures.Mentor);

        // Bütün çocukları kapalı olan satır HİÇ yer kaplamaz. Layout grubu
        // kapalı objeyi hesaba katmıyor, ama satırın kendisi açık kalırsa
        // kendi dolgusu ve aralığı boşluk bırakırdı.
        Set(modeRow, HubFeatures.BoilingPoint || HubFeatures.EndlessLab
                     || HubFeatures.WeeklyExperiment);

        // Laboratuvarım kendi satırında ve TEK çocuğu; bayrak kapanırsa
        // satır da kapanır (mod satırıyla aynı kural).
        Set(myLabCard, HubFeatures.Lab);
        Set(labRow, HubFeatures.Lab);

        // Günlük bulmaca gizliyken Bölüm Seçimi satırın TAMAMINI alır.
        LayoutElement levelElement = levelSelectCard != null
            ? levelSelectCard.GetComponent<LayoutElement>() : null;
        if (levelElement != null)
        {
            levelElement.flexibleWidth = 1f;
            levelElement.minWidth = 0f;
        }
    }

    private static void Set(GameObject go, bool visible)
    {
        if (go != null && go.activeSelf != visible) go.SetActive(visible);
    }

    // ----------------------------------------------------- sıradaki bölüm

    /// <summary>
    /// Oynanacak sıradaki bölüm. <b>Hesap BURADA DEĞİL</b>
    /// (<see cref="LevelProgress.NextLevelIndex"/>): 2.5'te bölüm
    /// haritası da aynı soruyu soruyor (hangi düğüm "SIRADAKİ", harita
    /// açılınca nereye kayacak) ve iki ayrı hesap sessizce ayrışırdı —
    /// menüde "Bölüm 4" yazarken haritada 5. düğüm vurgulanabilirdi.
    ///
    /// <b>TEK KAYNAK:</b> kartın yazdığı bölüm, kartın açtığı bölüm ve
    /// haritanın vurguladığı düğüm hep bu özellikten gelir.
    /// </summary>
    public int NextLevelIndex
    {
        get { return LevelProgress.NextLevelIndex; }
    }

    /// <summary>
    /// KAHRAMAN KARTA DOKUNULDU (2.5). Kartın yazdığı iş neyse onu yapar:
    ///
    ///   oynanacak bölüm var        -> bölümü başlatır
    ///   her bölüm üç yıldızlı      -> BÖLÜM HARİTASINI açar
    ///
    /// İkinci durumda başlatacak bir "sıradaki bölüm" kalmıyor: oyuncunun
    /// yapacak işi kalmadığında kart onu haritaya gönderir, çünkü oradan
    /// istediği bölümü tekrar oynayabilir. Kartın ETİKETİ de bunu söyler
    /// (<see cref="ApplyHero"/>) — buton yazdığından başka bir şey
    /// yapmaz.
    ///
    /// Sahne yükleyen metot: <c>NexumValidation.SceneLoadMethods</c>
    /// içinde kayıtlı.
    /// </summary>
    public void HeroTap()
    {
        if (LevelProgress.AllThreeStars)
        {
            MainMenuManager harita = FindObjectOfType<MainMenuManager>();
            if (harita == null)
            {
                Debug.LogError("MenuHub: MainMenuManager yok, harita açılamadı");
                return;
            }

            // Paneli AÇ, sahne YÜKLEME (CLAUDE.md panel erişimi).
            harita.OpenLevelSelection();
            return;
        }

        StartNextLevel();
    }

    /// <summary>
    /// Sıradaki bölümü başlatır. Kart dışından da çağrılabilir olsun diye
    /// ayrı duruyor; <see cref="HeroTap"/> karar verir, bu metot yapar.
    /// </summary>
    public void StartNextLevel()
    {
        MainMenuManager menu = FindObjectOfType<MainMenuManager>();
        if (menu == null)
        {
            Debug.LogError("MenuHub: MainMenuManager yok, bölüm başlatılamadı");
            return;
        }

        menu.LoadLevel(NextLevelIndex);
    }

    // --------------------------------------------------------- durum satırları

    private void ApplyStatus()
    {
        SaveData data = SaveService.Data;
        int bolumSayisi = LevelCount();

        if (playerNameText != null)
        {
            string ad = data.playerName;
            playerNameText.text = string.IsNullOrWhiteSpace(ad)
                ? Loc.Get(CodeStrings.ProfileDefaultName)
                : ad.Trim();
        }

        if (researchPointsText != null)
        {
            researchPointsText.text = Loc.Format(CodeStrings.HubResearchPoints, ResearchService.Balance);
        }

        ApplyHero();

        if (levelSelectStatusText != null)
        {
            int acik = bolumSayisi > 0 ? Mathf.Clamp(data.maxLevelUnlocked, 1, bolumSayisi) : 0;
            levelSelectStatusText.text = Loc.Format(CodeStrings.HubLevelStatus, acik, bolumSayisi);
        }

        if (recipeBookStatusText != null)
        {
            int kesfedilen = data.discoveredRecipes != null ? data.discoveredRecipes.Count : 0;
            int toplam = RecipeCount();
            recipeBookStatusText.text = Loc.Format(CodeStrings.HubRecipeStatus, kesfedilen, toplam);
        }

        // Laboratuvarım: "8 / 18 bileşik". Sayı UYDURULMAZ, vitrinin kendi
        // kaynağından gelir (Collection -> katalog + tarif defteri); hub
        // ikinci bir sayma kuralı yazmaz.
        if (myLabStatusText != null)
        {
            myLabStatusText.text = Loc.Format(CodeStrings.HubLabStatus,
                                              Collection.ProducedCount, Collection.TotalCount);
        }

        ApplyRank();
        ApplyHeroStars();
        ApplyDaily();
    }

    /// <summary>
    /// GÜNLÜK BULMACA KARTI (3.3): bugünün türü, çözüldü mü, seri. Hepsi
    /// GERÇEK KAYITTAN (<see cref="DailyProgress"/>); sahte değer yok.
    ///
    /// Önce saat gözlenir ve gün uzlaştırılır (<see cref="DailyProgress.Refresh"/>):
    /// bir gün atlanıp Donmuş Numune devreye girdiyse bilgi, tür ve durum
    /// satırlarının YERİNE bir kez yazılır.
    /// </summary>
    private void ApplyDaily()
    {
        if (!HubFeatures.DailyPuzzle && !HubFeatures.Streak) return;

        DailyProgress.Refresh();
        if (DailyProgress.ConsumeFreezeNotice()) FreezeNoticeVisible = true;

        if (dailyTypeText != null)
            dailyTypeText.text = PuzzleMode.TypeName(DailyLauncher.TodayType());

        if (dailyStatusText != null)
        {
            dailyStatusText.text = Loc.Get(DailyProgress.TodaySolved
                ? CodeStrings.DailyStatusSolved
                : CodeStrings.MenuDailyPuzzleUndone);
        }

        // Şerit rozeti: aynı kayıt, aynı kalıp (ikinci bir seri hesabı yok)
        if (streakBadgeText != null)
        {
            int rozetSeri = DailyProgress.CurrentStreak;
            streakBadgeText.text = Loc.Format(CodeStrings.HubStreakBadge, rozetSeri);
        }

        if (dailyStreakText != null)
        {
            int seri = DailyProgress.CurrentStreak;
            dailyStreakText.text = seri > 0
                ? Loc.Format(CodeStrings.DailyStreakDays, seri)
                : Loc.Get(CodeStrings.DailyStreakNone);
        }

        if (dailyNoticeText != null)
        {
            dailyNoticeText.text = Loc.Get(CodeStrings.DailyFreezeNotice);
            Set(dailyNoticeText.gameObject, FreezeNoticeVisible);
        }

        if (dailyTypeText != null) Set(dailyTypeText.gameObject, !FreezeNoticeVisible);
        if (dailyStatusText != null) Set(dailyStatusText.gameObject, !FreezeNoticeVisible);
    }

    /// <summary>
    /// KAHRAMAN KARTIN METNİ (2.5) — üç hâl, hepsi GERÇEK KAYITTAN:
    ///
    ///   1. oynanacak bölüm var   -> "Bölüm 4 · kaldığın yerden"
    ///   2. hepsi bitti, yıldız eksik -> "Bölüm 2 · yıldızları tamamla"
    ///      (en az yıldızlı bölüm; eşitlikte en küçük numara)
    ///   3. hepsi üç yıldızlı     -> "Tüm bölümler üç yıldızlı" ve kart
    ///      artık BÖLÜM HARİTASI'nı açar
    ///
    /// Etiket de burada yazılıyor: kart 3. hâlde bölüm başlatmadığı için
    /// "DENEYİ BAŞLAT" demesi YANLIŞ olurdu. Bu yüzden etiketin üstünde
    /// <c>LocalizedText</c> yok — metnin tek yazıcısı bu metot.
    ///
    /// Yazılan bölüm ile AÇILAN bölüm aynı kaynaktan
    /// (<see cref="NextLevelIndex"/> -> <see cref="LevelProgress"/>).
    /// </summary>
    private void ApplyHero()
    {
        bool hepsiUcYildiz = LevelProgress.AllThreeStars;
        bool hepsiBitti = LevelProgress.AllCompleted;

        if (heroLabel != null)
        {
            // Metnin tek yazıcısı LocalizedText; burada yalnızca ANAHTAR
            // seçiliyor. Böylece dil değişince etiket de kendiliğinden
            // güncelleniyor (iki yazıcı olsaydı biri diğerini geri alırdı).
            heroLabel.key = hepsiUcYildiz ? CodeStrings.HubHeroMap : CodeStrings.HubHero;
            heroLabel.Apply();
        }

        if (heroStatusText == null) return;

        if (hepsiUcYildiz)
        {
            heroStatusText.text = Loc.Get(CodeStrings.HubHeroAllStars);
            return;
        }

        heroStatusText.text = hepsiBitti
            ? Loc.Format(CodeStrings.HubHeroStatusStars, NextLevelIndex + 1)
            : Loc.Format(CodeStrings.HubHeroStatus, NextLevelIndex + 1);
    }

    /// <summary>
    /// Kahraman karttaki yıldızlar: SIRADAKİ bölümün en iyi sonucu
    /// (<see cref="NextLevelIndex"/> — kartın yazdığı ve açtığı bölümle
    /// aynı kaynak). Hiç oynanmadıysa üçü de boş; sahte değer yok.
    /// </summary>
    private void ApplyHeroStars()
    {
        if (heroStarImages == null) return;

        int mask = StarService.StarsFor(NextLevelIndex);

        for (int i = 0; i < heroStarImages.Length; i++)
        {
            if (heroStarImages[i] == null) continue;

            bool dolu = StarRules.Has(mask, StarRules.StarAt(i));
            Sprite hedef = dolu ? starFullSprite : starEmptySprite;
            if (hedef != null) heroStarImages[i].sprite = hedef;
        }
    }

    /// <summary>
    /// Rütbe adı ve XP çubuğu (2.1).
    ///
    /// <b>SAYI YAZILMAZ, ÇUBUK GÖSTERİR.</b> Şeritte rütbe adının yanında
    /// 190 birimlik bir çubuk var; "1736/2400" o kutuda 30 puntoda %88
    /// doluluk demek, yani %85 kuralının üstü. Kesin XP sayısı profil
    /// panelinin işi (2.3); kutlama da toplamı yazıyor. Çubuk ilerlemeyi
    /// anlatmaya yetiyor.
    ///
    /// Çubuğun dolan parçası <c>fillAmount</c> ile sürülür. Dolgu rect'ini
    /// daraltmak denendi ve 9-dilim ÇÖKTÜ: sprite'ın kenarlığı 17+17, yani
    /// 34 birimden dar her dolgu bozuluyor (<c>SlicedCollapseTests</c>).
    /// Filled'da sprite kendi ölçüsünde çizilip kırpılıyor.
    ///
    /// <b>HESAP BURADA DEĞİL.</b> 2.3'te kimlik kartı da rütbeyi
    /// gösterdiği için yazma işi <see cref="RankDisplay"/>'e taşındı; iki
    /// ekran aynı nüshayı kullanıyor. Şerit yalnızca hangi alanları
    /// doldurduğunu söylüyor — kesin XP ve malzeme çerçevesi burada yok,
    /// o ikisi kartın işi.
    /// </summary>
    private void ApplyRank()
    {
        RankDisplay.Apply(new RankDisplay.Slots
        {
            rankText = rankText,
            xpFill = xpFill,
        });
    }

    /// <summary>
    /// Bekleyen rütbe kutlaması. Ana menüde GEREKLİ: geriye dönük hesapla
    /// rütbe atlayan oyuncu kutlamayı bir kez burada görür (oyun sahnesine
    /// girmesi gerekmez).
    ///
    /// Koşulu panelin kendisi biliyor; burada ikinci bir kural YOK. Bayrak
    /// kapalıyken (rütbe henüz oyuncuya gösterilmiyorsa) kutlama da
    /// gösterilmez — tek kaynak <see cref="HubFeatures.RankAndXp"/>.
    /// </summary>
    private void TryCelebrate()
    {
        if (!HubFeatures.RankAndXp) return;

        RankUpPanel panel = RankUpPanel.Instance;
        if (panel != null) panel.ShowIfPending();
    }

    /// <summary>Bölüm sayısı katalogdan (ana menüde LevelManager yok).</summary>
    private static int LevelCount()
    {
        RecipeCatalog catalog = RecipeCatalog.Load();
        return catalog != null && catalog.levels != null ? catalog.levels.Count : 0;
    }

    private static int RecipeCount()
    {
        RecipeCatalog catalog = RecipeCatalog.Load();
        return catalog != null && catalog.entries != null ? catalog.entries.Count : 0;
    }

    // ------------------------------------------------------------------- ses

    /// <summary>
    /// Hızlı sessize alma. <b>TEK KAYNAK:</b> Ayarlar'daki müzik ve efekt
    /// anahtarlarıyla aynı <c>SaveService</c> alanlarını yazar — ikinci bir
    /// "sessiz" kaydı YOK. Ayarlar paneli açıldığında anahtarlar bu değeri
    /// gösterir, tersi de doğru.
    /// </summary>
    public void ToggleMute()
    {
        SaveData data = SaveService.Data;
        bool acik = data.musicOn == 1 || data.sfxOn == 1;
        int yeni = acik ? 0 : 1;

        data.musicOn = yeni;
        data.sfxOn = yeni;
        SaveService.SaveNow();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.UpdateMusicState();
            AudioManager.Instance.PlayButtonSound();
        }

        RefreshSoundIcon();
    }

    /// <summary>Simge kayıttaki duruma göre; ayrı bir bayrak tutulmaz.</summary>
    public void RefreshSoundIcon()
    {
        if (soundIconImage == null) return;

        SaveData data = SaveService.Data;
        bool acik = data.musicOn == 1 || data.sfxOn == 1;

        Sprite hedef = acik ? soundOnSprite : soundOffSprite;
        if (hedef != null) soundIconImage.sprite = hedef;
    }
}
