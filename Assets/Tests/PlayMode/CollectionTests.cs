using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// LABORATUVARIM — KOLEKSİYONUN İÇERİĞİ (Faz 2 / 2.4).
///
/// Üç şart ölçülüyor, üçü de 2.4'ün kabul kriteri:
///
///  1. <b>LİSTE ELLE YAZILMIYOR.</b> Vitrindeki bileşikler
///     <c>RecipeCatalog</c>'un ÜRÜNLERİ; temel elementler listede yok.
///     Tarif tablosu bir bileşik ekleyince vitrin kendiliğinden büyümeli
///     — sabit bir liste olsaydı yeni bileşik SESSİZCE görünmezdi.
///  2. <b>"ÜRETİLDİ" İKİNCİ KEZ KAYDEDİLMİYOR.</b> Tek kayıt tarif
///     defterinin keşif kümesi. Ayrı bir alan olsaydı geri alma, göç ve
///     kombo yollarında vitrin ile defter sessizce ayrışırdı.
///  3. <b>KARARSIZ ARA ÜRÜN BAYRAĞI TEK YERDE.</b> NH, C₂, Fe₂ —
///     katalogdaki tek <c>unstable</c> alanı; vitrin de ansiklopedi de
///     aynı yerden soruyor.
///
/// Hiçbir yerde taş listesi testin içine yazılmıyor (kararsız üçlü hariç:
/// o bir KARARdır, ölçüm onu korur).
/// </summary>
public class CollectionTests : NexumTestBase
{
    private const string Tag = "NEXUM_KOLEKSIYON";

    /// <summary>2.4 kararı: başka taş eklenmez, çıkarılmaz.</summary>
    private static readonly string[] KararsizUcluk = { "Tile_NH", "Tile_C2", "Tile_Fe2" };

    /// <summary>
    /// ÜRETİM KAYDI DEĞİL, GÖRÜNÜM DURUMU. Tarama "seen" geçen alanı da
    /// şüpheli sayıyor; bu ikisi 2.4'ün yeni şişe animasyonunun "bu şişenin
    /// gelişi gösterildi" mührü ve onun göç bayrağı. Muafiyet GEREKÇELİ ve
    /// AD AD verilir: listeyi silmek animasyonu tekrar oynatır, hiçbir
    /// bileşiği üretilmemiş yapmaz — kanıtı
    /// <see cref="GorulduKaydi_UretimKaydiDegil"/>. Yarın "seenProduced"
    /// gibi bir alan eklenirse tarama onu yakalamaya devam eder.
    /// </summary>
    private static readonly HashSet<string> GorunumKaydi =
        new HashSet<string> { "seenCompounds", "seenBackfillDone" };

    private string yedek;

    [SetUp]
    public void SetUp()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
        SaveService.Data.recipeBackfillDone = 1;   // geriye dönük doldurma karışmasın
    }

    [TearDown]
    public void GeriYukle()
    {
        SaveService.ImportRaw(yedek);
    }

    // ------------------------------------------------- 1. liste katalogdan

    [Test]
    public void Liste_KatalogdanTuretiliyor_TemelElementYok()
    {
        object catalog = Katalog();
        List<object> yuvalar = Yuvalar();

        // Katalogdaki ÜRÜN kümesi (beklenen küme) burada yeniden türetilir.
        HashSet<string> urunler = new HashSet<string>();
        foreach (object e in Liste(Reflect.Get(catalog, "entries")))
        {
            urunler.Add((string)Reflect.Get(e, "productName"));
        }

        List<string> vitrin = yuvalar.Select(s => (string)Reflect.Get(s, "tileName")).ToList();

        Debug.Log($"{Tag}: katalog ürünü {urunler.Count}, vitrin yuvası {vitrin.Count}");
        Debug.Log($"{Tag}_LISTE: {string.Join(", ", vitrin)}");

        Assert.AreEqual(urunler.Count, vitrin.Count,
            "vitrin katalogla aynı sayıda bileşik göstermiyor");
        CollectionAssert.AreEquivalent(urunler, vitrin,
            "vitrin listesi katalogdan türetilmiyor");

        List<string> temeller = new List<string>();
        foreach (string ad in vitrin)
        {
            if (Reflect.Call<bool>("TileLevels", "IsBasic", ad)) temeller.Add(ad);
        }
        Assert.IsEmpty(temeller, "temel element vitrine girdi: " + string.Join(", ", temeller));

        // Her yuvanın gösterilecek verisi TAM: formül ve ansiklopedi kartı.
        List<string> eksik = new List<string>();
        foreach (object s in yuvalar)
        {
            string ad = (string)Reflect.Get(s, "tileName");
            if (string.IsNullOrWhiteSpace((string)Reflect.Get(s, "symbol"))) eksik.Add(ad + ": formül");
            if ((Object)Reflect.Get(s, "data") == null) eksik.Add(ad + ": ElementData");
            if ((int)Reflect.Get(s, "level") < 1) eksik.Add(ad + ": seviye");
        }
        Assert.IsEmpty(eksik, string.Join(" | ", eksik));
    }

    /// <summary>
    /// Sayaç ("8 / 18 bileşik") katalogdan geliyor; 18 hiçbir yere yazılı
    /// değil. Raflar da seviye sırasıyla ve boş raf yok.
    /// </summary>
    [Test]
    public void Raflar_SeviyeSirasinda_SayilarKatalogdan()
    {
        List<object> yuvalar = Yuvalar();
        Assert.AreEqual(yuvalar.Count, Reflect.Prop<int>("Collection", "TotalCount"),
            "TotalCount yuva sayısıyla tutmuyor");

        object raflarObj = Reflect.Call("Collection", "Shelves");
        List<object> raflar = Liste(raflarObj);

        int toplam = 0, onceki = 0;
        List<string> dokum = new List<string>();

        foreach (object raf in raflar)
        {
            int seviye = (int)Reflect.Get(raf, "Key");
            List<object> icerik = Liste(Reflect.Get(raf, "Value"));

            Assert.Greater(seviye, onceki, "raflar seviye sırasında değil");
            Assert.IsNotEmpty(icerik, $"{seviye}. raf boş");
            onceki = seviye;
            toplam += icerik.Count;

            dokum.Add($"{seviye}. seviye {icerik.Count} bileşik");
        }

        Debug.Log($"{Tag}_RAF: {string.Join(" · ", dokum)} (toplam {toplam})");
        Assert.AreEqual(yuvalar.Count, toplam, "rafların toplamı vitrinle tutmuyor");
    }

    // --------------------------------------- 2. tek kayıt: tarif defteri

    /// <summary>
    /// Kayıtta "üretilen bileşikler" diye İKİNCİ bir alan OLAMAZ. Alan
    /// adları taranır: vitrin kendi kaydını tutmaya başlarsa bu test düşer.
    /// </summary>
    [Test]
    public void Kayitta_IkinciBirUretimKaydiYok()
    {
        List<string> suphe = new List<string>();

        foreach (FieldInfo f in typeof(SaveData).GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            string ad = f.Name.ToLowerInvariant();
            if (ad.Contains("discovered")) continue;        // defterin kendi kaydı
            if (GorunumKaydi.Contains(f.Name)) continue;    // görünüm durumu (aşağıda)
            if (ad.Contains("produced") || ad.Contains("collection") || ad.Contains("collected")
                || ad.Contains("vitrin") || ad.Contains("lab") || ad.Contains("seen"))
            {
                suphe.Add(f.Name);
            }
        }

        Debug.Log($"{Tag}_KAYIT: {typeof(SaveData).GetFields().Length} alan tarandı");
        Assert.IsEmpty(suphe, "vitrin için ikinci üretim kaydı eklenmiş: " + string.Join(", ", suphe));
    }

    /// <summary>
    /// GÖRÜLDÜ KAYDI ÜRETİM KAYDI DEĞİL. Bir taş "gösterildi" diye
    /// mühürlenince üretilmiş SAYILMAZ; tersine, keşif silinmeden mühür
    /// silinirse bileşik üretilmiş kalır. İki kayıt bilerek ayrık: mühür
    /// yalnızca animasyonun bir kez oynamasını sağlıyor.
    ///
    /// Bu test <see cref="GorunumKaydi"/> muafiyetinin bedelidir: alan adı
    /// taramadan muaf tutuluyorsa davranışı ÖLÇÜMLE bağlanmak zorunda.
    /// </summary>
    [Test]
    public void GorulduKaydi_UretimKaydiDegil()
    {
        string tas = (string)Reflect.Get(Yuvalar()[0], "tileName");

        Reflect.Call("Collection", "MarkSeen", new List<string> { tas });

        Debug.Log($"{Tag}_MUHUR: {tas} muhurlendi -> uretildi=" +
                  Reflect.Call<bool>("Collection", "Produced", tas) +
                  $", kayitta={SaveService.Data.seenCompounds.Count} ad");

        Assert.IsFalse(Reflect.Call<bool>("Collection", "Produced", tas),
            "mühür vurmak bileşiği üretilmiş yaptı");
        Assert.AreEqual(0, Reflect.Prop<int>("Collection", "ProducedCount"),
            "mühür sayaca karıştı");

        // Ters yön: keşif varken mührü silmek üretimi bozmuyor.
        string anahtar = IlkUretici(tas);
        Assert.IsTrue(Reflect.Call<bool>("RecipeBook", "Discover", anahtar),
            "keşif yazılamadı");
        Reflect.Call("Collection", "ResetSeen");

        Assert.IsTrue(Reflect.Call<bool>("Collection", "Produced", tas),
            "mühür silinince bileşik üretilmemiş oldu");
        Assert.AreEqual(1, Reflect.Prop<int>("Collection", "ProducedCount"));
    }

    /// <summary>
    /// YENİ ŞİŞE BİR KEZ YENİ SAYILIR. Keşiften sonra o taş
    /// <c>NewSince</c>'te; mühür vurulduktan sonra bir daha değil. Mühür
    /// yineleme eklemiyor ve koleksiyonda olmayan ad yazılmıyor.
    /// </summary>
    [Test]
    public void YeniKesif_BirKezYeniSayilir()
    {
        SaveService.Data.seenBackfillDone = 1;   // göç karışmasın

        string tas = (string)Reflect.Get(Yuvalar()[0], "tileName");
        Assert.IsTrue(Reflect.Call<bool>("RecipeBook", "Discover", IlkUretici(tas)),
            "keşif yazılamadı");

        List<string> yeni = Reflect.Call<List<string>>("Collection", "NewSince");
        Debug.Log($"{Tag}_YENI: kesiften sonra yeni = {string.Join(", ", yeni)}");
        CollectionAssert.AreEqual(new[] { tas }, yeni, "keşfedilen şişe yeni sayılmadı");

        Reflect.Call("Collection", "MarkSeen", new List<string> { tas });
        Assert.IsEmpty(Reflect.Call<List<string>>("Collection", "NewSince"),
            "mühürlenen şişe ikinci kez yeni sayıldı");

        // İkinci mühür yineleme eklemez; uydurma ad hiç yazılmaz.
        Reflect.Call("Collection", "MarkSeen", new List<string> { tas, "Tile_Yok" });
        Debug.Log($"{Tag}_YENI: kayit = {string.Join(", ", SaveService.Data.seenCompounds)}");
        CollectionAssert.AreEqual(new[] { tas }, SaveService.Data.seenCompounds,
            "mühür kaydı yineleme ya da koleksiyon dışı ad aldı");
    }

    /// <summary>
    /// GÖÇ: eski kayıttaki (sürüm 5) keşiflerin HEPSİ görüldü sayılır.
    /// Yoksa panel ilk açılışta 18 şişeyi birden oynatırdı. Göç adımı
    /// yalnızca bayrağı kurar; anlık görüntüyü <c>RunSeenBackfillOnce</c>
    /// alır (tarif defteri ve XP ile aynı desen).
    /// </summary>
    [Test]
    public void Goc_MevcutKesifler_GorulduSayilir()
    {
        // Katalogdaki her bileşiğin bir üreticisi keşfedilmiş eski kayıt.
        List<string> anahtarlar = new List<string>();
        foreach (object y in Yuvalar())
        {
            anahtarlar.Add(IlkUretici((string)Reflect.Get(y, "tileName")));
        }

        string defter = string.Join(",", anahtarlar.Select(a => "\"" + a + "\"").ToArray());
        SaveService.ImportRaw("{\"saveVersion\":5,\"maxLevelUnlocked\":7," +
                              "\"recipeBackfillDone\":1,\"discoveredRecipes\":[" + defter + "]}");

        SaveData d = SaveService.Data;      // ilk erişim göçü tetikler

        Assert.AreEqual(SaveService.CurrentVersion, d.saveVersion, "göç olmadı");
        Assert.AreEqual(0, d.seenBackfillDone, "göç adımı bayrağı açık bırakmalı");
        Assert.IsEmpty(d.seenCompounds, "göç adımı anlık görüntü almamalı");

        int uretilen = Reflect.Prop<int>("Collection", "ProducedCount");
        Reflect.Call("Collection", "RunSeenBackfillOnce");

        List<string> yeni = Reflect.Call<List<string>>("Collection", "NewSince");
        Debug.Log($"{Tag}_GOC: uretilen={uretilen} muhurlu={d.seenCompounds.Count} " +
                  $"yeni={yeni.Count}");

        Assert.AreEqual(uretilen, d.seenCompounds.Count,
            "doldurma üretilmiş bileşiklerin hepsini mühürlemedi");
        Assert.IsEmpty(yeni, "mevcut keşifler animasyon kuyruğuna girdi (animasyon yağmuru)");
        Assert.AreEqual(1, d.seenBackfillDone, "doldurma bayrağı kapanmadı");

        // Doldurma BİR KEZ: mühür silinip tekrar çağrılınca geri yazmaz.
        Reflect.Call("Collection", "ResetSeen");
        Reflect.Call("Collection", "RunSeenBackfillOnce");
        Assert.IsEmpty(d.seenCompounds, "doldurma ikinci kez koştu");
    }

    /// <summary>
    /// "Üretildi" DEFTERDEN geliyor: keşif kaydı yazılmadan hiçbir yuva
    /// dolu değil, bir tarif keşfedilince yalnızca O bileşiğin yuvası
    /// doluyor. Üreticisi birden fazla olan bileşikte HERHANGİ BİRİ yeter.
    /// </summary>
    [Test]
    public void Uretildi_DefterinKesfiyleAyni()
    {
        Assert.AreEqual(0, Reflect.Prop<int>("Collection", "ProducedCount"),
            "boş kayıtta üretilmiş bileşik var");

        object catalog = Katalog();
        List<object> tarifler = Liste(Reflect.Get(catalog, "entries"));

        // Her bileşik için üreticilerinden İLKİ keşfedilir; bileşik dolmalı,
        // başka hiçbir bileşik dolmamalı.
        Dictionary<string, string> ilkUretici = new Dictionary<string, string>();
        foreach (object e in tarifler)
        {
            string urun = (string)Reflect.Get(e, "productName");
            string anahtar = (string)Reflect.Get(e, "key");
            if (!ilkUretici.ContainsKey(urun)) ilkUretici[urun] = anahtar;
        }

        List<string> sorunlar = new List<string>();
        int sayac = 0;

        foreach (KeyValuePair<string, string> kv in ilkUretici)
        {
            Reflect.Call("RecipeBook", "Discover", kv.Value);
            sayac++;

            if (!Reflect.Call<bool>("Collection", "Produced", kv.Key))
            {
                sorunlar.Add($"{kv.Key}: {kv.Value} keşfedildi ama vitrinde üretilmemiş");
            }

            int uretilen = Reflect.Prop<int>("Collection", "ProducedCount");
            if (uretilen != sayac)
            {
                sorunlar.Add($"{kv.Key} sonrası sayaç {uretilen}, beklenen {sayac}");
            }
        }

        Debug.Log($"{Tag}_DEFTER: {sayac} bileşiğin üreticisi keşfedildi -> " +
                  $"üretilen {Reflect.Prop<int>("Collection", "ProducedCount")} / " +
                  $"{Reflect.Prop<int>("Collection", "TotalCount")}");

        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar.Take(5)));
        Assert.AreEqual(Reflect.Prop<int>("Collection", "TotalCount"),
            Reflect.Prop<int>("Collection", "ProducedCount"),
            "tüm üreticiler keşfedildi ama vitrin dolmadı");
    }

    /// <summary>
    /// Vitrin, defter ve ansiklopedi AYNI kayda bakıyor: defterin keşif
    /// sayısı arttıkça vitrin de artar, ansiklopedinin verisi de aynı
    /// ElementData'dır.
    /// </summary>
    [Test]
    public void Vitrin_DefterVeAnsiklopediyleAyniKaynakta()
    {
        object catalog = Katalog();
        List<object> yuvalar = Yuvalar();
        List<string> sorunlar = new List<string>();

        foreach (object s in yuvalar)
        {
            string ad = (string)Reflect.Get(s, "tileName");
            object data = Reflect.Get(s, "data");

            // Ansiklopedi kartının verisi katalogdaki taşın verisiyle AYNI
            // nesne; iki tablo tutulmuyor.
            object tile = Reflect.Call(catalog, "FindTile", ad);
            if (tile == null) { sorunlar.Add(ad + ": katalogda taş yok"); continue; }

            if (!ReferenceEquals(data, Reflect.Get(tile, "data")))
            {
                sorunlar.Add(ad + ": vitrinin verisi katalogdakinden farklı");
            }

            if ((bool)Reflect.Get(s, "unstable") != (bool)Reflect.Get(tile, "unstable"))
            {
                sorunlar.Add(ad + ": kararsızlık bayrağı katalogla tutmuyor");
            }

            // Kararsızlık sorusunun cevabı ansiklopedi yolundan da AYNI.
            if (Reflect.Call<bool>("Collection", "IsUnstable", data)
                != (bool)Reflect.Get(s, "unstable"))
            {
                sorunlar.Add(ad + ": IsUnstable(data) yuvayla tutmuyor");
            }
        }

        Assert.IsEmpty(sorunlar, string.Join(" | ", sorunlar.Take(5)));
        Debug.Log($"{Tag}_KAYNAK: {yuvalar.Count} yuva katalog verisiyle birebir");
    }

    // --------------------------------------------- 3. kararsız ara ürünler

    [Test]
    public void KararsizAraUrunler_SadeceUcu()
    {
        List<string> kararsizlar = Yuvalar()
            .Where(s => (bool)Reflect.Get(s, "unstable"))
            .Select(s => (string)Reflect.Get(s, "tileName"))
            .ToList();

        Debug.Log($"{Tag}_KARARSIZ: {string.Join(", ", kararsizlar)}");

        CollectionAssert.AreEquivalent(KararsizUcluk, kararsizlar,
            "kararsız ara ürün kümesi 2.4 kararından sapmış (NH, C₂, Fe₂)");
    }

    /// <summary>
    /// Kararsız ürünün açıklama notu SÖZLÜKTE ve iki dilde var; ham
    /// anahtar ekrana düşemez.
    /// </summary>
    [Test]
    public void KararsizNotu_IkiDildeDolu()
    {
        Loc.Language onceki = Loc.Current;
        string[] anahtarlar =
        {
            CodeStrings.LabUnstableNote, CodeStrings.LabUnstableTag,
            CodeStrings.LabCounter, CodeStrings.LabShelfLevel, CodeStrings.LabOpenButton,
        };

        try
        {
            foreach (Loc.Language dil in new[] { Loc.Language.Turkish, Loc.Language.English })
            {
                Loc.SetLanguage(dil);
                foreach (string a in anahtarlar)
                {
                    string m = Loc.Get(a);
                    Debug.Log($"{Tag}_METIN: [{dil}] {a} -> \"{m}\"");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(m), $"{dil}: {a} boş");

                    // SÖZLÜKTE KARŞILIĞI OLMAYAN ANAHTAR ham dönmez, KÖŞELİ
                    // PARANTEZ içinde döner ("[lab.unstable_note]"): anahtara
                    // eşitliğe bakmak bu hâli KAÇIRIR. Gerçek bir metin kendi
                    // anahtarını İÇERMEZ.
                    Assert.IsFalse(m.Contains(a), $"{dil}: {a} sözlükte yok (metin: \"{m}\")");
                }
            }
        }
        finally
        {
            Loc.SetLanguage(onceki);
        }
    }

    // ------------------------------------------------------------ yardımcı

    private static object Katalog()
    {
        object c = Reflect.Call("RecipeCatalog", "Load");
        Assert.IsNotNull(c, "RecipeCatalog yok (NexumRecipeCatalog koşturuldu mu?)");
        return c;
    }

    private static List<object> Yuvalar()
    {
        return Liste(Reflect.Call("Collection", "Slots"));
    }

    private static List<object> Liste(object enumerable)
    {
        Assert.IsNotNull(enumerable, "liste null");
        List<object> sonuc = new List<object>();
        foreach (object o in (IEnumerable)enumerable) sonuc.Add(o);
        return sonuc;
    }

    /// <summary>Taşı üreten İLK tarifin anahtarı (katalog sırası).</summary>
    private static string IlkUretici(string tileName)
    {
        foreach (object e in Liste(Reflect.Get(Katalog(), "entries")))
        {
            if ((string)Reflect.Get(e, "productName") == tileName)
            {
                return (string)Reflect.Get(e, "key");
            }
        }

        Assert.Fail("üreticisi olmayan taş: " + tileName);
        return null;
    }
}
