using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BÖLÜM ÖNİZLEME KARTI (Faz 2 / 2.5) — açık bir düğüme dokununca açılır.
///
/// Dört şey söyler, hiçbirini KENDİSİ hesaplamaz:
///   HEDEF              -> <see cref="LevelPlan.Goals"/> (taşın KENDİ görseli)
///   GEREKEN TEPKİMELER -> <see cref="LevelPlan.Steps"/> (üretim grafiği)
///   YILDIZLAR          -> <see cref="StarService"/> + <see cref="StarRules"/>
///   EN İYİ SONUÇ       -> <see cref="StarService.BestMoves"/>, biçim
///                         <see cref="MoveCount"/> ("27 / 37 hamle")
///
/// <b>KEŞİF BOZULMAZ.</b> Keşfedilmemiş tarif "? + ? → ?" yazar — tarif
/// defteriyle AYNI dil ve aynı simge anahtarı
/// (<c>recipebook.locked_symbol</c>). Kart "hangi tepkimeler gerekiyor"
/// sorusunun KAÇ TANE olduğunu söyler, hangisi olduğunu söylemez; defter
/// de böyle çalışıyor.
///
/// <b>Denklem metni TEK KAYNAKTAN</b> (<see cref="ReactionText"/>): kart
/// kendi "A + B → C" kalıbını kurmaz. Ok karakteri fontlarda yok, TMP
/// sprite'ı olarak geliyor.
///
/// <b>KART PANEL DEĞİL.</b> Açmak sahne yüklemez, panel de değiştirmez;
/// haritanın üstünde bir katman açılır. Bölümü başlatan tek yol
/// <see cref="StartLevel"/> ve o <c>MainMenuManager.LoadLevel</c>
/// çağırıyor — ikinci bir "bölüm başlat" yolu yok.
///
/// Kart YALNIZCA MainMenu sahnesinde kurulu, çünkü haritaya yalnızca ana
/// menüden giriliyor (kurucu sahneleri parametre alıyor:
/// <c>LevelMapBuilder.Scenes</c>). Oyun içinden harita açılacak olursa
/// kart da Game sahnesine kurulur.
/// </summary>
public class LevelPreviewCard : MonoBehaviour
{
    private const string Tag = "NEXUM_PREVIEW";

    [Tooltip("Renkler buradan gelir (UIBuilder bağlar).")]
    public NexumTheme theme;

    [Tooltip("\"BÖLÜM 7 · Level 7\"")]
    public TextMeshProUGUI titleText;

    [Header("Hedefler")]
    [Tooltip("Taşın kendi görseli (katalogdan pişirilmiş sprite).")]
    public Image[] goalIcons;
    public TextMeshProUGUI[] goalSymbolTexts;
    public TextMeshProUGUI[] goalAmountTexts;

    [Tooltip("Yuvalar arası yatay hatve; kullanılan yuvalar buna göre ortalanır.")]
    public float goalSpacing = 260f;

    [Header("Tepkimeler")]
    [Tooltip("SOL sütun. Liste İKİ SÜTUN: on satır tek sütunda 662 birim " +
             "istiyor (ölçüldü), kutu 460.")]
    public TextMeshProUGUI reactionsText;

    [Tooltip("SAĞ sütun; liste beş satıra sığdığında kapalı kalır.")]
    public TextMeshProUGUI reactionsText2;

    [Header("Yıldızlar")]
    [Tooltip("Üç yuva, soldan sağa (StarRules bit sırası).")]
    public Image[] starImages;
    public Sprite starFullSprite;
    public Sprite starEmptySprite;

    [Tooltip("İkinci yıldızın koşulu (hamle sınırı).")]
    public TextMeshProUGUI star2Text;

    [Tooltip("Üçüncü yıldızın koşulu (yardımsız).")]
    public TextMeshProUGUI star3Text;

    [Header("En iyi sonuç")]
    public TextMeshProUGUI bestText;

    [Header("Butonlar")]
    public Button startButton;
    public TextMeshProUGUI startLabel;
    public Button closeButton;

    [Tooltip("Bölümü başlatan tek yol (UIBuilder bağlar).")]
    public MainMenuManager menu;

    /// <summary>
    /// Kartın gösterdiği bölüm; kapalıyken -1.
    ///
    /// Değer ALANDA başlatılıyor, <c>Awake</c>'te DEĞİL: kart sahnede
    /// kapalı duruyor ve kapalı objenin <c>Awake</c>'i hiç koşmaz —
    /// orada sıfırlansaydı kapalı kart "bölüm 0'ı gösteriyorum" derdi.
    /// </summary>
    private int levelIndexShown = -1;

    public int LevelIndex { get { return levelIndexShown; } }

    public bool IsOpen { get { return gameObject.activeSelf; } }

    /// <summary>Kartı doldurup açar.</summary>
    public void Open(int levelIndex)
    {
        if (levelIndex < 0 || levelIndex >= LevelProgress.Count)
        {
            Debug.LogError($"{Tag}: akil disi bolum indeksi {levelIndex}");
            return;
        }

        levelIndexShown = levelIndex;
        Fill();
        gameObject.SetActive(true);
    }

    /// <summary>Kartı kapatır (kapat düğmesi ve geri tuşu).</summary>
    public void Close()
    {
        levelIndexShown = -1;
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    /// <summary>
    /// "BAŞLA" / "TEKRAR DENE". Sahne yükleyen TEK nokta
    /// (<c>NexumValidation.SceneLoadMethods</c> içinde kayıtlı).
    /// </summary>
    public void StartLevel()
    {
        if (LevelIndex < 0)
        {
            Debug.LogError($"{Tag}: kart kapali, bolum baslatilamadi");
            return;
        }

        if (menu == null)
        {
            Debug.LogError($"{Tag}: MainMenuManager bagli degil (LevelMapBuilder kosturulmali)");
            return;
        }

        menu.LoadLevel(LevelIndex);
    }

    // ------------------------------------------------------------- doldurma

    /// <summary>Kartı güncel kayda ve kataloga göre yazar.</summary>
    public void Fill()
    {
        FillTitle();
        FillGoals();
        FillReactions();
        FillStars();
        FillBest();
        FillButton();
    }

    private void FillTitle()
    {
        if (titleText == null) return;

        string ad = LevelPlan.LevelName(LevelIndex);
        titleText.text = string.IsNullOrEmpty(ad)
            ? Loc.Format(CodeStrings.ResultLevelOnly, LevelIndex + 1)
            : Loc.Format(CodeStrings.ResultLevelLine, LevelIndex + 1, ad);
    }

    /// <summary>
    /// Hedefler, taşın KENDİ görseliyle. Sprite katalogda pişirilmiş
    /// (<c>RecipeCatalog.TileInfo.sprite</c>): taş prefab'ları yalnızca
    /// Game sahnesinde, kart ise ana menüde açılıyor. Sonuç kartı aynı
    /// sprite'ı prefab'dan okuyor; ikisi aynı görsel çünkü katalog oradan
    /// pişiriliyor.
    ///
    /// Kullanılan yuvalar ORTALANIR (sonuç kartıyla aynı desen): iki
    /// yuvanın biri boşken hedef sola kaymasın.
    /// </summary>
    private void FillGoals()
    {
        if (goalIcons == null) return;

        List<LevelPlan.Goal> hedefler = LevelPlan.Goals(LevelIndex);
        int kullanilan = Mathf.Min(hedefler.Count, goalIcons.Length);

        for (int i = 0; i < goalIcons.Length; i++)
        {
            Image icon = goalIcons[i];
            if (icon == null) continue;

            bool dolu = i < kullanilan;
            Transform slot = icon.transform.parent;
            if (slot != null && slot.gameObject.activeSelf != dolu) slot.gameObject.SetActive(dolu);
            if (!dolu) continue;

            RectTransform slotRect = slot as RectTransform;
            if (slotRect != null)
            {
                float x = (i - (kullanilan - 1) * 0.5f) * goalSpacing;
                slotRect.anchoredPosition = new Vector2(x, slotRect.anchoredPosition.y);
            }

            LevelPlan.Goal hedef = hedefler[i];

            icon.sprite = hedef.sprite;
            icon.enabled = hedef.sprite != null;

            if (goalSymbolTexts != null && i < goalSymbolTexts.Length && goalSymbolTexts[i] != null)
            {
                goalSymbolTexts[i].text = hedef.symbol;
            }

            if (goalAmountTexts != null && i < goalAmountTexts.Length && goalAmountTexts[i] != null)
            {
                goalAmountTexts[i].text = Loc.Format(CodeStrings.ResultGoalAmount, hedef.amount);
            }
        }
    }

    /// <summary>
    /// Gereken tepkimeler, üretim grafiğinden. Keşfedilmiş tarif tam
    /// yazılır, keşfedilmemiş "? + ? → ?" olur — satır SAYISI gerçek,
    /// yani oyuncu işin boyunu görür ama cevabı görmez.
    /// </summary>
    private void FillReactions()
    {
        if (reactionsText == null) return;

        ReactionText.Bind(reactionsText);

        Color dim = theme != null ? theme.palette.textSecondary : Color.gray;
        Color bright = theme != null ? theme.palette.primaryBright : Color.cyan;
        string kilit = Loc.Get(CodeStrings.RecipeBookLockedSymbol);

        List<LevelPlan.Step> adimlar = LevelPlan.Steps(LevelIndex);

        // İKİ SÜTUN. Ölçüm: on tepkime tek sütunda 662 birim istiyor,
        // kutu 460 — ve punto küçültmek yasak (çalışma zamanı auto-size
        // yok, 30 zaten en küçük metin rolü). Sütun sayısı sabit 2:
        // en geniş satır 276 birim, sütun 414; üçüncü sütun sığmazdı.
        int solSatir = reactionsText2 != null ? (adimlar.Count + 1) / 2 : adimlar.Count;

        reactionsText.text = Sutun(adimlar, 0, solSatir, dim, bright, kilit);

        if (reactionsText2 != null)
        {
            ReactionText.Bind(reactionsText2);
            string sag = Sutun(adimlar, solSatir, adimlar.Count, dim, bright, kilit);
            reactionsText2.text = sag;

            // Boş sütun KAPATILIR: açık kalan boş kutu ölçümde de
            // görünür ve kartın en kötü hâlini yanıltır.
            bool dolu = !string.IsNullOrEmpty(sag);
            if (reactionsText2.gameObject.activeSelf != dolu)
            {
                reactionsText2.gameObject.SetActive(dolu);
            }
        }
    }

    /// <summary>Bir sütunun metni; satırları TEK kaynaktan dizer.</summary>
    private string Sutun(List<LevelPlan.Step> adimlar, int bas, int son,
                         Color dim, Color bright, string kilit)
    {
        StringBuilder sb = new StringBuilder();

        for (int i = bas; i < son && i < adimlar.Count; i++)
        {
            if (sb.Length > 0) sb.Append('\n');

            LevelPlan.Step a = adimlar[i];
            sb.Append(a.discovered
                ? ReactionText.Colored(a.inputASymbol, a.inputBSymbol, a.productSymbol, dim, bright)
                : ReactionText.Colored(kilit, kilit, kilit, dim, dim));
        }

        return sb.ToString();
    }

    /// <summary>
    /// Ekranda duran tepkime listesinin TAMAMI (iki sütun birlikte).
    /// Ölçümler ve "keşif sızmıyor" kontrolü buradan okur; tek sütuna
    /// bakmak listenin yarısını ölçmek olurdu.
    /// </summary>
    public string ReactionsOnScreen
    {
        get
        {
            string sol = reactionsText != null ? reactionsText.text : "";
            string sag = reactionsText2 != null && reactionsText2.gameObject.activeSelf
                ? reactionsText2.text
                : "";
            return string.IsNullOrEmpty(sag) ? sol : sol + "\n" + sag;
        }
    }

    /// <summary>
    /// Kazanılmış yıldızlar + KOŞULLAR. Koşul satırları kazanıldıysa
    /// başarı renginde, kazanılmadıysa sönük: oyuncu hangi işin
    /// kaldığını renkten de görür (renk TEK BAŞINA değil — yuvalar da
    /// dolu/boş).
    /// </summary>
    private void FillStars()
    {
        int maske = StarService.StarsFor(LevelIndex);

        if (starImages != null)
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;
                bool dolu = StarRules.Has(maske, StarRules.StarAt(i));
                Sprite hedef = dolu ? starFullSprite : starEmptySprite;
                if (hedef != null) starImages[i].sprite = hedef;
            }
        }

        Color kazanildi = theme != null ? theme.palette.success : Color.green;
        Color bekliyor = theme != null ? theme.palette.textSecondary : Color.gray;

        if (star2Text != null)
        {
            int sinir = StarRules.MoveLimit(LevelIndex);
            star2Text.text = sinir > 0
                ? Loc.Format(CodeStrings.PreviewStar2, MoveCount.WithUnit(sinir.ToString()))
                : Loc.Get(CodeStrings.PreviewStar2NoLimit);
            star2Text.color = StarRules.Has(maske, StarRules.UnderMoveLimit) ? kazanildi : bekliyor;
        }

        // Üçüncü koşulun METNİ sabit, bu yüzden onu LocalizedText yazıyor
        // (dil değişince kendiliğinden güncellenir); kart yalnızca RENGİ
        // veriyor. İkinci koşulun metni sınırı içerdiği için dinamik ve
        // onu kart yazar.
        if (star3Text != null)
        {
            star3Text.color = StarRules.Has(maske, StarRules.NoHelp) ? kazanildi : bekliyor;
        }
    }

    /// <summary>
    /// "27 / 37 hamle" — biçim <see cref="MoveCount"/>'tan. Hiç
    /// bitirilmediyse sahte sayı YAZILMAZ, "Henüz oynamadın" denir.
    /// </summary>
    private void FillBest()
    {
        if (bestText == null) return;

        int enIyi = StarService.BestMoves(LevelIndex);
        bestText.text = enIyi > 0
            ? MoveCount.ForLevel(LevelIndex, enIyi, true)
            : Loc.Get(CodeStrings.PreviewBestNone);
    }

    /// <summary>Hiç bitirilmediyse "BAŞLA", bitirildiyse "TEKRAR DENE".</summary>
    private void FillButton()
    {
        if (startLabel == null) return;

        bool bitti = LevelProgress.IsCompleted(LevelIndex);
        startLabel.text = Loc.Get(bitti ? CodeStrings.PreviewRetry : CodeStrings.PreviewStart);
    }

    // ------------------------------------------------------- test erişimi

    /// <summary>Test için: tepkime satırları.</summary>
    public string ReactionLines
    {
        get { return reactionsText != null ? reactionsText.text : null; }
    }

    /// <summary>Test için: görünen hedef yuvası sayısı.</summary>
    public int VisibleGoalCount
    {
        get
        {
            if (goalIcons == null) return 0;

            int n = 0;
            foreach (Image i in goalIcons)
            {
                if (i != null && i.transform.parent != null
                    && i.transform.parent.gameObject.activeSelf) n++;
            }
            return n;
        }
    }
}
