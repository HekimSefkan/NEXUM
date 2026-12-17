using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using Nexum.Daily;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// IZGARASIZ BULMACA PANELİ (Faz 3 / 3.2) — YALNIZCA MainMenu sahnesi.
///
/// <b>Formül bilmecesi:</b> atom sayısı ipucu gösterilir, oyuncu dört bileşik
/// arasından hangisi olduğunu seçer. <b>Kazayı bul:</b> deney kaydındaki satırlar
/// denklem olarak gösterilir, biri kimyasal olarak İMKÂNSIZDIR; oyuncu o satıra
/// dokunur.
///
/// <b>Bilgi yalnızca katalogdan:</b> formüller katalogdaki taşların sembolü
/// (alt simge TMP <c>&lt;sub&gt;</c>), denklemler <see cref="ReactionText"/>'ten
/// geçer, hatanın açıklaması (hangi element girdilerde yok, doğru ürün) katalogdaki
/// tariften okunur. Hiçbir kimya metni uydurulmaz. Çeldiriciler ve seçenek sırası
/// <see cref="DailyChoices"/>'tan deterministik gelir.
///
/// <b>Yanlış cevap:</b> sınırsız tekrar, ceza yok, KAYDA yazılmaz. Doğru cevap
/// ölçülü bir sonuç kartı açar (parlama yok, tek seferlik ölçek tween'i).
/// <b>Bu panel kayda YALNIZCA günlük alanları yazar</b> (3.3: çözülen gün + seri,
/// <c>DailyProgress</c>; 3.4: günlük ödül defterleri, XP, RP, günlük rozetler —
/// <c>DailyRewards</c>).
///
/// <b>Panel erişimi (CLAUDE.md):</b> yalnızca MainMenu'ye kurulu; oraya hub kartının
/// OYNA düğmesinden, takvim gününden (<c>DailyLauncher</c>) ve geliştirici panelinden
/// açılır. Oyun sahnesinden açma yolu yoktur ve bu bilerek: ızgarasız türlerin
/// oyun sahnesiyle işi yok. Oyun içinden girişi eklenirse Game sahnesine de kurulur.
/// </summary>
public class PuzzlePanel : MonoBehaviour
{
    public const int OptionSlots = 5;

    private static PuzzlePanel instance;

    /// <summary>Kapalı panel de bulunur (Awake kapalıyken çalışmaz).</summary>
    public static PuzzlePanel Instance
    {
        get
        {
            if (instance == null) instance = FindObjectOfType<PuzzlePanel>(true);
            return instance;
        }
    }

    [Header("Ana kart (UIBuilder bağlar)")]
    public GameObject card;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI numberText;
    public TextMeshProUGUI promptText;
    public TextMeshProUGUI clueText;
    public Button[] optionButtons;
    public TextMeshProUGUI[] optionLabels;
    public TextMeshProUGUI feedbackText;

    [Header("Sonuç kartı")]
    public GameObject resultRoot;
    public GameObject resultCard;
    public TextMeshProUGUI resultTitleText;
    public TextMeshProUGUI resultTypeText;
    public TextMeshProUGUI resultAttemptsText;
    public TextMeshProUGUI resultAnswerText;

    [Tooltip("Ödül satırı (3.4): \"+20 XP · +3 RP\", yeni rozet, tamamlanan ay. Ödül yoksa gizli.")]
    public TextMeshProUGUI resultRewardText;

    [Header("Paylaşım (3.5)")]
    [Tooltip("PAYLAŞ düğmesi: sonuç kartı yalnızca çözümde açıldığı için her zaman görünür.")]
    public GameObject resultShareButton;

    [Tooltip("\"Kopyalandı\" yazısı.")]
    public TextMeshProUGUI resultShareToast;

    [Header("Süre (temadan)")]
    public float appearDuration = 0.3f;

    // ---- durum (kayda yazılmaz)
    public DailyPuzzle Puzzle { get; private set; }
    public int Attempts { get; private set; }
    public bool Solved { get; private set; }
    public int CorrectIndex { get; private set; }
    public int OptionCount { get; private set; }

    private DailyCatalog catalog;

    private void Awake() { instance = this; }

    private void OnDestroy() { if (instance == this) instance = null; }

    public bool IsOpen { get { return gameObject.activeInHierarchy; } }

    /// <summary>Izgarasız tür mü?</summary>
    public static bool Handles(DailyPuzzleType type)
    {
        return type == DailyPuzzleType.FormulaRiddle || type == DailyPuzzleType.FindTheAccident;
    }

    // ------------------------------------------------------------ açma

    /// <summary>Bulmacayı açar; ızgarasız tür değilse false.</summary>
    public bool Open(DailyPuzzle puzzle)
    {
        if (puzzle == null || !Handles(puzzle.Type)) return false;

        catalog = DailyService.Catalog();
        Puzzle = puzzle;
        Attempts = 1;
        Solved = false;

        if (titleText != null) titleText.text = PuzzleMode.TypeName(puzzle.Type);
        if (numberText != null) numberText.text = Loc.Format(CodeStrings.PuzzleNumberDate, puzzle.Number, puzzle.Date);
        if (feedbackText != null) feedbackText.text = "";
        if (resultRoot != null) resultRoot.SetActive(false);

        string[] labels;
        if (puzzle.Type == DailyPuzzleType.FormulaRiddle) labels = FillFormula();
        else labels = FillAccident();

        OptionCount = labels.Length;
        for (int i = 0; i < OptionSlots; i++)
        {
            bool used = i < labels.Length;
            Button btn = optionButtons != null && i < optionButtons.Length ? optionButtons[i] : null;
            if (btn == null) continue;
            btn.gameObject.SetActive(used);
            btn.interactable = true;
            if (used && optionLabels != null && i < optionLabels.Length && optionLabels[i] != null)
            {
                ReactionText.Bind(optionLabels[i]);
                optionLabels[i].text = labels[i];
            }
        }

        if (card != null) card.SetActive(true);
        gameObject.SetActive(true);
        Appear(card);
        return true;
    }

    private string[] FillFormula()
    {
        promptText.text = Loc.Get(CodeStrings.PuzzleFormulaPrompt);

        List<string> atoms = new List<string>();
        foreach (DailyClueAtom a in Puzzle.Clue) atoms.Add(a.Element + ": " + a.Count);
        clueText.gameObject.SetActive(true);
        clueText.text = Loc.Format(CodeStrings.PuzzleFormulaClue, string.Join(", ", atoms.ToArray()));

        int correct;
        string[] names = DailyChoices.FormulaOptions(Puzzle, catalog, out correct);
        CorrectIndex = correct;

        string[] labels = new string[names.Length];
        for (int i = 0; i < names.Length; i++) labels[i] = Symbol(names[i]);
        return labels;
    }

    private string[] FillAccident()
    {
        promptText.text = Loc.Get(CodeStrings.PuzzleAccidentPrompt);
        clueText.gameObject.SetActive(false);

        CorrectIndex = Puzzle.AccidentIndex;
        string[] labels = new string[Puzzle.Log.Count];
        for (int i = 0; i < labels.Length; i++)
        {
            DailyLogLine l = Puzzle.Log[i];
            labels[i] = ReactionText.Equation(Symbol(l.A), Symbol(l.B), Symbol(l.Product));
        }
        return labels;
    }

    private string Symbol(string tileName)
    {
        return catalog.Tile(catalog.IdOf(tileName)).Symbol;
    }

    // ------------------------------------------------------------ cevap

    /// <summary>Seçenek butonları buraya bağlıdır (OnClick, int argümanlı).</summary>
    public void Choose(int index)
    {
        if (Puzzle == null || Solved || index < 0 || index >= OptionCount) return;

        if (index == CorrectIndex)
        {
            Solved = true;
            DailyRewards.Solved(Puzzle.Date);   // yalnızca günlük alanlar + ödül defterleri (3.3/3.4)
            ShowResult();
            return;
        }

        // Yanlış: ceza yok, sınırsız tekrar; seçilen seçenek soluklaşır.
        Attempts++;
        if (optionButtons != null && index < optionButtons.Length) optionButtons[index].interactable = false;
        if (feedbackText != null) feedbackText.text = Loc.Get(CodeStrings.PuzzleWrong);
    }

    private void ShowResult()
    {
        if (resultTitleText != null) resultTitleText.text = Loc.Get(CodeStrings.PuzzleSolvedTitle);
        if (resultTypeText != null) resultTypeText.text = PuzzleMode.TypeName(Puzzle.Type);
        if (resultAttemptsText != null) resultAttemptsText.text = Attempts.ToString();
        if (resultAnswerText != null) resultAnswerText.text = AnswerLine();
        ShowReward();
        DailyShareActions.HideToast(resultShareToast);
        if (resultShareButton != null) resultShareButton.SetActive(true);
        if (feedbackText != null) feedbackText.text = "";

        // Ana kart kapanır: iki kartın dokunma alanları aynı anda ekranda durmaz.
        if (card != null) { card.transform.DOKill(true); card.SetActive(false); }
        if (resultRoot != null) resultRoot.SetActive(true);
        Appear(resultCard);
    }

    /// <summary>
    /// PAYLAŞ (3.5): ızgarasız türlerde satır 2 yanlış denemeler (❌) ve son deneme (✅);
    /// metin bulmaca içeriğini (cevap, formül, tarif) taşımaz.
    /// </summary>
    public void Share()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonSound();
        if (Puzzle == null || !Solved) return;
        string metin = DailyShareActions.BuildText(Puzzle, 0, Attempts - 1);
        DailyShareActions.Share(metin, resultShareToast);
    }

    /// <summary>Ödül satırı: ödül yoksa nesne gizlenir ("ödül yoksa satır çıkmaz").</summary>
    private void ShowReward()
    {
        if (resultRewardText == null) return;

        string metin = DailyRewards.RewardText(DailyRewards.Last);
        resultRewardText.gameObject.SetActive(metin.Length > 0);
        resultRewardText.text = metin;
    }

    /// <summary>Cevabın açıklaması: yalnızca katalogdan okunan bilgi.</summary>
    public string AnswerLine()
    {
        if (Puzzle.Type == DailyPuzzleType.FormulaRiddle)
        {
            return Loc.Format(CodeStrings.PuzzleFormulaAnswer, Symbol(Puzzle.Goals[0].Tile));
        }

        DailyLogLine l = Puzzle.Log[Puzzle.AccidentIndex];
        string truth = DailyChoices.TrueProduct(Puzzle, catalog);
        string eq = ReactionText.Equation(Symbol(l.A), Symbol(l.B), truth.Length > 0 ? Symbol(truth) : "?");
        string line = Loc.Format(CodeStrings.PuzzleAccidentAnswer, eq);

        string missing = DailyChoices.MissingElement(Puzzle, catalog);
        if (missing.Length > 0) line += "\n" + Loc.Format(CodeStrings.PuzzleAccidentMissing, missing);
        return line;
    }

    // ------------------------------------------------------------ kapatma

    /// <summary>KAPAT / geri tuşu.</summary>
    public void Close()
    {
        if (card != null) card.transform.DOKill(true);
        if (resultCard != null) resultCard.transform.DOKill(true);
        gameObject.SetActive(false);
    }

    public void ClosePressed()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonSound();
        Close();
    }

    /// <summary>Tek seferlik ölçek: döngü yok, parlama yok.</summary>
    private void Appear(GameObject target)
    {
        if (target == null) return;
        target.transform.DOKill(true);
        target.transform.localScale = Vector3.zero;
        target.transform.DOScale(Vector3.one, appearDuration).SetEase(Ease.OutBack).SetUpdate(true);
    }
}
