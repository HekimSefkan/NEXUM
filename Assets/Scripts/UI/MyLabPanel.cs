using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// LABORATUVARIM (2.4) — koleksiyon vitrini.
///
/// Raflarda oyuncunun ÜRETTİĞİ bileşikler duruyor. İçerik burada
/// tanımlanmaz, <see cref="Collection"/>'dan gelir (tek kaynak: tarif
/// kataloğu + tarif defterinin keşif kaydı). Panel yalnızca GÖSTERİR.
///
/// Yuvalar sahnede önceden kurulur (<c>MyLabBuilder</c>) ve taş adıyla
/// adlandırılır (<c>Slot_Tile_H2O</c>); panel açılınca yalnızca durumları
/// yazılır. Eşleşmeyen yuva SESSİZCE geçilmez, hata loglanır: tarif
/// tablosu değişip kurucu yeniden koşturulmazsa vitrin eksik kalır ve
/// bunun fark edilmesi gerekir.
///
/// Üç durum:
///   ÜRETİLDİ            -> sıvı + cam, formül yazılı, dokunulabilir
///   ÜRETİLDİ (kararsız) -> mühürlü ampul + "KARARSIZ ARA ÜRÜN" etiketi
///   ÜRETİLMEDİ          -> siluet yuva, FORMÜL YOK (keşfi bozmasın)
///
/// Sıvının rengi taşın seviye rengidir ve <see cref="TileLevelPalette"/>'ten
/// gelir — sprite'lar düz beyaz çizilir, renk burada verilir.
///
/// <b>YENİ ŞİŞE ANİMASYONU (2.4).</b> Son ziyaretten beri eklenen şişeler
/// kısa bir "yerine oturma" hareketiyle gelir ve her şişe YALNIZCA BİR KEZ
/// oynar. "Gösterildi" kaydı <c>SaveData.seenCompounds</c>; hangi şişenin
/// yeni olduğunu <see cref="Collection.NewSince"/> söyler. Mühür animasyon
/// BAŞLARKEN vurulur, bitişinde değil: oyuncu paneli hareketin ortasında
/// kapatırsa şişe ikinci kez oynamamalı. Tam ekran efekt yok, parlama yok;
/// süreler temadan (<c>NexumTheme.motion</c>).
/// </summary>
public class MyLabPanel : MonoBehaviour
{
    private const string Tag = "NEXUM_LAB";

    /// <summary>Şişe bu kadar yukarıdan düşer (birim).</summary>
    private const float DropHeight = 36f;

    /// <summary>Şişe bu ölçekten büyüyerek oturur.</summary>
    private const float DropScale = 0.82f;

    [Tooltip("Renkler buradan gelir (UIBuilder bağlar).")]
    public NexumTheme theme;

    public ScrollRect scrollRect;
    public TextMeshProUGUI counterText;

    [Tooltip("Dolu kısmı gösteren halka (Filled / Radial360).")]
    public Image progressRing;

    [Tooltip("Halkanın ortasındaki \"8/18\" sayısı.")]
    public TextMeshProUGUI ringValueText;

    [Tooltip("Rafların ve yuvaların bulunduğu kaydırma içeriği.")]
    public Transform shelfContainer;

    [Tooltip("Şişeye dokununca açılacak ansiklopedi (UIBuilder bağlar).")]
    public EncyclopediaManager encyclopedia;

    [Tooltip("Raf listesinin üstündeki Laboratuvar Donanımı bölümü (2.6; UIBuilder bağlar).")]
    public LabEquipmentSection equipment;

    /// <summary>Bir yuvanın sahnedeki parçaları.</summary>
    private class SlotView
    {
        public GameObject root;
        public Button button;
        public Image liquid;
        public Image glass;
        public Image empty;
        public TextMeshProUGUI formula;
        public GameObject tag;

        /// <summary>Kurucunun verdiği dinlenme konumu (tween buraya oturur).</summary>
        public Vector2 rest;
    }

    private readonly Dictionary<string, SlotView> slots = new Dictionary<string, SlotView>();
    private readonly Dictionary<int, TextMeshProUGUI> headers = new Dictionary<int, TextMeshProUGUI>();
    private readonly List<string> lastAnimated = new List<string>();
    private bool cached;

    private void Awake()
    {
        CacheSlots();
    }

    private void OnEnable()
    {
        CacheSlots();
        RecipeBook.RunBackfillOnce();
        Collection.RunSeenBackfillOnce();
        Refresh(true);
        StartCoroutine(ResetScrollNextFrames());
    }

    private void CacheSlots()
    {
        if (cached || shelfContainer == null) return;
        cached = true;

        foreach (Transform t in shelfContainer.GetComponentsInChildren<Transform>(true))
        {
            // Raf basligi: metni BURADA yaziliyor, kurucuda degil. "2. SEVİYE"
            // bicimli bir metin ve LocalizedText yalnizca duz anahtar yazar;
            // kurucuda pisirilseydi ceviri disinda kalirdi.
            if (t.name.StartsWith("LevelHeader"))
            {
                int seviye;
                if (int.TryParse(t.name.Substring("LevelHeader".Length), out seviye))
                {
                    TextMeshProUGUI tmp = t.GetComponent<TextMeshProUGUI>();
                    if (tmp != null) headers[seviye] = tmp;
                }
                continue;
            }

            if (!t.name.StartsWith("Slot_")) continue;

            RectTransform rt = t as RectTransform;

            slots[t.name.Substring("Slot_".Length)] = new SlotView
            {
                root = t.gameObject,
                rest = rt != null ? rt.anchoredPosition : Vector2.zero,
                button = t.GetComponent<Button>(),
                liquid = Bul<Image>(t, "Liquid"),
                glass = Bul<Image>(t, "Glass"),
                empty = Bul<Image>(t, "Empty"),
                formula = Bul<TextMeshProUGUI>(t, "Formula"),
                tag = Nesne(t, "UnstableTag"),
            };
        }
    }

    private static T Bul<T>(Transform parent, string ad) where T : Component
    {
        Transform c = parent.Find(ad);
        return c != null ? c.GetComponent<T>() : null;
    }

    private static GameObject Nesne(Transform parent, string ad)
    {
        Transform c = parent.Find(ad);
        return c != null ? c.gameObject : null;
    }

    /// <summary>
    /// Panel her açılışta en üstten başlar. <c>ForceRebuildLayoutImmediate</c>
    /// KULLANILMAZ (ContentSizeFitter ile sürülen içerikte yasak).
    /// </summary>
    private IEnumerator ResetScrollNextFrames()
    {
        for (int i = 0; i < 2; i++)
        {
            if (scrollRect != null)
            {
                scrollRect.StopMovement();
                if (scrollRect.content != null) scrollRect.content.anchoredPosition = Vector2.zero;
            }
            yield return null;
        }
    }

    /// <summary>Vitrini güncel kayda göre yazar (animasyon YOK).</summary>
    public void Refresh()
    {
        Refresh(false);
    }

    /// <summary>
    /// Vitrini güncel kayda göre yazar. <paramref name="animasyon"/> true ise
    /// son ziyaretten beri gelen şişeler bir kez oynatılır (panel açılışı).
    /// </summary>
    public void Refresh(bool animasyon)
    {
        CacheSlots();

        // Yeni şişeler yazmadan ÖNCE sorulur: Yaz() yuvayı dolu hâline
        // getirdikten sonra "yeni mi" sorusunun cevabı değişmiyor ama
        // mühür vurulacağı için sıra açık olsun.
        List<string> yeniler = animasyon ? Collection.NewSince() : null;

        List<Collection.Slot> veri = Collection.Slots();
        int uretilen = 0;

        foreach (Collection.Slot s in veri)
        {
            if (s.produced) uretilen++;

            SlotView v;
            if (!slots.TryGetValue(s.tileName, out v))
            {
                Debug.LogError($"{Tag}: \"{s.tileName}\" icin sahnede yuva yok " +
                               "(NEXUM -> Laboratuvarimi Kur yeniden kosturulmali)");
                continue;
            }

            Yaz(v, s);
        }

        foreach (KeyValuePair<int, TextMeshProUGUI> h in headers)
        {
            h.Value.text = Loc.Format(CodeStrings.LabShelfLevel, h.Key);
        }

        int toplam = veri.Count;
        if (counterText != null) counterText.text = Loc.Format(CodeStrings.LabCounter, uretilen, toplam);
        if (progressRing != null) progressRing.fillAmount = toplam > 0 ? (float)uretilen / toplam : 0f;
        if (ringValueText != null) ringValueText.text = Loc.Format(CodeStrings.LabRingValue, uretilen, toplam);

        if (equipment != null) equipment.Refresh();

        if (yeniler != null) YeniSiseleriOynat(yeniler);
    }

    /// <summary>
    /// "Yerine oturma": şişe biraz yukarıdan ve küçükten gelip rafa oturur.
    /// Tam ekran efekt YOK; süreler temadan, gecikme üst sınırlı (18 şişe
    /// birden gelse bile hareket bir saniyeyi aşmaz).
    ///
    /// Mühür BAŞTA vurulur: panel hareketin ortasında kapanırsa şişe ikinci
    /// kez oynamaz. <c>DOKill(true)</c> üst üste binen tween'e karşı
    /// (CLAUDE.md göreli tween kuralı) ve yarım kalan hareketi dinlenme
    /// konumunda bitirir.
    /// </summary>
    private void YeniSiseleriOynat(List<string> yeniler)
    {
        lastAnimated.Clear();
        if (yeniler == null || yeniler.Count == 0) return;

        float sure = theme != null ? theme.motion.durationMedium : 0.3f;
        float adim = theme != null ? theme.motion.durationShort : 0.15f;
        float enFazlaGecikme = theme != null ? theme.motion.durationLong : 0.5f;

        int sira = 0;
        foreach (string ad in yeniler)
        {
            SlotView v;
            if (!slots.TryGetValue(ad, out v) || v.root == null) continue;

            RectTransform rt = v.root.transform as RectTransform;
            if (rt == null) continue;

            float gecikme = Mathf.Min(adim * sira, enFazlaGecikme);
            sira++;
            lastAnimated.Add(ad);

            rt.DOKill(true);
            rt.anchoredPosition = v.rest + new Vector2(0f, DropHeight);
            rt.localScale = new Vector3(DropScale, DropScale, 1f);

            // Eğriler temanın easeMove / easeAppear karşılıkları
            // (RankUpPanel ile aynı desen: tema eğriyi AD olarak tutuyor,
            //  DOTween'e bağımlılık yaratmamak için çeviri yapılmıyor).
            rt.DOAnchorPos(v.rest, sure).SetEase(Ease.OutQuad)
              .SetDelay(gecikme).SetUpdate(true);
            rt.DOScale(Vector3.one, sure).SetEase(Ease.OutBack)
              .SetDelay(gecikme).SetUpdate(true);
        }

        // Mühür: her şişe YALNIZCA BİR KEZ oynar.
        Collection.MarkSeen(lastAnimated);

        if (lastAnimated.Count > 0)
        {
            Debug.Log($"{Tag}: {lastAnimated.Count} yeni sise oynatildi -> " +
                      string.Join(", ", lastAnimated.ToArray()));
        }
    }

    private void Yaz(SlotView v, Collection.Slot s)
    {
        bool dolu = s.produced;

        if (v.empty != null && v.empty.gameObject.activeSelf != !dolu) v.empty.gameObject.SetActive(!dolu);
        if (v.liquid != null && v.liquid.gameObject.activeSelf != dolu) v.liquid.gameObject.SetActive(dolu);
        if (v.glass != null && v.glass.gameObject.activeSelf != dolu) v.glass.gameObject.SetActive(dolu);

        // Üretilmemiş bileşiğin FORMÜLÜ GÖSTERİLMEZ: vitrinin "ne üretebilirim"
        // sorusunu cevaplaması keşfi bozar. Defterdeki "? + ? -> ?" ile aynı dil.
        if (v.formula != null)
        {
            if (v.formula.gameObject.activeSelf != dolu) v.formula.gameObject.SetActive(dolu);
            if (dolu) v.formula.text = s.symbol;
        }

        // Etiket yalnızca ÜRETİLMİŞ kararsız üründe; üretilmemiş yuvada
        // "kararsız" yazmak da bir ipucu olurdu.
        if (v.tag != null)
        {
            bool goster = dolu && s.unstable;
            if (v.tag.activeSelf != goster) v.tag.SetActive(goster);
        }

        // Sıvının rengi SEVİYE rengidir; sprite düz beyaz çizilir.
        if (v.liquid != null) v.liquid.color = TileLevelPalette.Of(s.level);

        if (v.button != null)
        {
            v.button.interactable = dolu;
            v.button.onClick.RemoveAllListeners();
            if (dolu)
            {
                ElementData data = s.data;
                v.button.onClick.AddListener(() => OpenCard(data));
            }
        }
    }

    private void OpenCard(ElementData data)
    {
        if (data == null || encyclopedia == null) return;
        encyclopedia.OpenDetailPanel(data);
    }

    // ------------------------------------------------------------ test erişimi

    /// <summary>Test için: yuva sahnede var mı?</summary>
    public bool HasSlot(string tileName)
    {
        CacheSlots();
        return slots.ContainsKey(tileName);
    }

    /// <summary>Test için: yuvada formül görünüyor mu?</summary>
    public bool FormulaVisible(string tileName)
    {
        CacheSlots();
        SlotView v;
        return slots.TryGetValue(tileName, out v) && v.formula != null
               && v.formula.gameObject.activeSelf;
    }

    /// <summary>Test için: yuvada yazan formül (gizliyse null).</summary>
    public string FormulaText(string tileName)
    {
        CacheSlots();
        SlotView v;
        if (!slots.TryGetValue(tileName, out v) || v.formula == null) return null;
        return v.formula.gameObject.activeSelf ? v.formula.text : null;
    }

    /// <summary>Test için: yuva siluet mi (üretilmemiş)?</summary>
    public bool IsEmptyLook(string tileName)
    {
        CacheSlots();
        SlotView v;
        return slots.TryGetValue(tileName, out v) && v.empty != null && v.empty.gameObject.activeSelf;
    }

    /// <summary>Test için: "kararsız ara ürün" etiketi görünür mü?</summary>
    public bool UnstableTagVisible(string tileName)
    {
        CacheSlots();
        SlotView v;
        return slots.TryGetValue(tileName, out v) && v.tag != null && v.tag.activeSelf;
    }

    /// <summary>Test için: sıvının rengi.</summary>
    public Color LiquidColor(string tileName)
    {
        CacheSlots();
        SlotView v;
        return slots.TryGetValue(tileName, out v) && v.liquid != null ? v.liquid.color : Color.clear;
    }

    /// <summary>Test için: cam sprite'ı (şişe mi ampul mü).</summary>
    public Sprite GlassSprite(string tileName)
    {
        CacheSlots();
        SlotView v;
        return slots.TryGetValue(tileName, out v) && v.glass != null ? v.glass.sprite : null;
    }

    /// <summary>Test için: raf başlığının metni (yoksa null).</summary>
    public string HeaderText(int seviye)
    {
        CacheSlots();
        TextMeshProUGUI tmp;
        return headers.TryGetValue(seviye, out tmp) ? tmp.text : null;
    }

    /// <summary>Test için: sahnedeki yuva sayısı.</summary>
    public int SlotCount
    {
        get
        {
            CacheSlots();
            return slots.Count;
        }
    }

    /// <summary>Test için: yuvanın kurucudan gelen dinlenme konumu.</summary>
    public Vector2 SlotRest(string tileName)
    {
        CacheSlots();
        SlotView v;
        return slots.TryGetValue(tileName, out v) ? v.rest : Vector2.zero;
    }

    /// <summary>Test için: yuvanın o anki konumu (tween sürerken farklıdır).</summary>
    public Vector2 SlotPos(string tileName)
    {
        CacheSlots();
        SlotView v;
        if (!slots.TryGetValue(tileName, out v) || v.root == null) return Vector2.zero;
        RectTransform rt = v.root.transform as RectTransform;
        return rt != null ? rt.anchoredPosition : Vector2.zero;
    }

    /// <summary>Test için: yuvanın o anki ölçeği.</summary>
    public float SlotScale(string tileName)
    {
        CacheSlots();
        SlotView v;
        return slots.TryGetValue(tileName, out v) && v.root != null
            ? v.root.transform.localScale.x : -1f;
    }

    /// <summary>Test için: son açılışta oynatılan şişeler.</summary>
    public List<string> LastAnimated
    {
        get { return new List<string>(lastAnimated); }
    }

    /// <summary>Test için: halkanın dolum oranı.</summary>
    public float RingFill
    {
        get { return progressRing != null ? progressRing.fillAmount : -1f; }
    }
}
