using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// BÖLÜM HARİTASI — SAHNEDEKİ DAVRANIŞ (Faz 2 / 2.5).
///
/// Ölçülen altı şart:
///
///  1. <b>DÜĞÜMÜN ÜÇ HÂLİ KAYITTAN GELİR.</b> Tamamlanan yıldızını ve en
///     iyi hamlesini gösterir; açık-ama-oynanmamış olan "SIRADAKİ" diye
///     vurgulanır; kilitli siluet + hedef formülü kalır.
///  2. <b>DÜĞÜME DOKUNMAK DOĞRU BÖLÜMÜN KARTINI AÇAR.</b> Kalıcı
///     çağrının int argümanı yalnızca burada ölçülebiliyor (kurucu onu
///     karşılaştırmıyor, çünkü yeniden yazmak sapma taramasını
///     kırmızıya çevirirdi).
///  3. <b>KİLİTLİ DÜĞÜM ÖNİZLEME AÇMAZ</b>, hangi bölümün tamamlanması
///     gerektiğini söyler.
///  4. <b>HARİTA AÇILINCA SIRADAKİ BÖLÜME KAYAR</b> ve o bölüm
///     pencerenin içindedir. Hedef <c>MenuHub</c> ile AYNI kaynaktan
///     (<c>Sirada</c>).
///  5. <b>ÖNİZLEME KEŞFİ BOZMAZ:</b> keşfedilmemiş tepkime "? + ? → ?"
///     olarak görünür, ürünün formülü sızmaz.
///  6. <b>BİTİREN OYUNCUDA KAHRAMAN KART</b> yıldızı eksik bölüme
///     yönlendirir; her bölüm ★★★ ise haritayı açar.
///
/// Durumlar geliştirici panelinin hazır durumlarıyla kuruluyor
/// (<c>DevPanel.HaritaDurumu</c>) — cihaz render'ları da aynı kapıyı
/// kullanıyor, yani testin kurduğu durum elle bakılabilen durumla aynı.
/// </summary>
public class LevelMapTests : NexumTestBase
{
    private const string Tag = "NEXUM_MAP_TEST";

    private string yedek;
    private MonoBehaviour panel;
    private MonoBehaviour hub;
    private MonoBehaviour menu;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
        SaveService.Data.playerName = "Test Kimyager";
        SaveService.Data.recipeBackfillDone = 1;

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        panel = Bul("LevelMapPanel");
        Assert.IsNotNull(panel, "LevelMapPanel yok (LevelMapBuilder koşturuldu mu?)");

        hub = Bul("MenuHub");
        Assert.IsNotNull(hub, "MenuHub yok");

        menu = Bul("MainMenuManager");
        Assert.IsNotNull(menu, "MainMenuManager yok");
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    // ------------------------------------------- 0. düğüm metni tek yazıcı

    /// <summary>
    /// DÜĞÜMÜN HEDEF SATIRINI TEK ŞEY YAZAR: <c>LevelNodeView.Apply</c>.
    ///
    /// Bu test gerçek bir hatayı yakaladı: yedi düğümün hedef metninde
    /// eski bir otomatik çeviri bağı (<c>LocalizedText</c>,
    /// "mainmenu.levelN.text_tmp") duruyordu ve sözlükteki elle yazılmış
    /// eski metni Apply'ın üstüne yazıyordu — 4. bölümde oyuncu
    /// "F₂CO₃ / NH₃" görüyordu, doğrusu "Fe₂O₃ · NH₃". İki yazıcıdan
    /// hangisinin kazandığı çağrı sırasına kalıyordu, yani bazı
    /// düğümlerde doğru bazılarında yanlış görünüyordu.
    ///
    /// Ölçüm İKİ YÖNLÜ: (1) koddan sürülen metinlerde çeviri bileşeni
    /// YOK, (2) ekrandaki metin katalogdan türetilen satırın TA KENDİSİ.
    /// Birincisi olmadan ikinci ölçüm sözlük değerine denk gelen
    /// bölümlerde sessizce geçerdi.
    /// </summary>
    [UnityTest]
    public IEnumerator DugumMetni_TekYazicidan_Geliyor()
    {
        Reflect.Call("DevPanel", "HaritaDurumu", 1);
        yield return Ac();

        string ayirici = Loc.Get(CodeStrings.MapGoalSeparator);
        List<string> sorunlar = new List<string>();

        for (int i = 0; i < BolumSayisi; i++)
        {
            object dugum = Reflect.Call(panel, "Node", i);
            TMP_Text hedef = (TMP_Text)Reflect.Get(dugum, "goalText");
            TMP_Text enIyi = (TMP_Text)Reflect.Get(dugum, "bestText");

            foreach (TMP_Text metin in new[] { hedef, enIyi })
            {
                Component ceviri = metin.GetComponents<Component>()
                    .FirstOrDefault(c => c != null && c.GetType().Name == "LocalizedText");
                if (ceviri != null)
                    sorunlar.Add($"B{i + 1} {metin.name}: ikinci yazıcı (LocalizedText)");
            }

            // Beklenen satır: katalogdan türetilir, teste sabit yazılmaz.
            List<string> semboller = new List<string>();
            foreach (object g in (IEnumerable)Reflect.Call("LevelPlan", "Goals", i))
            {
                semboller.Add((string)Reflect.Get(g, "symbol"));
            }
            string beklenen = string.Join(ayirici, semboller);

            Debug.Log($"{Tag}_METIN: B{i + 1} ekranda=\"{hedef.text}\" beklenen=\"{beklenen}\"");

            if (hedef.text != beklenen)
                sorunlar.Add($"B{i + 1} hedef metni \"{hedef.text}\" != \"{beklenen}\"");
        }

        Assert.IsEmpty(sorunlar, "düğüm metni: " + string.Join(" | ", sorunlar));
    }

    // ------------------------------------------------------ 1. düğüm hâlleri

    [UnityTest]
    public IEnumerator DugumHalleri_KayittanGeliyor()
    {
        Reflect.Call("DevPanel", "HaritaDurumu", 1);                 // ilk üç bölüm bitmiş
        yield return Ac();

        int bolumSayisi = BolumSayisi;
        int sirada = Sirada;
        List<string> sorunlar = new List<string>();

        Assert.AreEqual(bolumSayisi, Reflect.Get<int>(panel, "NodeCount"),
            "haritadaki düğüm sayısı bölüm sayısıyla aynı değil");

        for (int i = 0; i < bolumSayisi; i++)
        {
            object dugum = Reflect.Call(panel, "Node", i);
            Assert.IsNotNull(dugum, "düğüm yok: bölüm " + (i + 1));

            string hal = Hal(i);
            Image dolgu = (Image)Reflect.Get(dugum, "fill");
            GameObject sirit = (GameObject)Reflect.Get(dugum, "nextBadge");
            GameObject kilit = (GameObject)Reflect.Get(dugum, "lockIcon");
            TMP_Text enIyi = (TMP_Text)Reflect.Get(dugum, "bestText");
            TMP_Text hedef = (TMP_Text)Reflect.Get(dugum, "goalText");

            string beklenenSprite = hal == Tamamlandi ? "doneSprite"
                                  : hal == Kilitli ? "lockedSprite"
                                  : "openSprite";
            Sprite beklenen = (Sprite)Reflect.Get(dugum, beklenenSprite);

            Debug.Log($"{Tag}_DUGUM: B{i + 1} {hal} sprite={dolgu.sprite?.name} " +
                      $"sırada={sirit.activeSelf} kilit={kilit.activeSelf} " +
                      $"enİyi=\"{enIyi.text}\" hedef=\"{hedef.text}\"");

            if (dolgu.sprite != beklenen)
                sorunlar.Add($"B{i + 1} {hal} ama sprite {dolgu.sprite?.name}");

            // Kilitli düğüm KARANLIK DEĞİL: hedef formülü yazılı kalıyor
            // (hangi bileşiğe gittiğini görmek oyuncunun hakkı).
            if (string.IsNullOrWhiteSpace(hedef.text))
                sorunlar.Add($"B{i + 1} hedef formülü boş");

            if (kilit.activeSelf != (hal == Kilitli))
                sorunlar.Add($"B{i + 1} kilit simgesi {kilit.activeSelf}, hâl {hal}");

            if (sirit.activeSelf != (i == sirada))
                sorunlar.Add($"B{i + 1} SIRADAKİ şeridi {sirit.activeSelf}, sıradaki {sirada + 1}");

            bool enIyiOlmali = hal == Tamamlandi && StarService.BestMoves(i) > 0;
            if (enIyi.gameObject.activeSelf != enIyiOlmali)
                sorunlar.Add($"B{i + 1} en iyi hamle satırı {enIyi.gameObject.activeSelf}");

            if (enIyiOlmali)
            {
                string beklenenMetin = Reflect.MovesForLevel(i, StarService.BestMoves(i), true);
                if (enIyi.text != beklenenMetin)
                    sorunlar.Add($"B{i + 1} en iyi hamle \"{enIyi.text}\" != \"{beklenenMetin}\"");
            }
        }

        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar.Take(6)));
    }

    // ------------------------------------------- 2+3. dokunma ve kilit

    [UnityTest]
    public IEnumerator DugumeDokunmak_DogruBolumunKartiniAciyor()
    {
        Reflect.Call("DevPanel", "HaritaDurumu", 1);
        yield return Ac();

        object kart = Reflect.Get(panel, "previewCard");
        Assert.IsNotNull(kart, "önizleme kartı bağlı değil");

        for (int i = 0; i < BolumSayisi; i++)
        {
            object dugum = Reflect.Call(panel, "Node", i);
            Button buton = (Button)Reflect.Get(dugum, "button");
            Assert.IsNotNull(buton, "düğümün butonu yok: " + (i + 1));

            Reflect.Call(panel, "ClosePreview");
            yield return null;

            // Sahnedeki KALICI çağrı tetikleniyor: argüman yanlışsa
            // başka bölümün kartı açılır.
            buton.onClick.Invoke();
            yield return null;

            bool kilitli = Hal(i) == Kilitli;
            bool acik = Reflect.Get<bool>(kart, "IsOpen");
            string bant = Reflect.Get<string>(panel, "MessageOnScreen");

            Debug.Log($"{Tag}_DOKUN: B{i + 1} kilitli={kilitli} kartAçık={acik} " +
                      $"kartBölüm={Reflect.Get<int>(kart, "LevelIndex") + 1} bant=\"{bant}\"");

            if (kilitli)
            {
                Assert.IsFalse(acik, $"B{i + 1} kilitli ama önizleme açıldı");
                Assert.AreEqual(Loc.Format(CodeStrings.MapLockedHint, i), bant,
                    $"B{i + 1} kilit mesajı yanlış");
                continue;
            }

            Assert.IsTrue(acik, $"B{i + 1} açık ama önizleme açılmadı");
            Assert.AreEqual(i, Reflect.Get<int>(kart, "LevelIndex"),
                $"B{i + 1} düğümü başka bölümün kartını açtı");
            Assert.IsNull(bant, $"B{i + 1} açık ama kilit mesajı görünüyor");
        }
    }

    // ------------------------------------------------------ 4. kayma hedefi

    [UnityTest]
    public IEnumerator HaritaAcilinca_SiradakiBolumeKayiyor()
    {
        // Kaydırma gereken en kötü hâl: sıradaki bölüm EN ALTTA.
        Reflect.Call("DevPanel", "HaritaDurumu", 1);
        yield return Ac();

        int sirada = Sirada;
        int hedef = Reflect.Get<int>(panel, "LastScrollTarget");
        float konum = Reflect.Get<float>(panel, "ScrollY");

        Debug.Log($"{Tag}_KAYMA: sıradaki={sirada + 1} hedef={hedef + 1} y={konum:F0} " +
                  $"hub={Reflect.Get<int>(hub, "NextLevelIndex") + 1}");

        Assert.AreEqual(sirada, hedef, "kayma hedefi sıradaki bölüm değil");
        Assert.IsTrue(Reflect.Call<bool>(panel, "IsLevelInView", sirada),
            "sıradaki bölüm pencerede görünmüyor");

        // TEK KAYNAK: kahraman kart ile harita aynı bölümü söylüyor.
        Assert.AreEqual(Reflect.Get<int>(hub, "NextLevelIndex"), sirada,
            "kahraman kart ile harita farklı bölüm söylüyor");

        // Yeni oyuncuda ilk bölüm görünür (kayma en üstte kalır).
        Reflect.Call("DevPanel", "HaritaDurumu", 0);
        yield return Ac();

        Debug.Log($"{Tag}_KAYMA_YENI: hedef={Reflect.Get<int>(panel, "LastScrollTarget") + 1} " +
                  $"y={Reflect.Get<float>(panel, "ScrollY"):F0}");

        Assert.AreEqual(0, Reflect.Get<int>(panel, "LastScrollTarget"));
        Assert.IsTrue(Reflect.Call<bool>(panel, "IsLevelInView", 0));
    }

    // ------------------------------------------------- 5. keşif bozulmuyor

    [UnityTest]
    public IEnumerator OnizlemeKarti_KesfedilmemisTarifiAcikEtmiyor()
    {
        Reflect.Call("DevPanel", "HaritaDurumu", 1);                 // keşif kaydı BOŞ
        yield return Ac();

        object kart = Reflect.Get(panel, "previewCard");
        string kilitliSembol = Loc.Get(CodeStrings.RecipeBookLockedSymbol);
        List<string> sizan = new List<string>();

        for (int i = 0; i < BolumSayisi; i++)
        {
            if (Hal(i) == Kilitli) continue;

            Reflect.Call(kart, "Open", i);
            yield return null;

            // İKİ SÜTUN birlikte okunuyor: tek sütuna bakmak listenin
            // yarısını ölçmek olurdu (sızma öbür sütunda kalabilir).
            string metin = Reflect.Get<string>(kart, "ReactionsOnScreen");

            Debug.Log($"{Tag}_ONIZLEME: B{i + 1}\n{metin}");

            Assert.IsTrue(metin.Contains(kilitliSembol),
                $"B{i + 1}: keşfedilmemiş tarif kilitli gösterilmiyor");

            // Ürünün formülü sızmamalı: keşfedilmemiş her adımın ürün
            // sembolü metinde GÖRÜNMEMELİ.
            foreach (object adim in (IEnumerable)Reflect.Call("LevelPlan", "Steps", i))
            {
                if ((bool)Reflect.Get(adim, "discovered")) continue;

                string urun = (string)Reflect.Get(adim, "productSymbol");
                if (!string.IsNullOrEmpty(urun) && metin.Contains(urun))
                    sizan.Add($"B{i + 1}: {urun}");
            }
        }

        Reflect.Call(kart, "Close");
        Assert.IsEmpty(sizan, "keşfedilmemiş ürünün formülü sızıyor: " +
                              string.Join(", ", sizan.Take(6)));
    }

    /// <summary>
    /// Keşfedilen tarif TAM gösterilir — kart yalnızca saklamakla
    /// kalmıyor, bilineni de yazıyor (yoksa 5. şart boş bir metinle de
    /// geçerdi).
    /// </summary>
    [UnityTest]
    public IEnumerator OnizlemeKarti_KesfedilenTarifiTamYaziyor()
    {
        Reflect.Call("DevPanel", "HaritaDurumu", 1);
        Reflect.Call("DevPanel", "TumBilesikleriKesfet");
        yield return Ac();

        object kart = Reflect.Get(panel, "previewCard");
        Reflect.Call(kart, "Open", 0);
        yield return null;

        string metin = Reflect.Get<string>(kart, "ReactionsOnScreen");
        Debug.Log($"{Tag}_KESFEDILDI: B1\n{metin}");

        Assert.IsFalse(metin.Contains(Loc.Get(CodeStrings.RecipeBookLockedSymbol)),
            "her tarif keşfedildi ama kart hâlâ kilitli gösteriyor");

        foreach (object adim in (IEnumerable)Reflect.Call("LevelPlan", "Steps", 0))
        {
            string urun = (string)Reflect.Get(adim, "productSymbol");
            Assert.IsTrue(metin.Contains(urun), "keşfedilen ürün yazılmıyor: " + urun);
        }

        Reflect.Call(kart, "Close");
    }

    // --------------------------------------------------- 6. kahraman kart

    [UnityTest]
    public IEnumerator BitirenOyuncu_KahramanKartYildizaYonlendiriyor()
    {
        Reflect.Call("DevPanel", "HaritaDurumu", 2);                 // hepsi bitti, yıldız eksik
        yield return Yenile();

        TMP_Text durum = (TMP_Text)Reflect.Get(hub, "heroStatusText");
        object etiket = Reflect.Get(hub, "heroLabel");
        int azYildizli = Reflect.Prop<int>("LevelProgress", "FewestStarsLevel");

        Debug.Log($"{Tag}_KAHRAMAN: \"{durum.text}\" en az yıldızlı={azYildizli + 1} " +
                  $"hepsiBitti={Bitti} " +
                  $"hepsi★★★={UcYildiz}");

        Assert.IsTrue(Bitti, "hazır durum bütün bölümleri bitirmedi");
        Assert.IsFalse(UcYildiz, "hazır durum yıldızları da tamamlamış");
        Assert.AreEqual(Loc.Format(CodeStrings.HubHeroStatusStars, azYildizli + 1), durum.text,
            "kahraman kart yıldızı eksik bölüme yönlendirmiyor");
        Assert.AreEqual(CodeStrings.HubHero, (string)Reflect.Get(etiket, "key"),
            "etiket hâlâ bölüm başlatmayı söylemeli");

        // Oynanacak bölüm kaldığı sürece kart haritayı DEĞİL bölümü açar.
        Assert.AreEqual(azYildizli, Sirada,
            "kart en az yıldızlı bölümü başlatmıyor");
    }

    [UnityTest]
    public IEnumerator UcYildizliOyuncu_KahramanKartHaritayiAciyor()
    {
        Reflect.Call("DevPanel", "HaritaDurumu", 3);                 // hepsi ★★★
        yield return Yenile();

        TMP_Text durum = (TMP_Text)Reflect.Get(hub, "heroStatusText");
        object etiket = Reflect.Get(hub, "heroLabel");

        Debug.Log($"{Tag}_UC_YILDIZ: \"{durum.text}\" etiket={Reflect.Get(etiket, "key")}");

        Assert.IsTrue(UcYildiz, "hazır durum ★★★ vermedi");
        Assert.AreEqual(Loc.Get(CodeStrings.HubHeroAllStars), durum.text);
        Assert.AreEqual(CodeStrings.HubHeroMap, (string)Reflect.Get(etiket, "key"),
            "etiket haritayı açtığını söylemiyor");

        // Dokunmak haritayı açar, SAHNE YÜKLEMEZ.
        string sahne = SceneManager.GetActiveScene().name;
        Reflect.Call(hub, "HeroTap");
        yield return null;
        yield return new WaitForSeconds(0.6f);

        Assert.AreEqual(sahne, SceneManager.GetActiveScene().name,
            "kahraman kart sahne yükledi (panel açmalıydı)");
        Assert.IsTrue(panel.gameObject.activeInHierarchy, "bölüm haritası açılmadı");
    }

    // ------------------------------------------- Faz 5 girişi gizli duruyor

    [UnityTest]
    public IEnumerator SonsuzLaboratuvar_BayrakKapaliykenGorunmez()
    {
        yield return Ac();

        GameObject sonsuz = (GameObject)Reflect.Get(panel, "endlessNode");
        Assert.IsNotNull(sonsuz, "Sonsuz Laboratuvar düğümü kurulmamış");

        Debug.Log($"{Tag}_SONSUZ: bayrak={SonsuzBayrak} açık={sonsuz.activeSelf}");

        Assert.AreEqual(SonsuzBayrak, sonsuz.activeSelf,
            "gizli giriş görünüyor (ya da bayrak açıkken gizli)");
        Assert.IsNull(sonsuz.GetComponentInChildren<Button>(true),
            "kurulmamış mod için buton bağlanmış (hiçbir şey yapmayan buton)");
    }

    // ------------------------------------------------------------ yardımcı

    // Oyun tipleri Assembly-CSharp'ta, testler kendi asmdef'inde: erişim
    // yansımayla (CLAUDE.md "Test derlemesi ve yansıma"). Düğüm hâli ENUM
    // ADIYLA karşılaştırılıyor, sayıyla değil — enum'a yeni bir hâl
    // eklenip sıra değişirse test yanlış hâli ölçmesin.
    private const string Kilitli = "Locked";
    private const string Tamamlandi = "Completed";

    private static int BolumSayisi { get { return Reflect.Prop<int>("LevelProgress", "Count"); } }

    private static int Sirada
    {
        get { return Reflect.Prop<int>("LevelProgress", "NextLevelIndex"); }
    }

    private static bool Bitti { get { return Reflect.Prop<bool>("LevelProgress", "AllCompleted"); } }

    private static bool UcYildiz
    {
        get { return Reflect.Prop<bool>("LevelProgress", "AllThreeStars"); }
    }

    private static bool SonsuzBayrak
    {
        get { return Reflect.Prop<bool>("HubFeatures", "EndlessLab"); }
    }

    private static string Hal(int bolum)
    {
        return Reflect.Call("LevelProgress", "StateOf", bolum).ToString();
    }

    private static MonoBehaviour Bul(string tip)
    {
        return Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == tip);
    }

    /// <summary>
    /// Panel geçişi bitene kadar bekler. SABİT SÜRE YETMİYOR: geçiş
    /// 0,3 + 0,3 saniye ve <c>MainMenuManager.SwitchPanel</c> geçiş
    /// sürerken yeni geçişi SESSİZCE yok sayıyor — 0,5 saniyelik
    /// beklemeyle "paneli aç" çağrısı düşüyordu ve ölçüm bir önceki
    /// durumun kayma hedefini okuyordu.
    /// </summary>
    private IEnumerator GecisBitsin()
    {
        yield return null;
        for (int i = 0; i < 300 && Reflect.Get<bool>(menu, "IsSwitching"); i++)
        {
            yield return null;
        }
        Assert.IsFalse(Reflect.Get<bool>(menu, "IsSwitching"), "panel geçişi bitmedi");
    }

    /// <summary>
    /// Haritayı açar (panel geçişi beklenir) ve kaymayı bitirir.
    ///
    /// ÖNCE KAPATIR: panel zaten açıksa <c>SetActive(true)</c> hiçbir şey
    /// yapmaz, <c>OnEnable</c> koşmaz ve kayma bir önceki durumun
    /// hedefinde kalır (aynı testte iki kayıt denerken bu ölçüldü:
    /// beklenen 1. bölüm, gelen 4. bölüm).
    /// </summary>
    private IEnumerator Ac()
    {
        Reflect.Call(menu, "BackToMainMenu");
        yield return GecisBitsin();

        Reflect.Call(menu, "OpenLevelSelection");
        yield return GecisBitsin();

        // Kayma iki kare sonra yazılıyor (ContentSizeFitter).
        yield return null;
        yield return null;
    }

    /// <summary>Hub'ı güncel kayıtla yeniden çizer (harita açılmadan).</summary>
    private IEnumerator Yenile()
    {
        Reflect.Call(hub, "Apply");
        yield return null;
    }
}
