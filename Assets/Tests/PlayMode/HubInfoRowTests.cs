using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// HUB BİLGİ SATIRI — KART GENİŞLİĞİ MERDİVENİ (2.4 / 5).
///
/// 2.4'te hub'ın bilgi satırına üçüncü bir giriş geldi (Laboratuvarım).
/// İki düzen vardı:
///
///   A) ÜÇ EŞİT KART tek satırda -> kart (1000 - 2x24) / 3 = 317 birim
///   B) Üstte bugünkü iki kart (Ansiklopedi 488 · Tarif Defteri 488),
///      ALTTA tam genişlik Laboratuvarım (1000)
///
/// Etiket kutusu kart kenarından çerçeve KENARLIĞI + tasarım payı kadar
/// içeride durur; kenarlık canlı sprite'tan okunur.
///
/// Hangisinin uygulanacağı tahminle değil ÖLÇÜMLE seçildi: metin kutusunun
/// %85'ini geçemez (CLAUDE.md, kırma KAPALI ölçülür). Bu test merdiveni iki
/// dilde ölçer, tabloyu loglar ve KARARI korur:
///
///   - A düzeninde EN AZ BİR etiket sınırı aşmak zorunda — yoksa daha sade
///     olan A tercih edilmeliydi ve bu test "neden B" sorusunu artık
///     cevaplamıyor demektir,
///   - B düzeninin kullandığı genişliklerde HİÇBİR etiket sınırı aşmaz.
///
/// Uygulanan düzenin SAHNEDEKİ hâli ayrıca <c>MenuHubFitTests</c> ile dört
/// canvas boyutunda, iki dilde ve iki bayrak hâlinde ölçülüyor; burası
/// yalnızca SEÇİMİN gerekçesi.
///
/// Ölçüm en dar canvas'ta (1080) yapılır: hub kökü 1080 - 2x40 = 1000 birim
/// ve 1440 genişlikte kartlar yalnızca GENİŞLER.
/// </summary>
public class HubInfoRowTests : NexumTestBase
{
    private const string Tag = "NEXUM_HUB_INFO";

    /// <summary>Hub kökünün dolgu içi genişliği (1080 canvas, SidePad 40).</summary>
    private const float SatirGenisligi = 1000f;

    /// <summary>Satır içi kart aralığı (MenuHubBuilder.Yatay(info, 24)).</summary>
    private const float KartAraligi = 24f;

    /// <summary>
    /// Çerçevenin iç kenarı ile içeriğin arasındaki tasarım payı
    /// (<c>UITokens.PanelPadding</c>). Kenarlığın KENDİSİ buna EKLENİR ve
    /// teste sabit yazılmaz: canlı <c>Image.sprite.border</c>'dan okunur
    /// (CLAUDE.md — sprite ölçüsü teste sabit yazılmaz).
    /// </summary>
    private const float PanelPay = 24f;

    /// <summary>Kart kenarından etiket kutusuna toplam pay (kenarlık + tasarım payı).</summary>
    private float IcPay;

    private static readonly Loc.Language[] Diller = { Loc.Language.Turkish, Loc.Language.English };

    /// <summary>Bilgi satırındaki üç girişin başlığı.</summary>
    private static readonly string[] Basliklar =
    {
        CodeStrings.HubEncyclopedia,
        CodeStrings.HubRecipeBook,
        CodeStrings.HubMyLab,
    };

    private MonoBehaviour hub;
    private TMP_Text sonda;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.5f);

        hub = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "MenuHub");
        Assert.IsNotNull(hub, "MenuHub yok");

        // ÖLÇÜ ALETİNİN PUNTOSU SAHNEDEN GELİR: testin içine yazılmış bir
        // punto, kurucu değerini değiştirdiği gün ölçümü sessizce yanlış
        // yapardı. Örnek: bilgi satırının bugünkü etiketi.
        TMP_Text ornek = hub.GetComponentsInChildren<TMP_Text>(true)
            .FirstOrDefault(t => t != null && Yol(t.transform) ==
                                 "InfoRow/EncyclopediaButton/Label");
        Assert.IsNotNull(ornek, "InfoRow/EncyclopediaButton/Label yok " +
                                "(MenuHubBuilder koşturuldu mu?)");

        // Sahnedeki etiket STRETCH kurulu (kutusu kartla birlikte değişir),
        // bu yüzden ölçüm onun üzerinde yapılmaz: aynı fontla kendi sondamız
        // kurulur ve genişliği serbestçe değiştirilir. Sonda HUB'IN ALTINA
        // KONMAZ — hub kökü bir VerticalLayoutGroup ve sonda orada satır
        // sayılıp yerleşimi bozardı; yüksekliği ölçen testler de yanılırdı.
        GameObject obje = new GameObject("HubInfoRowProbe");
        sonda = obje.AddComponent<TextMeshProUGUI>();      // RectTransform'u kendisi kurar

        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        Assert.IsNotNull(safeRoot, "SafeAreaRoot yok");
        sonda.rectTransform.SetParent(safeRoot, false);

        sonda.font = ornek.font;
        sonda.fontSize = ornek.fontSize;
        sonda.fontStyle = ornek.fontStyle;
        sonda.characterSpacing = ornek.characterSpacing;
        sonda.wordSpacing = ornek.wordSpacing;
        sonda.enableAutoSizing = false;
        sonda.alignment = TextAlignmentOptions.Center;

        // İÇ PAY: çerçeve kenarlığı canlı sprite'tan + tasarım payı.
        UnityEngine.UI.Image cerceve = ornek.transform.parent != null
            ? ornek.transform.parent.GetComponent<UnityEngine.UI.Image>() : null;
        Assert.IsNotNull(cerceve, "kart çerçevesi (Image) yok");
        Assert.IsNotNull(cerceve.sprite, "kart çerçevesinin sprite'ı yok");

        Vector4 kenar = cerceve.sprite.border;
        float kenarlik = Mathf.Max(Mathf.Max(kenar.x, kenar.y), Mathf.Max(kenar.z, kenar.w));
        IcPay = kenarlik + PanelPay;

        RectTransform rt = sonda.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(269f, ornek.rectTransform.rect.height);

        Debug.Log($"{Tag}: ölçü aleti punto {sonda.fontSize:F0} " +
                  $"font \"{(sonda.font != null ? sonda.font.name : "yok")}\" " +
                  $"kutu yüksekliği {rt.rect.height:F0} · " +
                  $"iç pay {IcPay:F0} (kenarlık {kenarlik:F0} + pay {PanelPay:F0})");
        yield return null;
    }

    [TearDown]
    public void GeriYukle()
    {
        if (sonda != null) Object.Destroy(sonda.gameObject);
        Reflect.Call("HubFeatures", "Varsayilana");
    }

    [UnityTest]
    public IEnumerator BilgiSatiri_KartGenisligiMerdiveni()
    {
        Loc.Language onceki = Loc.Current;

        float aKart = (SatirGenisligi - 2f * KartAraligi) / 3f;   // 317.33
        float bKart = (SatirGenisligi - KartAraligi) / 2f;        // 488
        float bTam = SatirGenisligi;                              // 1000

        List<string> tablo = new List<string>();
        List<string> aAsanlar = new List<string>();
        List<string> bAsanlar = new List<string>();

        foreach (Loc.Language dil in Diller)
        {
            Loc.SetLanguage(dil);
            yield return null;

            foreach (string anahtar in Basliklar)
            {
                string metin = Loc.Get(anahtar);

                // A: üç eşit kart
                float a = Oran(aKart, metin);
                tablo.Add($"[{dil}] A kart {aKart:F0} · {anahtar,-18} " +
                          $"\"{metin}\" -> %{a * 100f:F0}");
                if (a > LayoutCheck.MaxFillRatio)
                    aAsanlar.Add($"[{dil}] {anahtar} %{a * 100f:F0}");

                // B: laboratuvarım tam genişlik, ötekiler bugünkü yerinde
                float kart = anahtar == CodeStrings.HubMyLab ? bTam : bKart;
                float b = Oran(kart, metin);
                tablo.Add($"[{dil}] B kart {kart:F0} · {anahtar,-18} " +
                          $"\"{metin}\" -> %{b * 100f:F0}");
                if (b > LayoutCheck.MaxFillRatio)
                    bAsanlar.Add($"[{dil}] {anahtar} %{b * 100f:F0}");
            }
        }

        Loc.SetLanguage(onceki);

        foreach (string s in tablo) Debug.Log($"{Tag}: {s}");
        Debug.Log($"{Tag}_SONUC: sınır %{LayoutCheck.MaxFillRatio * 100f:F0} · " +
                  $"A düzeninde aşan {aAsanlar.Count} ({string.Join(", ", aAsanlar)}) · " +
                  $"B düzeninde aşan {bAsanlar.Count}");

        Assert.IsNotEmpty(aAsanlar,
            "üç eşit kart sınırı AŞMIYOR: daha sade olan A düzeni " +
            "tercih edilmeliydi, bu test artık \"neden B\" sorusunu cevaplamıyor");
        Assert.IsEmpty(bAsanlar,
            "uygulanan düzende sığmayan etiket: " + string.Join(" | ", bAsanlar));
    }

    /// <summary>
    /// Kart genişliği verilince etiketin doluluk oranı. Kutu kart
    /// kenarından <see cref="IcPay"/> kadar içeride; kırma KAPALI
    /// ölçülür (<c>LayoutCheck.FillRatioWidth</c>).
    /// </summary>
    private float Oran(float kartGenisligi, string metin)
    {
        RectTransform rt = sonda.rectTransform;
        float kutu = kartGenisligi - 2f * IcPay;
        rt.sizeDelta = new Vector2(kutu, rt.sizeDelta.y);

        return LayoutCheck.FillRatioWidth(sonda, metin);
    }

    private static string Yol(Transform t)
    {
        string yol = t.name;
        while (t.parent != null && t.parent.name != "HubRoot")
        {
            t = t.parent;
            yol = t.name + "/" + yol;
        }
        return yol;
    }
}
