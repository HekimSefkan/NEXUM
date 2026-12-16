using DG.Tweening;
using Nexum.Notify;
using TMPro;
using UnityEngine;

/// <summary>
/// İZİN GEREKÇE KARTI (Faz 3 / 3.5) — yalnızca MainMenu, ana menünün üstünde modal.
///
/// Kural: <b>ilk oturumda ASLA</b>; ikinci ve sonraki oturumlarda BİR kez
/// (<c>ReminderService.ShouldShowPrompt</c>). <b>İZİN VER</b> hatırlatmayı açar ve
/// (Android 13+) sistem iznini ister; <b>ŞİMDİ DEĞİL</b> hiçbir şey açmaz. İkisi de
/// kartı "gösterildi" yapar: kart bir daha kendiliğinden çıkmaz; hatırlatmaya
/// yalnızca Ayarlar'dan ulaşılır. İzin reddedilirse bir daha otomatik sorulmaz.
///
/// Kutlama değil bir soru: tek seferlik ölçek, parlama/döngü yok. Geri tuşu
/// ŞİMDİ DEĞİL ile aynı yoldan kapanır.
/// </summary>
public class ReminderPrompt : MonoBehaviour
{
    private static ReminderPrompt instance;

    public static ReminderPrompt Instance
    {
        get
        {
            if (instance == null) instance = FindObjectOfType<ReminderPrompt>(true);
            return instance;
        }
    }

    [Header("Parçalar (UIBuilder bağlar)")]
    public GameObject card;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI bodyText;

    public float appearDuration = 0.3f;

    private void Awake() { instance = this; }

    private void OnDestroy() { if (instance == this) instance = null; }

    public bool IsOpen { get { return gameObject.activeInHierarchy; } }

    /// <summary>Kural izin veriyorsa kartı açar. true = açıldı.</summary>
    public static bool TryShow()
    {
        ReminderPrompt p = Instance;
        if (p == null || p.IsOpen) return false;
        if (!ReminderService.ShouldShowPrompt()) return false;

        p.Open();
        return true;
    }

    public void Open()
    {
        ReminderService.MarkPromptShown();   // bir daha kendiliğinden çıkmaz

        if (titleText != null) titleText.text = Loc.Get(CodeStrings.ReminderPromptTitle);
        if (bodyText != null) bodyText.text = Loc.Get(CodeStrings.ReminderPromptBody);

        gameObject.SetActive(true);
        if (card != null)
        {
            card.transform.DOKill(true);
            card.transform.localScale = Vector3.zero;
            card.transform.DOScale(Vector3.one, appearDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    /// <summary>İZİN VER.</summary>
    public void Allow()
    {
        PlaySound();
        ReminderBootstrap.AcceptPrompt(ok => Close());
    }

    /// <summary>ŞİMDİ DEĞİL (ve geri tuşu).</summary>
    public void Later()
    {
        PlaySound();
        ReminderService.DeclinePrompt();
        Close();
    }

    public void Close()
    {
        if (card != null) card.transform.DOKill(true);
        gameObject.SetActive(false);
    }

    private static void PlaySound()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonSound();
    }
}
