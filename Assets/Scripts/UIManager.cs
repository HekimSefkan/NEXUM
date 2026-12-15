using UnityEngine;
using TMPro;
using DG.Tweening;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance; 

    // Sahne başında bir kez bulunur; her panel açılışında aranmaz
    private GameManager gameManager;

    [Header("Arayüz Bağlantıları")]
    public GameObject gameOverPanel; 
    public GameObject winPanel; 

    [Header("Bölüm Hedefi (hedefin kendi taşı)")]
    public Transform goalsContainer;

    [Tooltip("Taş yuvası + sayaç satırı (GoalTileBuilder üretir ve bağlar).")]
    public GameObject goalTilePrefab;

    private List<TextMeshProUGUI> goalTexts = new List<TextMeshProUGUI>();
    private List<TileVisual> goalTiles = new List<TileVisual>();

    [Header("Eğitim ve Duraklatma Paneli")]
    public GameObject pausePanel;

    [Tooltip("Oyun sahnesindeki tarif defteri paneli (RecipeBookBuilder bağlar).")]
    public GameObject recipeBookPanel;

    [Tooltip("Defterden açılan ansiklopedi kartı (EncyclopediaDetailBuilder bağlar).")]
    public GameObject elementDetailPanel;
    public TextMeshProUGUI factTextUI; 
    public List<ChemistryFact> allFacts; 

    [Header("Quiz (Kurtarma) Sistemi")]
    public GameObject quizPanel;
    public TextMeshProUGUI questionTextUI; 
    public TextMeshProUGUI[] optionTexts;  
    public List<ChemistryQuiz> allQuizzes; 
    private int currentCorrectIndex; 
    private Vector2 quizQuestionPos;      // Soru metninin tasarımdaki yeri
    private Vector2 quizQuestionSize;
    private bool quizRectCaptured;

    [Header("Game Over & Revive Butonu")]
    public GameObject reviveButton; 
    public GameObject[] optionButtonObjects; 

    [Header("Hipotez (Joker) Paneli")]
    public GameObject hypothesisPanel;

    [Header("Tersinir Tepkime Paneli")]
    public GameObject undoPanel;
    public TextMeshProUGUI undoInfoText; 

    [Header("Asistan (İpucu) Sistemi")]
    public GameObject focusPanel;
    public GameObject assistantPanel;
    public TextMeshProUGUI hintMessageText;

    [Header("Asistan Avatar Ayarları")]
    public UnityEngine.UI.Image assistantAvatarImage; 
    public Sprite[] avatarSprites; 

    [Header("Sistem Basıncı (Entropi) UI")]
    public UnityEngine.UI.Image pressureLiquidFill; 
    public TextMeshProUGUI catalystLabelText;   // göstergenin ne işe yaradığını söyleyen başlık
    private float[] pressureSteps = { 0f, 0.340f, 0.500f, 0.618f, 0.745f, 1f };
    
    [Header("Deney Föyü (Tutorial) Sistemi")]
    public GameObject tutorialPanel;
    public TextMeshProUGUI tutorialTitleText;
    public TextMeshProUGUI tutorialContentText;
    public UnityEngine.UI.Image largeImage1; 
    public UnityEngine.UI.Image largeImage2; 
    
    [Header("Kombo Bildirim (Yüzen Yazı) Sistemi")]
    public GameObject comboTextPrefab; 
    public Transform canvasTransform; 

    [Header("Görsel Efektler")]
    public UnityEngine.UI.Image dangerGlowImage; // YENİ: Kırmızı alarm ışığı

    // Girdiyi engelleyen (modal) paneller: açıkken swipe ve klavye hamlesi işlenmez.
    // AssistantPanel ve FocusPanel bilerek dışarıda: ipucu mesajı oyunu durdurmaz,
    // oyuncu mesaj ekrandayken hamle yapabilmeli.
    // Her karede çağrıldığı için arama yapmaz; sadece activeInHierarchy okur.
    public bool IsModalPanelOpen
    {
        get
        {
            return IsPanelOpen(tutorialPanel)
                || IsPanelOpen(pausePanel)
                || IsPanelOpen(quizPanel)
                || IsPanelOpen(gameOverPanel)
                || IsPanelOpen(winPanel)
                || IsPanelOpen(hypothesisPanel)
                || IsPanelOpen(undoPanel)
                || IsPanelOpen(recipeBookPanel)
                || IsPanelOpen(elementDetailPanel)
                || IsPanelOpen(rankUpPanel);
        }
    }

    private static bool IsPanelOpen(GameObject panel)
    {
        return panel != null && panel.activeInHierarchy;
    }

    void Awake()
    {
        Instance = this;
        gameManager = FindObjectOfType<GameManager>();
    }

    void Start()
    {
        InitGoalsUI(); 

        int currentLevel = LevelManager.Instance.currentLevelIndex;
        int isTutorialRead = SaveService.IsTutorialRead(currentLevel) ? 1 : 0;

        if (isTutorialRead == 0 && !PuzzleMode.Active)
        {
            ShowTutorialPanel(currentLevel);
        }
        else
        {
            tutorialPanel.SetActive(false);
        }
    }

    /// <summary>
    /// Hedef gösterimi: BEHER DEĞİL, HEDEFİN KENDİ TAŞI (3c/3).
    ///
    /// Oyuncunun tahtada arayacağı görsel ile hedef kutusunda gördüğü görsel
    /// artık aynı: hedefin prefab'ı olduğu gibi klonlanır, formül taşın
    /// üstünde (prefab'ın kendi metni, pişmiş puntosuyla), sayaç altında.
    /// Taş görseli hiçbir yerde ÇOĞALTILMAZ — tek kaynak hedefin prefab'ı.
    /// </summary>
    public void InitGoalsUI()
    {
        foreach(Transform child in goalsContainer) Destroy(child.gameObject);
        goalTexts.Clear();
        goalTiles.Clear();

        // Serbest modda bölüm hedefi yok; beher paneli hiç gösterilmez.
        // Ayar doğrudan kayıttan okunur: GridManager.Start ile UIManager.Start
        // arasındaki sıra garanti değil.
        bool freeMode = SaveService.Data.gameMode == 2 && !PuzzleMode.Active;
        goalsContainer.gameObject.SetActive(!freeMode);
        if (freeMode) return;

        var currentGoals = LevelManager.Instance.levels[LevelManager.Instance.currentLevelIndex].levelGoals;

        foreach(var goal in currentGoals)
        {
            GameObject item = Instantiate(goalTilePrefab, goalsContainer);
            Transform slot = item.transform.Find("TileSlot");

            GameObject tile = Instantiate(goal.targetPrefab, slot);
            HazirlaHedefTasi(tile, slot as RectTransform);
            goalTiles.Add(tile.GetComponent<TileVisual>());

            TextMeshProUGUI text = item.transform.Find("CountText").GetComponent<TextMeshProUGUI>();
            text.text = $"0 / {goal.targetAmount}";
            goalTexts.Add(text);
        }
    }

    /// <summary>
    /// Hedef kutusundaki taş GÖSTERİMDİR: dokunulmaz, oynanmaz.
    ///
    /// Ölçek CANLI hücre boyutundan hesaplanır (tahtanın GridLayoutGroup'u);
    /// böylece taşın pişmiş puntosu ile görseli arasındaki oran korunur ve
    /// hücre boyutu değişirse hedef kutusu kendiliğinden uyar.
    /// </summary>
    private void HazirlaHedefTasi(GameObject tile, RectTransform slot)
    {
        TileInteraction dokunma = tile.GetComponent<TileInteraction>();
        if (dokunma != null) Destroy(dokunma);

        UnityEngine.UI.Image img = tile.GetComponent<UnityEngine.UI.Image>();
        if (img != null) img.raycastTarget = false;

        RectTransform rt = tile.GetComponent<RectTransform>();
        if (rt == null || slot == null) return;

        float hucre = HucreBoyutu();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(hucre, hucre);
        rt.anchoredPosition = Vector2.zero;

        float olcek = slot.rect.width / hucre;
        rt.localScale = new Vector3(olcek, olcek, 1f);
    }

    /// <summary>Tahtadaki hücrenin canlı boyutu; okunamazsa tasarım değeri.</summary>
    private float HucreBoyutu()
    {
        GridManager grid = GridManager.Instance;
        if (grid != null && grid.gridBoard != null)
        {
            UnityEngine.UI.GridLayoutGroup glg =
                grid.gridBoard.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            if (glg != null && glg.cellSize.x > 1f) return glg.cellSize.x;
        }
        return 200f;
    }

    public void UpdateGoalUI()
    {
        if (goalTexts.Count == 0) return;   // serbest modda hedef yok

        var currentGoals = LevelManager.Instance.levels[LevelManager.Instance.currentLevelIndex].levelGoals;

        for(int i = 0; i < currentGoals.Count && i < goalTexts.Count; i++)
        {
            var goal = currentGoals[i];
            bool tamam = goal.currentAmount >= goal.targetAmount;

            string color = tamam ? "#2ECC71" : "#FFFFFF";
            goalTexts[i].text = $"<color={color}>{goal.currentAmount} / {goal.targetAmount}</color>";

            // Tamamlanan hedef taşın KENDİ keşif durumuyla işaretlenir;
            // yeni sprite üretilmez.
            if (i < goalTiles.Count && goalTiles[i] != null)
            {
                goalTiles[i].SetState(tamam ? "discovered" : "normal");
            }
        }
    }

    public void ShowUndoPanel() 
    { 
        int cost = GridManager.Instance.undoCost;
        int remaining = GridManager.Instance.currentUndoLimit - GridManager.Instance.usedUndos;
        GameManager gm = gameManager != null ? gameManager : FindObjectOfType<GameManager>();
        int currentScore = (gm != null) ? gm.currentScore : 0;

        string costColor = (currentScore >= cost) ? "green" : "red";
        string limitColor = (remaining > 0) ? "green" : "red";

        undoInfoText.text = Loc.Format(CodeStrings.UndoExplain, costColor, cost, limitColor, remaining);

        undoPanel.SetActive(true); 
    }
    public void HideUndoPanel() { undoPanel.SetActive(false); }

    public void ShowQuizPanel()
    {
        // İkinci şans hakkı quiz açıldığı anda tüketilir: yanlış cevap verilse de panel kapatılıp
        // tekrar açılsa da aynı oyun oturumunda ikinci bir hak doğmaz.
        if (GridManager.Instance != null) GridManager.Instance.hasUsedRevive = true;

        // Soru düzeni: metin üstte. Geri bildirimde ortaya alınıyor, tekrar açılışta eski yerine döner.
        if (questionTextUI != null)
        {
            if (!quizRectCaptured)
            {
                quizQuestionPos = questionTextUI.rectTransform.anchoredPosition;
                quizQuestionSize = questionTextUI.rectTransform.sizeDelta;
                quizRectCaptured = true;
            }
            else
            {
                questionTextUI.rectTransform.anchoredPosition = quizQuestionPos;
                questionTextUI.rectTransform.sizeDelta = quizQuestionSize;
            }
        }

        quizPanel.SetActive(true);

        // Seçim kuralı QuizSelector'da (yanlış cevap havuzu, oran tavanı,
        // üst üste tekrar yasağı). Burada düz Random.Range YOKTUR.
        ChemistryQuiz selectedQuiz = QuizSelector.Pick(allQuizzes);
        if (selectedQuiz == null)
        {
            Debug.LogError("UIManager: quiz bankası boş, panel kapatılıyor");
            quizPanel.SetActive(false);
            return;
        }

        currentQuiz = selectedQuiz;
        questionTextUI.text = selectedQuiz.questionText;
        currentCorrectIndex = selectedQuiz.correctAnswerIndex;
        for (int i = 0; i < optionTexts.Length; i++) optionTexts[i].text = selectedQuiz.options[i];
    }

    public void CheckAnswer(int selectedIndex) { StartCoroutine(ProvideFeedbackRoutine(selectedIndex)); }

    // --- Doğru cevap paneli: açıklama (1.5) ------------------------------
    // Eski hâl: "DOĞRU CEVAP" yazısı 2 saniye durup kapanıyordu. Artık
    // altında sorunun AÇIKLAMASI var (sözlükten, soru asset'inden türetilen
    // anahtarla) ve 2 saniye 1-2 cümleyi okumaya yetmiyor.
    //
    // KURAL: en az QuizMinHold bekler (yanlışlıkla dokunup atlamasın),
    // sonra YALNIZCA dokununca kapanır. Kendiliğinden kapanma YOK — süre
    // sınırı, metni okuması yavaş olan oyuncuyu cezalandırıyordu ve
    // "okuyacak kadar süre" diye bir evrensel değer yok. Panel açık
    // kaldığı sürece oyun zaten duruyor (quiz modal, girdi kilitli).
    private const float QuizWrongHold = 2f;        // yanlış cevap: eski süre
    private const float QuizMinHold = 2f;          // dokunuş kabul edilmeden önce

    private ChemistryQuiz currentQuiz;

    /// <summary>Başlık + açıklama + "dokun" ipucu (hepsi sözlükten).</summary>
    private static string BuildCorrectFeedback(ChemistryQuiz quiz)
    {
        string basligi = Loc.Get(CodeStrings.QuizCorrect);
        if (quiz == null) return basligi;

        string aciklama = Loc.Get(quiz.ExplanationKey);
        return Loc.Format(CodeStrings.QuizCorrectExplained, basligi, aciklama,
                          Loc.Get(CodeStrings.QuizContinueHint));
    }

    /// <summary>
    /// En az <see cref="QuizMinHold"/> bekler, sonra dokunuşu bekler.
    /// Üst sınır YOK: dokunulmadıkça panel kapanmaz.
    /// </summary>
    private static System.Collections.IEnumerator ReadHold()
    {
        float gecen = 0f;
        while (gecen < QuizMinHold)
        {
            gecen += Time.unscaledDeltaTime;
            yield return null;
        }

        while (!DokunusVar()) yield return null;
    }

    /// <summary>
    /// Ham girdi okunur: quiz paneli açıkken GameManager'ın girdisi zaten
    /// kilitli (IsModalPanelOpen), yani bu dokunuş kaydırmaya dönüşmez.
    /// </summary>
    private static bool DokunusVar()
    {
        if (Input.GetMouseButtonDown(0)) return true;

        for (int i = 0; i < Input.touchCount; i++)
        {
            if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
        }
        return false;
    }

    private System.Collections.IEnumerator ProvideFeedbackRoutine(int selectedIndex)
    {
        foreach (var btn in optionButtonObjects) btn.SetActive(false);

        // Şıklar gizlendi; geri bildirim metni panelin ortasında dursun (üstte sıkışmasın)
        if (questionTextUI != null && quizRectCaptured)
        {
            questionTextUI.rectTransform.anchoredPosition = new Vector2(quizQuestionPos.x, 0f);
            questionTextUI.rectTransform.sizeDelta = new Vector2(quizQuestionSize.x, 700f);
        }

        int totalAttempts = SaveService.Data.quizAttempts + 1;
        SaveService.Data.quizAttempts = totalAttempts;

        bool dogru = selectedIndex == currentCorrectIndex;

        // KESİNLEŞMİŞ cevap: yanlış cevap havuzu burada (ve yalnızca burada)
        // değişir. Quiz cevabının geri alınması yok.
        QuizSelector.RecordAnswer(currentQuiz, dogru);

        if (dogru)
        {
            if(AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.quizCorrectClip);
            
            int totalCorrect = SaveService.Data.quizCorrect + 1;
            SaveService.Data.quizCorrect = totalCorrect;

            // XP: bir soru ömründe BİR KEZ öder (ProgressionService). "Bilerek
            // yanlış yap, sonra doğru yap" döngüsü XP üretmez.
            ProgressionService.AwardQuizCorrect(currentQuiz != null ? currentQuiz.name : null,
                                                ProgressionBootstrap.QuizCount());

            SaveService.SaveNow();

            questionTextUI.text = BuildCorrectFeedback(currentQuiz);
            yield return ReadHold();
            quizPanel.SetActive(false); 
            GridManager.Instance.ApplyReviveBonus(); 
        }
        else
        {
            if(AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.quizWrongClip);
            SaveService.SaveNow(); 
            
            questionTextUI.text = Loc.Get(CodeStrings.QuizWrong);
            yield return new WaitForSeconds(QuizWrongHold); 
            quizPanel.SetActive(false);
            ShowGameOver(); 
        }
        
        foreach (var btn in optionButtonObjects) btn.SetActive(true);
    }

    // Duraklat kartı (gamepanel.png) ekranın tamamını kaplamıyor: ölçümde kart
    // x -375..375, y -448..734 arasında kalıyor, oysa JokerButton (x 275..525,
    // y 732..832) ve UndoButton (x 275..525, y 603..703) kartın dışına taşıyor
    // ve kenarından sızıyor. Kart açıkken bu objeler gizlenir.
    // Listeyi UIBuilder doldurur (RecipeBookBuilder.BuildPauseEntry).
    [Tooltip("Duraklat kartı açıkken gizlenecek HUD objeleri (UIBuilder bağlar).")]
    public GameObject[] hudHiddenWhilePaused;

    // Bilgi kartı = duraklat kartındaki "BİLİYOR MUYDUN?" alt başlığı + bilgi
    // metni. Ayar kapalıyken ikisi de gizlenir; kartın kendisi, başlığı ve üç
    // butonu yerinde kalır. Listeyi UIBuilder doldurur
    // (RecipeBookBuilder.BuildPauseEntry).
    [Tooltip("\"BİLİYOR MUYDUN?\" kartının parçaları; Bilgi Kartları ayarı " +
             "kapalıyken gizlenir (UIBuilder bağlar).")]
    public GameObject[] flashcardObjects;

    /// <summary>Bilgi kartı parçalarını gösterir/gizler.</summary>
    private void SetFlashcardsVisible(bool visible)
    {
        if (flashcardObjects == null) return;

        foreach (GameObject go in flashcardObjects)
        {
            if (go != null) go.SetActive(visible);
        }
    }

    public void TogglePause(bool isPaused)
    {
        PlayButtonSound();   // PausePanel'deki "Devam Et" butonunun OnClick'inde ses yok

        if (isPaused)
        {
            Time.timeScale = 0f;
            pausePanel.SetActive(true);

            // BİLGİ KARTLARI AYARI (1.5): kapalıysa "BİLİYOR MUYDUN?" kartı
            // hiç görünmez; duraklat menüsünün gerisi (başlık, Devam Et,
            // Ana Menü, Tarif Defteri) değişmez.
            bool bilgiKartlari = SaveService.Data.flashcardsOn == 1;
            SetFlashcardsVisible(bilgiKartlari);

            if (bilgiKartlari && allFacts != null && allFacts.Count > 0)
                factTextUI.text = allFacts[Random.Range(0, allFacts.Count)].factText;
        }
        else { Time.timeScale = 1f; pausePanel.SetActive(false); }

        SetPauseHudVisible(!isPaused);
    }

    /// <summary>Kartın dışına taşan HUD objelerini gizler/gösterir.</summary>
    private void SetPauseHudVisible(bool visible)
    {
        if (hudHiddenWhilePaused == null) return;

        foreach (GameObject go in hudHiddenWhilePaused)
        {
            if (go != null) go.SetActive(visible);
        }
    }

    // Kaza sayacı oyun başına bir kez artar. Oyun sonu ekranı ikinci şans quizi
    // yanlış cevaplanınca tekrar açıldığı için aynı oyun iki kez sayılmamalı.
    // Bayrak sahne örneğinde durur; yeniden başlatınca (sahne yüklenince) sıfırlanır.
    private bool accidentCounted = false;

    public void ShowGameOver()
    {
        // Serbest modda kaybetme yok: modal açılmaz, matris kendiliğinden
        // yeniden düzenlenir ve oyuncuya kısa bir bildirim gösterilir.
        if (GridManager.Instance != null && GridManager.Instance.IsFreeMode)
        {
            GridManager.Instance.ReshuffleMatrix();
            return;
        }

        if(AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.gameOverClip);

        if (!accidentCounted)
        {
            accidentCounted = true;
            SaveService.Data.totalAccidents++;
            SaveService.SaveNow();
        }

        // "Kazasız Bölüm" rozeti: bu oynanışta oyun sonu ekranı GÖRÜLDÜ.
        // accidentCounted bayrağının DIŞINDA tutuluyor, çünkü o bayrak
        // "sayaç arttı mı" sorusunu yanıtlıyor; rozetin sorusu "kaza oldu
        // mu" ve ikinci şans sonrası tekrar açılışta da cevap aynı.
        LevelRun.NoteAccident();

        gameOverPanel.SetActive(true);
        reviveButton.SetActive(!GridManager.Instance.hasUsedRevive);
    }

    // Sistem bildirimi (yeni tarif, matris yenilendi) KOMBO BANDINI KULLANAMAZ:
    // yeni tarif keşfi ile kombo yazısı AYNI karede doğuyor, ikisi de 328
    // merkezli bantta olsaydı üst üste binerdi. Bu yüzden bildirimin kendi
    // bandı var: tahtanın ALTI ile katalizör göstergesinin ÜSTÜ arasındaki
    // boşluk (referans ölçüm: grid alt kenarı -610, PressureMeter üstü -718).
    // Bant tahtaya göre hesaplanır, ekran merkezine göre değil: ikisi de
    // (0.5, 0.41666666) anchor'ında olduğu için uzun ekranlarda birlikte kayar.
    // ÖLÇÜM (referans birimi): grid alt kenarı -610, katalizör ETİKETİ
    // -718..-674, gösterge barı -778..-718. Tahtanın hemen altındaki boşluk
    // etikete ait; bildirim göstergenin ALTINDAKİ banda konur (-778 ile
    // güvenli alanın altı arasında).
    private const float SystemBelowBoard = 240f;    // tahta alt kenarından aşağı
    private const float SystemBoxWidth = 900f;
    private const float SystemBoxHeight = 72f;
    /// <summary>Tahta yoksa (test / tahta kurulmamış) ekran merkezine göre bant.</summary>
    private const float SystemFallbackY = -850f;

    /// <summary>Tahtanın altındaki kendi bandında kısa bir sistem bildirimi.</summary>
    public void ShowSystemMessage(string message, float duration = 1.5f)
    {
        if (comboTextPrefab == null || canvasTransform == null) return;

        float scale = 1f;
        Canvas parentCanvas = canvasTransform.GetComponentInParent<Canvas>();
        if (parentCanvas != null) scale = parentCanvas.scaleFactor;

        Vector3 position = new Vector3(Screen.width * 0.5f,
                                       Screen.height * 0.5f + SystemFallbackY * scale, 0f);

        RectTransform board = GridManager.Instance != null ? GridManager.Instance.BoardRect : null;
        if (board != null)
        {
            Vector3[] corners = new Vector3[4];
            board.GetWorldCorners(corners);
            position.x = (corners[0].x + corners[2].x) * 0.5f;
            position.y = corners[0].y - SystemBelowBoard * scale;
        }

        GameObject floatingObj = Instantiate(comboTextPrefab, position, Quaternion.identity, canvasTransform);
        TextMeshProUGUI tmpText = floatingObj.GetComponent<TextMeshProUGUI>();
        if (tmpText == null) { Destroy(floatingObj); return; }

        // Kombo kutusu 700x100; bildirim kendi bandına sığmalı (108 birim)
        tmpText.rectTransform.sizeDelta = new Vector2(SystemBoxWidth, SystemBoxHeight);

        tmpText.text = message;
        tmpText.color = NexumPalette.PrimaryBright;    // tema: primaryBright #8FD8FF

        floatingObj.transform.localScale = Vector3.zero;
        floatingObj.transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);

        Sequence seq = DOTween.Sequence();
        seq.AppendInterval(duration * 0.55f);
        seq.Append(tmpText.DOFade(0f, duration * 0.45f).SetEase(Ease.InQuad));
        seq.SetUpdate(true).OnComplete(() => Destroy(floatingObj));
    }

    // Bölüm sonu sonuç kartı (1.6b). Kartı ResultCardBuilder kurar ve bu
    // alanı bağlar; dolduran ResultCard.Fill.
    [Tooltip("Bölüm sonu sonuç kartı (UIBuilder bağlar).")]
    public ResultCard resultCard;

    // Rütbe atlama kutlaması (2.1). Panel iki sahnede de kurulu; bu alan
    // yalnızca Game sahnesindeki örneği gösterir (RankUpPanelBuilder bağlar).
    [Tooltip("Rütbe atlama kutlaması paneli (UIBuilder bağlar).")]
    public GameObject rankUpPanel;

    /// <summary>
    /// Sonuç kartındaki PAYLAŞ butonu. Görseli üretip Android paylaşım
    /// menüsünü açar; işin tamamı <see cref="ResultShare"/> içinde.
    /// </summary>
    public void ShareResultCard()
    {
        PlayButtonSound();
        ResultShare.Share(resultCard);
    }

    public void ShowWinScreen()
    {
        if(AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.winClip);
        winPanel.SetActive(true);

        // XP: KAZANILAN puandan (LevelRun.EarnedScore), kalan skordan DEĞİL.
        // Kart doldurulmadan ÖNCE ödenir ki "+N XP" satırı ödenen tutarı
        // gösterebilsin. Verilen tutar 0 olabilir: aynı bölüm daha iyi
        // oynanmadıysa XP verilmez (çiftlik koruması).
        int levelIndex = LevelManager.Instance != null ? LevelManager.Instance.currentLevelIndex : 0;
        int xp = ProgressionService.AwardLevelComplete(levelIndex, LevelRun.EarnedScore);

        // YILDIZLAR (2.2). Kural StarRules'te, muhasebe StarService'te;
        // burada yalnızca GİRDİLER toplanıyor. Serbest modda yıldız yok
        // (zaten oraya kazanma ekranı da gelmiyor, ama kural çağrıda
        // açıkça duruyor: sessiz bir varsayıma bırakılmadı).
        bool yildizVerilir = GridManager.Instance == null || !GridManager.Instance.IsFreeMode;
        int yildizlar = StarRules.Evaluate(levelIndex, LevelRun.Moves, LevelRun.HintUsed,
                                           LevelRun.PaidJokerUsed, yildizVerilir);
        LevelRun.NoteStars(yildizlar);
        xp += StarService.Record(levelIndex, yildizlar, LevelRun.Moves);

        LevelRun.NoteXp(xp);

        // Rozetler: "Kazasız Bölüm" YALNIZCA burada değerlendirilebilir
        // (ölçüt bu oynanışta oyun sonu ekranının görülmemiş olması).
        Badges.Evaluate(ProgressionBootstrap.RecipeCount(), !LevelRun.AccidentHappened);

        // Kart KESİNLEŞMİŞ durumdan doldurulur: LevelRun sayaçları geri
        // almayla birlikte geri gidiyor, hedef sayaçları da öyle.
        if (resultCard != null) resultCard.Fill();

        winPanel.transform.localScale = Vector3.zero;

        // Kutlama KARTTAN SONRA: kartın kendi ölçek tween'i bitince açılır,
        // yeni bir zamanlama sabiti girmez. Bölüm ortasında hiçbir yoldan
        // açılmaz.
        winPanel.transform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack)
                .OnComplete(ShowRankUpIfPending);

        int currentLevelIndex = LevelManager.Instance.currentLevelIndex;
        int levelCount = LevelManager.Instance.levels.Count;
        int highestUnlocked = SaveService.Data.unlockedLevel; 
        if (currentLevelIndex >= highestUnlocked)
        {
            // VAR OLMAYAN BÖLÜM AÇILMAZ (1.4). Son bölüm kazanılınca eski kod
            // indeks+1 ve indeks+2 yazıyordu; 7 bölümlük oyunda sonuç 7 ve 8
            // oluyor, profil kartı "AÇILAN BÖLÜM 8" diyordu. Sayaçlar artık
            // bölüm sayısına kırpılıyor (eski kayıtlar: StatsIntegrity).
            SaveService.Data.unlockedLevel = Mathf.Min(currentLevelIndex + 1, levelCount - 1);
            SaveService.Data.maxLevelUnlocked = Mathf.Min(currentLevelIndex + 2, levelCount);
            SaveService.SaveNow(); 
        }
    }

    /// <summary>
    /// Bekleyen rütbe atlaması varsa kutlamayı açar. Sonuç kartının ölçek
    /// tween'i bittiğinde çağrılır; koşulu panelin kendisi biliyor
    /// (<c>RankUpPanel.ShowIfPending</c>), burada ikinci bir kural yok.
    /// </summary>
    public void ShowRankUpIfPending()
    {
        RankUpPanel panel = rankUpPanel != null
            ? rankUpPanel.GetComponent<RankUpPanel>() : RankUpPanel.Instance;
        if (panel != null) panel.ShowIfPending();
    }

    // Sahne yükleyen üç metotta da ses koddan çalınır: PausePanel'deki "Ana Menü" ve
    // GameOverPanel'deki "Yeniden Başlat" butonlarının OnClick'inde ses bağlı değil.
    public void RestartGame()
    {
        PlayButtonSound();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>
    /// Duraklat menüsünden tarif defteri.
    ///
    /// ESKİ DAVRANIŞ BİR HATAYDI: <c>SceneManager.LoadScene("MainMenu")</c>
    /// çağrılıyordu, yani defter açmak OYUNDAN ÇIKMAK demekti — tahta, skor
    /// ve duraklatılmış durum yok oluyordu. Defter paneli artık Game
    /// sahnesinde de var (RecipeBookBuilder iki sahneye birden kuruyor);
    /// sahne terk edilmiyor.
    ///
    /// <c>Time.timeScale</c>'e DOKUNULMAZ: oyun duraklatılmış kalır.
    /// </summary>
    public void OpenRecipeBook()
    {
        PlayButtonSound();

        if (recipeBookPanel == null)
        {
            // Panel kurulmamışsa eski yola düş (ana menüde aç).
            MainMenuManager.OpenRecipeBookOnLoad = true;
            SceneManager.LoadScene("MainMenu");
            return;
        }

        if (pausePanel != null) pausePanel.SetActive(false);
        recipeBookPanel.SetActive(true);

        RecipeBookPanel panel = recipeBookPanel.GetComponent<RecipeBookPanel>();
        if (panel != null) panel.Refresh();
    }

    /// <summary>Defterden duraklat menüsüne dön. Oyun durumu korunur.</summary>
    public void CloseRecipeBook()
    {
        PlayButtonSound();

        if (recipeBookPanel != null) recipeBookPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    public void GoToMainMenu()
    {
        PlayButtonSound();
        SceneManager.LoadScene("MainMenu");
    }

    public void NextLevel()
    {
        PlayButtonSound();
        int nextLevel = SaveService.Data.selectedLevel + 1;
        if(nextLevel >= LevelManager.Instance.levels.Count) SceneManager.LoadScene("MainMenu");
        else { SaveService.Data.selectedLevel = nextLevel; SaveService.SaveNow(); SceneManager.LoadScene("Game"); }
    }

    public void ShowHypothesisPanel() { hypothesisPanel.SetActive(true); }
    public void HideHypothesisPanel() { hypothesisPanel.SetActive(false); }

    public void ShowHintMessage(string message)
    {
        hintMessageText.text = message;
        focusPanel.SetActive(true);
        assistantPanel.SetActive(true);

        if (assistantAvatarImage != null && avatarSprites != null && avatarSprites.Length > 0)
        {
            int avatarIndex = SaveService.Data.avatarIndex;
            if (avatarIndex < avatarSprites.Length) assistantAvatarImage.sprite = avatarSprites[avatarIndex];
        }
    }
    public void HideHintMessage()
    {
        if (focusPanel != null) focusPanel.SetActive(false);
        if (assistantPanel != null) assistantPanel.SetActive(false);
        if (GridManager.Instance != null) GridManager.Instance.StopHintHighlight();
    }

    // Katalizör şarjı: her sentezde dolar, dolunca bedava Joker hakkı verir.
    // (Eskiden entropi cezasını gösteriyordu; ceza sistemi kaldırıldı.)
    public void UpdateCatalystMeter(int charge, int freeJokers)
    {
        // Eşik yükseltmeyle düşebilir (2.6): gösterge basamağı doluluk ORANINDAN seçilir,
        // yoksa eşik 3 iken şarj en çok 2 olur ve gösterge hiç dolmazdı.
        int limit = GridManager.Instance != null ? GridManager.Instance.CatalystLimit
                                                  : GridManager.CatalystChargeLimit;
        int sonBasamak = pressureSteps.Length - 1;
        int step = Mathf.Clamp(Mathf.RoundToInt(charge / (float)Mathf.Max(1, limit) * sonBasamak),
                               0, sonBasamak);

        if (pressureLiquidFill != null)
        {
            pressureLiquidFill.DOFillAmount(pressureSteps[step], 0.25f);
        }

        if (catalystLabelText != null)
        {
            catalystLabelText.text = freeJokers > 0
                ? Loc.Format(CodeStrings.CatalystReadyLabel, freeJokers)
                : Loc.Format(CodeStrings.CatalystChargeLabel, charge, limit);
        }

        SetCatalystGlow(freeJokers > 0, false);
    }

    // Katalizör parıltısı: ESKİDEN tam ekran yeşil tint (dangerGlowImage,
    // 1080x1920) 0 ↔ 0.35 arasında 0.8 sn'de yanıp sönüyordu; tahtayı okumayı
    // engelliyordu. ARTIK parıltı yalnızca göstergenin kendi üzerinde
    // (catalystGlowImage, PressureMeter'ın çocuğu): tepe alfa 0.085 (eskinin
    // dörtte birinden az), nabız periyodu 1.8 sn, ease-in-out.
    // Şarj dolduğu an iki nabız atılır, sonra sabit düşük parıltıda kalınır.
    private const float CatalystGlowSteady = 0.05f;
    private const float CatalystGlowPulse = 0.085f;
    private const float CatalystPulsePeriod = 1.8f;
    private const string CatalystTweenId = "CatalystReady";

    [Tooltip("Katalizör göstergesinin yerel parıltısı (UIBuilder bağlar).")]
    public UnityEngine.UI.Image catalystGlowImage;

    private void SetCatalystGlow(bool ready, bool announce)
    {
        // Tam ekran ışık bir daha kullanılmıyor: açık kalmışsa söndürülür.
        if (dangerGlowImage != null && dangerGlowImage.color.a > 0f)
        {
            dangerGlowImage.DOKill();
            dangerGlowImage.DOFade(0f, 0.3f).SetUpdate(true);
        }

        if (catalystGlowImage == null) return;

        DOTween.Kill(CatalystTweenId);
        catalystGlowImage.DOKill();

        if (!ready)
        {
            catalystGlowImage.DOFade(0f, 0.3f).SetUpdate(true).SetLink(gameObject);
            return;
        }

        if (!announce)
        {
            // Sessiz durum (geri alma, sahne yüklenmesi): doğrudan sabit parıltı
            catalystGlowImage.DOFade(CatalystGlowSteady, 0.3f)
                .SetUpdate(true).SetId(CatalystTweenId).SetLink(gameObject);
            return;
        }

        // İki nabız, sonra sabit düşük parıltı
        Sequence seq = DOTween.Sequence();
        for (int i = 0; i < 2; i++)
        {
            seq.Append(catalystGlowImage.DOFade(CatalystGlowPulse, CatalystPulsePeriod * 0.5f)
                .SetEase(Ease.InOutSine));
            seq.Append(catalystGlowImage.DOFade(CatalystGlowSteady, CatalystPulsePeriod * 0.5f)
                .SetEase(Ease.InOutSine));
        }
        seq.SetUpdate(true).SetId(CatalystTweenId).SetLink(gameObject);
    }

    // Şarj dolduğunda: görsel + sesli geri bildirim
    public void ShowCatalystReady(int freeJokers)
    {
        if (pressureLiquidFill != null && pressureLiquidFill.transform.parent != null)
        {
            Transform meter = pressureLiquidFill.transform.parent;
            meter.DOKill(true);
            meter.DOPunchScale(Vector3.one * 0.12f, 0.45f, 8, 0.6f);
        }

        if (factTextUI != null)
        {
            factTextUI.text = Loc.Get(CodeStrings.CatalystReadyMessage);
        }

        SetCatalystGlow(true, true);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.comboClip);
        }

        Handheld.Vibrate();
    }

    private void ShowTutorialPanel(int levelIndex)
    {
        LevelData currentLevelData = LevelManager.Instance.levels[levelIndex];

        if (!string.IsNullOrEmpty(currentLevelData.tutorialTitle)) tutorialTitleText.text = currentLevelData.tutorialTitle;
        if (!string.IsNullOrEmpty(currentLevelData.tutorialContent)) tutorialContentText.text = currentLevelData.tutorialContent;

        if (currentLevelData.tutorialLargeSprite1 != null)
        {
            largeImage1.sprite = currentLevelData.tutorialLargeSprite1;
            largeImage1.color = Color.white; 
            largeImage1.gameObject.SetActive(true);
        }
        else largeImage1.gameObject.SetActive(false); 

        if (currentLevelData.tutorialLargeSprite2 != null)
        {
            largeImage2.sprite = currentLevelData.tutorialLargeSprite2;
            largeImage2.color = Color.white;
            largeImage2.gameObject.SetActive(true);
        }
        else largeImage2.gameObject.SetActive(false); 

        GridManager.Instance.enabled = false;
        tutorialPanel.SetActive(true);
    }

    public void StartExperiment()
    {
        int currentLevel = LevelManager.Instance.currentLevelIndex;
        SaveService.SetTutorialRead(currentLevel);
        SaveService.Flush();
        tutorialPanel.SetActive(false);
        GridManager.Instance.enabled = true;
    }

    // Kombo yazısı birleşmenin olduğu yerde doğunca grid'in üst sırasının üstüne biniyordu.
    // Artık grid ile skor göstergesi arasındaki boş banda sabitleniyor (referans birimi,
    // kanvas merkezine göre): grid üstü 290, ScoreButton altı 411 -> bant 121 birim.
    // Yazı 45 birim yüksekliğinde ve 45 birim yükseldiği için 328 merkezde iki yana
    // 15'er birim pay kalır. Yatayda birleşmenin sütunu korunur, ekran dışına taşmaz.
    private const float ComboAnchorY = 328f;
    private const float ComboFloatY = 45f;
    // Kombo/sistem yazısının kutusu 700 birim geniş (ComboTextPrefab);
    // ekran kenarına taşmaması için yarı genişliği kadar içeride tutulur.
    private const float ComboHalfWidth = 350f;

    public void ShowComboText(int comboCount, Vector3 spawnPosition)
    {
        if (comboTextPrefab == null || canvasTransform == null) return;

        float scale = 1f;
        Canvas parentCanvas = canvasTransform.GetComponentInParent<Canvas>();
        if (parentCanvas != null) scale = parentCanvas.scaleFactor;

        // Overlay canvas'ta dünya koordinatı = ekran pikseli
        float posY = Screen.height * 0.5f + ComboAnchorY * scale;
        float margin = ComboHalfWidth * scale;
        float posX = Mathf.Clamp(spawnPosition.x, margin, Screen.width - margin);
        spawnPosition = new Vector3(posX, posY, 0f);

        GameObject floatingObj = Instantiate(comboTextPrefab, spawnPosition, Quaternion.identity, canvasTransform);
        TextMeshProUGUI tmpText = floatingObj.GetComponent<TextMeshProUGUI>();
        
        if (tmpText == null) return;

        string comboMessage = "";
        Color comboColor = Color.white;

        if (comboCount == 1)
        {
            comboMessage = Loc.Get(CodeStrings.Combo1);
            comboColor = NexumPalette.Success;        // tema: success (eskiden #33CC33)
        }
        else if (comboCount == 2)
        {
            comboMessage = Loc.Get(CodeStrings.Combo2);
            comboColor = NexumPalette.Warning;        // tema: warning (eskiden #FF9900)
        }
        else if (comboCount >= 3)
        {
            comboMessage = Loc.Get(CodeStrings.Combo3);
            comboColor = NexumPalette.Danger;         // tema: danger (eskiden #FF3333)
        }

        tmpText.text = comboMessage;
        tmpText.color = comboColor;

        floatingObj.transform.localScale = Vector3.zero;
        floatingObj.transform.DOScale(Vector3.one * 1.2f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);

        Sequence seq = DOTween.Sequence();
        seq.Append(floatingObj.transform.DOMoveY(ComboFloatY * scale, 1.5f).SetRelative().SetEase(Ease.OutQuad));
        seq.Join(tmpText.DOFade(0, 1.5f).SetEase(Ease.InExpo)); 
        seq.SetUpdate(true).OnComplete(() => Destroy(floatingObj)); 
    }

    // Buton sesi tek kaynaktan çalar. Bazı butonlarda ses OnClick listesinde bağlı,
    // bazılarında yok; sesi ilgili metotların içine de koyduğumuz için aynı karede
    // iki kez çalma riski doğuyor. Kare koruması bunu engeller (çift ses olmaz),
    // sahne OnClick listelerine dokunmak gerekmez.

    // Kare koruması AudioManager.PlayButtonSound içinde; burada yalnızca iletim var.
    // AudioManager.PlaySFX zaten "SfxOn" ayarına bakıyor; kapalıyken ses çıkmaz.
    public void PlayButtonSound()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonSound();
    }
}