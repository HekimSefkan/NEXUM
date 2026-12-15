using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sahneye obje ve bileşen ekleme işinin tek çatısı. Elle YAML düzenlemek
/// yerine kurucular bu API'yi kullanır.
///
/// Garantiler:
///  - IDEMPOTENT: obje ADLA bulunur, yoksa oluşturulur. İkinci çalıştırmada
///    hiçbir değer değişmez, sahne kaydedilmez, <c>git diff</c> boş kalır.
///  - İMZA: kurucunun yönettiği her yol <c>managed.json</c> kaydına yazılır.
///    Böylece hangi objenin script tarafından yönetildiği sahneyi kirletmeden
///    (marker bileşeni eklemeden) bellidir.
///  - GÜVENLİK: kayıtta olmayan ama sahnede var olan bir ada rastlanırsa kurucu
///    DURUR ve hata verir; elle yapılmış işi sessizce sahiplenmez. Bilerek
///    devralmak için <c>Ensure(..., adopt: true)</c> gerekir.
///  - DRY-RUN: <c>dryRun</c> açıkken hiçbir şey değiştirilmez, yalnızca ne
///    yapılacağı raporlanır.
///
/// Örnek:
/// <code>
/// var b = UIBuilder.Begin("SettingsCard", "Assets/Scenes/MainMenu.unity", dryRun);
/// GameObject card = b.Ensure("Canvas/SafeAreaRoot/SettingsPanel/GlassBackground",
///                            "CardContent", adopt: true);
/// b.SetStretch(card, Vector2.zero, Vector2.one);
/// b.EnsureComponent&lt;AspectRatioFitter&gt;(card, f =&gt; {
///     f.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
///     f.aspectRatio = kartGenisligi / kartYuksekligi;
/// });
/// b.End();
/// </code>
/// </summary>
public class UIBuilder
{
    public const string Tag = "NEXUM_UIBUILDER";
    private const string RegistryPath = "Assets/Editor/UIBuilder/managed.json";

    // ------------------------------------------------------------- kayıt defteri

    [Serializable]
    private class Registry
    {
        [Serializable]
        public class Entry
        {
            public string path;      // sahne yolu: <sahne>::Canvas/.../Obje
            public string builder;   // yöneten kurucunun adı
        }

        public List<Entry> managed = new List<Entry>();
    }

    private static Registry LoadRegistry()
    {
        if (!File.Exists(RegistryPath)) return new Registry();
        try
        {
            return JsonUtility.FromJson<Registry>(File.ReadAllText(RegistryPath)) ?? new Registry();
        }
        catch (Exception e)
        {
            Debug.LogError($"{Tag}: kayıt defteri okunamadı ({e.Message}); boş kabul edildi");
            return new Registry();
        }
    }

    private static void SaveRegistry(Registry registry)
    {
        registry.managed = registry.managed
            .GroupBy(e => e.path)
            .Select(g => g.First())
            .OrderBy(e => e.path, StringComparer.Ordinal)
            .ToList();

        Directory.CreateDirectory(Path.GetDirectoryName(RegistryPath));
        File.WriteAllText(RegistryPath, JsonUtility.ToJson(registry, true));
        AssetDatabase.ImportAsset(RegistryPath);
    }

    // --------------------------------------------------------------- tarama
    // Kurucu sapması taraması (1.6): NexumBuilderSweep bütün kurucuları
    // DRY-RUN koşturur ve her birinin kayıtlı sahneyi aynen üretip
    // üretmediğine bakar. Rapor loga değil buraya yazılır; log ayrıştırmak
    // kırılgan.
    //
    // Neden burada: her kurucu End() çağırıyor, yani tek nokta. Kurucuların
    // kendisine dokunmadan hepsi taranabiliyor.

    /// <summary>Tarama açıkken her <see cref="End"/> buraya bir satır yazar.</summary>
    public static bool SweepActive;

    public class SweepEntry
    {
        public string builder;
        public string scene;
        public List<string> created = new List<string>();
        public List<string> updated = new List<string>();
        public List<string> errors = new List<string>();

        public int Changes { get { return created.Count + updated.Count; } }
    }

    public static readonly List<SweepEntry> SweepLog = new List<SweepEntry>();

    // ------------------------------------------------------------------ durum

    private readonly string builderName;
    private readonly string scenePath;
    private readonly bool dryRun;
    private readonly Registry registry;
    private readonly Scene scene;

    private readonly List<string> created = new List<string>();
    private readonly List<string> updated = new List<string>();
    private readonly List<string> untouched = new List<string>();
    private readonly List<string> errors = new List<string>();

    public bool HasErrors { get { return errors.Count > 0; } }
    public int CreatedCount { get { return created.Count; } }
    public int UpdatedCount { get { return updated.Count; } }

    private UIBuilder(string name, string path, bool isDryRun)
    {
        builderName = name;
        scenePath = path;
        dryRun = isDryRun;
        registry = LoadRegistry();
        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    }

    /// <summary>Kurucuyu başlatır ve hedef sahneyi açar.</summary>
    public static UIBuilder Begin(string builderName, string scenePath, bool dryRun = false)
    {
        return new UIBuilder(builderName, scenePath, dryRun);
    }

    /// <summary>Kurucu dry-run'da mı? (Obje durumunu elle değiştiren yardımcılar bakar.)</summary>
    public bool IsDryRun { get { return dryRun; } }

    /// <summary>
    /// Bileşen alanı OLMAYAN bir değişikliği (ör. objenin açık/kapalı hâli)
    /// "güncellendi" olarak kaydeder. Bu olmadan <c>SetActive</c> hiçbir
    /// sayaca girmiyor, başka değişiklik yoksa sahne KAYDEDİLMİYOR ve aynı
    /// bayrak her koşuda yeniden çevriliyordu (3.3'te hub rozetinde bulundu).
    /// </summary>
    public void NoteUpdate(string label)
    {
        updated.Add(label);
    }

    /// <summary>Komut satırında <c>-dryRun</c> var mı?</summary>
    public static bool DryRunRequested
    {
        get { return Environment.GetCommandLineArgs().Any(a => a == "-dryRun"); }
    }

    // ----------------------------------------------------------------- objeler

    private string Key(string objectPath)
    {
        return Path.GetFileNameWithoutExtension(scenePath) + "::" + objectPath;
    }

    private bool IsManaged(string objectPath)
    {
        string key = Key(objectPath);
        return registry.managed.Any(e => e.path == key);
    }

    private void Claim(string objectPath)
    {
        string key = Key(objectPath);
        if (registry.managed.Any(e => e.path == key)) return;
        registry.managed.Add(new Registry.Entry { path = key, builder = builderName });
    }

    /// <summary>
    /// Verilen ebeveyn altında adı geçen objeyi bulur; yoksa oluşturur.
    /// Obje var ama kurucu kaydında yoksa: <paramref name="adopt"/> true değilse
    /// HATA verir (elle yapılmış obje sessizce sahiplenilmez).
    /// </summary>
    public GameObject Ensure(string parentPath, string name, bool adopt = false)
    {
        Transform parent = Find(parentPath);
        if (parent == null)
        {
            Error($"ebeveyn bulunamadı: {parentPath}");
            return null;
        }

        string objectPath = parentPath + "/" + name;
        Transform existing = parent.Find(name);

        if (existing != null)
        {
            if (!IsManaged(objectPath))
            {
                if (!adopt)
                {
                    Error($"isim çakışması: {objectPath} sahnede var ama kurucu kaydında yok " +
                          "(elle yapılmışsa adını değiştirin ya da Ensure(..., adopt: true) deyin)");
                    return null;
                }
                Claim(objectPath);
                updated.Add($"{objectPath} (devralındı)");
                return existing.gameObject;
            }

            untouched.Add(objectPath);
            return existing.gameObject;
        }

        created.Add(objectPath);
        Claim(objectPath);

        if (dryRun) return null;

        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    /// <summary>
    /// Kurucunun KENDİ kaydındaki bir objeyi sahneden kaldırır.
    ///
    /// Sahiplik kuralı silmede de geçerli: kayıtta olmayan (elle yapılmış)
    /// bir obje kaldırılmaz, HATA verir. Obje zaten yoksa sessizce
    /// "dokunulmayan" sayılır — ikinci koşuda sahne değişmez.
    /// </summary>
    public void Remove(string parentPath, string name)
    {
        string objectPath = parentPath + "/" + name;
        Transform parent = Find(parentPath);
        Transform existing = parent != null ? parent.Find(name) : null;

        if (existing == null)
        {
            untouched.Add(objectPath + " (zaten yok)");
            return;
        }

        if (!IsManaged(objectPath))
        {
            Error($"kaldırılamaz: {objectPath} kurucu kaydında yok (elle yapılmış olabilir)");
            return;
        }

        updated.Add(objectPath + " (KALDIRILDI)");
        if (!dryRun) UnityEngine.Object.DestroyImmediate(existing.gameObject);
    }

    /// <summary>
    /// Kurucunun KENDİ kaydındaki bir objeden BİLEŞEN kaldırır.
    ///
    /// Gerekçe: devralınan bir etiketin metni artık script yazıyorsa
    /// üstündeki <c>LocalizedText</c>'in yeri yoktur. Anahtarı boşaltmak
    /// yetmez — <c>NexumValidation</c> boş anahtarı FAIL sayıyor (haklı:
    /// boş anahtar "bu etiket çevrilmeyi bekliyor ama kimse doldurmuyor"
    /// demek). Bileşen kalkar, ölçüm temiz kalır.
    ///
    /// Sahiplik kuralı burada da geçerli: kayıtta olmayan (elle yapılmış)
    /// bir objeden bileşen kaldırılmaz, HATA verir. Bileşen zaten yoksa
    /// "dokunulmayan" sayılır — ikinci koşuda sahne değişmez.
    /// </summary>
    public void RemoveComponent<T>(GameObject go) where T : Component
    {
        if (go == null) return;

        string objectPath = HierarchyPath(go.transform);
        string label = $"{objectPath} - {typeof(T).Name}";

        T component = go.GetComponent<T>();
        if (component == null)
        {
            untouched.Add(label + " (zaten yok)");
            return;
        }

        if (!IsManaged(objectPath))
        {
            Error($"bileşen kaldırılamaz: {objectPath} kurucu kaydında yok " +
                  "(elle yapılmış olabilir)");
            return;
        }

        updated.Add(label + " (KALDIRILDI)");
        if (!dryRun) UnityEngine.Object.DestroyImmediate(component);
    }

    /// <summary>Objeyi başka bir ebeveynin altına taşır (zaten oradaysa dokunmaz).</summary>
    public void Reparent(GameObject go, GameObject newParent)
    {
        if (go == null || newParent == null) return;
        if (go.transform.parent == newParent.transform)
        {
            untouched.Add(HierarchyPath(go.transform) + " (ebeveyn)");
            return;
        }

        updated.Add(HierarchyPath(go.transform) + " -> " + HierarchyPath(newParent.transform));
        if (!dryRun) go.transform.SetParent(newParent.transform, false);
    }

    // -------------------------------------------------------------- bileşenler

    /// <summary>Bileşen yoksa ekler, varsa bulur; ardından <paramref name="configure"/> uygular.</summary>
    public T EnsureComponent<T>(GameObject go, Action<T> configure = null) where T : Component
    {
        if (go == null) return null;

        T component = go.GetComponent<T>();
        if (component == null)
        {
            created.Add($"{HierarchyPath(go.transform)} + {typeof(T).Name}");
            if (dryRun) return null;
            component = go.AddComponent<T>();
        }

        if (configure != null) Apply(go, component, configure);
        return component;
    }

    /// <summary>
    /// Bileşeni yapılandırır. Dry-run'da DEĞER YAZILMAZ: kopya üzerinde denenir
    /// ve yalnızca fark olup olmadığı raporlanır.
    /// </summary>
    /// <summary>
    /// Bileşeni yapılandırır, DEĞİŞTİ Mİ diye bakar, dry-run'da geri alır.
    ///
    /// <b>Neden <c>EditorJsonUtility</c>:</b> <c>JsonUtility</c> çekirdek
    /// motor tiplerini (CanvasGroup, Canvas, Camera…) ne yazabiliyor ne
    /// okuyabiliyor — "Engine types cannot be overwritten from JSON" diye
    /// patlıyor. uGUI (Image, AspectRatioFitter) ve TMP yönetilen paketlerde
    /// olduğu için sorun yalnızca motor tiplerinde çıkıyordu ve iki ayrı
    /// biçimde görünüyordu:
    ///
    ///   1. Dry-run'da geri alma PATLIYORDU. <c>InvalidMergeBuilder</c> ilk
    ///      satırında <c>CanvasGroup</c> kurduğu için hiç dry-run
    ///      koşulamıyordu; sapma taraması o kurucuyu atlıyordu (1.6a).
    ///   2. Değişiklik algısı YANLIŞTI. <c>Snapshot</c> JSON üretemeyince
    ///      her çağrıda rastgele bir değer dönüyor, bileşen DEĞERLERİ AYNI
    ///      KALSA BİLE "güncellendi" sayılıyordu — yani sahte sapma.
    ///
    /// <c>EditorJsonUtility</c> ikisini de doğru yapar; editör tarafında
    /// olduğumuz için kullanılabilir.
    /// </summary>
    public void Apply<T>(GameObject go, T component, Action<T> configure) where T : Component
    {
        if (component == null || configure == null) return;

        string before = Snapshot(component);
        configure(component);
        string after = Snapshot(component);

        string label = $"{HierarchyPath(go.transform)} :: {typeof(T).Name}";
        if (before == after)
        {
            untouched.Add(label);
            return;
        }

        updated.Add(label);

        if (!dryRun)
        {
            EditorUtility.SetDirty(component);
            return;
        }

        // Dry-run hiçbir şeyi değiştirmemeli
        try
        {
            EditorJsonUtility.FromJsonOverwrite(before, component);
        }
        catch (Exception e)
        {
            // SESSİZ KALMA: dry-run sahneyi kaydetmiyor, yani dosyaya bir şey
            // sızmaz; ama bu bileşenin sonraki ölçümleri yanıltabilir.
            Debug.LogWarning($"{Tag}: dry-run geri alınamadı -> {label}: {e.Message}");
        }
    }

    /// <summary>
    /// Bileşenin serileştirilmiş hâli. <c>EditorJsonUtility</c> motor
    /// tiplerinde de çalışır; <c>JsonUtility</c> çalışmıyordu ve her
    /// karşılaştırma "değişti" diyordu (bkz. <see cref="Apply"/>).
    /// </summary>
    private static string Snapshot(Component component)
    {
        try
        {
            return EditorJsonUtility.ToJson(component);
        }
        catch (Exception e)
        {
            // Burası artık beklenmiyor: sessizce "değişti" saymak sahte
            // sapma üretiyordu, o yüzden duyurulur.
            Debug.LogWarning($"{Tag}: anlık görüntü alınamadı " +
                             $"({component.GetType().Name}): {e.Message}");
            return Guid.NewGuid().ToString();
        }
    }

    // ---------------------------------------------------------- RectTransform

    /// <summary>Ebeveyni tamamen dolduran (stretch) yerleşim.</summary>
    public void SetStretch(GameObject go, Vector2 anchorMin, Vector2 anchorMax)
    {
        SetRect(go, anchorMin, anchorMax, UITokens.Center, Vector2.zero, Vector2.zero);
    }

    /// <summary>Oransal band: anchor'lar yüzde, offset'ler sıfır.</summary>
    public void SetBand(GameObject go, float x0, float x1, float y0, float y1)
    {
        SetRect(go, new Vector2(x0, y0), new Vector2(x1, y1), UITokens.Center, Vector2.zero, Vector2.zero);
    }

    /// <summary>Nokta anchor + sabit boyut (anchor noktasında durur).</summary>
    public void SetFixed(GameObject go, Vector2 anchor, Vector2 size)
    {
        SetFixed(go, anchor, size, Vector2.zero);
    }

    /// <summary>
    /// Nokta anchor + sabit boyut + konum. Konumu ayrıca <see cref="SetRectPosition"/>
    /// ile vermek YERİNE bunu kullan: aksi hâlde ilk çağrı konumu sıfırlar,
    /// ikinci çağrı geri yazar ve kurucu her koşuda "güncellendi" raporlar
    /// (dosya değişmese bile).
    /// </summary>
    public void SetFixed(GameObject go, Vector2 anchor, Vector2 size, Vector2 anchoredPosition)
    {
        if (go == null) return;
        RectTransform rect = go.GetComponent<RectTransform>();
        if (rect == null) return;

        ApplyRect(go, rect, anchor, anchor, UITokens.Center, size, anchoredPosition, true);
    }

    /// <summary>Nokta anchor'li objenin konumunu ayarlar (boyuta dokunmaz).</summary>
    public void SetRectPosition(GameObject go, Vector2 anchoredPosition)
    {
        if (go == null) return;
        RectTransform rect = go.GetComponent<RectTransform>();
        if (rect == null) return;

        string label = HierarchyPath(rect) + " :: anchoredPosition";
        if (rect.anchoredPosition == anchoredPosition)
        {
            untouched.Add(label);
            return;
        }

        updated.Add(label);
        if (dryRun) return;

        rect.anchoredPosition = anchoredPosition;
        EditorUtility.SetDirty(rect);
    }

    public void SetRect(GameObject go, Vector2 anchorMin, Vector2 anchorMax,
                        Vector2 pivot, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (go == null) return;
        RectTransform rect = go.GetComponent<RectTransform>();
        if (rect == null) return;

        ApplyRect(go, rect, anchorMin, anchorMax, pivot, offsetMin, offsetMax, false);
    }

    private void ApplyRect(GameObject go, RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
                           Vector2 pivot, Vector2 a, Vector2 b, bool fixedSize)
    {
        bool changed = false;

        if (rect.anchorMin != anchorMin) changed = true;
        if (rect.anchorMax != anchorMax) changed = true;
        if (rect.pivot != pivot) changed = true;
        if (rect.localScale != Vector3.one) changed = true;

        if (fixedSize)
        {
            if (rect.sizeDelta != a) changed = true;
            if (rect.anchoredPosition != b) changed = true;
        }
        else
        {
            if (rect.offsetMin != a) changed = true;
            if (rect.offsetMax != b) changed = true;
        }

        string label = HierarchyPath(rect) + " :: RectTransform";
        if (!changed)
        {
            untouched.Add(label);
            return;
        }

        updated.Add(label);
        if (dryRun) return;

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.localScale = Vector3.one;

        if (fixedSize)
        {
            rect.sizeDelta = a;
            rect.anchoredPosition = b;
        }
        else
        {
            // anchoredPosition BURADA SIFIRLANMAZ. offsetMin/offsetMax zaten
            // hem boyutu hem konumu belirler; ayrıca sıfırlamak, anchor'ları
            // bir eksende çakışık olan bandları (ör. yatayda stretch, dikeyde
            // sabit yükseklik) kartın ortasına topluyordu.
            rect.offsetMin = a;
            rect.offsetMax = b;
        }

        EditorUtility.SetDirty(rect);
    }

    // ------------------------------------------------------------------ bitiş

    public void Error(string message)
    {
        errors.Add(message);
        Debug.LogError($"{Tag}[{builderName}]: {message}");
    }

    /// <summary>Kaydeder (dry-run değilse ve değişiklik varsa) ve raporu basar.</summary>
    public bool End()
    {
        bool changed = created.Count > 0 || updated.Count > 0;

        if (!dryRun && changed && errors.Count == 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            SaveRegistry(registry);
            AssetDatabase.SaveAssets();
        }

        if (SweepActive)
        {
            SweepLog.Add(new SweepEntry
            {
                builder = builderName,
                scene = scenePath,
                created = new List<string>(created),
                updated = new List<string>(updated),
                errors = new List<string>(errors),
            });
        }

        string mode = dryRun ? "DRY-RUN" : "UYGULANDI";
        Debug.Log($"{Tag}[{builderName}] {mode}: oluşturulan={created.Count} " +
                  $"güncellenen={updated.Count} dokunulmayan={untouched.Count} hata={errors.Count}");

        foreach (string s in created) Debug.Log($"{Tag}_OLUSTURULDU: {s}");
        foreach (string s in updated) Debug.Log($"{Tag}_GUNCELLENDI: {s}");
        foreach (string s in errors) Debug.Log($"{Tag}_HATA: {s}");

        return errors.Count == 0;
    }

    // ------------------------------------------------------------- yardımcılar

    private Transform Find(string path)
    {
        string[] parts = path.Split('/');
        Transform current = scene.GetRootGameObjects()
            .Select(g => g.transform)
            .FirstOrDefault(t => t.name == parts[0]);

        for (int i = 1; i < parts.Length && current != null; i++)
        {
            current = current.Find(parts[i]);
        }
        return current;
    }

    public GameObject FindObject(string path)
    {
        Transform t = Find(path);
        return t != null ? t.gameObject : null;
    }

    private static string HierarchyPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}
