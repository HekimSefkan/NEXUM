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
/// PROFİL PANELİ METİNLERİNİN SIĞMASI (Faz 2 / 2.3).
///
/// Dört canvas boyutu × iki dil, %85 doluluk + genişlik sığma kuralı
/// (<c>LayoutCheck.FillRatio</c> + <c>FillRatioWidth</c>, kırma kapalı).
///
/// Metinler EN KÖTÜ hâlleriyle ölçülüyor, bugünkü kayıtla değil:
///  - yedi rütbe adının hepsi,
///  - beş haneli XP ("99999 / 99999 XP") — XP'nin tavanı yok,
///  - en uzun oran ("999 / 999") — bölüm ve soru sayısı büyüyebilir,
///  - dokuz rozet adının ve dört "nasıl kazanılır" satırının hepsi,
///  - dokuz mentorun en uzun adı, hem kart satırında hem mentor bölümünde.
///
/// Sözlükte İngilizce karşılık YOK (çeviri Faz 6; en.json Türkçe tohumla
/// dolu), yani "iki dilde ölç" tek başına İngilizce'yi kapsamıyor. Faz
/// 6'da gelecek karşılıklar GENİŞLİK MUHAFIZI olarak ölçülen kümede.
///
/// Ayrıca bölümlerin ÇAKIŞMADIĞI ve panelin içinde kaldığı ölçülüyor:
/// bölüm boyları elle değil, içerikten hesaplanıyor (rozet duvarı görünür
/// rozet sayısına göre büyüyor), yani bir yanlış hesap sessizce üst üste
/// binme üretir.
/// </summary>
public class ProfileFitTests : NexumTestBase
{
    private const string Tag = "NEXUM_PROFIL_FIT";

    private static readonly Loc.Language[] Diller = { Loc.Language.Turkish, Loc.Language.English };

    /// <summary>Faz 6'da gelecek İngilizce karşılıklar — GENİŞLİK MUHAFIZI.</summary>
    private static readonly string[] IngilizceRozetAdlari =
    {
        "Encyclopedia Devourer",
        "Flawless Experiment",
        "All Reactions Discovered",
    };

    private static readonly string[] IngilizceIpuclari =
    {
        "Discover all 21 reactions in the recipe book",
        "Finish a level without a single laboratory accident",
        "Earn all three stars on any level",
    };

    private string yedek;
    private MonoBehaviour view;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.6f);

        view = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "ProfileView");
        Assert.IsNotNull(view, "ProfileView yok (ProfileBuilder koşturuldu mu?)");

        // Panel MENÜDEN açılıyor, SetActive ile değil: ızgara düzeni ve
        // ContentSizeFitter ancak gerçek açılış akışında koşuyor.
        MonoBehaviour menu = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "MainMenuManager");
        Assert.IsNotNull(menu, "MainMenuManager yok");

        Reflect.Call(menu, "OpenProfile");
        yield return new WaitForSeconds(0.9f);
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    [UnityTest]
    public IEnumerator ProfilMetinleri_EnKotuHalleriyleSigiyor()
    {
        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        Assert.IsNotNull(safeRoot, "SafeAreaRoot yok");

        TMP_Text rutbe = (TMP_Text)Reflect.Get(view, "rankText");
        TMP_Text xp = (TMP_Text)Reflect.Get(view, "xpText");
        TMP_Text kartMentor = (TMP_Text)Reflect.Get(view, "cardMentorText");
        TMP_Text mentorAd = (TMP_Text)Reflect.Get(view, "mentorNameText");
        TMP_Text ipucu = (TMP_Text)Reflect.Get(view, "badgeHintText");

        foreach (string ad in new[] { "rankText", "xpText", "cardMentorText",
                                      "mentorNameText", "badgeHintText" })
        {
            Assert.IsNotNull(Reflect.Get(view, ad), ad + " bağlı değil");
        }

        TMP_Text halka = HalkaMetni("levelRing");
        TMP_Text rozetAd = IlkRozetAdi();
        string[] mentorlar = MentorAdlari();

        List<string> asanlar = new List<string>();
        List<string> tablo = new List<string>();
        Loc.Language onceki = Loc.Current;

        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            LayoutCheck.SetCanvasSize(safeRoot, canvas);
            yield return null;

            foreach (Loc.Language dil in Diller)
            {
                Loc.SetLanguage(dil);
                yield return null;

                foreach (ProgressionTable.Rank r in ProgressionTable.Ranks)
                {
                    Olc(asanlar, tablo, canvas, dil, "Rutbe", rutbe, Loc.Get(r.nameKey));
                }

                Olc(asanlar, tablo, canvas, dil, "XP", xp,
                    Loc.Format(CodeStrings.ProfileXpProgress, 99999, 99999));
                Olc(asanlar, tablo, canvas, dil, "XP_son", xp,
                    Loc.Format(CodeStrings.RankXpTotal, 99999));

                Olc(asanlar, tablo, canvas, dil, "Halka", halka,
                    Loc.Format(CodeStrings.ProfileRatio, 999, 999));
                Olc(asanlar, tablo, canvas, dil, "Halka_bos", halka, "—");

                foreach (Badges.Badge b in Badges.All)
                {
                    Olc(asanlar, tablo, canvas, dil, "RozetAd", rozetAd, Loc.Get(b.nameKey));
                }
                foreach (string s in IngilizceRozetAdlari)
                {
                    Olc(asanlar, tablo, canvas, dil, "RozetAd_en", rozetAd, s);
                }

                foreach (string key in NasilKazanilirAnahtarlari())
                {
                    Olc(asanlar, tablo, canvas, dil, "Ipucu", ipucu, Loc.Get(key));
                }
                Olc(asanlar, tablo, canvas, dil, "Ipucu_sayac", ipucu,
                    Loc.Format(CodeStrings.ProfileBadgeCount, 99, 99));
                foreach (string s in IngilizceIpuclari)
                {
                    Olc(asanlar, tablo, canvas, dil, "Ipucu_en", ipucu, s);
                }

                foreach (string m in mentorlar)
                {
                    Olc(asanlar, tablo, canvas, dil, "MentorAd", mentorAd, m);
                    Olc(asanlar, tablo, canvas, dil, "KartMentor", kartMentor,
                        Loc.Format(CodeStrings.ProfileMentorLine, m));
                }
            }
        }

        Loc.SetLanguage(onceki);

        Debug.Log($"{Tag}: ölçülen {tablo.Count} metin, aşan {asanlar.Count}, " +
                  $"sınır %{LayoutCheck.MaxFillRatio * 100f:F0}");
        foreach (string s in tablo.OrderByDescending(Doluluk).Take(6))
        {
            Debug.Log($"{Tag}_EN_KOTU: {s}");
        }

        Assert.IsEmpty(asanlar, "sığmayan metin: " + string.Join(" | ", asanlar.Take(6)));
    }

    /// <summary>
    /// Bölümler ÇAKIŞMIYOR ve hepsi panelin içinde. Nesne listesi elle
    /// yazılmıyor: <c>Content</c>'in AKTİF çocukları geziliyor, yani
    /// bugün gizli olan bölümler (seri takvimi, Laboratuvarım) ölçüme
    /// girmiyor — çünkü düzende yer de kaplamıyorlar.
    /// </summary>
    [UnityTest]
    public IEnumerator Bolumler_CakismiyorVeIcerikteKaliyor()
    {
        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        Transform content = view.transform.Find("Scroll View/Viewport/Content");
        Assert.IsNotNull(content, "Content yok");

        List<string> sorunlar = new List<string>();

        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            LayoutCheck.SetCanvasSize(safeRoot, canvas);
            Reflect.Call(view, "Apply");
            yield return null;
            yield return null;

            List<RectTransform> rects = new List<RectTransform>();
            List<string> adlar = new List<string>();
            foreach (Transform t in content)
            {
                if (!t.gameObject.activeSelf) continue;
                rects.Add(t as RectTransform);
                adlar.Add(t.name);
            }

            Assert.GreaterOrEqual(rects.Count, 4,
                "beklenen bölümler yok (kart, istatistik, rozet, mentor)");

            Vector4 kapsayan = LayoutCheck.LocalRect(safeRoot, content as RectTransform);

            for (int i = 0; i < rects.Count; i++)
            {
                Vector4 r = LayoutCheck.LocalRect(safeRoot, rects[i]);
                float tasma = LayoutCheck.Overflow(r, kapsayan);
                if (tasma > 1f)
                {
                    sorunlar.Add($"{canvas.x:F0}x{canvas.y:F0} {adlar[i]} içerikten {tasma:F0} taşıyor");
                }

                for (int j = i + 1; j < rects.Count; j++)
                {
                    float alan = LayoutCheck.OverlapArea(r, LayoutCheck.LocalRect(safeRoot, rects[j]));
                    if (alan > 1f)
                    {
                        sorunlar.Add($"{canvas.x:F0}x{canvas.y:F0} {adlar[i]} × {adlar[j]} " +
                                     $"çakışma {alan:F0} birim²");
                    }
                }
            }

            Debug.Log($"{Tag}_RITIM: {canvas.x:F0}x{canvas.y:F0} " + string.Join("  ",
                adlar.Select((ad, k) => $"{ad} {rects[k].rect.height:F0}")));
        }

        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar.Take(6)));
    }

    /// <summary>
    /// Rozet adları ve ipuçları yuvanın İÇİNDE: ızgara hücresi 430x250 ve
    /// ad kutusu 410 — çerçeve, glif ve ad üst üste binmemeli.
    /// </summary>
    [UnityTest]
    public IEnumerator RozetYuvasi_CerceveVeAdCakismiyor()
    {
        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        Reflect.Call(view, "Apply");
        yield return null;
        yield return null;

        System.Array slots = (System.Array)Reflect.Get(view, "badgeSlots");
        List<string> sorunlar = new List<string>();

        for (int i = 0; i < slots.Length; i++)
        {
            object slot = slots.GetValue(i);
            GameObject root = (GameObject)Reflect.Get(slot, "root");
            if (!root.activeInHierarchy) continue;

            RectTransform yuva = root.transform as RectTransform;
            RectTransform cerceve = ((Image)Reflect.Get(slot, "frame")).rectTransform;
            Transform adT = root.transform.Find("NameText");
            Assert.IsNotNull(adT, "yuvada NameText yok");

            Vector4 y = LayoutCheck.LocalRect(safeRoot, yuva);
            Vector4 c = LayoutCheck.LocalRect(safeRoot, cerceve);
            Vector4 a = LayoutCheck.LocalRect(safeRoot, adT as RectTransform);

            float cakisma = LayoutCheck.OverlapArea(c, a);
            if (cakisma > 1f)
            {
                sorunlar.Add($"{Badges.All[i].key}: çerçeve × ad {cakisma:F0} birim²");
            }

            if (LayoutCheck.Overflow(c, y) > 1f) sorunlar.Add($"{Badges.All[i].key}: çerçeve taşıyor");
            if (LayoutCheck.Overflow(a, y) > 1f) sorunlar.Add($"{Badges.All[i].key}: ad taşıyor");

            Debug.Log($"{Tag}_YUVA: {Badges.All[i].key,-18} hücre {yuva.rect.width:F0}x" +
                      $"{yuva.rect.height:F0}  çerçeve {cerceve.rect.width:F0}");
        }

        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar));
    }

    // ------------------------------------------------------------ yardımcı

    private static IEnumerable<string> NasilKazanilirAnahtarlari()
    {
        yield return CodeStrings.BadgeHowFirstSynthesis;
        yield return CodeStrings.BadgeHowAllReactions;
        yield return CodeStrings.BadgeHowFlawlessLevel;
        yield return CodeStrings.BadgeHowThreeStars;
        yield return CodeStrings.BadgeHowStreak7;
        yield return CodeStrings.BadgeHowStreak30;
        yield return CodeStrings.BadgeHowStreak100;
        yield return CodeStrings.BadgeHowDailyPuzzle10;
    }

    private TMP_Text HalkaMetni(string alan)
    {
        object ring = Reflect.Get(view, alan);
        Assert.IsNotNull(ring, alan + " bağlı değil");
        TMP_Text tmp = (TMP_Text)Reflect.Get(ring, "valueText");
        Assert.IsNotNull(tmp, alan + ".valueText bağlı değil");
        return tmp;
    }

    private TMP_Text IlkRozetAdi()
    {
        System.Array slots = (System.Array)Reflect.Get(view, "badgeSlots");
        GameObject root = (GameObject)Reflect.Get(slots.GetValue(0), "root");
        Transform ad = root.transform.Find("NameText");
        Assert.IsNotNull(ad, "rozet yuvasında NameText yok");
        return ad.GetComponent<TMP_Text>();
    }

    private string[] MentorAdlari()
    {
        object kaynak = Reflect.Get(view, "mentorSource");
        Assert.IsNotNull(kaynak, "mentorSource bağlı değil");

        // MentorData tipi Assembly-CSharp'ta; test derlemesi onu referans
        // ALMIYOR (Reflect.cs bunun için var), bu yüzden ad yansımayla
        // okunuyor.
        System.Array tablo = (System.Array)Reflect.Get(kaynak, "mentors");
        Assert.IsNotNull(tablo, "mentor tablosu boş");

        List<string> adlar = new List<string>();
        for (int i = 0; i < tablo.Length; i++)
        {
            object m = tablo.GetValue(i);
            if (m == null) continue;
            string ad = Reflect.Get(m, "mentorName") as string;
            if (!string.IsNullOrEmpty(ad)) adlar.Add(ad);
        }

        Assert.IsNotEmpty(adlar, "mentor adı yok");
        return adlar.ToArray();
    }

    private static void Olc(List<string> asanlar, List<string> tablo, Vector2 canvas,
                            Loc.Language dil, string etiket, TMP_Text tmp, string metin)
    {
        if (tmp == null || string.IsNullOrWhiteSpace(metin)) return;

        float y = LayoutCheck.FillRatio(tmp, metin);
        float x = LayoutCheck.FillRatioWidth(tmp, metin);

        string satir = $"{canvas.x:F0}x{canvas.y:F0} {dil} {etiket} \"{Kisalt(metin)}\" " +
                       $"dikey %{y * 100f:F0} yatay %{x * 100f:F0}";
        tablo.Add(satir);

        if (y > LayoutCheck.MaxFillRatio || x > LayoutCheck.MaxFillRatio) asanlar.Add(satir);
    }

    private static string Kisalt(string s)
    {
        return s.Length <= 34 ? s : s.Substring(0, 31) + "...";
    }

    private static float Doluluk(string satir)
    {
        int i = satir.IndexOf("dikey %");
        if (i < 0) return 0f;
        string kalan = satir.Substring(i + 7);
        int bosluk = kalan.IndexOf(' ');
        float v;
        return float.TryParse(bosluk > 0 ? kalan.Substring(0, bosluk) : kalan, out v) ? v : 0f;
    }
}
