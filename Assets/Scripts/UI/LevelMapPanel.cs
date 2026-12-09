using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BÖLÜM HARİTASI (Faz 2 / 2.5) — fasıllar, düğüm durumları, önizleme.
///
/// Panel yalnızca GÖSTERİR ve YÖNLENDİRİR; ilerleme kuralı
/// <see cref="LevelProgress"/>'te, fasıl eşlemesi
/// <see cref="LevelChapters"/>'ta, hedef/tepkime türetimi
/// <see cref="LevelPlan"/>'de. Burada ikinci bir kural yok.
///
/// <b>Harita açılınca SIRADAKİ bölüme kayar</b> ve o bölüm kahraman
/// kartın açtığı bölümle AYNI (<see cref="LevelProgress.NextLevelIndex"/>).
/// Kaydırmayı <c>MainMenuManager</c>'ın "paneli en üste al" döngüsünden
/// korumak için kaydırma <see cref="ScrollKeepsOwnPosition"/> taşır —
/// coroutine sırasına güvenilmiyor.
///
/// <b>Düğüme dokunmak SAHNE YÜKLEMEZ.</b> Açık bölümde önizleme kartı
/// açılır (bölümü oradaki "BAŞLA" başlatır), kilitli bölümde yalnızca
/// hangi bölümün tamamlanması gerektiği yazılır. Kilitli düğüm önizleme
/// AÇMAZ: kart hedefleri ve gereken tepkimeleri gösteriyor, yani
/// kilitliye açmak ilerlemenin önündeki keşfi bedavaya verirdi.
///
/// <b>Sonsuz Laboratuvar düğümü KURULU ama GİZLİ</b>
/// (<see cref="HubFeatures.EndlessLab"/>, Faz 5). Hub'daki kuralın
/// aynısı: uygulanmamış giriş gösterilmez, yeri şimdiden ayrılır ki
/// Faz 5'te harita yeniden kurulmasın.
///
/// Ölçüm: <c>LevelMapTests</c>, <c>LevelMapFitTests</c>,
/// <c>BackButtonTests</c>.
/// </summary>
public class LevelMapPanel : MonoBehaviour
{
    private const string Tag = "NEXUM_MAP";

    [Tooltip("Renkler ve süreler buradan gelir (UIBuilder bağlar).")]
    public NexumTheme theme;

    [Tooltip("Haritanın kaydırması.")]
    public ScrollRect scrollRect;

    [Tooltip("Kaydırma içeriği (düğüm satırları ve fasıl başlıkları).")]
    public RectTransform content;

    [Tooltip("Kaydırma penceresi; kayma hedefi buna göre ortalanır.")]
    public RectTransform viewport;

    [Tooltip("Bölüm önizleme kartı (açık bölüme dokununca).")]
    public LevelPreviewCard previewCard;

    [Tooltip("Kilitli düğüm mesajının bandı.")]
    public GameObject messageBand;

    [Tooltip("Band metni.")]
    public TextMeshProUGUI messageText;

    [Tooltip("Sonsuz Laboratuvar düğümü (Faz 5; bayrakla gizli).")]
    public GameObject endlessNode;

    [Tooltip("Mesajın ekranda kalma süresi (saniye).")]
    public float messageSeconds = 2.5f;

    private readonly List<LevelNodeView> nodes = new List<LevelNodeView>();
    private bool cached;
    private Coroutine messageRoutine;

    /// <summary>Son kayma hedefi (ölçüm için; -1 = kaymadı).</summary>
    public int LastScrollTarget { get; private set; }

    private void Awake()
    {
        LastScrollTarget = -1;
        CacheNodes();
    }

    private void OnEnable()
    {
        CacheNodes();
        Refresh();
        HideMessage();
        if (previewCard != null) previewCard.Close();
        StartCoroutine(ScrollToNextNextFrames());
    }

    private void OnDisable()
    {
        messageRoutine = null;
    }

    private void CacheNodes()
    {
        if (cached || content == null) return;
        cached = true;

        nodes.Clear();
        foreach (LevelNodeView v in content.GetComponentsInChildren<LevelNodeView>(true))
        {
            nodes.Add(v);
        }
        nodes.Sort((a, b) => a.levelIndex.CompareTo(b.levelIndex));
    }

    /// <summary>Düğümleri ve gizli girişleri güncel kayda göre çizer.</summary>
    public void Refresh()
    {
        CacheNodes();

        foreach (LevelNodeView v in nodes)
        {
            if (v != null) v.Apply();
        }

        // Faz 5 girişi: bayrak kapalıyken düğüm HİÇ yer kaplamaz (hub'daki
        // "uygulanmamış giriş tamamen gizli" kuralı).
        if (endlessNode != null && endlessNode.activeSelf != HubFeatures.EndlessLab)
        {
            endlessNode.SetActive(HubFeatures.EndlessLab);
        }
    }

    // ------------------------------------------------------------- dokunma

    /// <summary>
    /// Düğüme dokunuldu. Kilitli bölümde önizleme AÇILMAZ, yalnızca
    /// hangi bölümün tamamlanması gerektiği söylenir; açık ve
    /// tamamlanmış bölümde önizleme kartı açılır.
    ///
    /// Düğüm butonları bu metodu int argümanla çağırır (kurucu bağlar).
    /// </summary>
    public void TapLevel(int levelIndex)
    {
        if (LevelProgress.StateOf(levelIndex) == LevelProgress.State.Locked)
        {
            // "Önce Bölüm N tamamlanmalı": N bu bölümün bir öncesi.
            // Kilidin kuralı burada DEĞİL (LevelProgress.IsUnlocked);
            // mesaj yalnızca onu açıklıyor.
            ShowMessage(Loc.Format(CodeStrings.MapLockedHint, levelIndex));
            return;
        }

        if (previewCard == null)
        {
            Debug.LogError($"{Tag}: onizleme karti bagli degil (LevelMapBuilder kosturulmali)");
            return;
        }

        HideMessage();
        previewCard.Open(levelIndex);
    }

    /// <summary>Önizleme kartı açık mı? (geri tuşu zinciri için)</summary>
    public bool IsPreviewOpen
    {
        get { return previewCard != null && previewCard.IsOpen; }
    }

    /// <summary>Önizleme kartını kapatır (geri tuşu ve kapat düğmesi).</summary>
    public void ClosePreview()
    {
        if (previewCard != null) previewCard.Close();
    }

    // -------------------------------------------------------------- mesaj

    /// <summary>
    /// Tahtanın altındaki banda kısa bir satır yazar. Oyun içindeki
    /// sistem bildirimiyle aynı fikir: kendi bandı var, başka bir metnin
    /// üstüne yazmıyor.
    /// </summary>
    public void ShowMessage(string message)
    {
        if (messageText == null || messageBand == null) return;

        messageText.text = message;
        messageBand.SetActive(true);

        if (messageRoutine != null) StopCoroutine(messageRoutine);
        if (isActiveAndEnabled) messageRoutine = StartCoroutine(HideMessageAfterDelay());
    }

    /// <summary>Bandı kapatır.</summary>
    public void HideMessage()
    {
        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
            messageRoutine = null;
        }
        if (messageBand != null && messageBand.activeSelf) messageBand.SetActive(false);
    }

    private IEnumerator HideMessageAfterDelay()
    {
        float gecen = 0f;
        while (gecen < messageSeconds)
        {
            gecen += Time.unscaledDeltaTime;
            yield return null;
        }

        if (messageBand != null) messageBand.SetActive(false);
        messageRoutine = null;
    }

    /// <summary>Test için: bandın o anki metni (kapalıysa null).</summary>
    public string MessageOnScreen
    {
        get
        {
            if (messageBand == null || !messageBand.activeSelf || messageText == null) return null;
            return messageText.text;
        }
    }

    // ----------------------------------------------------------- kaydırma

    /// <summary>
    /// İki kare bekleyip sıradaki bölüme kayar. <c>ContentSizeFitter</c>
    /// ile sürülen içerikte <c>ForceRebuildLayoutImmediate</c> YASAK
    /// (CLAUDE.md); içerik yüksekliği geç hesaplandığı için kayma iki kez
    /// yazılır.
    /// </summary>
    private IEnumerator ScrollToNextNextFrames()
    {
        for (int i = 0; i < 2; i++)
        {
            yield return null;
            ScrollToLevel(LevelProgress.NextLevelIndex);
        }
    }

    /// <summary>Bölümün satırını kaydırma penceresinin ortasına alır.</summary>
    public void ScrollToLevel(int levelIndex)
    {
        if (scrollRect == null || content == null || viewport == null) return;

        RectTransform satir = RowOf(levelIndex);
        if (satir == null) return;

        scrollRect.StopMovement();
        content.anchoredPosition = new Vector2(0f, TargetOffset(satir));
        LastScrollTarget = levelIndex;
    }

    /// <summary>Düğümün satırı (kaydırma içeriğinin doğrudan çocuğu).</summary>
    private RectTransform RowOf(int levelIndex)
    {
        CacheNodes();

        foreach (LevelNodeView v in nodes)
        {
            if (v == null || v.levelIndex != levelIndex) continue;

            Transform t = v.transform;
            while (t != null && t.parent != content) t = t.parent;
            return t as RectTransform;
        }
        return null;
    }

    /// <summary>
    /// İçeriğin kayma miktarı: hedefin merkezi pencerenin ortasına
    /// gelecek şekilde, içerik sınırlarına kırpılmış.
    ///
    /// İçeriğin pivotu ÜSTTE (y = 1), yani yerel y = 0 üst kenar ve
    /// <c>anchoredPosition.y</c> POZİTİF değer aşağı kaydırır
    /// (<c>MainMenuManager</c> da bu yüzden 0 yazarak en üste alıyor).
    /// </summary>
    private float TargetOffset(RectTransform target)
    {
        Vector3 merkez = content.InverseTransformPoint(target.TransformPoint(target.rect.center));
        float ustten = -merkez.y;
        float hedef = ustten - viewport.rect.height * 0.5f;
        float enFazla = Mathf.Max(0f, content.rect.height - viewport.rect.height);
        return Mathf.Clamp(hedef, 0f, enFazla);
    }

    // ------------------------------------------------------- test erişimi

    /// <summary>Test için: haritadaki düğüm sayısı.</summary>
    public int NodeCount
    {
        get
        {
            CacheNodes();
            return nodes.Count;
        }
    }

    /// <summary>Test için: bölümün düğümü.</summary>
    public LevelNodeView Node(int levelIndex)
    {
        CacheNodes();
        foreach (LevelNodeView v in nodes)
        {
            if (v != null && v.levelIndex == levelIndex) return v;
        }
        return null;
    }

    /// <summary>Test için: kaydırmanın o anki konumu.</summary>
    public float ScrollY
    {
        get { return content != null ? content.anchoredPosition.y : 0f; }
    }

    /// <summary>Test için: bölümün satırı pencerenin içinde mi?</summary>
    public bool IsLevelInView(int levelIndex)
    {
        RectTransform satir = RowOf(levelIndex);
        if (satir == null || viewport == null) return false;

        Vector3 merkez = viewport.InverseTransformPoint(satir.TransformPoint(satir.rect.center));
        return Mathf.Abs(merkez.y) <= viewport.rect.height * 0.5f;
    }
}
