using Nexum.Notify;
using TMPro;
using UnityEngine;

/// <summary>
/// Ayarlar panelindeki "HATIRLATMA ›" satırının değer yazısı (Faz 3 / 3.5):
/// kapalıyken "Kapalı", açıkken seçili saat ("20:00"). Satırın kendisi bir
/// buton; <c>MainMenuManager.OpenReminder</c>'a bağlıdır.
/// </summary>
public class ReminderEntryRow : MonoBehaviour
{
    public TextMeshProUGUI valueText;

    private void OnEnable()
    {
        ReminderService.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        ReminderService.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (valueText == null) return;
        valueText.text = ReminderService.Enabled ? ReminderService.TimeText : Loc.Get(CodeStrings.ReminderStateOff);
    }
}
