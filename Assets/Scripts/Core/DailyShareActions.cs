using System;
using DG.Tweening;
using Nexum.Daily;
using TMPro;
using UnityEngine;

/// <summary>
/// GÜNLÜK BULMACA PAYLAŞIMI (Faz 3 / 3.5): metni saf fonksiyondan
/// (<see cref="DailyShare.Compose"/>) alır, Android'in kendi paylaşım menüsüne
/// (ACTION_SEND, text/plain) verir ve AYNI ANDA panoya kopyalar.
///
/// Emoji yalnızca paylaşılan metinde bulunur; oyun içinde hiçbir ekran göstermez.
/// Mağaza bağlantısı yok (Faz 7). Veri hiçbir yere yüklenmez: yalnızca cihazın
/// paylaşım menüsü ve pano.
///
/// <b>ÇÖKMEZ:</b> paylaşım üçüncü taraf pakete bağlı (<c>ResultShare</c> ile aynı
/// sebep); hata yakalanır, metin yine panoya gider ve "Kopyalandı" yazar.
/// </summary>
public static class DailyShareActions
{
    private const string Tag = "NEXUM_PAYLASIM";

    /// <summary>"Kopyalandı" yazısının ekranda kalma süresi (saniye).</summary>
    public const float ToastSeconds = 1.6f;

    /// <summary>Son üretilen metin (test ve cihaz görüntüsü okur).</summary>
    public static string LastText { get; private set; }

    /// <summary>Paylaşım menüsü açıldı mı (editörde hep false: menü yok).</summary>
    public static bool LastOpenedMenu { get; private set; }

    /// <summary>Metni üretir (saf fonksiyonu yerelleştirilmiş sözcüklerle çağırır).</summary>
    public static string BuildText(DailyPuzzle puzzle, int movesUsed, int wrongAttempts)
    {
        if (puzzle == null) return string.Empty;

        DailyShare.Words words = new DailyShare.Words
        {
            TypeName = PuzzleMode.TypeName(puzzle.Type),
            MovesWord = Loc.Get(CodeStrings.ShareDailyMoves),
            StreakWord = Loc.Get(CodeStrings.ShareDailyStreak),
        };
        DailyShare.Outcome outcome = new DailyShare.Outcome
        {
            MovesUsed = movesUsed,
            WrongAttempts = wrongAttempts,
            Streak = DailyProgress.CurrentStreak,
        };
        return DailyShare.Compose(puzzle, outcome, words);
    }

    /// <summary>
    /// Panoya kopyalar + paylaşım menüsünü açar. <paramref name="toast"/> verilirse
    /// "Kopyalandı" kısa süre gösterilir.
    /// </summary>
    public static void Share(string text, TextMeshProUGUI toast)
    {
        LastText = text;
        LastOpenedMenu = false;
        if (string.IsNullOrEmpty(text)) return;

        try { GUIUtility.systemCopyBuffer = text; }
        catch (Exception e) { Debug.LogWarning($"{Tag}: pano yazılamadı -> {e.GetType().Name}: {e.Message}"); }

        try
        {
#if UNITY_EDITOR || !UNITY_ANDROID
            Debug.Log($"{Tag}: editörde paylaşım menüsü yok; metin panoya kopyalandı:\n{text}");
#else
            new NativeShare().SetText(text).Share();
            LastOpenedMenu = true;
#endif
        }
        catch (Exception e)
        {
            Debug.LogWarning($"{Tag}: paylaşım menüsü açılamadı -> {e.GetType().Name}: {e.Message}");
        }

        ShowCopied(toast);
    }

    /// <summary>"Kopyalandı": tek satır, kendiliğinden kaybolur (döngü/parlama yok).</summary>
    public static void ShowCopied(TextMeshProUGUI toast)
    {
        if (toast == null) return;

        toast.text = Loc.Get(CodeStrings.ShareCopied);
        toast.gameObject.SetActive(true);
        toast.DOKill();
        DOVirtual.DelayedCall(ToastSeconds, () =>
        {
            if (toast != null) toast.gameObject.SetActive(false);
        }).SetUpdate(true).SetId(toast);
    }

    /// <summary>Kart kapanırken ya da yeniden açılırken: bekleyen gizleme iptal, yazı gizli.</summary>
    public static void HideToast(TextMeshProUGUI toast)
    {
        if (toast == null) return;
        DOTween.Kill(toast);
        toast.gameObject.SetActive(false);
    }
}
