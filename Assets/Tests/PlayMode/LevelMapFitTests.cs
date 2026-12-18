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
/// BÖLÜM HARİTASI — METİNLERİN SIĞMASI VE YERLEŞİM (Faz 2 / 2.5).
///
/// Dört canvas boyutu × iki dil, %85 doluluk + genişlik sığma kuralı.
/// Ölçülen kutular:
///
///   · DÜĞÜMÜN HEDEF FORMÜLÜ — tek hedefli bölümde büyük, iki hedefli
///     bölümde küçük punto (auto-size YOK, punto pişirildi). En kötü hâl
///     iki hedefin yan yana yazıldığı bölüm.
///   · "SIRADAKİ" şeridi ve EN İYİ HAMLE satırı. En iyi hamlede en kötü
///     hâl üç basamaklı kullanım + iki basamaklı sınır ("999 / 43 hamle").
///   · FASIL BAŞLIKLARI (üçü de, iki dilde).
///   · KİLİT MESAJI — en uzun bölüm numarasıyla.
///   · ÖNİZLEME KARTI: başlık, dört etiket, hedef sembolleri ve
///     adetleri, TEPKİME LİSTESİ (en uzun bölüm: on satır), iki yıldız
///     koşulu, en iyi sonuç ve iki buton yazısı.
///
/// Yerleşim tarafı: satırlar birbirine GİRMEZ ve hiçbir metin kutusuna
/// KIRPILMAZ. Nesne listesi elle yazılmaz — harita gezilir.
///
/// Dokunma hedefi, çakışma ve kontrast ölçümleri projenin genel
/// kapılarından geliyor (<c>TouchTargetTests</c>, <c>ContrastTests</c>)
/// ve ikisi de panelleri kendiliğinden tarıyor; burada tekrarlanmıyor.
/// </summary>
public class LevelMapFitTests : NexumTestBase
{
    private const string Tag = "NEXUM_MAP_FIT";

    private static readonly Loc.Language[] Diller = { Loc.Language.Turkish, Loc.Language.English };

    /// <summary>En kötü hâl: üç basamaklı kullanım (bot bile 100'ü geçmiyor).</summary>
    private const int EnGenisHamle = 999;

    private string yedek;
    private Loc.Language onceki;
    private MonoBehaviour panel;
    private MonoBehaviour menu;
    private object kart;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();
        onceki = Loc.Current;
        SaveService.ImportRaw(null);
        SaveService.Data.playerName = "Test Kimyager";
        SaveService.Data.recipeBackfillDone = 1;

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        panel = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "LevelMapPanel");
        Assert.IsNotNull(panel, "LevelMapPanel yok");

        menu = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "MainMenuManager");
        Assert.IsNotNull(menu, "MainMenuManager yok");

        // En kötü hâl: her bölüm bitmiş (yıldız + en iyi hamle satırları
        // AÇIK) ve her tarif keşfedilmiş (tepkime listesi en uzun).
        Reflect.Call("DevPanel", "HaritaDurumu", 3);
        Reflect.Call("DevPanel", "TumBilesikleriKesfet");

        Reflect.Call(menu, "OpenLevelSelection");
        yield return null;
        yield return new WaitForSeconds(0.6f);

        kart = Reflect.Get(panel, "previewCard");
        Assert.IsNotNull(kart, "önizleme kartı bağlı değil");
    }

    [TearDown]
    public void GeriYukle()
    {
        Loc.SetLanguage(onceki);
        SaveService.ImportRaw(yedek);
    }

    [UnityTest]
    public IEnumerator HaritaMetinleri_DortBoyutIkiDilde_Siginiyor()
    {
        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        Assert.IsNotNull(safeRoot, "SafeAreaRoot yok");

        int bolumSayisi = Reflect.Prop<int>("LevelProgress", "Count");
        List<string> asanlar = new List<string>();
        List<string> tablo = new List<string>();

        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            LayoutCheck.SetCanvasSize(safeRoot, canvas);
            yield return null;

            foreach (Loc.Language dil in Diller)
            {
                Loc.SetLanguage(dil);
                Reflect.Call(panel, "Refresh");
                yield return null;

                string ekran = $"{canvas.x:F0}x{canvas.y:F0} [{dil}]";

                // --- düğümler
                for (int i = 0; i < bolumSayisi; i++)
                {
                    object dugum = Reflect.Call(panel, "Node", i);
                    Assert.IsNotNull(dugum, "düğüm yok: " + (i + 1));

                    TMP_Text hedef = (TMP_Text)Reflect.Get(dugum, "goalText");
                    TMP_Text enIyi = (TMP_Text)Reflect.Get(dugum, "bestText");
                    GameObject sirit = (GameObject)Reflect.Get(dugum, "nextBadge");

                    Olc(asanlar, tablo, ekran, $"Hedef/B{i + 1}", hedef, hedef.text, true);
                    Olc(asanlar, tablo, ekran, $"EnIyi/B{i + 1}", enIyi,
                        Reflect.MovesForLevel(i, EnGenisHamle, true), true);

                    TMP_Text siritMetin = sirit.GetComponent<TMP_Text>();
                    Olc(asanlar, tablo, ekran, $"Sirada/B{i + 1}", siritMetin,
                        Loc.Get(CodeStrings.MapNextBadge), true);
                }

                // --- fasıl başlıkları
                foreach (TMP_Text baslik in Fasillar())
                {
                    Olc(asanlar, tablo, ekran, "Fasil/" + baslik.name, baslik, baslik.text, true);
                }

                // --- kilit mesajı (en uzun bölüm numarası)
                TMP_Text bant = (TMP_Text)Reflect.Get(panel, "messageText");
                Olc(asanlar, tablo, ekran, "KilitMesaji", bant,
                    Loc.Format(CodeStrings.MapLockedHint, bolumSayisi - 1), false);

                // --- Sonsuz Laboratuvar (bugün gizli; açılırsa metni sığmalı)
                GameObject sonsuz = (GameObject)Reflect.Get(panel, "endlessNode");
                TMP_Text sonsuzMetin = sonsuz != null
                    ? sonsuz.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault()
                    : null;
                Olc(asanlar, tablo, ekran, "SonsuzLab", sonsuzMetin,
                    Loc.Get(CodeStrings.MapEndlessLab), false);
            }
        }

        Loc.SetLanguage(onceki);
        Debug.Log($"{Tag}: ölçülen {tablo.Count} metin, aşan {asanlar.Count}, " +
                  $"sınır %{LayoutCheck.MaxFillRatio * 100f:F0}");
        foreach (string s in tablo.OrderByDescending(Doluluk).Take(8)) Debug.Log($"{Tag}_EN_KOTU: {s}");

        Assert.IsEmpty(asanlar, "sığmayan metin: " + string.Join(" | ", asanlar.Take(6)));
    }

    [UnityTest]
    public IEnumerator OnizlemeKarti_DortBoyutIkiDilde_Siginiyor()
    {
        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        int bolumSayisi = Reflect.Prop<int>("LevelProgress", "Count");

        List<string> asanlar = new List<string>();
        List<string> tablo = new List<string>();

        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            LayoutCheck.SetCanvasSize(safeRoot, canvas);
            yield return null;

            foreach (Loc.Language dil in Diller)
            {
                Loc.SetLanguage(dil);
                yield return null;

                string ekran = $"{canvas.x:F0}x{canvas.y:F0} [{dil}]";

                for (int i = 0; i < bolumSayisi; i++)
                {
                    Reflect.Call(kart, "Open", i);
                    yield return null;

                    string b = $"B{i + 1}";

                    Olc1(asanlar, tablo, ekran, "Baslik/" + b, Metin("titleText"), true);
                    Olc1(asanlar, tablo, ekran, "Tepkimeler/" + b, Metin("reactionsText"), false);
                    Olc1(asanlar, tablo, ekran, "Tepkimeler2/" + b, Metin("reactionsText2"), false);
                    Olc1(asanlar, tablo, ekran, "Yildiz2/" + b, Metin("star2Text"), false);
                    Olc1(asanlar, tablo, ekran, "Yildiz3/" + b, Metin("star3Text"), false);
                    Olc1(asanlar, tablo, ekran, "EnIyi/" + b, Metin("bestText"), true);
                    Olc1(asanlar, tablo, ekran, "Baslat/" + b, Metin("startLabel"), true);

                    // Hedef sembolleri ve adetleri (yalnızca kullanılan yuvalar)
                    TMP_Text[] semboller = (TMP_Text[])Dizi("goalSymbolTexts");
                    TMP_Text[] adetler = (TMP_Text[])Dizi("goalAmountTexts");
                    for (int y = 0; y < semboller.Length; y++)
                    {
                        if (!semboller[y].gameObject.activeSelf) continue;
                        Olc1(asanlar, tablo, ekran, $"Hedef{y}/{b}", semboller[y], true);
                        Olc1(asanlar, tablo, ekran, $"Adet{y}/{b}", adetler[y], true);
                    }

                    // En iyi sonuç henüz yokmuş gibi de ölçülür (ayrı metin).
                    Olc(asanlar, tablo, ekran, "EnIyiYok/" + b, Metin("bestText"),
                        Loc.Get(CodeStrings.PreviewBestNone), true);
                }

                // Etiketler bölümden bağımsız; bir kez ölçmek yeter.
                foreach (string ad in new[] { "GoalsLabel", "ReactionsLabel",
                                              "StarsLabel", "BestLabel" })
                {
                    TMP_Text etiket = KartMetni(ad);
                    Olc1(asanlar, tablo, ekran, "Etiket/" + ad, etiket, true);
                }
            }
        }

        Reflect.Call(kart, "Close");
        Loc.SetLanguage(onceki);

        Debug.Log($"{Tag}_KART: ölçülen {tablo.Count} metin, aşan {asanlar.Count}");
        foreach (string s in tablo.OrderByDescending(Doluluk).Take(8))
            Debug.Log($"{Tag}_KART_EN_KOTU: {s}");

        Assert.IsEmpty(asanlar, "karta sığmayan metin: " + string.Join(" | ", asanlar.Take(6)));
    }

    /// <summary>
    /// YERLEŞİM: satırlar birbirine girmiyor ve hiçbir metin kırpılmıyor.
    /// Kaydırma içeriğinde satırları <c>VerticalLayoutGroup</c> diziyor,
    /// yani çakışma yüksekliklerin yanlış hesaplanmasından doğar —
    /// "SIRADAKİ" şeridi bir üstteki satıra girmişti (ölçüldü: şerit
    /// satır dışına 14 birim taşıyordu, satır 330'a çıkarıldı).
    /// </summary>
    [UnityTest]
    public IEnumerator HaritaSatirlari_BirbirineGirmiyor()
    {
        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        int bolumSayisi = Reflect.Prop<int>("LevelProgress", "Count");
        RectTransform icerik = (RectTransform)Reflect.Get(panel, "content");
        RectTransform pencere = (RectTransform)Reflect.Get(panel, "viewport");
        Assert.IsNotNull(icerik, "içerik bağlı değil");

        List<string> sorunlar = new List<string>();

        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            LayoutCheck.SetCanvasSize(safeRoot, canvas);
            yield return null;
            yield return null;

            foreach (Loc.Language dil in Diller)
            {
                Loc.SetLanguage(dil);
                Reflect.Call(panel, "Refresh");
                yield return null;

                string ekran = $"{canvas.x:F0}x{canvas.y:F0} [{dil}]";

                // Satırlar: içeriğin doğrudan çocukları
                List<RectTransform> satirlar = new List<RectTransform>();
                foreach (Transform t in icerik)
                {
                    if (t.gameObject.activeSelf) satirlar.Add((RectTransform)t);
                }

                foreach (string s in LayoutCheck.FindOverlaps(safeRoot, satirlar))
                {
                    sorunlar.Add(ekran + " " + s);
                }

                // Düğüm parçaları satırın DIŞINA taşmıyor (şerit ve en iyi
                // hamle satırı dahil): taşan parça komşu satıra girer.
                for (int i = 0; i < bolumSayisi; i++)
                {
                    object dugum = Reflect.Call(panel, "Node", i);
                    RectTransform kapsul = ((Component)dugum).GetComponent<RectTransform>();
                    RectTransform satir = kapsul.parent as RectTransform;

                    foreach (RectTransform parca in kapsul
                             .GetComponentsInChildren<RectTransform>(true))
                    {
                        if (parca == kapsul) continue;

                        float tasma = LayoutCheck.Overflow(
                            LayoutCheck.LocalRect(safeRoot, parca),
                            LayoutCheck.LocalRect(safeRoot, satir));
                        if (tasma > 1f)
                            sorunlar.Add($"{ekran} B{i + 1}/{parca.name} satır dışına {tasma:F0}");
                    }
                }

                Debug.Log($"{Tag}_YERLESIM: {ekran} satır {satirlar.Count} " +
                          $"içerik {icerik.rect.height:F0} pencere {pencere.rect.height:F0}");
            }
        }

        Loc.SetLanguage(onceki);
        Assert.IsEmpty(sorunlar, "yerleşim sorunu: " + string.Join(" | ", sorunlar.Take(6)));
    }

    /// <summary>
    /// Kartın parçaları kartın İÇİNDE mi? Sığma ölçümü metnin kutusuna bakar,
    /// kutunun NEREDE olduğuna bakmaz: imlecle dizilen bir satıra ÜST yerine
    /// MERKEZ anchor verilirse kutu doğru boyda kalır ama kartın dışına düşer
    /// (2.5'te Başla/Kapat butonları ve hedef sembolleri böyle kaçtı, cihaz
    /// render'ında görüldü). İki iddia: (1) çerçevenin her aktif torunu
    /// çerçevenin içinde, (2) hedef sembolü/adedi kendi yuvasının içinde.
    /// </summary>
    [UnityTest]
    public IEnumerator OnizlemeKarti_ParcalariYerinde()
    {
        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        LayoutCheck.SetCanvasSize(safeRoot, LayoutCheck.CanvasSizes[0]);
        yield return null;

        Transform kartKok = ((Component)kart).transform;
        RectTransform cerceve = (RectTransform)kartKok.Find("Frame");
        Assert.IsNotNull(cerceve, "kartta Frame yok");

        List<string> sorunlar = new List<string>();
        int bolumSayisi = Reflect.Prop<int>("LevelProgress", "Count");

        for (int i = 0; i < bolumSayisi; i++)
        {
            Reflect.Call(kart, "Open", i);
            yield return null;

            Vector4 sinir = LayoutCheck.LocalRect(safeRoot, cerceve);

            foreach (RectTransform r in cerceve.GetComponentsInChildren<RectTransform>(false))
            {
                if (r == cerceve) continue;
                float tasma = LayoutCheck.Overflow(LayoutCheck.LocalRect(safeRoot, r), sinir);
                if (tasma > 1f)
                    sorunlar.Add($"B{i + 1} {Yol(cerceve, r)} kartın dışında {tasma:F0} birim");
            }

            TMP_Text[] semboller = (TMP_Text[])Dizi("goalSymbolTexts");
            TMP_Text[] adetler = (TMP_Text[])Dizi("goalAmountTexts");

            for (int y = 0; y < semboller.Length; y++)
            {
                if (semboller[y] == null || !semboller[y].gameObject.activeInHierarchy) continue;

                RectTransform yuva = (RectTransform)semboller[y].transform.parent;
                Vector4 yuvaRect = LayoutCheck.LocalRect(safeRoot, yuva);

                foreach (TMP_Text parca in new[] { semboller[y], adetler[y] })
                {
                    if (parca == null) continue;
                    float tasma = LayoutCheck.Overflow(
                        LayoutCheck.LocalRect(safeRoot, (RectTransform)parca.transform), yuvaRect);
                    if (tasma > 1f)
                        sorunlar.Add($"B{i + 1} {parca.name} hedef yuvasının dışında {tasma:F0} birim");
                }
            }
        }

        Assert.IsEmpty(sorunlar, "kart yerleşimi: " + string.Join(" | ", sorunlar.Take(8)));
    }

    /// <summary>
    /// Harita düğümü GERÇEKTEN ÇİZİLİYOR mu? Yerleşim ölçümü rect'e bakar,
    /// pikselin çizilip çizilmediğine bakmaz: kaydırma alanının maskesi
    /// (<c>Mask</c>) alfası 0 bir grafikle kurulursa stencil'e hiçbir şey
    /// yazılmaz ve kaydırma içindeki HER ŞEY görünmez olur — rect'ler yerli
    /// yerinde, ekran bomboş (2.5'te böyleydi, cihaz render'ı gösterdi).
    ///
    /// Ölçüm kendi kendini ayarlıyor: aynı kare düğüm AÇIKken ve KAPALIyken
    /// çekilip karşılaştırılıyor. Düğümü kapatmak kareyi değiştirmiyorsa
    /// düğüm zaten çizilmiyordu.
    /// </summary>
    [UnityTest]
    public IEnumerator HaritaDugumu_EkranaCiziliyor()
    {
        GameObject canvasGo = GameObject.Find("Canvas");
        Assert.IsNotNull(canvasGo, "Canvas yok");

        Transform dugum = ((Component)panel).GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t.name == "Level1");
        Assert.IsNotNull(dugum, "haritada Level1 düğümü yok");

        PixelProbe.Session oturum = PixelProbe.Begin(canvasGo, new Vector2Int(540, 960), false);
        yield return null;
        yield return null;

        PixelProbe.Render(oturum);
        if (PixelProbe.IsBlank(oturum))
        {
            PixelProbe.End(oturum);
            Assert.Fail("BOŞ KARE — süit -nographics ile koşuyor olabilir");
            yield break;
        }

        RectInt? sinir = PixelProbe.Bounds(oturum, (RectTransform)dugum);
        Assert.IsTrue(sinir.HasValue, "düğüm karenin dışında kaldı");

        Color acik = Ortalama(oturum.frame, sinir.Value);

        dugum.gameObject.SetActive(false);
        yield return null;
        PixelProbe.Render(oturum);
        Color kapali = Ortalama(oturum.frame, sinir.Value);

        dugum.gameObject.SetActive(true);
        PixelProbe.End(oturum);
        yield return null;

        float fark = Mathf.Abs(acik.r - kapali.r) + Mathf.Abs(acik.g - kapali.g)
                     + Mathf.Abs(acik.b - kapali.b);

        Debug.Log($"{Tag}_CIZIM: düğüm açık {PixelProbe.Hex(acik)} / kapalı " +
                  $"{PixelProbe.Hex(kapali)} fark={fark:F3}");

        Assert.Greater(fark, 0.02f,
                       "düğüm ekrana ÇİZİLMİYOR: açıkken ve kapalıyken kare aynı " +
                       $"({PixelProbe.Hex(acik)})");
    }

    // ------------------------------------------------------------ yardımcı

    private static Color Ortalama(Texture2D kare, RectInt r)
    {
        float kr = 0f, kg = 0f, kb = 0f;
        int n = 0;
        int adimX = Mathf.Max(1, r.width / 16);
        int adimY = Mathf.Max(1, r.height / 16);

        for (int y = r.yMin; y < r.yMax; y += adimY)
        {
            for (int x = r.xMin; x < r.xMax; x += adimX)
            {
                Color c = kare.GetPixel(x, y);
                kr += c.r; kg += c.g; kb += c.b; n++;
            }
        }
        return n == 0 ? Color.black : new Color(kr / n, kg / n, kb / n);
    }

    private static string Yol(Transform kok, Transform t)
    {
        string yol = t.name;
        for (Transform p = t.parent; p != null && p != kok; p = p.parent) yol = p.name + "/" + yol;
        return yol;
    }

    private List<TMP_Text> Fasillar()
    {
        RectTransform icerik = (RectTransform)Reflect.Get(panel, "content");
        List<TMP_Text> sonuc = new List<TMP_Text>();

        foreach (Transform t in icerik)
        {
            if (!t.name.StartsWith("Chapter")) continue;
            TMP_Text tmp = t.GetComponent<TMP_Text>();
            if (tmp != null) sonuc.Add(tmp);
        }

        Assert.IsNotEmpty(sonuc, "haritada fasıl başlığı yok");
        return sonuc;
    }

    private TMP_Text Metin(string alan)
    {
        return (TMP_Text)Reflect.Get(kart, alan);
    }

    private object Dizi(string alan)
    {
        return Reflect.Get(kart, alan);
    }

    private TMP_Text KartMetni(string ad)
    {
        Transform t = ((Component)kart).transform
            .GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(x => x.name == ad);
        Assert.IsNotNull(t, "kartta yok: " + ad);
        return t.GetComponent<TMP_Text>();
    }

    /// <summary>Kutuyu O ANKİ metniyle ölçer (kart gerçek veriyle dolu).</summary>
    private static void Olc1(List<string> asanlar, List<string> tablo, string ekran,
                             string etiket, TMP_Text tmp, bool tekSatir)
    {
        if (tmp == null || !tmp.gameObject.activeSelf) return;
        Olc(asanlar, tablo, ekran, etiket, tmp, tmp.text, tekSatir);
    }

    private static void Olc(List<string> asanlar, List<string> tablo, string ekran,
                            string etiket, TMP_Text tmp, string metin, bool tekSatir)
    {
        if (tmp == null || string.IsNullOrWhiteSpace(metin)) return;

        float y = LayoutCheck.FillRatio(tmp, metin);
        float x = LayoutCheck.FillRatioWidth(tmp, metin);
        int satir = LayoutCheck.LineCount(tmp, metin);

        tablo.Add($"{ekran} {etiket,-20} \"{Kisalt(metin)}\" " +
                  $"kutu {tmp.rectTransform.rect.width:F0}x{tmp.rectTransform.rect.height:F0} " +
                  $"y%{y * 100f:F0} x%{x * 100f:F0} satır {satir}");

        if (y > LayoutCheck.MaxFillRatio)
            asanlar.Add($"{ekran} {etiket} yükseklik %{y * 100f:F0}");
        if (tekSatir && x > LayoutCheck.MaxFillRatio)
            asanlar.Add($"{ekran} {etiket} genişlik %{x * 100f:F0}");
        if (tekSatir && satir > 1)
            asanlar.Add($"{ekran} {etiket} {satir} satıra kırıldı");

        string detay;
        if (LayoutCheck.IsClipped(tmp, out detay))
            asanlar.Add($"{ekran} {etiket} kırpılıyor ({detay})");
    }

    private static float Doluluk(string satir)
    {
        int i = satir.IndexOf("y%");
        float v;
        return i >= 0 && float.TryParse(new string(satir.Substring(i + 2)
            .TakeWhile(char.IsDigit).ToArray()), out v) ? v : 0f;
    }

    private static string Kisalt(string s)
    {
        s = s.Replace("\n", " / ");
        return s.Length <= 42 ? s : s.Substring(0, 40) + "…";
    }
}
