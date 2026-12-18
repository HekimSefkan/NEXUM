using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// HAMLE SAYACININ TEK BİÇİMİ (Faz 2 / 2.5).
///
/// Kural: <b>her yerde "kullandığın / sınır"</b>, bu sırayla. Sayaç dört
/// yerde görünüyor:
///
///   · sonuç kartının HAMLE kutusu
///   · sonuç kartının kaçan-yıldız satırı
///   · bölüm haritası düğümünün "en iyi" satırı
///   · önizleme kartının "en iyi sonuç" satırı
///
/// <b>Neden bu test var:</b> 2.2'de kutu "37/33" diye kullandığın/sınır
/// yazarken, AYNI kartın yönlendirme satırı "Hamle sınırı 33 — sen 37
/// hamlede bitirdin" diyordu; iki sayı aynı kartta TERS SIRADA
/// okunuyordu. İki kalıp iki dosyada durduğu sürece bu fark hiçbir
/// ölçüme takılmıyordu — <see cref="BaskaDosya_KendiHamleKalibiniKurmuyor"/>
/// tam olarak bunu yakalıyor.
///
/// Testler beklenen metni ELLE KURMAZ, <c>MoveCount</c>'a sorar
/// (<c>Reflect.Moves*</c>): biçim bilerek değişirse testler yeni biçimi
/// ölçer, eskisini kemikleştirmez. Ölçülen şey "hepsi AYNI kaynaktan
/// geliyor mu".
/// </summary>
public class MoveFormatTests : NexumTestBase
{
    private const string Tag = "NEXUM_MOVE_FORMAT";

    private string yedek;
    private Loc.Language onceki;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();
        onceki = Loc.Current;
        SaveService.ImportRaw(null);
        SaveService.Data.recipeBackfillDone = 1;
        yield return null;
    }

    [TearDown]
    public void GeriYukle()
    {
        Loc.SetLanguage(onceki);
        SaveService.ImportRaw(yedek);
    }

    // ------------------------------------------------------- 1. sıra doğru

    /// <summary>
    /// Çift "kullandığın / sınır" sırasında okunuyor. Sayılar 27 ve 37
    /// seçildi: ikisi de iki basamaklı ama FARKLI, yani ters sıra
    /// metinde görünür (33/33 gibi bir çift hatayı saklardı).
    /// </summary>
    [Test]
    public void Cift_KullandiginSinir_SirasindaOkunuyor()
    {
        string cift = Reflect.MovesUsedOfLimit(27, 37);
        int kullanilan = cift.IndexOf("27");
        int sinir = cift.IndexOf("37");

        Debug.Log($"{Tag}: \"{cift}\"  birimli \"{Reflect.MovesUsedOfLimitWithUnit(27, 37)}\"");

        Assert.GreaterOrEqual(kullanilan, 0, "kullanılan hamle yazılmıyor: " + cift);
        Assert.GreaterOrEqual(sinir, 0, "sınır yazılmıyor: " + cift);
        Assert.Less(kullanilan, sinir, "sıra TERS: kullandığın önce gelmeli -> " + cift);

        // Birim sarmalayıcı sayı biçimini DEĞİŞTİRMEZ, sarar.
        string birimli = Reflect.MovesUsedOfLimitWithUnit(27, 37);
        Assert.IsTrue(birimli.Contains(cift),
            $"birimli biçim çifti bozuyor: \"{birimli}\" içinde \"{cift}\" yok");
    }

    /// <summary>
    /// Sınırı olmayan bölümde yalnızca hamle yazılır — uydurma bir sınır
    /// (0 ya da -1) ekrana düşmez.
    /// </summary>
    [Test]
    public void SinirYoksa_YalnizHamleYaziliyor()
    {
        int bolumSayisi = Reflect.Prop<int>("LevelProgress", "Count");
        int sinirsiz = -1;

        for (int i = 0; i < bolumSayisi; i++)
        {
            if (StarRules.MoveLimit(i) <= 0) { sinirsiz = i; break; }
        }

        if (sinirsiz < 0)
        {
            // Bugün her bölümün sınırı var; kural yine de ölçülüyor
            // (ForLevel'ın sınırsız dalı doğrudan).
            Debug.Log($"{Tag}: sınırsız bölüm yok, yalnız Used() ölçüldü");
            Assert.AreEqual(Reflect.MovesWithUnit("12"), Reflect.MovesUsed(12));
            return;
        }

        string metin = Reflect.MovesForLevel(sinirsiz, 12, true);
        Debug.Log($"{Tag}: sınırsız bölüm {sinirsiz + 1} -> \"{metin}\"");
        Assert.AreEqual(Reflect.MovesUsed(12), metin);
    }

    // ----------------------------------------------- 2. aynı kaynak her yerde

    /// <summary>
    /// SONUÇ KARTI: hamle kutusu ve kaçan-yıldız satırı aynı çifti aynı
    /// sırada yazıyor. Kart gerçek sahnede dolduruluyor; iddia metnin
    /// kendisinden değil <c>MoveCount</c>'tan geliyor.
    /// </summary>
    [UnityTest]
    public IEnumerator SonucKarti_KutuVeSatir_AyniBicimi_Yaziyor()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        MonoBehaviour kart = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "ResultCard");
        Assert.IsNotNull(kart, "ResultCard yok");

        int bolum = 0;
        int sinir = StarRules.MoveLimit(bolum);
        Assert.Greater(sinir, 0, "1. bölümün hamle sınırı yok");

        // Sınırı AŞAN bir oyun: ikinci yıldız kaçıyor, yani hem kutu hem
        // yönlendirme satırı yazılıyor.
        // Hamle sayısı GERÇEK KOD YOLUNDAN artırılıyor (LevelRun.Moves
        // salt okunur bir özellik; alanı zorlamak ölçümü oyunun
        // yazmadığı bir duruma kurardı).
        int hamle = sinir + 6;
        Reflect.Call("LevelRun", "Reset");
        for (int i = 0; i < hamle; i++) Reflect.Call("LevelRun", "CountMove");
        Assert.AreEqual(hamle, Reflect.Prop<int>("LevelRun", "Moves"), "hamle sayacı kurulamadı");
        SaveService.Data.selectedLevel = bolum;

        Reflect.Call(kart, "Fill");
        yield return null;

        TMP_Text kutu = (TMP_Text)Reflect.Get(kart, "movesValueText");
        TMP_Text satir = (TMP_Text)Reflect.Get(kart, "starHintText");
        Assert.IsNotNull(kutu, "movesValueText bağlı değil");
        Assert.IsNotNull(satir, "starHintText bağlı değil");

        string beklenenKutu = Reflect.MovesUsedOfLimit(hamle, sinir);
        string beklenenSatir = Loc.Format(CodeStrings.ResultStarNeedMoves,
                                          Reflect.MovesUsedOfLimitWithUnit(hamle, sinir));

        Debug.Log($"{Tag}_KART: kutu \"{kutu.text}\" satır \"{satir.text}\"");

        Assert.AreEqual(beklenenKutu, kutu.text, "hamle kutusu başka biçim yazıyor");
        Assert.AreEqual(beklenenSatir, satir.text, "yıldız satırı başka biçim yazıyor");

        // Asıl iddia: iki yerde de ÇİFT aynı sırada okunuyor.
        Assert.IsTrue(satir.text.Contains(beklenenKutu),
            $"satırdaki çift kutudakiyle aynı değil: \"{satir.text}\" vs \"{beklenenKutu}\"");
    }

    // ------------------------------------------- 3. başka kalıp kuran yok

    /// <summary>
    /// YAPISAL KAPI: hamle kalıbının anahtarlarına
    /// (<c>CodeStrings.MovesUsedOfLimit</c> / <c>MovesUnit</c>) yalnızca
    /// <c>MoveCount.cs</c> dokunabilir. Başka bir dosya kendi kalıbını
    /// kurarsa — 2.2'de olan tam buydu — biçim sessizce ikiye ayrılır ve
    /// ekranda ters sıra çıkar.
    ///
    /// Eski kalıp (<c>result.moves_with_limit</c>) hiçbir dosyada
    /// kalmamalı; kalırsa iki kalıp yan yana yaşamaya devam ediyor
    /// demektir.
    /// </summary>
    [Test]
    public void BaskaDosya_KendiHamleKalibiniKurmuyor()
    {
        string kok = Path.Combine(Application.dataPath, "Scripts");
        string[] dosyalar = Directory.GetFiles(kok, "*.cs", SearchOption.AllDirectories);

        List<string> kacaklar = new List<string>();
        List<string> eskiKalip = new List<string>();
        int sahipSayisi = 0;

        foreach (string yol in dosyalar)
        {
            string ad = Path.GetFileName(yol);

            // YORUMLAR TARANMAZ: kaldırılan anahtarın NEDEN kaldırıldığı
            // CodeStrings'te bir yorum olarak duruyor ve durması iyi —
            // aranan şey anahtarın KULLANILMASI.
            string metin = Kod(File.ReadAllText(yol));

            if (metin.Contains("result.moves_with_limit") ||
                metin.Contains("ResultMovesWithLimit"))
            {
                eskiKalip.Add(ad);
            }

            bool dokunuyor = metin.Contains("CodeStrings.MovesUsedOfLimit") ||
                             metin.Contains("CodeStrings.MovesUnit") ||
                             metin.Contains("\"moves.used_of_limit\"") ||
                             metin.Contains("\"moves.unit\"");
            if (!dokunuyor) continue;

            // Sözlüğün KENDİSİ (anahtarların tanımı) ve biçimin sahibi muaf.
            if (ad == "MoveCount.cs") { sahipSayisi++; continue; }
            if (ad == "CodeStrings.cs") continue;

            kacaklar.Add(ad);
        }

        Debug.Log($"{Tag}_TARAMA: {dosyalar.Length} dosya, kalıbın sahibi " +
                  $"{sahipSayisi}, kaçak {kacaklar.Count}");

        Assert.AreEqual(1, sahipSayisi, "hamle kalıbının sahibi MoveCount.cs olmalı");
        Assert.IsEmpty(kacaklar, "kendi hamle kalıbını kuran dosya: " +
                                 string.Join(", ", kacaklar));
        Assert.IsEmpty(eskiKalip, "eski hamle kalıbı hâlâ kullanılıyor: " +
                                  string.Join(", ", eskiKalip));
    }

    /// <summary>
    /// Dosyanın yorumsuz hâli: tek satırlık (<c>//</c>) yorumlar atılır.
    /// Blok yorum projede kullanılmıyor.
    /// </summary>
    private static string Kod(string metin)
    {
        IEnumerable<string> satirlar = metin
            .Split('\n')
            .Where(x => !x.TrimStart().StartsWith("//"));
        return string.Join("\n", satirlar);
    }

    /// <summary>
    /// Sözlükte de eski anahtar kalmamalı: kalan anahtar bir sonraki
    /// turda "zaten var" diye yeniden kullanılır.
    /// </summary>
    [Test]
    public void Sozlukte_EskiKalipKalmadi()
    {
        Assert.IsFalse(Loc.Has("result.moves_with_limit"),
            "eski kalıp sözlükte duruyor (NexumLocalize.Run koşturuldu mu?)");
        Assert.IsTrue(Loc.Has(CodeStrings.MovesUsedOfLimit), "yeni kalıp sözlükte yok");
        Assert.IsTrue(Loc.Has(CodeStrings.MovesUnit), "birim sözlükte yok");
    }
}
