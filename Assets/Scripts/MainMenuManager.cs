using UnityEngine;
using DG.Tweening; 
using UnityEngine.SceneManagement; 
using System.Collections;
using System.Collections.Generic;

public class MainMenuManager : MonoBehaviour
{
    [Header("Paneller")]
    public GameObject mainMenuPanel;
    public GameObject levelSelectionPanel;
    public GameObject encyclopediaPanel;
    public GameObject howToPlayPanel;
    public GameObject profilePanel;
    public GameObject settingsPanel; 
    public GameObject recipeBookPanel;   // tarif defteri (UIBuilder bağlar)
    public GameObject myLabPanel;        // Laboratuvarım vitrini (UIBuilder bağlar)
    public GameObject calendarPanel;     // Günlük bulmaca takvimi (UIBuilder bağlar, 3.3)
    public GameObject reminderPanel;     // Günlük hatırlatma ayarı (UIBuilder bağlar, 3.5)

    private GameObject currentPanel;

    // Her panelin NEREDEN açıldığı (3.3). Geri tuşu ve panelin ekrandaki geri
    // butonu bu kayda bakar: panel hangi ekrandan açıldıysa oraya döner.
    // Eskiden vitrinin dönüşü "Profil" diye sabitti; vitrin hub kartından da
    // açılınca oyuncu hiç gitmediği Profil paneline düşüyordu.
    private readonly Dictionary<GameObject, GameObject> openedFrom =
        new Dictionary<GameObject, GameObject>();

    // Panel geçişi (iki DOTween) sürerken true. Geri tuşu bu sırada yok sayılır;
    // ayrıca hızlı çift dokunuşta iki geçişin çakışıp paneli ölçek 0'da bırakması engellenir.
    public bool IsSwitching { get; private set; }

    // Geri tuşu için: ana menü kökünde miyiz?
    public bool IsAtMainMenuRoot { get { return currentPanel == mainMenuPanel; } }

    /// <summary>Oyun ekranındaki duraklat menüsünden geliniyorsa defter açılır.</summary>
    public static bool OpenRecipeBookOnLoad;

    [Header("Profil Butonu Avatarı")]
    public UnityEngine.UI.Image profileButtonAvatarImage; 
    public Sprite[] avatarSprites; 

    void Start()
    {
        levelSelectionPanel.SetActive(false);
        encyclopediaPanel.SetActive(false);
        if (recipeBookPanel != null) recipeBookPanel.SetActive(false);
        if (myLabPanel != null) myLabPanel.SetActive(false);
        if (calendarPanel != null) calendarPanel.SetActive(false);
        if (reminderPanel != null) reminderPanel.SetActive(false);
        howToPlayPanel.SetActive(false);
        profilePanel.SetActive(false);
        if(settingsPanel != null) settingsPanel.SetActive(false); 

        mainMenuPanel.SetActive(true);
        currentPanel = mainMenuPanel;

        // Oyun başladığında avatarı güncelle
        UpdateProfileAvatar();

        // İzin gerekçe kartı (3.5): ilk oturumda ASLA, ikinci ve sonrakinde bir kez
        StartCoroutine(ShowReminderPromptWhenIdle());

        // Duraklat menüsünden "Tarif Defteri" ile gelindiyse paneli aç
        if (OpenRecipeBookOnLoad)
        {
            OpenRecipeBookOnLoad = false;
            if (recipeBookPanel != null) OpenRecipeBook();
        }
    }

    // YENİ EKLENEN: Avatarı anında güncellemek için dışarıdan çağrılabilir fonksiyon
    public void UpdateProfileAvatar()
    {
        if (profileButtonAvatarImage != null && avatarSprites != null && avatarSprites.Length > 0)
        {
            int avatarIndex = SaveService.HasProfile ? SaveService.Data.avatarIndex : -1; 
            if (avatarIndex >= 0 && avatarIndex < avatarSprites.Length)
            {
                profileButtonAvatarImage.sprite = avatarSprites[avatarIndex];
            }
        }
    }

    private void SwitchPanel(GameObject targetPanel, bool isBack = false)
    {
        if (currentPanel == targetPanel) return;
        if (IsSwitching) return;   // geçiş sürerken yeni geçiş başlatma (panel ölçek 0'da kalmasın)

        // Geri dönüş kaynağı DEĞİŞTİRMEZ: vitrinden profile dönmek profili
        // "vitrinden açılmış" yapmamalı, profil hâlâ hub'dan açılmıştır.
        if (!isBack && targetPanel != mainMenuPanel) openedFrom[targetPanel] = currentPanel;

        IsSwitching = true;

        currentPanel.transform.DOScale(Vector3.zero, 0.3f).OnComplete(() =>
        {
            currentPanel.SetActive(false);

            targetPanel.SetActive(true);
            StartCoroutine(ResetScrollPositionsNextFrame(targetPanel));
            targetPanel.transform.localScale = Vector3.zero;
            targetPanel.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack)
                .OnComplete(() => IsSwitching = false);

            currentPanel = targetPanel;
        });
    }

    // Kaydırmayı en üste al. ScrollRect'in viewport/content sınırları panel aktif edildiği karede
    // henüz güncel olmadığı için normalizedPosition ataması yanlış sonuç veriyor (içerik dibe kayıyor);
    // bu yüzden bir kare beklenip içerik doğrudan konumlandırılıyor. ContentSizeFitter ile boyutu
    // sürülen RectTransform'larda ForceRebuildLayoutImmediate kullanılmıyor.
    private IEnumerator ResetScrollPositionsNextFrame(GameObject panel)
    {
        UnityEngine.UI.ScrollRect[] scrolls = panel.GetComponentsInChildren<UnityEngine.UI.ScrollRect>(true);
        if (scrolls.Length == 0) yield break;

        // İki kare: ilki düzenin kurulması, ikincisi geç hesaplanan içerik boyutları için
        for (int pass = 0; pass < 2; pass++)
        {
            yield return null;

            foreach (UnityEngine.UI.ScrollRect scroll in scrolls)
            {
                if (scroll == null || scroll.content == null) continue;

                // KENDİ KONUMUNU YÖNETEN kaydırma atlanır (2.5): bölüm
                // haritası açılınca SIRADAKİ bölüme kayıyor, en üste
                // değil. İstek sahnede işaretli (ScrollKeepsOwnPosition);
                // coroutine sırasına güvenmek kırılgandı, iki istek aynı
                // kareleri paylaşıyor.
                if (scroll.GetComponent<ScrollKeepsOwnPosition>() != null) continue;

                scroll.StopMovement();
                // İçerik pivotu üstte (y=1) olduğu için y=0 her zaman en üst demek
                scroll.content.anchoredPosition = new Vector2(0f, 0f);
            }
        }
    }

    public void OpenLevelSelection() { SwitchPanel(levelSelectionPanel); }
    public void OpenEncyclopedia() { SwitchPanel(encyclopediaPanel); }
    public void OpenHowToPlay() { SwitchPanel(howToPlayPanel); }
    public void OpenProfile() { SwitchPanel(profilePanel); }
    public void OpenSettingsPanel() { SwitchPanel(settingsPanel); }
    public void OpenRecipeBook() { SwitchPanel(recipeBookPanel); }

    /// <summary>
    /// Laboratuvarım vitrini (2.4). Profil panelinden açılıyor; SAHNE
    /// YÜKLENMEZ, panel değişir.
    /// </summary>
    public void OpenMyLab() { SwitchPanel(myLabPanel); }

    /// <summary>
    /// Günlük bulmaca takvimi (3.3). Hub kartının TAKVİM butonundan açılır;
    /// SAHNE YÜKLENMEZ, panel değişir. Geri tuşu açan ekrana (hub) döner.
    /// </summary>
    public void OpenCalendar() { SwitchPanel(calendarPanel); }

    public void OpenReminder() { SwitchPanel(reminderPanel); }

    /// <summary>
    /// Gerekçe kartını ana menü SAKİNKEN gösterir: profil yoksa (kayıt akışı), bir
    /// panel açıkken ya da rütbe kutlaması üstteyken değil. Kısa bir bekleme, açılışta
    /// başka katmanların (kutlama, geriye dönük hesap) önce oturması için.
    /// </summary>
    private IEnumerator ShowReminderPromptWhenIdle()
    {
        yield return new WaitForSecondsRealtime(0.8f);

        if (!SaveService.HasProfile) yield break;
        if (currentPanel != mainMenuPanel || IsSwitching) yield break;

        RankUpPanel rank = RankUpPanel.Instance;
        if (rank != null && rank.IsOpen) yield break;

        ReminderPrompt.TryShow();
    }

    /// <summary>Takvimde miyiz? (geri tuşu testleri için)</summary>
    public bool IsCalendarOpen { get { return calendarPanel != null && currentPanel == calendarPanel; } }

    /// <summary>Vitrinde miyiz? (geri tuşu zinciri için)</summary>
    public bool IsMyLabOpen { get { return myLabPanel != null && currentPanel == myLabPanel; } }
    
    public void BackToMainMenu() { SwitchPanel(mainMenuPanel); }

    /// <summary>
    /// Açık panelden, onu AÇAN ekrana döner (geri tuşu ve panellerin ekrandaki
    /// geri butonları). Kaynak bilinmiyorsa ana menü. Birden fazla yerden
    /// açılabilen her panelin geri butonu <c>BackToMainMenu</c> değil bunu
    /// çağırır.
    /// </summary>
    public void GoBack()
    {
        GameObject hedef = mainMenuPanel;

        GameObject kaynak;
        if (currentPanel != null && openedFrom.TryGetValue(currentPanel, out kaynak)
            && kaynak != null && kaynak != currentPanel)
        {
            hedef = kaynak;
        }

        SwitchPanel(hedef, true);
    }

    public void LoadLevel(int levelIndex)
    {
        SaveService.Data.selectedLevel = levelIndex;
        SaveService.SaveNow();
        SceneManager.LoadScene("Game"); 
    }
}