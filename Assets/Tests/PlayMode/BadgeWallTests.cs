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
/// ROZET DUVARI (Faz 2 / 2.3).
///
/// Üç kural ölçülüyor, üçü de 2.3'ün şartı:
///
///  1. <b>GÖRÜNÜRLÜK.</b> Özelliği henüz olmayan rozet TAMAMEN gizli
///     (hub kuralı: kilitli kutu "ne zaman açılacak" sorusunu doğurur ve
///     cevabı yok). Kazanılabilir ama kazanılmamış rozet SİLUET; dokununca
///     NASIL kazanılacağı yazıyor. Kazanılmış rozet tam parlaklıkta.
///  2. <b>AYNI SIRADA, AYNI SAYIDA.</b> Yuvalar <c>Badges.All</c> ile
///     indeksten eşleşiyor; yuvaya anahtar yazılmıyor. Sayı tutmazsa
///     duvar yanlış rozeti gösterir ve bu SESSİZ bir hatadır.
///  3. <b>GLİFLER AYIRT EDİLİYOR.</b> 2.1'de "Tüm Tepkimeler" ile
///     "Ansiklopedi Kurdu" AYNI kitap glifini kullanıyordu
///     (docs/STATUS.md 2.3). Gün serisinin üç kademesi bilerek aynı alev
///     glifini paylaşıyor; onları ÇERÇEVE MALZEMESİ ayırıyor.
///
/// Ölçüm sahneden geziliyor, elle yazılmış nesne listesinden değil.
/// </summary>
public class BadgeWallTests : NexumTestBase
{
    private const string Tag = "NEXUM_ROZET_DUVARI";

    private string yedek;
    private MonoBehaviour view;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
        SaveService.Data.xpBackfillDone = 1;
        SaveService.Data.starBackfillDone = 1;

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.6f);

        view = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "ProfileView");
        Assert.IsNotNull(view, "ProfileView yok (ProfileBuilder koşturuldu mu?)");
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    // ------------------------------------------------------- 2. sayı ve sıra

    [Test]
    public void YuvaSayisi_TabloylaAyni()
    {
        object[] slots = Yuvalar();
        Assert.AreEqual(Badges.All.Length, slots.Length,
            "yuva sayısı tabloyla tutmuyor: duvar yanlış rozeti gösterir");

        for (int i = 0; i < slots.Length; i++)
        {
            Assert.IsNotNull(slots[i], $"{i}. yuva boş");
            Assert.IsNotNull(Reflect.Get(slots[i], "root"), $"{i}. yuvanın kökü bağlı değil");
            Assert.IsNotNull(Reflect.Get(slots[i], "glyph"), $"{i}. yuvanın glifi bağlı değil");
            Assert.IsNotNull(Reflect.Get(slots[i], "button"), $"{i}. yuvanın butonu bağlı değil");
        }

        Debug.Log($"{Tag}: {slots.Length} yuva, bugün kazanılabilir {Badges.AvailableCount}");
    }

    // ------------------------------------------------------- 1. görünürlük

    /// <summary>
    /// HİÇ ROZETİ OLMAYAN OYUNCU (boş durum). Kazanılabilir sekiz rozet siluet
    /// (3.4'te dört günlük rozet açıldı), kalan (ansiklopedi) tamamen gizli,
    /// sayaç "0 / 8". Sayılar tablodan okunur, elle yazılmaz.
    /// </summary>
    [UnityTest]
    public IEnumerator YeniOyuncu_KazanilabilirlerSiluet_DigeriGizli()
    {
        SaveService.Data.badges = new List<string>();
        Reflect.Call(view, "Apply");
        yield return null;

        object[] slots = Yuvalar();
        float solgun = (float)Reflect.Get(view, "lockedAlpha");
        List<string> sorunlar = new List<string>();

        for (int i = 0; i < slots.Length; i++)
        {
            Badges.Badge badge = Badges.All[i];
            GameObject root = (GameObject)Reflect.Get(slots[i], "root");
            Image glyph = (Image)Reflect.Get(slots[i], "glyph");

            if (!badge.available)
            {
                if (root.activeSelf) sorunlar.Add($"{badge.key} kazanılamıyor ama görünür");
                continue;
            }

            if (!root.activeSelf) { sorunlar.Add($"{badge.key} kazanılabilir ama gizli"); continue; }

            if (Mathf.Abs(glyph.color.a - solgun) > 0.01f)
            {
                sorunlar.Add($"{badge.key} kazanılmamış ama solgun değil (a={glyph.color.a:F2})");
            }

            Sprite kilitli = (Sprite)Reflect.Get(slots[i], "glyphLocked");
            if (kilitli != null && glyph.sprite != kilitli)
            {
                sorunlar.Add($"{badge.key} siluet sprite'ına geçmemiş");
            }
        }

        int gorunur = (int)Reflect.Get(view, "GorunurRozetSayisi");
        TMP_Text ipucu = (TMP_Text)Reflect.Get(view, "badgeHintText");

        Debug.Log($"{Tag}_BOS: görünür {gorunur}, sayaç \"{ipucu.text}\"");

        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar));
        Assert.AreEqual(Badges.AvailableCount, gorunur);
        Assert.AreEqual(Loc.Format(CodeStrings.ProfileBadgeCount, 0, Badges.AvailableCount),
            ipucu.text, "boş durumda sayaç yanlış");
    }

    [UnityTest]
    public IEnumerator KazanilanRozet_TamParlaklikta()
    {
        SaveService.Data.totalSynthesis = 1;
        Badges.TryEarn(Badges.FirstSynthesis);

        Reflect.Call(view, "Apply");
        yield return null;

        int index = System.Array.FindIndex(Badges.All, b => b.key == Badges.FirstSynthesis);
        object slot = Yuvalar()[index];
        Image glyph = (Image)Reflect.Get(slot, "glyph");
        Sprite kazanilan = (Sprite)Reflect.Get(slot, "glyphEarned");

        Debug.Log($"{Tag}_KAZANILAN: alfa {glyph.color.a:F2}, sprite {glyph.sprite?.name}");

        Assert.AreEqual(1f, glyph.color.a, 0.01f, "kazanılmış rozet solgun");
        Assert.AreEqual(kazanilan, glyph.sprite, "kazanılmış rozet siluet sprite'ında kalmış");

        TMP_Text ipucu = (TMP_Text)Reflect.Get(view, "badgeHintText");
        Assert.AreEqual(Loc.Format(CodeStrings.ProfileBadgeCount, 1, Badges.AvailableCount),
            ipucu.text);
    }

    /// <summary>
    /// Siluete dokununca "kilitli" değil, NASIL kazanılacağı yazıyor;
    /// kazanılmışa dokununca adı. Metin boş kalamaz ve anahtar ham
    /// görünemez.
    /// </summary>
    [UnityTest]
    public IEnumerator Dokunma_SiluettekiRozetinNasilKazanilacaginiYaziyor()
    {
        SaveService.Data.badges = new List<string>();
        Reflect.Call(view, "Apply");
        yield return null;

        TMP_Text ipucu = (TMP_Text)Reflect.Get(view, "badgeHintText");
        List<string> sorunlar = new List<string>();

        for (int i = 0; i < Badges.All.Length; i++)
        {
            if (!Badges.All[i].available) continue;

            Reflect.Call(view, "RozeteDokunuldu", i);
            yield return null;

            string metin = ipucu.text;
            Debug.Log($"{Tag}_DOKUNMA: {Badges.All[i].key} -> \"{metin}\"");

            if (string.IsNullOrWhiteSpace(metin)) sorunlar.Add($"{Badges.All[i].key}: boş satır");
            if (metin.Contains("badge.how.")) sorunlar.Add($"{Badges.All[i].key}: ham anahtar");
            if (metin == Loc.Get(Badges.All[i].nameKey))
            {
                sorunlar.Add($"{Badges.All[i].key}: siluette ad yazıyor, nasıl kazanılacağı değil");
            }
        }

        Badges.TryEarn(Badges.FirstSynthesis);
        Reflect.Call(view, "Apply");
        int ilk = System.Array.FindIndex(Badges.All, b => b.key == Badges.FirstSynthesis);
        Reflect.Call(view, "RozeteDokunuldu", ilk);
        yield return null;

        Debug.Log($"{Tag}_DOKUNMA_KAZANILAN: \"{ipucu.text}\"");
        Assert.AreEqual(Loc.Get(Badges.All[ilk].nameKey), ipucu.text,
            "kazanılmış rozete dokununca adı yazmalı");

        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar));
    }

    // -------------------------------------------------------- 3. glifler

    /// <summary>
    /// Hiçbir iki rozet AYNI görünmüyor: ya glif ya çerçeve farklı.
    /// 2.1'de "Tüm Tepkimeler" ile "Ansiklopedi Kurdu" ikisi de kitaptı.
    /// </summary>
    [Test]
    public void HicbirIkiRozet_AyniGorunmuyor()
    {
        object[] slots = Yuvalar();
        Dictionary<string, string> gorulen = new Dictionary<string, string>();
        List<string> cakisanlar = new List<string>();

        for (int i = 0; i < slots.Length; i++)
        {
            Image glyph = (Image)Reflect.Get(slots[i], "glyph");
            Image frame = (Image)Reflect.Get(slots[i], "frame");

            Assert.IsNotNull(glyph.sprite, $"{Badges.All[i].key}: glif sprite'ı yok");
            Assert.IsNotNull(frame.sprite, $"{Badges.All[i].key}: çerçeve sprite'ı yok");

            string imza = glyph.sprite.name + " + " + frame.sprite.name;
            Debug.Log($"{Tag}_GORUNUM: {Badges.All[i].key,-18} {imza}");

            if (gorulen.ContainsKey(imza))
            {
                cakisanlar.Add($"{Badges.All[i].key} ile {gorulen[imza]} aynı görünüyor ({imza})");
            }
            else
            {
                gorulen[imza] = Badges.All[i].key;
            }
        }

        Assert.IsEmpty(cakisanlar, string.Join(" | ", cakisanlar));
    }

    /// <summary>
    /// Gün serisinin üç kademesi bilerek aynı glifi paylaşıyor; ayrım
    /// ÇERÇEVEDE ve kademeli: bronz -> gümüş -> altın.
    /// </summary>
    [Test]
    public void SeriKademeleri_BronzGumusAltin()
    {
        object[] slots = Yuvalar();
        string[] kademe = { Badges.Streak7, Badges.Streak30, Badges.Streak100 };
        string[] beklenen =
        {
            ProgressionTable.MaterialBronze,
            ProgressionTable.MaterialSilver,
            ProgressionTable.MaterialGold,
        };

        for (int k = 0; k < kademe.Length; k++)
        {
            int i = System.Array.FindIndex(Badges.All, b => b.key == kademe[k]);
            Assert.GreaterOrEqual(i, 0, "tabloda yok: " + kademe[k]);

            Image frame = (Image)Reflect.Get(slots[i], "frame");
            string ad = frame.sprite.name;

            Debug.Log($"{Tag}_KADEME: {kademe[k]} -> {ad}");
            StringAssert.Contains(beklenen[k], ad,
                $"{kademe[k]} kademesinin çerçevesi {beklenen[k]} değil");
        }
    }

    /// <summary>
    /// Glif madalyanın içinde ve KÜÇÜK DEĞİL. 2.1'in kanıt sayfasında
    /// glif çerçevenin ~%15'iydi; sınır %50.
    /// </summary>
    [Test]
    public void Glif_CercevenınYarisindanBuyuk()
    {
        object[] slots = Yuvalar();
        List<string> kucukler = new List<string>();

        for (int i = 0; i < slots.Length; i++)
        {
            RectTransform glyph = ((Image)Reflect.Get(slots[i], "glyph")).rectTransform;
            RectTransform frame = ((Image)Reflect.Get(slots[i], "frame")).rectTransform;

            float oran = glyph.rect.width / Mathf.Max(1f, frame.rect.width);
            Debug.Log($"{Tag}_OLCU: {Badges.All[i].key,-18} glif {glyph.rect.width:F0} / " +
                      $"çerçeve {frame.rect.width:F0} = %{oran * 100f:F0}");

            if (oran < 0.5f) kucukler.Add($"{Badges.All[i].key} %{oran * 100f:F0}");
        }

        Assert.IsEmpty(kucukler, "glif çerçeveye göre çok küçük: " + string.Join(", ", kucukler));
    }

    // ------------------------------------------------------------ yardımcı

    private object[] Yuvalar()
    {
        System.Array dizi = (System.Array)Reflect.Get(view, "badgeSlots");
        Assert.IsNotNull(dizi, "badgeSlots bağlı değil");

        object[] slots = new object[dizi.Length];
        for (int i = 0; i < dizi.Length; i++) slots[i] = dizi.GetValue(i);
        return slots;
    }
}
