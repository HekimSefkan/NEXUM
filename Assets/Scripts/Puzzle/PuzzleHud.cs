using System.Collections;
using Nexum.Daily;
using TMPro;
using UnityEngine;

/// <summary>
/// BULMACA MODU ÜST BANDI (Faz 3 / 3.2) — Game sahnesinde.
///
/// Yalnızca bulmaca modu açıkken (<see cref="PuzzleMode.Active"/>) bir şey
/// yapar; normal bölümde obje sahnede hiç görünmez ve hiçbir davranışı
/// değiştirmez. Mod açıksa:
///  - bandı gösterir: tür adı, "No N  tarih", "HAMLE" + "kullandığın / sınır",
///  - Eksik tarif türünde tarif defterindeki "? + ? [ok] ?" dilini gösterir,
///  - bulmacada anlamı olmayan HUD parçalarını (skor, geri al, ipucu, Joker,
///    katalizör göstergesi) gizler,
///  - çözülünce / başarısız olunca sonuç kartını açar.
///
/// "Üst bant" ScoreButton'ın satırında durur (hedef kutularıyla tahta
/// arasındaki boşluk); skor bulmacada gösterilmediği için o satır boştur.
/// </summary>
public class PuzzleHud : MonoBehaviour
{
    [Header("Parçalar (UIBuilder bağlar)")]
    [Tooltip("Üst bant: yalnızca bulmaca modunda açılır.")]
    public GameObject bar;

    public TextMeshProUGUI typeText;
    public TextMeshProUGUI numberText;
    public TextMeshProUGUI movesText;

    [Tooltip("Eksik tarif satırı: yalnızca o türde açılır.")]
    public TextMeshProUGUI hiddenRecipeText;

    [Tooltip("Çözüldü / başarısız sonuç kartı.")]
    public PuzzleResultPanel result;

    [Tooltip("Bulmaca modunda gizlenen normal HUD parçaları.")]
    public GameObject[] hiddenInPuzzle;

    [Header("Süre")]
    [Tooltip("Son hamle görünsün diye sonuç kartı bu kadar sonra açılır (temadan: durationMedium).")]
    public float resultDelay = 0.6f;

    private bool shown;

    private void Start()
    {
        if (!PuzzleMode.Active) return;

        Populate();
        PuzzleMode.Changed += OnChanged;
        shown = true;
        HideNormalHud();
    }

    /// <summary>
    /// Bandı açar ve metinleri doldurur. Start çağırır; cihaz görüntüsü aracı
    /// (edit mode, Start çalışmaz) aynı yolu kullanır — görüntüdeki bant,
    /// oyuncunun göreceği bandın ta kendisi.
    /// </summary>
    public void Populate()
    {
        if (bar != null) bar.SetActive(true);
        FillStatic();
        Refresh();
    }

    private void OnDestroy()
    {
        if (shown) PuzzleMode.Changed -= OnChanged;
    }

    private void Update()
    {
        // Duraklat menüsü kapanınca UIManager gizlediği HUD parçalarını geri
        // açar (hudHiddenWhilePaused); bulmaca modunda yeniden gizlenir.
        if (shown) HideNormalHud();
    }

    private void HideNormalHud()
    {
        if (hiddenInPuzzle == null) return;
        foreach (GameObject go in hiddenInPuzzle)
        {
            if (go != null && go.activeSelf) go.SetActive(false);
        }
    }

    private void FillStatic()
    {
        DailyPuzzle p = PuzzleMode.Puzzle;
        if (p == null) return;

        if (typeText != null) typeText.text = PuzzleMode.TypeName(p.Type);
        if (numberText != null) numberText.text = Loc.Format(CodeStrings.PuzzleNumberDate, p.Number, p.Date);

        bool eksikTarif = p.Type == DailyPuzzleType.MissingRecipe;
        if (hiddenRecipeText != null)
        {
            hiddenRecipeText.gameObject.SetActive(eksikTarif);
            if (eksikTarif)
            {
                // Tarif defterindeki keşfedilmemiş satırın dili: "? + ? [ok] ?"
                string kilit = Loc.Get(CodeStrings.RecipeBookLockedSymbol);
                string denklem = ReactionText.Colored(kilit, kilit, kilit,
                                                      NexumPalette.TextSecondary, NexumPalette.TextSecondary);
                ReactionText.Bind(hiddenRecipeText);
                hiddenRecipeText.text = Loc.Format(CodeStrings.PuzzleHiddenRecipe, denklem);
            }
        }
    }

    private void Refresh()
    {
        if (movesText != null)
        {
            movesText.text = MoveCount.UsedOfLimit(PuzzleMode.MovesUsed, PuzzleMode.MoveLimit);
        }
    }

    private void OnChanged()
    {
        Refresh();

        if (PuzzleMode.Current == PuzzleMode.State.Solved || PuzzleMode.Current == PuzzleMode.State.Failed)
        {
            // Girdi hemen kapanır: sonuç kartı gelene kadar fazladan hamle yapılamaz.
            if (GridManager.Instance != null) GridManager.Instance.enabled = false;
            StartCoroutine(ShowResultAfterDelay());
        }
    }

    private IEnumerator ShowResultAfterDelay()
    {
        yield return new WaitForSeconds(resultDelay);
        if (result != null) result.Show();
    }
}
