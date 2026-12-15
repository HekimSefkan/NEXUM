using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// LABORATUVAR DONANIMI (2.6) — Laboratuvarım'ın içinde, raf listesinin
/// ÜSTÜNDEKİ bölüm. Yeni bir hub girişi yok.
///
/// Her satır: ad · etki cümlesi (MEVCUT → SONRAKİ) · fiyat butonu ya da
/// "TAMAM". Fiyat butonuna dokunmak SATIN ALMAZ: önce onay kartı açılır
/// (bedel, bakiyenin ne olacağı, "iade yok"); satın alma yalnızca kartın
/// "SATIN AL" butonuyla yapılır. Yanlış dokunuşla puan harcanmaz.
///
/// Bölümün Laboratuvarım'daki konumu, onay kartının geri tuşu zincirindeki
/// yeri ve sahne erişimi: panel YALNIZCA <c>MainMenu</c>'ye kurulu
/// (<c>LabEquipmentBuilder.Scenes</c> bir parametre). Oyun içinden
/// Laboratuvarım'a giriş eklenirse Game sahnesine de kurulur.
///
/// Satın alma sonrası yapılan her şey <see cref="UpgradeService"/>'tir;
/// burada hesap yok.
/// </summary>
public class LabEquipmentSection : MonoBehaviour
{
    private const string Tag = "NEXUM_EQUIP";

    [System.Serializable]
    public class Row
    {
        public int id;
        public GameObject root;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI effectText;
        public TextMeshProUGUI priceText;
        public TextMeshProUGUI doneText;
        public Button buyButton;
    }

    [Tooltip("Renkler buradan gelir (UIBuilder bağlar).")]
    public NexumTheme theme;

    public TextMeshProUGUI balanceText;
    public TextMeshProUGUI examNoteText;
    public Row[] rows;

    [Header("Onay kartı")]
    public GameObject confirmRoot;
    public TextMeshProUGUI confirmNameText;
    public TextMeshProUGUI confirmEffectText;
    public TextMeshProUGUI confirmCostText;
    public TextMeshProUGUI confirmBalanceText;

    private int pendingId = -1;

    /// <summary>Onay kartı açık mı? (Geri tuşu zinciri önce bunu kapatır.)</summary>
    public bool IsConfirmOpen
    {
        get { return confirmRoot != null && confirmRoot.activeSelf; }
    }

    private void OnEnable()
    {
        CloseConfirm();
        Refresh();
    }

    private void OnDisable()
    {
        CloseConfirm();
    }

    /// <summary>Bakiyeyi ve satırları güncel kayda göre yazar.</summary>
    public void Refresh()
    {
        int bakiye = ResearchService.Balance;
        if (balanceText != null) balanceText.text = Loc.Format(CodeStrings.EquipBalance, bakiye);

        if (examNoteText != null)
            examNoteText.gameObject.SetActive(SaveService.Data.gameMode == UpgradeTable.ExamGameMode);

        if (rows == null) return;

        foreach (Row r in rows)
        {
            if (r == null) continue;

            int tier = UpgradeService.TierOf(r.id);
            int fiyat = UpgradeService.NextPrice(r.id);
            bool tamam = fiyat < 0;

            if (r.nameText != null) r.nameText.text = UpgradeText.Name(r.id);
            if (r.effectText != null) r.effectText.text = UpgradeText.Effect(r.id, tier);

            if (r.doneText != null)
            {
                r.doneText.gameObject.SetActive(tamam);
                r.doneText.text = Loc.Get(CodeStrings.EquipDone);
            }

            if (r.buyButton != null)
            {
                r.buyButton.gameObject.SetActive(!tamam);
                r.buyButton.interactable = !tamam && bakiye >= fiyat;
            }

            if (r.priceText != null && !tamam)
                r.priceText.text = Loc.Format(CodeStrings.EquipPrice, fiyat);
        }
    }

    /// <summary>
    /// Fiyat butonu: SATIN ALMAZ, onay kartını açar. Alınamayan (bakiye
    /// yetmiyor ya da son basamak) bir satır için kart açılmaz.
    /// </summary>
    public void RequestPurchase(int id)
    {
        int fiyat = UpgradeService.NextPrice(id);
        if (fiyat < 0 || ResearchService.Balance < fiyat) return;

        if (confirmRoot == null)
        {
            Debug.LogError($"{Tag}: onay karti bagli degil, satin alma yapilmadi");
            return;
        }

        pendingId = id;

        int tier = UpgradeService.TierOf(id);
        if (confirmNameText != null) confirmNameText.text = UpgradeText.Name(id);
        if (confirmEffectText != null) confirmEffectText.text = UpgradeText.Effect(id, tier);
        if (confirmCostText != null) confirmCostText.text = Loc.Format(CodeStrings.EquipConfirmCost, fiyat);

        int bakiye = ResearchService.Balance;
        if (confirmBalanceText != null)
        {
            confirmBalanceText.text = Loc.Format(CodeStrings.EquipConfirmBalance,
                ReactionText.Equation(bakiye.ToString(), (bakiye - fiyat).ToString()));
        }

        confirmRoot.SetActive(true);
    }

    /// <summary>Onay kartının "SATIN AL" butonu: bedeli düşer, basamağı verir.</summary>
    public void ConfirmPurchase()
    {
        int id = pendingId;
        CloseConfirm();
        if (id < 0) return;

        UpgradeService.PurchaseResult sonuc = UpgradeService.TryPurchase(id);
        if (sonuc != UpgradeService.PurchaseResult.Ok)
            Debug.Log($"{Tag}: satin alma olmadi ({sonuc})");

        Refresh();
    }

    /// <summary>"VAZGEÇ" ve geri tuşu: hiçbir şey harcanmaz.</summary>
    public void CloseConfirm()
    {
        pendingId = -1;
        if (confirmRoot != null && confirmRoot.activeSelf) confirmRoot.SetActive(false);
    }

    /// <summary>Test için: onay beklenen yükseltme (yoksa -1).</summary>
    public int PendingId
    {
        get { return pendingId; }
    }
}
