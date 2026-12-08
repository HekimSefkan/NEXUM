using System.Collections;
using System.Collections.Generic;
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
/// </summary>
public class MyLabPanel : MonoBehaviour
{
    private const string Tag = "NEXUM_LAB";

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
    }

    private readonly Dictionary<string, SlotView> slots = new Dictionary<string, SlotView>();
    private readonly Dictionary<int, TextMeshProUGUI> headers = new Dictionary<int, TextMeshProUGUI>();
    private bool cached;

    private void Awake()
    {
        CacheSlots();
    }

    private void OnEnable()
    {
        CacheSlots();
        RecipeBook.RunBackfillOnce();
        Refresh();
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

            slots[t.name.Substring("Slot_".Length)] = new SlotView
            {
                root = t.gameObject,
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

    /// <summary>Vitrini güncel kayda göre yazar.</summary>
    public void Refresh()
    {
        CacheSlots();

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

    /// <summary>Test için: halkanın dolum oranı.</summary>
    public float RingFill
    {
        get { return progressRing != null ? progressRing.fillAmount : -1f; }
    }
}
