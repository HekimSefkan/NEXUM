using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// PROFİL PANELİNİN İLERLEME KATMANI (Faz 2 / 2.3).
///
/// <see cref="ProfileManager"/> kimlik bilgilerini (ad, kimlik no, e-posta,
/// avatar) ve dört istatistik sayısını yazmaya devam eder; burası 2.3'te
/// eklenenleri sürer: rütbe, XP, ilerleme halkaları, rozet duvarı, mentor
/// bölümü ve bugün GİZLİ olan iki giriş (seri takvimi, Laboratuvarım).
///
/// ================================================================
/// 1. RÜTBE HESABI BURADA DEĞİL
/// ================================================================
/// Rütbe adı, XP çubuğu, kesin XP ve çerçeve malzemesi
/// <see cref="RankDisplay"/> üzerinden yazılır — ana menüdeki profil
/// şeridiyle AYNI nüsha. Kopyalansaydı iki ekran bugün aynı şeyi yazar,
/// ilk değişiklikte sessizce ayrışırdı (ikisi aynı anda görünmüyor).
///
/// ================================================================
/// 2. GÖRÜNÜRLÜK: SİLUET Mİ, GİZLİ Mİ
/// ================================================================
/// Hub'ın kuralı burada da geçerli (<see cref="HubFeatures"/>):
///
///   özelliği HENÜZ OLMAYAN rozet   -> TAMAMEN GİZLİ
///   kazanılabilir ama kazanılmamış -> SİLUET (dokununca nasıl kazanılacağı)
///   kazanılmış                     -> tam parlaklıkta
///
/// "Kazanılabilir mi" sorusunun cevabı <c>Badges.Badge.available</c>;
/// burada ikinci bir liste YOK. Faz 3 gün serisini bitirdiğinde o bayrak
/// açılır ve rozet kendiliğinden görünür — bu dosya değişmez.
///
/// Yuvalar <c>Badges.All</c> ile AYNI SIRADA ve aynı sayıda; eşleşme
/// indeksle kurulur, yuvaya anahtar yazılmaz (iki liste iki kaynak
/// demekti). <c>BadgeWallTests</c> sayıyı ölçüyor.
///
/// ================================================================
/// 3. HALKA YALNIZCA PAYDASI OLANA
/// ================================================================
/// Dört istatistik kartından ikisinin paydası var: "açılan bölüm"
/// (bölüm sayısı) ve "quiz başarısı" (denenen soru). "Toplam sentez" ve
/// "laboratuvar kazası" birer sayaç — bir paydaya bölünemezler ve
/// uydurulmuş bir hedefe ("100 sentez") halka takmak oyuncuya var
/// olmayan bir hedef gösterirdi. O iki kart halkasız kalır.
/// </summary>
public class ProfileView : MonoBehaviour
{
    private const string Tag = "NEXUM_PROFILVIEW";

    // ------------------------------------------------------- kimlik kartı

    [Header("Kimlik kartı — rütbe (hesap: RankDisplay)")]
    [Tooltip("Rütbe adı. Ana menü şeridiyle aynı değeri gösterir.")]
    public TextMeshProUGUI rankText;

    [Tooltip("XP çubuğunun dolan parçası (Image.Type.Filled, yatay).")]
    public Image xpFill;

    [Tooltip("Kesin XP: \"1736 / 2400 XP\". Şeritte yok, kartta var.")]
    public TextMeshProUGUI xpText;

    [Tooltip("Avatarın arkasındaki rütbe çerçevesi; malzeme rütbeden gelir.")]
    public Image rankFrame;

    [Header("Çerçeve malzemeleri (ProgressionTable eşlemesi)")]
    public Sprite materialBronze;
    public Sprite materialSilver;
    public Sprite materialGold;
    public Sprite materialGoldPlus;

    // ------------------------------------------------------------ halkalar

    [System.Serializable]
    public class StatRing
    {
        [Tooltip("Radial dolan halka.")]
        public Image fill;

        [Tooltip("Halkanın ortasındaki oran: \"4 / 7\".")]
        public TextMeshProUGUI valueText;
    }

    [Header("İlerleme halkaları")]
    [Tooltip("Açılan bölüm: payda bölüm sayısı.")]
    public StatRing levelRing;

    [Tooltip("Quiz başarısı: payda denenen soru sayısı.")]
    public StatRing quizRing;

    // ------------------------------------------------------------- rozetler

    [System.Serializable]
    public class BadgeSlot
    {
        public GameObject root;

        [Tooltip("Madalya çerçevesi.")]
        public Image frame;

        [Tooltip("Glif. Kazanılmışta parlak, siluette sönük sprite.")]
        public Image glyph;

        public Sprite glyphEarned;
        public Sprite glyphLocked;

        [Tooltip("Siluete dokunulunca ipucu yazdıran buton.")]
        public Button button;
    }

    [Header("Rozet ızgarası (sıra: Badges.All)")]
    public BadgeSlot[] badgeSlots;

    [Tooltip("Izgaranın altındaki satır: sayaç ya da dokunulan rozetin ipucu.")]
    public TextMeshProUGUI badgeHintText;

    [Tooltip("Siluet rozetin solgunluğu (0..1).")]
    [Range(0f, 1f)]
    public float lockedAlpha = 0.35f;

    // --------------------------------------------------------------- mentor

    [Header("Mentor")]
    public TextMeshProUGUI mentorNameText;
    public Image mentorPortrait;

    /// <summary>
    /// Kimlik kartındaki mentor satırı. Sahnede SABİT "Mentor: Marie
    /// Curie" yazıyordu — hangi mentor seçilmiş olursa olsun. Rütbe
    /// satırıyla aynı hata (docs/DESIGN_TOKENS.md 12.1); aynı yerden
    /// düzeltiliyor, yeni bir satır açılmadan.
    /// </summary>
    [Tooltip("Kimlik kartındaki \"Mentor: ...\" satırı.")]
    public TextMeshProUGUI cardMentorText;

    /// <summary>
    /// Mentor adları ve portreleri KOPYALANMAZ: profil, kayıt ekranının
    /// kendi tablosunu okur. İkinci bir liste (ya da tablodan üretilmiş
    /// bir asset) tutulsaydı, sahnedeki mentor verisi değiştiğinde
    /// profildeki ad sessizce eskide kalırdı.
    ///
    /// Referans sahnede kurulu (<c>ProfileBuilder</c>); çalışma zamanında
    /// arama yapılmıyor ve boş kalırsa validator uyarıyor.
    /// </summary>
    [Tooltip("Mentor adları ve portreleri — kayıt ekranının TABLOSU.")]
    public RegistrationManager mentorSource;

    // -------------------------------------------------- bugün gizli girişler

    [Header("Bugün GİZLİ (bayrakla açılır)")]
    [Tooltip("Seri takvimi (Faz 3): HubFeatures.Streak.")]
    public GameObject streakSection;

    [Tooltip("Takvimin boş durumu: hiç bulmaca çözülmediyse tek gösterim.")]
    public GameObject streakEmptyState;

    [Tooltip("Seri özeti (şu anki / en uzun); boş durumla AYNI yuvada, ikisi birlikte görünmez.")]
    public TextMeshProUGUI streakSummaryText;

    [Tooltip("Son 30 gün, soldan sağa eskiden bugüne; son hücre bugün (3.3).")]
    public Image[] streakDays;

    [Tooltip("Renkler palet rollerinden (UIBuilder bağlar).")]
    public NexumTheme theme;

    [Tooltip("Laboratuvarım girişi (2.4): HubFeatures.Lab.")]
    public GameObject labSection;

    // ----------------------------------------------------------------- akış

    private void OnEnable()
    {
        Loc.LanguageChanged += Apply;
        DailyProgress.Changed += Apply;
        Apply();
    }

    private void OnDisable()
    {
        Loc.LanguageChanged -= Apply;
        DailyProgress.Changed -= Apply;
    }

    /// <summary>Paneldeki her şeyi kayıttan tazeler.</summary>
    public void Apply()
    {
        ApplyRank();
        ApplyRings();
        ApplyBadges();
        ApplyMentor();
        ApplyVisibility();
    }

    // ----------------------------------------------------------------- rütbe

    private void ApplyRank()
    {
        RankDisplay.Apply(new RankDisplay.Slots
        {
            rankText = rankText,
            xpFill = xpFill,
            xpText = xpText,
            materialFrame = rankFrame,
            bronze = materialBronze,
            silver = materialSilver,
            gold = materialGold,
            goldPlus = materialGoldPlus,
        });
    }

    // --------------------------------------------------------------- halkalar

    private void ApplyRings()
    {
        SaveData d = SaveService.Data;

        int bolumSayisi = LevelCount();
        int acik = bolumSayisi > 0 ? Mathf.Clamp(d.maxLevelUnlocked, 0, bolumSayisi) : 0;
        Halka(levelRing, acik, bolumSayisi);

        // Payda DENENEN soru, banka boyu değil: "başarı" oranı oyuncunun
        // cevapladıkları üzerinden okunur. Hiç denenmediyse halka boş ve
        // ortada tire durur (ProfileManager de "—" yazıyor) — %0 yanıltır.
        Halka(quizRing, d.quizCorrect, d.quizAttempts);
    }

    private void Halka(StatRing ring, int pay, int payda)
    {
        if (ring == null) return;

        bool veriVar = payda > 0;

        if (ring.fill != null)
        {
            ring.fill.fillAmount = veriVar ? Mathf.Clamp01(pay / (float)payda) : 0f;
        }

        if (ring.valueText != null)
        {
            ring.valueText.text = veriVar
                ? Loc.Format(CodeStrings.ProfileRatio, pay, payda)
                : "—";
        }
    }

    private static int LevelCount()
    {
        RecipeCatalog catalog = RecipeCatalog.Load();
        return catalog != null && catalog.levels != null ? catalog.levels.Count : 0;
    }

    // --------------------------------------------------------------- rozetler

    private void ApplyBadges()
    {
        if (badgeSlots == null) return;

        if (badgeSlots.Length != Badges.All.Length)
        {
            Debug.LogError($"{Tag}: rozet yuvasi {badgeSlots.Length}, tablo " +
                           $"{Badges.All.Length} — yuvalar tabloyla ayni sirada ve " +
                           "ayni sayida olmali");
        }

        int kazanilan = 0, gorunur = 0;
        int n = Mathf.Min(badgeSlots.Length, Badges.All.Length);

        for (int i = 0; i < n; i++)
        {
            Badges.Badge badge = Badges.All[i];
            BadgeSlot slot = badgeSlots[i];
            if (slot == null) continue;

            // Özelliği olmayan rozet TAMAMEN gizli: kilitli kutu da
            // gösterilmez, çünkü "ne zaman açılacak" sorusunun cevabı yok.
            if (!badge.available)
            {
                if (slot.root != null && slot.root.activeSelf) slot.root.SetActive(false);
                continue;
            }

            gorunur++;
            if (slot.root != null && !slot.root.activeSelf) slot.root.SetActive(true);

            bool var = Badges.IsEarned(badge.key);
            if (var) kazanilan++;

            if (slot.glyph != null)
            {
                Sprite hedef = var ? slot.glyphEarned : slot.glyphLocked;
                if (hedef != null) slot.glyph.sprite = hedef;
                slot.glyph.color = Solgunluk(Color.white, var);
            }

            if (slot.frame != null) slot.frame.color = Solgunluk(Color.white, var);

            Baglan(slot, i, var);
        }

        VarsayilanIpucu(kazanilan, gorunur);
    }

    private Color Solgunluk(Color renk, bool kazanilmis)
    {
        renk.a = kazanilmis ? 1f : lockedAlpha;
        return renk;
    }

    /// <summary>
    /// Dokunma bağı HER UYGULAMADA yeniden kurulur: aynı dinleyici iki kez
    /// eklenmesin diye önce temizlenir. Bağ çalışma zamanında kurulduğu
    /// için sahnede kalıcı OnClick yok — yuvanın hangi rozete baktığı
    /// yalnızca indeksten geliyor.
    /// </summary>
    private void Baglan(BadgeSlot slot, int index, bool kazanilmis)
    {
        if (slot.button == null) return;

        slot.button.onClick.RemoveAllListeners();
        int kopya = index;
        slot.button.onClick.AddListener(() => RozeteDokunuldu(kopya));
    }

    /// <summary>
    /// Rozete dokunuldu: kazanılmışta adı, siluette NASIL kazanılacağı
    /// yazılır. "Kilitli" demek bilgi vermez.
    /// </summary>
    public void RozeteDokunuldu(int index)
    {
        if (badgeHintText == null) return;
        if (index < 0 || index >= Badges.All.Length) return;

        Badges.Badge badge = Badges.All[index];
        bool var = Badges.IsEarned(badge.key);

        badgeHintText.text = var
            ? Loc.Get(badge.nameKey)
            : Loc.Get(NasilKazanilir(badge.key));

        if (UIManager.Instance != null) UIManager.Instance.PlayButtonSound();
    }

    /// <summary>
    /// Rozet anahtarı -> "nasıl kazanılır" sözlük anahtarı.
    ///
    /// Tanımsız rozet SESSİZCE geçmez: bir rozet kazanılabilir yapılıp
    /// metni yazılmazsa siluete dokunan oyuncu boş satır görürdü.
    /// </summary>
    private static string NasilKazanilir(string badgeKey)
    {
        switch (badgeKey)
        {
            case Badges.FirstSynthesis: return CodeStrings.BadgeHowFirstSynthesis;
            case Badges.AllReactions: return CodeStrings.BadgeHowAllReactions;
            case Badges.FlawlessLevel: return CodeStrings.BadgeHowFlawlessLevel;
            case Badges.ThreeStars: return CodeStrings.BadgeHowThreeStars;
            case Badges.Streak7: return CodeStrings.BadgeHowStreak7;
            case Badges.Streak30: return CodeStrings.BadgeHowStreak30;
            case Badges.Streak100: return CodeStrings.BadgeHowStreak100;
            case Badges.DailyPuzzle10: return CodeStrings.BadgeHowDailyPuzzle10;
        }

        Debug.LogError($"{Tag}: \"{badgeKey}\" kazanilabilir ama nasil kazanilacagi yazili degil");
        return CodeStrings.ProfileBadgesTitle;
    }

    private void VarsayilanIpucu(int kazanilan, int gorunur)
    {
        if (badgeHintText == null) return;
        badgeHintText.text = Loc.Format(CodeStrings.ProfileBadgeCount, kazanilan, gorunur);
    }

    /// <summary>Test ve ölçüm için: bugün ekranda duran rozet sayısı.</summary>
    public int GorunurRozetSayisi
    {
        get
        {
            int n = 0;
            if (badgeSlots == null) return 0;
            for (int i = 0; i < badgeSlots.Length && i < Badges.All.Length; i++)
            {
                if (badgeSlots[i] != null && badgeSlots[i].root != null &&
                    badgeSlots[i].root.activeSelf) n++;
            }
            return n;
        }
    }

    // ----------------------------------------------------------------- mentor

    /// <summary>
    /// Seçilen mentorun adı ve portresi. İkisi de
    /// <see cref="mentorSource"/> üzerinden: kayıt ekranı da aynı tabloyu
    /// okuyor, yani profilde görünen mentor ile kayıtta seçilen mentor
    /// AYNI kaynaktan geliyor.
    ///
    /// Ad iki yerde görünüyor (kartın satırı + mentor bölümü) ama TEK
    /// hesaptan: ikisi de bu metodun okuduğu değeri yazıyor.
    /// </summary>
    private void ApplyMentor()
    {
        if (mentorSource == null) return;

        int index = SaveService.Data.avatarIndex;
        MentorData[] tablo = mentorSource.mentors;
        string ad = (tablo != null && index >= 0 && index < tablo.Length)
            ? tablo[index].mentorName
            : "";

        if (mentorNameText != null) mentorNameText.text = ad;

        if (cardMentorText != null)
        {
            cardMentorText.text = string.IsNullOrEmpty(ad)
                ? ""
                : Loc.Format(CodeStrings.ProfileMentorLine, ad);
        }

        if (mentorPortrait != null)
        {
            Sprite[] portreler = mentorSource.avatarSprites;
            if (portreler != null && index >= 0 && index < portreler.Length &&
                portreler[index] != null)
            {
                mentorPortrait.sprite = portreler[index];
            }
        }
    }

    // ------------------------------------------------------------ görünürlük

    private void ApplyVisibility()
    {
        Ayarla(streakSection, HubFeatures.Streak);
        Ayarla(labSection, HubFeatures.Lab);

        // Seri verisi KAYITTAN gelir (DailyProgress; ikinci bir kayıt yok).
        // Bölüm açıksa ya özet ya boş durum görünür, ikisi aynı yuvada.
        if (!HubFeatures.Streak) return;

        DailyProgress.Refresh();
        bool var = StreakVarMi();

        if (streakEmptyState != null && streakEmptyState.activeSelf == var)
            streakEmptyState.SetActive(!var);

        if (streakSummaryText != null)
        {
            if (streakSummaryText.gameObject.activeSelf != var)
                streakSummaryText.gameObject.SetActive(var);

            streakSummaryText.text = Loc.Format(CodeStrings.ProfileStreakSummary,
                DailyProgress.CurrentStreak, DailyProgress.LongestStreak);
        }

        DrawStreakDays();
    }

    /// <summary>Hiç bulmaca çözülmüş mü? (Boş durumun tek ölçütü.)</summary>
    private static bool StreakVarMi()
    {
        return DailyProgress.SolvedCount > 0 || DailyProgress.LongestStreak > 0;
    }

    /// <summary>
    /// Son 30 gün, soldan sağa eskiden bugüne; son hücre HER ZAMAN bugün.
    /// Çözülmüş gün başarı rengi, bugün altın (çözülmemişse yarı saydam),
    /// geri kalanı sönük. Renkler palet rollerinden.
    /// </summary>
    private void DrawStreakDays()
    {
        if (streakDays == null || theme == null) return;

        Nexum.Daily.DailyDate today = DailyClock.LocalToday;
        Color none = theme.palette.textPrimary; none.a = 0.25f;
        Color todayOpen = theme.palette.warning; todayOpen.a = 0.6f;

        for (int i = 0; i < streakDays.Length; i++)
        {
            Image cell = streakDays[i];
            if (cell == null) continue;

            Nexum.Daily.DailyDate day = today.AddDays(i - (streakDays.Length - 1));
            bool solved = DailyProgress.IsSolved(day);
            bool isToday = i == streakDays.Length - 1;

            if (solved) cell.color = isToday ? theme.palette.warning : theme.palette.success;
            else cell.color = isToday ? todayOpen : none;
        }
    }

    private static void Ayarla(GameObject go, bool gorunur)
    {
        if (go != null && go.activeSelf != gorunur) go.SetActive(gorunur);
    }
}
