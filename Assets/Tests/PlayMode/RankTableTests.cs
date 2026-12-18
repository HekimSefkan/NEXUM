using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// RÜTBE TABLOSUNUN ÖLÇÜMÜ (Faz 2 / 2.1).
///
/// Tablo yalnızca "geçerli mi" diye değil, TASARIM SÖZÜNÜ tutuyor mu diye
/// ölçülür:
///  - ilk atlama ilk oturumda gelir,
///  - sonraki aralıklar giderek büyür,
///  - bugünkü içeriğin tavanı hangi rütbeye denk geliyor.
///
/// Sayılar teste SABİT YAZILMAZ: hepsi <c>ProgressionTable</c>'dan okunur,
/// yani bir sabit değişince test ölçümü yeniden yapar ve log'a yazar.
/// </summary>
public class RankTableTests : NexumTestBase
{
    private const string Tag = "NEXUM_RUTBE";

    // Bugünkü içerik (ölçüm girdisi, uydurulmadı):
    //   7 bölüm, 21 tarif, 36 soru.
    private const int Bolum = 7;
    private const int Tarif = 21;
    private const int Soru = 36;

    /// <summary>
    /// Kazanan oyunda bölüm başına KAZANILAN puan (Tools/sim_xp.py, 400 oyun,
    /// derinlik-2 REFERANS BOT). Tavan hesabı bu ölçümden türetilir.
    ///
    /// 3 Aralık 2026'da yeniden ölçüldü: denge turu L4–L7'yi kolaylaştırdı ve
    /// sim_xp referans bota bağlandı (bedava Joker). Eski ölçüm 80 oyunla
    /// { 58, 57, 81, 251, 215, 204, 430 } veriyordu; L7'nin 430'u yalnızca
    /// 18 kazanan oyundan geliyordu. Bu dizi DEĞİŞİRSE Tools/sim_xp.py
    /// yeniden koşturulup docs/DESIGN_TOKENS.md 12.2 güncellenir.
    /// </summary>
    private static readonly int[] BolumPuani = { 57, 56, 82, 281, 209, 298, 389 };

    private string yedek;

    [SetUp]
    public void TemizKayit()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
        SaveService.Data.xpBackfillDone = 1;
        XpSources.Varsayilana();
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    [Test]
    public void EsiklerArtiyorVeAraliklarBuyuyor()
    {
        ProgressionTable.Rank[] r = ProgressionTable.Ranks;
        Assert.AreEqual(7, r.Length, "plan yedi rütbe diyor");
        Assert.AreEqual(0, r[0].threshold, "ilk rütbenin eşiği 0 olmalı");

        List<int> araliklar = new List<int>();
        for (int i = 1; i < r.Length; i++)
        {
            Assert.Greater(r[i].threshold, r[i - 1].threshold,
                $"eşik artmıyor: {i - 1} -> {i}");
            araliklar.Add(r[i].threshold - r[i - 1].threshold);
        }

        Debug.Log($"{Tag}_ARALIK: {string.Join(" / ", araliklar)}");
        for (int i = 1; i < araliklar.Count; i++)
        {
            Assert.Greater(araliklar[i], araliklar[i - 1],
                $"aralık {i} öncekinden büyük değil ({araliklar[i - 1]} -> {araliklar[i]}): " +
                "ilerleme yavaşlamıyor");
        }
    }

    [Test]
    public void EsikGecisleriTamNoktadaOluyor()
    {
        ProgressionTable.Rank[] r = ProgressionTable.Ranks;
        for (int i = 1; i < r.Length; i++)
        {
            Assert.AreEqual(i - 1, ProgressionTable.RankForXp(r[i].threshold - 1),
                $"eşiğin 1 altında rütbe {i} oldu");
            Assert.AreEqual(i, ProgressionTable.RankForXp(r[i].threshold),
                $"eşikte rütbe {i} olmadı");
        }

        Assert.AreEqual(0, ProgressionTable.RankForXp(0));
        Assert.AreEqual(r.Length - 1, ProgressionTable.RankForXp(int.MaxValue / 2));
    }

    /// <summary>
    /// İLK OTURUM: L1 ve L2 bitirilir. L1'in hedefi H₂O, yani en az iki
    /// tarif (H+H, H₂+O) keşfedilir; L2'nin hedefi NaCl, en az bir tarif.
    /// Quiz hesaba KATILMAZ (quiz yalnızca kaybedince açılıyor).
    /// </summary>
    [Test]
    public void IlkRutbeAtlamasiIlkOturumdaGeliyor()
    {
        int xp = 0;
        xp += ProgressionService.AwardLevelComplete(0, BolumPuani[0]);
        xp += ProgressionService.AwardRecipeDiscovery("Tile_H_Tile_H");
        xp += ProgressionService.AwardRecipeDiscovery("Tile_H2_Tile_O");

        int l1Sonu = ProgressionService.Xp;
        int rutbeL1 = ProgressionService.RankIndex;

        xp += ProgressionService.AwardLevelComplete(1, BolumPuani[1]);
        xp += ProgressionService.AwardRecipeDiscovery("Tile_Cl_Tile_Na");

        Debug.Log($"{Tag}_ILKOTURUM: L1 sonu {l1Sonu} XP (rutbe {rutbeL1}), " +
                  $"L2 sonu {ProgressionService.Xp} XP (rutbe {ProgressionService.RankIndex}), " +
                  $"2. rutbe esigi {ProgressionTable.Ranks[1].threshold}");

        Assert.GreaterOrEqual(ProgressionService.RankIndex, 1,
            "ilk oturumda (L1 + L2) rütbe atlanmıyor");
        Assert.AreEqual(0, rutbeL1,
            "ilk bölüm tek başına rütbe atlatıyor: eşik çok düşük");
    }

    /// <summary>
    /// BUGÜNKÜ TAVAN: 7 bölüm (ölçülen puanlarla), 21 tarif, 36 soru.
    /// Sonuç log'a yazılır ve tabloyla karşılaştırılır.
    /// </summary>
    /// <summary>
    /// Bugünkü içeriğin tamamını bitiren oyuncunun XP'si. İki ölçüm
    /// (tavan rütbesi ve tavan malzemesi) AYNI hesaptan okunur; ayrı ayrı
    /// yazılsaydı biri güncellenip öteki eskiyebilirdi.
    /// </summary>
    private int TavanXp(out int bolumXp, out int tarifXp, out int quizXp)
    {
        bolumXp = 0;
        for (int i = 0; i < Bolum; i++) bolumXp += ProgressionService.AwardLevelComplete(i, BolumPuani[i]);

        tarifXp = 0;
        for (int i = 0; i < Tarif; i++) tarifXp += ProgressionService.AwardRecipeDiscovery("t" + i);

        quizXp = 0;
        for (int i = 0; i < Soru; i++) quizXp += ProgressionService.AwardQuizCorrect("s" + i, Soru);

        return ProgressionService.Xp;
    }

    [Test]
    public void BugunkuIcerigin_UlasilabilirEnYuksekRutbesi()
    {
        int bolumXp, tarifXp, quizXp;
        int toplam = TavanXp(out bolumXp, out tarifXp, out quizXp);
        int rutbe = ProgressionService.RankIndex;

        Debug.Log($"{Tag}_TAVAN: bolum {bolumXp} + tarif {tarifXp} + quiz {quizXp} = {toplam} XP");
        Debug.Log($"{Tag}_TAVAN: ulasilan rutbe {rutbe + 1}/{ProgressionTable.Ranks.Length} " +
                  $"({ProgressionTable.Ranks[rutbe].nameKey}); " +
                  $"sonraki esik {ProgressionTable.NextThreshold(rutbe)}");

        for (int i = 0; i < ProgressionTable.Ranks.Length; i++)
        {
            ProgressionTable.Rank r = ProgressionTable.Ranks[i];
            Debug.Log($"{Tag}_SATIR: {i + 1}. {r.nameKey,-18} esik {r.threshold,5} " +
                      $"{(toplam >= r.threshold ? "ULASILIR" : "ulasilmaz")}");
        }

        Assert.AreEqual(toplam, bolumXp + tarifXp + quizXp);
        Assert.Less(rutbe, ProgressionTable.Ranks.Length - 1,
            "bugünkü içerik son rütbeyi veriyor: Faz 3-5 için yer kalmamış");
        Assert.GreaterOrEqual(rutbe, 3,
            "her şeyi bitiren oyuncu 4. rütbeye bile ulaşamıyor: eşikler çok yüksek");
    }

    /// <summary>
    /// RÜTBE -> ÇERÇEVE MALZEMESİ (2.3, 7 Aralık 2026'da ONAYLANDI).
    ///
    /// Üç ölçüm:
    ///  1. Her rütbenin malzemesi TANIMLI dört addan biri — yazım hatası
    ///     <c>RankDisplay</c>'de sessizce eski çerçeveyi bırakmaz, ama
    ///     burada da yakalanır.
    ///  2. Malzeme GERİ GİTMEZ: bronz -> gümüş -> altın -> altın+ sırası
    ///     bozulmaz ve <c>gold_plus</c> yalnızca son rütbede.
    ///  3. <b>Bugünkü içerikle ALTIN'A ULAŞILIR.</b> Eşlemenin ölçülen
    ///     gerekçesi bu: tavan 5. rütbe olduğu için 3/3/1 bölüşüm altını
    ///     erişilemez kılardı — oyuncu hiç göremeyeceği bir malzeme için
    ///     oynardı.
    /// </summary>
    [Test]
    public void MalzemeMerdiveni_SiraliVeAltinaUlasilir()
    {
        string[] sira =
        {
            ProgressionTable.MaterialBronze,
            ProgressionTable.MaterialSilver,
            ProgressionTable.MaterialGold,
            ProgressionTable.MaterialGoldPlus,
        };

        int oncekiKademe = 0;
        for (int i = 0; i < ProgressionTable.Ranks.Length; i++)
        {
            string malzeme = ProgressionTable.Ranks[i].material;
            int kademe = System.Array.IndexOf(sira, malzeme);

            Assert.GreaterOrEqual(kademe, 0,
                $"{i + 1}. rütbenin malzemesi tanımlı değil: \"{malzeme}\"");
            Assert.GreaterOrEqual(kademe, oncekiKademe,
                $"{i + 1}. rütbede malzeme geri gitti: {malzeme}");
            oncekiKademe = kademe;

            bool son = i == ProgressionTable.Ranks.Length - 1;
            if (!son)
            {
                Assert.AreNotEqual(ProgressionTable.MaterialGoldPlus, malzeme,
                    "gold_plus yalnızca son rütbenin vurgusu olmalı");
            }

            Debug.Log($"{Tag}_MALZEME: {i + 1}. {ProgressionTable.Ranks[i].nameKey,-18} " +
                      $"esik {ProgressionTable.Ranks[i].threshold,5} -> {malzeme}");
        }

        Assert.AreEqual(ProgressionTable.MaterialGoldPlus,
            ProgressionTable.Ranks[ProgressionTable.Ranks.Length - 1].material,
            "son rütbenin ayrı vurgusu yok");

        int b, t, q;
        TavanXp(out b, out t, out q);
        string tavanMalzeme = ProgressionService.RankMaterial;
        int tavanKademe = System.Array.IndexOf(sira, tavanMalzeme);

        Debug.Log($"{Tag}_MALZEME: bugunku tavan {ProgressionService.Xp} XP -> " +
                  $"{ProgressionService.RankIndex + 1}. rutbe, malzeme {tavanMalzeme}");

        Assert.GreaterOrEqual(tavanKademe, System.Array.IndexOf(sira, ProgressionTable.MaterialGold),
            "bugünkü içerikle altın çerçeveye ulaşılamıyor: eşleme oyuncuya " +
            "hiç göremeyeceği bir malzeme gösteriyor");
    }

    [Test]
    public void IlerlemeOraniSinirlarDaDogru()
    {
        ProgressionTable.Rank[] r = ProgressionTable.Ranks;

        SaveService.Data.xp = 0;
        Assert.AreEqual(0f, ProgressionService.RankProgress01, 0.001f);

        SaveService.Data.xp = r[1].threshold - 1;
        float neredeyse = ProgressionService.RankProgress01;

        SaveService.Data.xp = r[r.Length - 1].threshold + 10000;
        float sonRutbe = ProgressionService.RankProgress01;

        Debug.Log($"{Tag}_ORAN: esik-1 -> {neredeyse:F3}, son rutbe -> {sonRutbe:F3}");

        Assert.Greater(neredeyse, 0.9f, "eşiğin hemen altında çubuk dolmamış");
        Assert.AreEqual(1f, sonRutbe, 0.001f, "son rütbede çubuk dolu kalmalı");
    }

    /// <summary>
    /// Rütbe ve rozet adları SÖZLÜKTE olmalı: anahtar ekranda ham
    /// görünmemeli, iki dilde de.
    /// </summary>
    [Test]
    public void RutbeVeRozetAdlariSozlukte()
    {
        Loc.Language onceki = Loc.Current;
        List<string> eksik = new List<string>();

        IEnumerable<string> anahtarlar = ProgressionTable.Ranks.Select(r => r.nameKey)
            .Concat(Badges.All.Select(b => b.nameKey))
            .Concat(new[] { CodeStrings.RankUpTitle, CodeStrings.RankUpHint,
                            CodeStrings.RankXpTotal, CodeStrings.ResultXpLabel,
                            CodeStrings.ResultXpValue });

        foreach (Loc.Language dil in new[] { Loc.Language.Turkish, Loc.Language.English })
        {
            Loc.SetLanguage(dil);
            foreach (string key in anahtarlar)
            {
                string metin = Loc.Get(key);
                if (string.IsNullOrWhiteSpace(metin) || metin == key)
                {
                    eksik.Add($"[{dil}] {key}");
                }
            }
        }

        Loc.SetLanguage(onceki);
        Debug.Log($"{Tag}_SOZLUK: eksik {eksik.Count}");
        Assert.IsEmpty(eksik, "sözlükte karşılığı olmayan anahtar: " + string.Join(" | ", eksik));
    }
}
