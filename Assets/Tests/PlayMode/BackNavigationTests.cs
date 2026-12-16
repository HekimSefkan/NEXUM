using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// GERİ TUŞU HER ZAMAN PANELİ AÇAN EKRANA DÖNER (3.3).
///
/// Cihazda bulunan hata: Laboratuvarım hub kartından da açılıyor, ama geri
/// tuşu (ve vitrinin ekrandaki geri butonu) vitrine PROFİLDEN girilmiş
/// varsayıyordu; hub'dan giren oyuncu geri basınca hiç gitmediği Profil
/// paneline düşüyordu. Düzeltme tek bir panele yama değil: ana menü hangi
/// panelin nereden açıldığını tutar (<c>MainMenuManager.GoBack</c>).
///
/// Bu test hatayı tek panelde aramaz, TÜM girişleri tarar: sahnedeki her
/// butonun <c>MainMenuManager.Open*</c> bağı bir giriş noktasıdır. Her giriş
/// için "kaynaktan aç → geri tuşu → kaynak ekran" ve "kaynaktan aç → panelin
/// ekrandaki geri butonu → kaynak ekran" ölçülür. Yeni bir panel ya da yeni bir
/// giriş eklenirse listeye elle yazılmaz, tarama onu kendisi bulur.
/// </summary>
public class BackNavigationTests
{
    private const string Tag = "NEXUM_BACKNAV";

    private MethodInfo handleBackPress;
    private MonoBehaviour menu;
    private string yedek;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();
        SaveService.Data.playerName = "Test Kimyager";
        SaveService.Data.avatarIndex = 0;
        ProgressionService.MarkCelebrationShown();
        // 3.5: ikinci oturumda ana menü SAKİNKEN hatırlatma gerekçe kartı kendiliğinden açılır ve geri tuşu
        // ÖNCE onu kapatır (doğru davranış). Düzenleyicideki kalıcı kayıt oturum sayısını biriktirdiği için bu
        // testler kartın açılıp açılmamasına BAĞLI kalmamalı; önkoşul belirli yapılır. Kartın kendi ölçümü
        // ReminderTests içinde.
        SaveService.Data.reminderPromptShown = 1;

        System.Type type = System.AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => a.GetTypes())
            .FirstOrDefault(t => t.FullName == "Nexum.Core.BackButtonHandler");
        Assert.IsNotNull(type, "BackButtonHandler tipi yok");
        handleBackPress = type.GetMethod("HandleBackPress", BindingFlags.Public | BindingFlags.Static);
        type.GetMethod("ResetExitWindow", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(1f);

        menu = Object.FindObjectsOfType<MonoBehaviour>()
            .FirstOrDefault(m => m.GetType().Name == "MainMenuManager");
        Assert.IsNotNull(menu, "MainMenuManager yok");
    }

    [TearDown]
    public void TearDown()
    {
        SaveService.ImportRaw(yedek);
    }

    // ------------------------------------------------------------ yardımcılar

    private bool Back() { return (bool)handleBackPress.Invoke(null, null); }

    private GameObject Current()
    {
        return (GameObject)menu.GetType()
            .GetField("currentPanel", BindingFlags.NonPublic | BindingFlags.Instance)
            .GetValue(menu);
    }

    private IEnumerator Settle()
    {
        float t = 0f;
        yield return null;
        while (Reflect.Get<bool>(menu, "IsSwitching") && t < 3f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        yield return new WaitForSeconds(0.05f);
    }

    /// <summary>MainMenuManager'ın panel alanları (GameObject, adı "...Panel").</summary>
    private Dictionary<string, GameObject> Panels()
    {
        Dictionary<string, GameObject> map = new Dictionary<string, GameObject>();
        foreach (FieldInfo f in menu.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (f.FieldType != typeof(GameObject) || !f.Name.EndsWith("Panel")) continue;
            GameObject go = (GameObject)f.GetValue(menu);
            if (go != null) map[f.Name] = go;
        }
        return map;
    }

    private static bool IsAncestor(Transform ancestor, Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            if (p == ancestor) return true;
        }
        return false;
    }

    /// <summary>Butonun ana menü metotlarına bağlı kalıcı dinleyicileri.</summary>
    private List<string> MenuCalls(Button b)
    {
        List<string> adlar = new List<string>();
        for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
        {
            if (b.onClick.GetPersistentTarget(i) != menu) continue;
            adlar.Add(b.onClick.GetPersistentMethodName(i));
        }
        return adlar;
    }

    private struct Entry
    {
        public Button button;
        public string method;
        public GameObject source;   // butonun durduğu panel (kök dahil)
    }

    private List<Entry> FindEntries(Dictionary<string, GameObject> panels)
    {
        GameObject root = panels["mainMenuPanel"];
        List<Entry> list = new List<Entry>();

        foreach (Button b in Object.FindObjectsOfType<Button>(true))
        {
            foreach (string call in MenuCalls(b))
            {
                if (!call.StartsWith("Open")) continue;

                // En içteki panel kaynaktır (profil panelindeki buton profilden açar).
                GameObject source = root;
                int derinlik = -1;
                foreach (GameObject p in panels.Values)
                {
                    if (p == root || !IsAncestor(p.transform, b.transform)) continue;
                    int d = 0;
                    for (Transform t = p.transform; t != null; t = t.parent) d++;
                    if (d > derinlik) { derinlik = d; source = p; }
                }

                list.Add(new Entry { button = b, method = call, source = source });
            }
        }
        return list;
    }

    private IEnumerator ToRoot(GameObject root)
    {
        if (Current() != root)
        {
            Reflect.Call(menu, "BackToMainMenu");
            yield return Settle();
        }
        Assert.AreSame(root, Current(), "ana menü köküne dönülemedi");
    }

    // ------------------------------------------------------------------ testler

    /// <summary>
    /// Her giriş noktası: kaynaktan aç → GERİ TUŞU → kaynak. Ardından aynı
    /// girişle tekrar aç → panelin EKRANDAKİ geri butonu → kaynak.
    /// </summary>
    [UnityTest]
    public IEnumerator HerGirisNoktasi_GeriKaynagaDoner()
    {
        Dictionary<string, GameObject> panels = Panels();
        GameObject root = panels["mainMenuPanel"];
        List<Entry> entries = FindEntries(panels);
        Assert.Greater(entries.Count, 0, "hiç giriş noktası bulunamadı");

        // 1) Her Open* metodunun hedef paneli: kökten çağır, nerede bittiğine bak.
        Dictionary<string, GameObject> hedef = new Dictionary<string, GameObject>();
        foreach (string method in entries.Select(e => e.method).Distinct())
        {
            yield return ToRoot(root);
            Reflect.Call(menu, method);
            yield return Settle();
            hedef[method] = Current();
            Assert.AreNotSame(root, Current(), method + " hiçbir panel açmadı");
        }
        yield return ToRoot(root);

        // 2) Bir panele ulaşmanın yolu: o paneli kökten açan metot.
        Dictionary<GameObject, string> yol = new Dictionary<GameObject, string>();
        foreach (var kv in hedef)
        {
            if (!yol.ContainsKey(kv.Value)) yol[kv.Value] = kv.Key;
        }

        int olculen = 0;
        List<string> log = new List<string>();

        foreach (Entry e in entries)
        {
            GameObject beklenen = e.source;
            GameObject hedefPanel = hedef[e.method];
            string etiket = $"{e.button.name}.{e.method}: {beklenen.name} -> {hedefPanel.name}";

            // kaynağa ulaş
            yield return ToRoot(root);
            if (beklenen != root)
            {
                Assert.IsTrue(yol.ContainsKey(beklenen), $"kaynak panele giden yol yok: {beklenen.name}");
                Reflect.Call(menu, yol[beklenen]);
                yield return Settle();
                Assert.AreSame(beklenen, Current(), $"kaynak panel açılamadı: {beklenen.name}");
            }

            // --- A) GERİ TUŞU
            e.button.onClick.Invoke();
            yield return Settle();
            Assert.AreSame(hedefPanel, Current(), $"giriş hedefi açmadı: {etiket}");

            bool quit = Back();
            yield return Settle();
            Assert.IsFalse(quit, $"geri tuşu çıkış istedi: {etiket}");
            Assert.AreSame(beklenen, Current(),
                $"GERİ TUŞU KAYNAĞA DÖNMEDİ: {etiket} (şimdi: {Current().name})");

            // --- B) panelin EKRANDAKİ geri butonu
            e.button.onClick.Invoke();
            yield return Settle();
            Assert.AreSame(hedefPanel, Current(), $"giriş ikinci kez hedefi açmadı: {etiket}");

            Button[] geri = hedefPanel.GetComponentsInChildren<Button>(true)
                .Where(b => b.name.IndexOf("Back", System.StringComparison.OrdinalIgnoreCase) >= 0
                            && MenuCalls(b).Count > 0)
                .ToArray();
            Assert.Greater(geri.Length, 0, $"panelde menüye bağlı geri butonu yok: {hedefPanel.name}");

            geri[0].onClick.Invoke();
            yield return Settle();
            Assert.AreSame(beklenen, Current(),
                $"EKRANDAKİ GERİ BUTONU KAYNAĞA DÖNMEDİ: {etiket} (şimdi: {Current().name})");

            olculen++;
            log.Add(etiket);
        }

        Debug.Log($"{Tag}: {olculen} giriş noktası ölçüldü\n  " + string.Join("\n  ", log));
        Assert.GreaterOrEqual(olculen, 6, "beklenenden az giriş noktası (ana menü kartları + profil + vitrin)");
    }

    /// <summary>
    /// Takvim (3.3) hub kartından açılır: geri tuşu da ekrandaki geri butonu da
    /// hub'a döner. Genel tarama bunu kapsar; bu test taramanın takvimi
    /// GERÇEKTEN bulduğunu adıyla sabitler (tarama zayıflarsa görünür kalsın).
    /// </summary>
    [UnityTest]
    public IEnumerator Takvim_HubdanAcilinca_GeriTusuVeEkrandakiButonHubaDoner()
    {
        Dictionary<string, GameObject> panels = Panels();
        GameObject root = panels["mainMenuPanel"];
        Assert.IsTrue(panels.ContainsKey("calendarPanel"), "takvim paneli sahnede yok");
        GameObject takvim = panels["calendarPanel"];

        Assert.IsTrue(FindEntries(panels).Any(e => e.method == "OpenCalendar" && e.source == root),
            "tarama hub'daki TAKVİM girişini bulamadı");

        yield return ToRoot(root);
        Reflect.Call(menu, "OpenCalendar");
        yield return Settle();
        Assert.AreSame(takvim, Current());

        Assert.IsFalse(Back(), "geri tuşu çıkış istedi");
        yield return Settle();
        Assert.AreSame(root, Current(), "geri tuşu takvimden hub'a dönmedi");

        Reflect.Call(menu, "OpenCalendar");
        yield return Settle();
        Button geri = takvim.GetComponentsInChildren<Button>(true)
            .First(b => b.name == "BackButton");
        Assert.Greater(MenuCalls(geri).Count, 0, "takvimin geri butonu menüye bağlı değil");
        geri.onClick.Invoke();
        yield return Settle();
        Assert.AreSame(root, Current(), "ekrandaki geri butonu takvimden hub'a dönmedi");
    }

    /// <summary>
    /// Vitrin İKİ yerden açılır (hub kartı ve profil): ikisinin de dönüşü ayrı
    /// ölçülür. Genel tarama bunu zaten kapsıyor; bu test hatanın kendisini adıyla
    /// sabitler ki tarama yanlışlıkla zayıflarsa da hata görünür kalsın.
    /// </summary>
    [UnityTest]
    public IEnumerator Vitrin_HubdanAcilinca_GeriHubaDoner_ProfildenAcilinca_Profile()
    {
        Dictionary<string, GameObject> panels = Panels();
        GameObject root = panels["mainMenuPanel"];
        GameObject profil = panels["profilePanel"];

        // hub'dan
        Reflect.Call(menu, "OpenMyLab");
        yield return Settle();
        Assert.IsTrue(Reflect.Get<bool>(menu, "IsMyLabOpen"), "vitrin açılmadı");
        Assert.IsFalse(Back());
        yield return Settle();
        Assert.AreSame(root, Current(), "vitrin HUB'dan açıldı ama geri tuşu hub'a dönmedi");

        // profilden
        Reflect.Call(menu, "OpenProfile");
        yield return Settle();
        Reflect.Call(menu, "OpenMyLab");
        yield return Settle();
        Assert.IsFalse(Back());
        yield return Settle();
        Assert.AreSame(profil, Current(), "vitrin PROFİLDEN açıldı ama geri tuşu profile dönmedi");

        // profile dönüş, profilin kendi kaynağını bozmamalı (profil hâlâ hub'dan açılmış sayılır)
        Assert.IsFalse(Back());
        yield return Settle();
        Assert.AreSame(root, Current(), "profilden geri hub'a dönmedi");
    }
}
