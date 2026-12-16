using DG.Tweening;
using Nexum.Daily;
using TMPro;
using UnityEngine;

/// <summary>
/// BULMACA SONUÇ KARTI (Faz 3 / 3.2) — Game sahnesinde.
///
/// Çözüldü ve başarısız durumları için TEK kart: başlık, tür, hamle
/// ("kullandığın / sınır") ve iki buton (TEKRAR DENE, ANA MENÜ).
///
/// <b>Ölçülü kutlama:</b> RankUpPanel ile aynı dil — zemin sabit alfalı düz
/// perde, tek hareket kartın bir seferlik ölçek tween'i (süre temadan);
/// tam ekran parlama, hale ya da yanıp sönme YOK. Başarısızlıkta aynı kart,
/// başlık değişir (ceza yok, sınırsız tekrar).
///
/// <b>Ödül satırı (3.4):</b> çözümde kazanılan XP/RP, yeni rozet ve tamamlanan ay
/// (<see cref="DailyRewards"/>); ödül yoksa satır çıkmaz. Yazılan şeyleri bu panel
/// DEĞİL <c>PuzzleMode.Evaluate</c> yazar, panel yalnızca gösterir.
/// </summary>
public class PuzzleResultPanel : MonoBehaviour
{
    private static PuzzleResultPanel instance;

    /// <summary>Kapalı panel de bulunur (Awake kapalıyken çalışmaz).</summary>
    public static PuzzleResultPanel Instance
    {
        get
        {
            if (instance == null) instance = FindObjectOfType<PuzzleResultPanel>(true);
            return instance;
        }
    }

    [Header("Parçalar (UIBuilder bağlar)")]
    public GameObject card;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI typeText;
    public TextMeshProUGUI movesText;

    [Tooltip("Ödül satırı (3.4): \"+20 XP · +3 RP\", yeni rozet, tamamlanan ay. Ödül yoksa ya da başarısızlıkta gizli.")]
    public TextMeshProUGUI rewardText;

    [Header("Paylaşım (3.5)")]
    [Tooltip("PAYLAŞ düğmesi: YALNIZCA çözüldüyse görünür (başarısızlıkta paylaşılacak sonuç yok).")]
    public GameObject shareButton;

    [Tooltip("\"Kopyalandı\" yazısı: paylaşım anında kısa süre görünür.")]
    public TextMeshProUGUI shareToast;

    [Header("Süre (temadan)")]
    public float appearDuration = 0.3f;

    private void Awake() { instance = this; }

    private void OnDestroy() { if (instance == this) instance = null; }

    public bool IsOpen { get { return gameObject.activeInHierarchy; } }

    /// <summary>Mevcut bulmaca durumuna göre kartı doldurur ve açar.</summary>
    public void Show()
    {
        DailyPuzzle p = PuzzleMode.Puzzle;
        if (p == null) return;

        bool solved = PuzzleMode.Current == PuzzleMode.State.Solved;
        string title = solved ? CodeStrings.PuzzleSolvedTitle
                     : PuzzleMode.Reason == PuzzleMode.FailReason.Stuck ? CodeStrings.PuzzleStuckTitle
                     : CodeStrings.PuzzleOutOfMovesTitle;

        if (titleText != null) titleText.text = Loc.Get(title);
        if (typeText != null) typeText.text = PuzzleMode.TypeName(p.Type);
        if (movesText != null) movesText.text = MoveCount.UsedOfLimit(PuzzleMode.MovesUsed, p.MoveLimit);

        // Ödül yalnızca ÇÖZÜMDE gösterilir; başarısızlıkta ya da ödül yoksa satır çıkmaz.
        if (rewardText != null)
        {
            string odul = solved ? DailyRewards.RewardText(DailyRewards.Last) : string.Empty;
            rewardText.gameObject.SetActive(odul.Length > 0);
            rewardText.text = odul;
        }

        // PAYLAŞ yalnızca çözümde (3.5); önceki denemeden kalan "Kopyalandı" kapanır
        DailyShareActions.HideToast(shareToast);
        if (shareButton != null) shareButton.SetActive(solved);

        gameObject.SetActive(true);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(solved ? AudioManager.Instance.winClip : AudioManager.Instance.gameOverClip);
        }

        // Tek seferlik ölçek: döngü yok, parlama yok (CLAUDE.md "Kutlama ölçülü olmalı").
        if (card != null)
        {
            card.transform.DOKill(true);
            card.transform.localScale = Vector3.zero;
            card.transform.DOScale(Vector3.one, appearDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    /// <summary>TEKRAR DENE: tahta baştan kurulur, sınırsız, ceza yok.</summary>
    public void Retry()
    {
        PlaySound();
        PuzzleMode.Retry();
    }

    /// <summary>
    /// PAYLAŞ (3.5): sonuç metni (bulmaca içeriği YOK) panoya kopyalanır ve Android'in
    /// paylaşım menüsü açılır. Izgaralı türlerde satır 2 kullanılan hamlelerdir.
    /// </summary>
    public void Share()
    {
        PlaySound();
        if (PuzzleMode.Current != PuzzleMode.State.Solved) return;
        string metin = DailyShareActions.BuildText(PuzzleMode.Puzzle, PuzzleMode.MovesUsed, 0);
        DailyShareActions.Share(metin, shareToast);
    }

    /// <summary>ANA MENÜ.</summary>
    public void Exit()
    {
        PlaySound();
        if (card != null) card.transform.DOKill(true);
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }

    private static void PlaySound()
    {
        if (UIManager.Instance != null) UIManager.Instance.PlayButtonSound();
    }
}
