using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ARAYÜZ TUTARLILIK KAPILARI (Faz 3 / 3.6). <c>NexumValidation.Run</c> içinden çağrılır;
/// her kural FAIL üretir. Hiçbir şeyi kaydetmez.
///
///  1. GERİ / PANEL STANDARDI — geri simgesi taşıyan her düğme (adım düğmeleri hariç) ve
///     "BackButton" adlı her obje <see cref="StandardBackButton"/> taşır ve geometrisi
///     <see cref="PanelStandard"/> ile aynıdır; geri düğmesinin paneli tam ekran ya da alt sayfadır;
///     panel kökünü AspectRatioFitter (Envelope) SÜRMEZ (taşma kök nedeni, bkz. docs/UI_CONSISTENCY.md);
///     her panel üç boyut sınıfından birindedir.
///  2. GÜVENLİ ALAN — etkileşimli/görünür bir obje SafeArea dışında kalamaz. Tam ekran arka planlar
///     <see cref="FullBleedNames"/> ile AÇIKÇA muaf tutulur. Dört canvas boyutunda (1080×1920,
///     1080×2114, 1080×2300, 1440×1920) kayıtlı yerleşimden hesaplanan rect canvas'ın dışına çıkamaz.
///  3. METİN TAŞMASI — TMP'nin tercih ettiği yükseklik alanını aşıyorsa ya da metin, aynı panelde
///     bir içerik görselinin üstüne biniyorsa FAIL.
///  4. HARFİ HARFİNE "\n" — sözlük metinlerinde ve sahne verisinde (Deney Föyü) ters eğik çizgi + n yok.
///
/// Her kuralın negatif kontrolü vardır; ayrıntı docs/UI_CONSISTENCY.md.
/// </summary>
public static class NexumUiGate
{
    public const string Tag = "NEXUM_UIGATE";

    private static readonly Vector2[] Canvases =
    {
        new Vector2(1080f, 1920f), new Vector2(1080f, 2114f),
        new Vector2(1080f, 2300f), new Vector2(1440f, 1920f),
    };

    /// <summary>
    /// Tam ekran ARKA PLAN objeleri: SafeArea dışında durabilir ve ARF sürebilir (kenardan kenara
    /// görsel, güvenli alan dışına taşması beklenen şey). Yalnızca bu adlar ve yalnızca Image.
    /// </summary>
    public static readonly string[] FullBleedNames = { "Background", "Backdrop", "BG", "MapBG", "GlassBackground", "BackgroundTreatment" };

    /// <summary>Panel gibi adlandırılmış ama panel olmayan objeler (afiş, şerit). Gerekçe yanında.</summary>
    private static readonly Dictionary<string, string> PanelExempt = new Dictionary<string, string>
    {
        { "InvalidMergePanel", "geçersiz birleşme afişi (1000×58 bant), panel değil" },
    };

    // ------------------------------------------------------------------ giriş

    /// <summary>Yalnızca bu kapıyı koşar ve sorunları Logs/ui_gate.txt'ye yazar (hızlı tanı).</summary>
    public static void Run()
    {
        var problems = new List<string>();
        var dokum = new List<string>();
        Denetle(problems, dokum);
        Directory.CreateDirectory("Logs");
        File.WriteAllLines("Logs/ui_gate.txt", dokum.Concat(problems.Select(x => "SORUN: " + x)));
        Debug.Log($"{Tag}: sorun {problems.Count}");
    }

    public static void Denetle(List<string> problems, List<string> dokum)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        int n0 = problems.Count;

        foreach (EditorBuildSettingsScene bs in EditorBuildSettings.scenes)
        {
            if (!File.Exists(bs.path)) continue;
            var scene = EditorSceneManager.OpenScene(bs.path, OpenSceneMode.Single);
            string sn = Path.GetFileNameWithoutExtension(bs.path);
            var rts = new List<RectTransform>();
            foreach (GameObject root in scene.GetRootGameObjects())
                rts.AddRange(root.GetComponentsInChildren<RectTransform>(true));

            DenetleGeriVePanel(sn, rts, problems, dokum);
            DenetleGuvenliAlan(sn, rts, problems, dokum);
            DenetleMetinTasmasi(sn, rts, problems, dokum);
            DenetleTekSatirKacis(sn, rts, problems);
        }

        DenetleSozlukKacis(problems);
        dokum.Add($"UI kapısı: sorun {problems.Count - n0}");
    }

    // ------------------------------------------------------------------ 1. geri + panel

    private static void DenetleGeriVePanel(string sn, List<RectTransform> rts, List<string> problems, List<string> dokum)
    {
        Sprite backSprite = NexumIconBinder.SimgeYuva(PanelStandard.BackName);
        int geri = 0, panel = 0;

        foreach (RectTransform rt in rts)
        {
            string p = $"{sn}:{Path_(rt)}";
            Button btn = rt.GetComponent<Button>();
            Image im = rt.GetComponent<Image>();
            bool adli = rt.name == PanelStandard.BackName;
            bool simgeli = btn != null && im != null && im.sprite != null && backSprite != null &&
                           im.sprite == backSprite && Array.IndexOf(PanelStandard.Steppers, rt.name) < 0;

            if (adli || simgeli)
            {
                geri++;
                StandardBackButton sbb = rt.GetComponent<StandardBackButton>();
                if (sbb == null)
                {
                    problems.Add($"UI kapısı/geri -> {p}: StandardBackButton yok (geri düğmesi standarda bağlı değil)");
                }
                else if (!sbb.MatchesStandard(out string neden))
                {
                    problems.Add($"UI kapısı/geri -> {p}: standart dışı ({neden})");
                }

                if (!InsideSafeArea(rt))
                    problems.Add($"UI kapısı/geri -> {p}: SafeArea dışında");

                RectTransform panelRt = rt.parent as RectTransform;
                if (panelRt != null && panelRt.parent is RectTransform pp)
                {
                    PanelStandard.PanelClass c = SinifOf(panelRt, pp);
                    if (c != PanelStandard.PanelClass.FullScreen && c != PanelStandard.PanelClass.SubPage)
                        problems.Add($"UI kapısı/geri -> {p}: geri düğmesinin paneli {c} (tam ekran ya da alt sayfa olmalı)");
                }

                // panel kökünü AspectRatioFitter sürmez
                AspectRatioFitter arf = rt.parent != null ? rt.parent.GetComponent<AspectRatioFitter>() : null;
                if (arf != null && arf.enabled && arf.aspectMode != AspectRatioFitter.AspectMode.None)
                    problems.Add($"UI kapısı/panel -> {sn}:{Path_(rt.parent)}: panel kökünü AspectRatioFitter sürüyor (geri düğmesi ekran dışına taşar); arka planı 'Backdrop' çocuğuna taşı");
            }

            if (IsPanel(rt) && !PanelExempt.ContainsKey(rt.name) && rt.parent is RectTransform par)
            {
                panel++;
                PanelStandard.PanelClass c = SinifOf(rt, par);
                if (c == PanelStandard.PanelClass.None)
                    problems.Add($"UI kapısı/panel -> {p}: üç panel sınıfından hiçbirine uymuyor (tam ekran / modal kart ≤{PanelStandard.ModalMaxWidth} / alt sayfa)");
            }

            // AspectRatioFitter yalnızca adlandırılmış tam ekran arka planda
            AspectRatioFitter f = rt.GetComponent<AspectRatioFitter>();
            if (f != null && f.enabled && f.aspectMode == AspectRatioFitter.AspectMode.EnvelopeParent &&
                Array.IndexOf(FullBleedNames, rt.name) < 0)
            {
                problems.Add($"UI kapısı/panel -> {p}: AspectRatioFitter(Envelope) tam ekran arka plan adlarının ({string.Join("/", FullBleedNames)}) dışında");
            }
        }

        dokum.Add($"UI kapısı/{sn}: geri düğmesi {geri}, panel {panel}");
    }

    private static bool IsPanel(RectTransform rt)
    {
        string n = rt.name;
        if (n == "Canvas" || n == "SafeAreaRoot") return false;
        bool ad = n.EndsWith("Panel", StringComparison.Ordinal);
        return ad && Depth(rt) <= 4;
    }

    private static PanelStandard.PanelClass SinifOf(RectTransform panel, RectTransform parent)
    {
        Vector2 parentSize = Resolve(parent, Canvases[0]).size;
        return PanelStandard.Classify(panel.anchorMin, panel.anchorMax, panel.sizeDelta, parentSize);
    }

    // ------------------------------------------------------------------ 2. güvenli alan

    private static void DenetleGuvenliAlan(string sn, List<RectTransform> rts, List<string> problems, List<string> dokum)
    {
        int sayi = 0;
        foreach (RectTransform rt in rts)
        {
            if (!Gorunur(rt)) continue;
            if (SurulenAltAgac(rt)) continue;
            string p = $"{sn}:{Path_(rt)}";

            // (a) SafeArea bileşeni olmayan zincir (Canvas'ın doğrudan çocuğu olan modal/karartma paneller):
            // tipik çentik ve hareket çubuğu bandına (üst/alt) girmeyen, yani her güvenli alanda görünür kalan
            // yerde durmalı. Tam ekran arka planlar (FullBleedNames) muaf.
            bool tmpDugmeIcinde = rt.GetComponent<TMP_Text>() != null && rt.parent != null &&
                                  rt.parent.GetComponent<Selectable>() != null;
            if (!InsideSafeArea(rt) && !BirTamEkranArkaPlanIcinde(rt) && !tmpDugmeIcinde && !TamEkranKarartma(rt) &&
                (rt.GetComponent<Selectable>() != null || rt.GetComponent<TMP_Text>() != null))
            {
                foreach (Vector2 cv in Canvases)
                {
                    Rect r = Resolve(rt, cv);
                    if (r.yMax > cv.y - PanelStandard.OutsideSafeTop + 1.5f || r.yMin < PanelStandard.OutsideSafeBottom - 1.5f)
                    {
                        problems.Add($"UI kapısı/güvenli alan -> {p}: SafeArea dışında ve çentik/hareket çubuğu bandına giriyor " +
                                     $"({cv.x:0}×{cv.y:0}; y {r.yMin:0.#}..{r.yMax:0.#}; izinli {PanelStandard.OutsideSafeBottom:0}..{cv.y - PanelStandard.OutsideSafeTop:0})");
                        break;
                    }
                }
            }

            // (b) dört canvas boyutunda canvas dışına taşma (kayıtlı yerleşimden)
            if (rt.GetComponent<Selectable>() == null && rt.GetComponent<TMP_Text>() == null) continue;
            if (BirTamEkranArkaPlanIcinde(rt)) continue;
            sayi++;
            foreach (Vector2 cv in Canvases)
            {
                Rect r = Resolve(rt, cv);
                const float tol = 1.5f;
                if (r.xMin < -tol || r.yMin < -tol || r.xMax > cv.x + tol || r.yMax > cv.y + tol)
                {
                    problems.Add($"UI kapısı/güvenli alan -> {p}: {cv.x:0}×{cv.y:0} canvas'ta ekran dışına taşıyor " +
                                 $"(x {r.xMin:0.#}..{r.xMax:0.#}, y {r.yMin:0.#}..{r.yMax:0.#})");
                    break;
                }
            }
        }
        dokum.Add($"UI kapısı/{sn}: güvenli alan için taranan etkileşimli/metin obje {sayi}");
    }

    // ------------------------------------------------------------------ 3. metin taşması

    private static void DenetleMetinTasmasi(string sn, List<RectTransform> rts, List<string> problems, List<string> dokum)
    {
        int olculen = 0;
        foreach (RectTransform rt in rts)
        {
            TMP_Text tx = rt.GetComponent<TMP_Text>();
            if (tx == null || string.IsNullOrEmpty(tx.text)) continue;
            if (!Gorunur(rt)) continue;
            if (SurulenAltAgac(rt) || rt.GetComponent<ContentSizeFitter>() != null) continue;
            if (tx.enableAutoSizing || tx.overflowMode != TextOverflowModes.Overflow) continue;
            // etiketleri çalışma zamanında Loc dolduruyor: kayıtlı metin yalnızca yer tutucu olabilir
            if (rt.GetComponent<LocalizedText>() != null) continue;

            Rect r = Resolve(rt, Canvases[0]);
            if (r.width < 1f || r.height < 1f) continue;
            olculen++;
            Vector2 tercih = tx.GetPreferredValues(tx.text, r.width, 0f);
            if (tercih.y > r.height + 1f)
            {
                problems.Add($"UI kapısı/taşma -> {sn}:{Path_(rt)}: tercih edilen yükseklik {tercih.y:0.#} > alan {r.height:0.#}");
            }
        }

        // metin ↔ içerik görseli örtüşmesi (aynı panel)
        foreach (RectTransform rt in rts)
        {
            TMP_Text tx = rt.GetComponent<TMP_Text>();
            if (tx == null || string.IsNullOrEmpty(tx.text) || !Gorunur(rt)) continue;
            if (SurulenAltAgac(rt) || rt.GetComponentInParent<Button>(true) != null) continue;
            RectTransform panel = PanelOf(rt);
            if (panel == null) continue;
            Rect tr = Resolve(rt, Canvases[0]);
            if (tr.width < 1f || tr.height < 1f) continue;

            // gerçek çizilen alan (glif sınırları): kutu ile görsel kutusu yan yana dururken bile
            // kutuların örtüşmesi yanlış alarm olurdu; çizilen metnin kendisi görsele biniyorsa alarm
            // (GetTextInfo: kapalı objelerde de çalışır; ForceMeshUpdate kapalı objede boş sınır verir)
            TMP_TextInfo info = tx.GetTextInfo(tx.text);
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int ci = 0; ci < info.characterCount; ci++)
            {
                TMP_CharacterInfo c = info.characterInfo[ci];
                if (!c.isVisible) continue;
                minX = Mathf.Min(minX, c.bottomLeft.x); maxX = Mathf.Max(maxX, c.topRight.x);
                minY = Mathf.Min(minY, c.bottomLeft.y); maxY = Mathf.Max(maxY, c.topRight.y);
            }
            if (minX > maxX) continue;
            Vector2 pivotWorld = tr.min + Vector2.Scale(rt.pivot, tr.size);
            Rect metinAlani = new Rect(pivotWorld.x + minX, pivotWorld.y + minY, maxX - minX, maxY - minY);

            foreach (Image im in panel.GetComponentsInChildren<Image>(true))
            {
                if (!IcerikGorseli(im) || im.transform == rt || im.transform.IsChildOf(rt) || rt.IsChildOf(im.transform)) continue;
                if (!Gorunur(im.rectTransform)) continue;
                Rect ir = Resolve(im.rectTransform, Canvases[0]);
                if (metinAlani.Overlaps(ir))
                {
                    problems.Add($"UI kapısı/taşma -> {sn}:{Path_(rt)}: metin '{im.name}' görselinin üstüne biniyor (aynı panel)");
                }
            }
        }
        dokum.Add($"UI kapısı/{sn}: taşma için ölçülen metin {olculen}");
    }

    /// <summary>İçerik görseli: tercihen düğme/çerçeve/arka plan olmayan, oran korunan görsel.</summary>
    private static bool IcerikGorseli(Image im)
    {
        if (im.sprite == null || !im.preserveAspect) return false;
        if (im.GetComponent<Selectable>() != null) return false;
        if (Array.IndexOf(FullBleedNames, im.name) >= 0) return false;
        if (im.GetComponentInParent<Button>(true) != null) return false;
        if (im.GetComponentInParent<ScrollRect>(true) != null) return false;
        return true;
    }

    // ------------------------------------------------------------------ 4. "\n" kaçışı

    private static void DenetleTekSatirKacis(string sn, List<RectTransform> rts, List<string> problems)
    {
        foreach (RectTransform rt in rts)
        {
            TMP_Text tx = rt.GetComponent<TMP_Text>();
            if (tx != null && VarMi(tx.text))
                problems.Add($"UI kapısı/kaçış -> {sn}:{Path_(rt)}: metinde harfi harfine \\n var");

            foreach (MonoBehaviour mb in rt.GetComponents<MonoBehaviour>())
            {
                if (mb == null) continue;
                SerializedObject so = new SerializedObject(mb);
                SerializedProperty it = so.GetIterator();
                bool enter = true;
                while (it.Next(enter))
                {
                    enter = true;
                    if (it.propertyType == SerializedPropertyType.String && VarMi(it.stringValue) &&
                        !(mb is TMP_Text))
                    {
                        problems.Add($"UI kapısı/kaçış -> {sn}:{Path_(rt)}.{mb.GetType().Name}.{it.propertyPath}: harfi harfine \\n var");
                    }
                }
            }
        }
    }

    private static void DenetleSozlukKacis(List<string> problems)
    {
        LocalizationTable table = AssetDatabase.LoadAssetAtPath<LocalizationTable>(
            "Assets/Resources/Localization/LocalizationTable.asset");
        if (table == null) return;
        foreach (LocalizationTable.Entry e in table.entries)
        {
            if (e == null) continue;
            if (VarMi(e.turkish)) problems.Add($"UI kapısı/kaçış -> sözlük {e.key} (tr): harfi harfine \\n var");
            if (VarMi(e.english)) problems.Add($"UI kapısı/kaçış -> sözlük {e.key} (en): harfi harfine \\n var");
        }
    }

    /// <summary>Gerçek ters eğik çizgi karakteri ve hemen ardından 'n'. Gerçek satır sonu (U+000A) DEĞİL.</summary>
    public static bool VarMi(string s)
    {
        return !string.IsNullOrEmpty(s) && s.Contains("\\n");
    }

    // ------------------------------------------------------------------ yardımcılar

    private static bool Gorunur(RectTransform rt)
    {
        // kayıtlı durumdan bağımsız: kapalı paneller de açılabilir, hepsi denetlenir
        return rt != null;
    }

    private static bool InsideSafeArea(Transform t)
    {
        while (t != null) { if (t.GetComponent<SafeArea>() != null) return true; t = t.parent; }
        return false;
    }

    /// <summary>Ebeveyni tamamen kaplayan, metin taşımayan Selectable: "dokununca kapanır" karartması.</summary>
    private static bool TamEkranKarartma(RectTransform rt)
    {
        return rt.GetComponent<TMP_Text>() == null &&
               rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one &&
               rt.sizeDelta.sqrMagnitude < 0.01f;
    }

    private static bool BirTamEkranArkaPlanIcinde(Transform t)
    {
        while (t != null)
        {
            if (Array.IndexOf(FullBleedNames, t.name) >= 0) return true;
            t = t.parent;
        }
        return false;
    }

    /// <summary>LayoutGroup / ScrollRect / ContentSizeFitter sürdüğü alt ağaçların kayıtlı rect'i bayat olabilir.</summary>
    private static bool SurulenAltAgac(RectTransform rt)
    {
        for (Transform t = rt.parent; t != null; t = t.parent)
        {
            if (t.GetComponent<LayoutGroup>() != null) return true;
            if (t.GetComponent<ScrollRect>() != null) return true;
            if (t.GetComponent<ContentSizeFitter>() != null) return true;
        }
        return false;
    }

    private static RectTransform PanelOf(RectTransform rt)
    {
        for (Transform t = rt.parent; t != null; t = t.parent)
            if (t is RectTransform r && IsPanel(r)) return r;
        return null;
    }

    private static int Depth(Transform t)
    {
        int d = 0;
        while (t.parent != null) { d++; t = t.parent; }
        return d;
    }

    private static string Path_(Transform t)
    {
        var parts = new List<string>();
        while (t != null) { parts.Add(t.name); t = t.parent; }
        parts.Reverse();
        return string.Join("/", parts);
    }

    /// <summary>
    /// Kayıtlı anchor/ofsetten, verilen canvas boyutunda (güvenli alan = tüm ekran) rect.
    /// AspectRatioFitter ve LayoutGroup'un çalışma zamanı etkisini BİLMEZ; onları ayrı kurallar yakalar.
    /// </summary>
    private static Rect Resolve(RectTransform rt, Vector2 canvas)
    {
        if (rt.parent == null || !(rt.parent is RectTransform))
            return new Rect(Vector2.zero, canvas);
        Rect p = Resolve((RectTransform)rt.parent, canvas);
        Vector2 aMin = p.min + Vector2.Scale(rt.anchorMin, p.size);
        Vector2 aMax = p.min + Vector2.Scale(rt.anchorMax, p.size);
        Vector2 size = (aMax - aMin) + rt.sizeDelta;
        Vector2 pivotWorld = aMin + Vector2.Scale(rt.pivot, aMax - aMin) + rt.anchoredPosition;
        return new Rect(pivotWorld - Vector2.Scale(rt.pivot, size), size);
    }
}
