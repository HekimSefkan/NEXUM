using Nexum.Notify;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HATIRLATMA PANELİ (Faz 3 / 3.5) — yalnızca MainMenu. Ayarlar panelindeki
/// "HATIRLATMA" satırından açılır (<c>MainMenuManager.OpenReminder</c>; sahne
/// yüklemesi DEĞİL); ekrandaki geri butonu ve Android geri tuşu açan ekrana
/// (Ayarlar) döner (<c>MainMenuManager.GoBack</c>).
///
/// İçerik: aç/kapa anahtarı, saat seçimi (‹ 20:00 ›, 07:00–23:00, 30 dk adım),
/// "günde en fazla bir bildirim" notu ve izin reddedildiyse tek satırlık ipucu.
/// Kural ve kayıt <c>ReminderService</c>'te; bu sınıf yalnızca gösterir ve
/// oyuncunun eylemini <c>ReminderBootstrap</c> kapısına iletir.
///
/// <b>Panel erişimi (CLAUDE.md):</b> yalnızca MainMenu'ye kurulu. Hatırlatma
/// ayarı oyun içinden açılmaz (<c>ReminderBuilder.Scenes</c> parametre).
/// </summary>
public class ReminderPanel : MonoBehaviour
{
    [Header("Parçalar (UIBuilder bağlar)")]
    public Button toggleButton;
    public Image toggleImage;
    public Sprite toggleOnSprite;
    public Sprite toggleOffSprite;
    public Button earlierButton;
    public Button laterButton;
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI hintText;

    private void OnEnable()
    {
        ReminderService.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        ReminderService.Changed -= Refresh;
    }

    /// <summary>Anahtar: açarken gerekirse sistem izni ISTENİR (oyuncunun eylemi bu).</summary>
    public void Toggle()
    {
        PlaySound();
        ReminderBootstrap.SetEnabled(!ReminderService.Enabled, ok => Refresh());
    }

    public void Earlier()
    {
        PlaySound();
        ReminderBootstrap.StepMinutes(-1);
    }

    public void Later()
    {
        PlaySound();
        ReminderBootstrap.StepMinutes(1);
    }

    public void Refresh()
    {
        bool on = ReminderService.Enabled;

        if (toggleImage != null) toggleImage.sprite = on ? toggleOnSprite : toggleOffSprite;
        if (timeText != null) timeText.text = ReminderService.TimeText;

        // Kapalıyken saat değişmez (kapalıyken hiçbir şey planlanmaz; değer boşa giderdi)
        int m = ReminderService.Minutes;
        if (earlierButton != null) earlierButton.interactable = on && m > ReminderTable.MinMinutes;
        if (laterButton != null) laterButton.interactable = on && m < ReminderTable.MaxMinutes;

        // İzin reddedildi: anahtar kapalı kalır, oyuncuya tek satır yol gösterilir.
        bool ipucu = ReminderService.PermissionDenied || (on && !ReminderService.PermissionGranted);
        if (hintText != null)
        {
            hintText.gameObject.SetActive(ipucu);
            hintText.text = Loc.Get(CodeStrings.ReminderDeniedHint);
        }
    }

    private static void PlaySound()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonSound();
    }
}
