using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// MENTOR SEÇİCİ (Faz 2 / 2.3).
///
/// Profildeki "Mentoru Değiştir" bunu açar. Oyuncu kayıt ekranında bir
/// mentor seçiyordu ve o seçim ÖMÜR BOYU değiştirilemiyordu; artık
/// değiştirilebiliyor.
///
/// ================================================================
/// NEDEN KAYIT EKRANININ IZGARASI KULLANILMIYOR
/// ================================================================
/// Kayıt ekranının <c>MentorGrid</c>'i <c>RegistrationPanel</c>'in
/// ÇOCUĞU ve o panelin akışına bağlı (seçince "detayları gör" butonu,
/// uyarı satırı ve kimlik kartı animasyonu tetikleniyor). Onu ana
/// menüden açmak ya kayıt akışını yeniden başlatır ya da ızgarayı
/// paneliyle birlikte taşımayı gerektirir — ikincisi ilk açılış
/// ekranının yeniden tasarımıdır.
///
/// Bu yüzden ızgara AYRI kuruluyor ama <b>VERİ TEK KAYNAK</b>: adlar ve
/// portreler <see cref="source"/> üzerinden kayıt ekranının kendi
/// tablosundan okunuyor (<c>RegistrationManager.mentors</c> /
/// <c>avatarSprites</c>). Kopyalanmış bir mentor listesi YOK; tabloya
/// bir mentor eklendiğinde seçici kendiliğinden büyür
/// (<c>MentorPickerTests</c> sayıyı ölçüyor).
///
/// Panel yalnızca <c>MainMenu</c>'ye kuruluyor, çünkü profil paneli de
/// yalnızca oradan açılıyor (panel erişim kuralı).
/// </summary>
public class MentorPicker : MonoBehaviour
{
    private const string Tag = "NEXUM_MENTOR_SECICI";

    [System.Serializable]
    public class Slot
    {
        public GameObject root;
        public Image portrait;

        [Tooltip("Seçili mentorun üstündeki onay halkası.")]
        public GameObject highlight;

        public Button button;
    }

    [Header("Panel")]
    public GameObject panel;

    [Header("Veri — kayıt ekranının TABLOSU (kopya yok)")]
    public RegistrationManager source;

    [Header("Seçim sonrası tazelenecek ekranlar")]
    public ProfileManager profile;
    public ProfileView view;

    [Header("Izgara")]
    public Slot[] slots;

    [Tooltip("Başlığın altındaki seçili mentor adı.")]
    public TextMeshProUGUI selectedNameText;

    public bool IsOpen { get { return panel != null && panel.activeSelf; } }

    // Awake YOK ve bu bilerek: panel sahnede KAPALI kaydediliyor
    // (ProfileBuilder), yani "başlarken kapat" diye bir koda gerek yok.
    // Böyle bir Awake eklenirse Open() İŞLEMEZ — kapalı başlayan obje
    // SetActive(true) anında Awake'i çalıştırır ve panel kendi kendini
    // hemen kapatır (2.3'te ölçüldü: MentorPickerTests "seçici açılmadı").

    /// <summary>Paneli açar ve ızgarayı kayıttan doldurur.</summary>
    public void Open()
    {
        if (panel == null || source == null)
        {
            Debug.LogError($"{Tag}: panel ya da mentor kaynagi bagli degil");
            return;
        }

        Doldur();
        panel.SetActive(true);
        Ses();
    }

    public void Close()
    {
        if (panel == null) return;
        panel.SetActive(false);
        Ses();
    }

    /// <summary>
    /// Mentoru değiştirir. Seçim ANINDA kesinleşir ve kayda yazılır:
    /// ayrı bir "onayla" adımı yok, çünkü geri alınabilir bir karar
    /// (oyuncu istediği zaman yeniden değiştirebilir).
    /// </summary>
    public void Sec(int index)
    {
        int n = SlotSayisi();
        if (index < 0 || index >= n)
        {
            Debug.LogError($"{Tag}: tabloda olmayan mentor secildi -> {index}");
            return;
        }

        SaveService.Data.avatarIndex = index;
        SaveService.MarkDirty();

        Doldur();

        // Mentor üç yerde görünüyor: ana menü avatarı, kimlik kartı,
        // profilin mentor bölümü. Üçü de kayıttan okuyor; tazelemek
        // yeterli, hiçbirine değer kopyalanmıyor.
        if (profile != null) profile.LoadProfileData();
        if (view != null) view.Apply();

        Debug.Log($"{Tag}: mentor degisti -> {index} ({Ad(index)})");

        Ses();
        if (panel != null) panel.SetActive(false);
    }

    // ---------------------------------------------------------------- iç

    private void Doldur()
    {
        if (slots == null || source == null) return;

        Sprite[] portreler = source.avatarSprites;
        int secili = SaveService.Data.avatarIndex;
        int n = SlotSayisi();

        if (slots.Length != n)
        {
            Debug.LogError($"{Tag}: yuva {slots.Length}, mentor {n} — " +
                           "ızgara tabloyla aynı sayıda olmalı");
        }

        for (int i = 0; i < slots.Length; i++)
        {
            Slot slot = slots[i];
            if (slot == null) continue;

            bool var = i < n;
            if (slot.root != null && slot.root.activeSelf != var) slot.root.SetActive(var);
            if (!var) continue;

            if (slot.portrait != null && portreler != null && i < portreler.Length)
            {
                slot.portrait.sprite = portreler[i];
            }

            if (slot.highlight != null)
            {
                bool bu = i == secili;
                if (slot.highlight.activeSelf != bu) slot.highlight.SetActive(bu);
            }

            Baglan(slot, i);
        }

        if (selectedNameText != null) selectedNameText.text = Ad(secili);
    }

    /// <summary>
    /// Dokunma bağı HER doldurmada yeniden kurulur (aynı dinleyici iki
    /// kez eklenmesin). Sahnede kalıcı OnClick yok: yuvanın hangi
    /// mentora baktığı yalnızca indeksten geliyor.
    /// </summary>
    private void Baglan(Slot slot, int index)
    {
        if (slot.button == null) return;

        slot.button.onClick.RemoveAllListeners();
        int kopya = index;
        slot.button.onClick.AddListener(() => Sec(kopya));
    }

    private int SlotSayisi()
    {
        if (source == null) return 0;

        int ad = source.mentors != null ? source.mentors.Length : 0;
        int portre = source.avatarSprites != null ? source.avatarSprites.Length : 0;
        return Mathf.Min(ad, portre);
    }

    private string Ad(int index)
    {
        MentorData[] tablo = source != null ? source.mentors : null;
        if (tablo == null || index < 0 || index >= tablo.Length) return "";
        return tablo[index].mentorName;
    }

    private static void Ses()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonSound();
    }
}
