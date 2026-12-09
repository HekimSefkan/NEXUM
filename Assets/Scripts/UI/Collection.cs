using System.Collections.Generic;

/// <summary>
/// LABORATUVARIM (2.4) — koleksiyonun İÇERİĞİ. Tek kaynak: tarif kataloğu.
///
/// <b>Liste elle yazılmaz.</b> Koleksiyon = oyuncunun ÜRETEBİLDİĞİ bileşikler,
/// yani <c>RecipeCatalog</c> içindeki bir tarifin ÜRÜNÜ olan her taş. Temel
/// elementler (H, O, C, N, Na, Cl, Fe, Ca) listede yoktur: üretilmiyorlar,
/// doğuyorlar. "Temel mi" sorusunun cevabı da burada tahmin edilmez,
/// <see cref="TileLevels"/>'ten gelir (tarif grafiğinden türetilir).
///
/// <b>"Üretildi" bilgisi İKİNCİ KEZ KAYDEDİLMEZ.</b> Kayıt tarif defterinin
/// keşif kümesidir (<see cref="RecipeBook"/>): bir bileşiği üreten
/// tariflerden HERHANGİ BİRİ keşfedilmişse o bileşik üretilmiş sayılır.
/// Böylece vitrin, defter ve ansiklopedi aynı kayda bakar; ayrı bir
/// "producedCompounds" alanı olsaydı geri alma, göç ve kombo yollarında
/// üçü sessizce ayrışabilirdi. Mevcut oyuncuda defterin geriye dönük
/// doldurması (<c>RecipeBook.RunBackfillOnce</c>) ne verdiyse vitrin onu
/// gösterir — yeni veri uydurulmaz.
///
/// Ölçüm: <c>Assets/Tests/PlayMode/CollectionTests.cs</c>.
/// </summary>
public static class Collection
{
    /// <summary>Vitrindeki tek yuva.</summary>
    public class Slot
    {
        /// <summary>Taş adı (Tile_H2O) — kalıcı kimlik.</summary>
        public string tileName;

        /// <summary>Formül (TMP alt simgeli: H&lt;sub&gt;2&lt;/sub&gt;O).</summary>
        public string symbol;

        /// <summary>Ansiklopedi kartının verisi; null olabilir.</summary>
        public ElementData data;

        /// <summary>Üretim derinliğinden türetilen seviye (1..n).</summary>
        public int level;

        /// <summary>Kararsız ara ürün mü? (katalogdaki tek bayrak)</summary>
        public bool unstable;

        /// <summary>Oyuncu bunu üretti mi? (tarif defterinin keşif kaydı)</summary>
        public bool produced;
    }

    /// <summary>
    /// Vitrinin tamamı, raf sırasıyla: önce seviye (artan), seviye içinde
    /// katalog sırası. Katalog sırası tarif tablosunun sırasıdır, yani
    /// oyuncunun karşılaşma sırasına yakın; alfabetik dizmek NH ile NH₃'ü
    /// ayırıp aynı zinciri bölüyordu.
    ///
    /// Her çağrıda yeniden hesaplanır (18 yuva): önbellek tutmak, keşif
    /// olayından sonra bayat liste göstermek demekti.
    /// </summary>
    public static List<Slot> Slots()
    {
        return Build(true);
    }

    /// <summary>
    /// Yalnızca YERLEŞİM: aynı liste, aynı sıra, ama <c>produced</c> hep
    /// false ve kayda HİÇ dokunulmaz. Kurucu (Editor) bunu kullanır —
    /// sahnedeki yuvaları kurmak için oyuncunun ilerlemesi gerekmiyor ve
    /// batch mode'da kayıt katmanını uyandırmanın anlamı yok.
    /// </summary>
    public static List<Slot> Layout()
    {
        return Build(false);
    }

    private static List<Slot> Build(bool kayitOku)
    {
        List<Slot> sonuc = new List<Slot>();

        RecipeCatalog catalog = RecipeCatalog.Load();
        if (catalog == null) return sonuc;

        // Üretilebilir taşlar: bir tarifin ürünü olanlar.
        HashSet<string> urun = new HashSet<string>();
        foreach (RecipeCatalog.Entry e in catalog.entries) urun.Add(e.productName);

        foreach (RecipeCatalog.TileInfo t in catalog.tiles)
        {
            if (!urun.Contains(t.name)) continue;      // temel element

            sonuc.Add(new Slot
            {
                tileName = t.name,
                symbol = t.symbol,
                data = t.data,
                level = TileLevels.Level(t.name),
                unstable = t.unstable,
                produced = kayitOku && Produced(catalog, t.name),
            });
        }

        // KARARLI SIRALAMA. List.Sort kararsızdır: eşit seviyedeki yuvalar
        // için 0 döndürmek katalog sırasını koruma GARANTİSİ vermez ve
        // raflar koşudan koşuya yer değiştirebilirdi. Sıra numarası
        // ikincil ölçüt olarak veriliyor.
        List<int> sira = new List<int>();
        for (int i = 0; i < sonuc.Count; i++) sira.Add(i);

        sira.Sort((x, y) => sonuc[x].level != sonuc[y].level
            ? sonuc[x].level.CompareTo(sonuc[y].level)
            : x.CompareTo(y));

        List<Slot> dizili = new List<Slot>(sonuc.Count);
        foreach (int i in sira) dizili.Add(sonuc[i]);
        return dizili;
    }

    /// <summary>
    /// Vitrinin rafları: seviye → o seviyenin yuvaları, seviye sırasıyla.
    /// Raf sayısı sabit yazılmaz; tarif tablosu bir seviye ekler ya da
    /// kaldırırsa raf sayısı kendiliğinden değişir.
    /// </summary>
    public static List<KeyValuePair<int, List<Slot>>> Shelves()
    {
        return Shelves(Layout());
    }

    /// <summary>Verilen yuva listesini seviyeye göre raflara böler.</summary>
    public static List<KeyValuePair<int, List<Slot>>> Shelves(List<Slot> yuvalar)
    {
        List<KeyValuePair<int, List<Slot>>> raflar = new List<KeyValuePair<int, List<Slot>>>();

        foreach (Slot s in yuvalar)
        {
            if (raflar.Count == 0 || raflar[raflar.Count - 1].Key != s.level)
            {
                raflar.Add(new KeyValuePair<int, List<Slot>>(s.level, new List<Slot>()));
            }
            raflar[raflar.Count - 1].Value.Add(s);
        }

        return raflar;
    }

    /// <summary>Koleksiyondaki bileşik sayısı (katalogdan).</summary>
    public static int TotalCount
    {
        get { return Layout().Count; }
    }

    /// <summary>Üretilmiş bileşik sayısı.</summary>
    public static int ProducedCount
    {
        get
        {
            int n = 0;
            foreach (Slot s in Slots())
            {
                if (s.produced) n++;
            }
            return n;
        }
    }

    /// <summary>
    /// Bileşik üretilmiş mi? Onu üreten tariflerden HERHANGİ BİRİ
    /// keşfedilmişse evet. "Hepsi" denmesi yanlış olurdu: CO₂'nin iki
    /// üreticisi var, oyuncu birini yapmışsa bileşiği gerçekten üretmiştir.
    /// </summary>
    public static bool Produced(string tileName)
    {
        return Produced(RecipeCatalog.Load(), tileName);
    }

    private static bool Produced(RecipeCatalog catalog, string tileName)
    {
        if (catalog == null || string.IsNullOrEmpty(tileName)) return false;

        foreach (RecipeCatalog.Entry e in catalog.entries)
        {
            if (e.productName == tileName && RecipeBook.IsDiscovered(e.key)) return true;
        }
        return false;
    }

    /// <summary>
    /// Bu bileşik kararsız ara ürün mü? Cevap katalogdaki TEK bayraktan
    /// gelir; ansiklopedi kartı da vitrin de aynı yerden sorar.
    /// </summary>
    public static bool IsUnstable(ElementData data)
    {
        RecipeCatalog catalog = RecipeCatalog.Load();
        if (catalog == null || data == null) return false;

        RecipeCatalog.TileInfo t = catalog.FindTileByData(data);
        return t != null && t.unstable;
    }

    // ------------------------------------------------- "görüldü" kaydı (2.4)

    /// <summary>
    /// Bu şişenin gelişi bir kez gösterildi mi? Kayıt
    /// <c>SaveData.seenCompounds</c>; ÜRETİM KAYDI DEĞİLDİR. Üretim tek
    /// kaynaktan gelir (<see cref="Produced(string)"/> → tarif defteri) ve
    /// bu liste o sorunun cevabına HİÇ karışmaz: listeyi silmek yalnızca
    /// animasyonu tekrar oynatır, bir bileşiği üretilmemiş yapmaz.
    /// </summary>
    public static bool IsSeen(string tileName)
    {
        return !string.IsNullOrEmpty(tileName)
               && SaveService.Data.seenCompounds.Contains(tileName);
    }

    /// <summary>
    /// SON ZİYARETTEN BERİ gelen şişeler: üretilmiş ama henüz
    /// gösterilmemiş yuvalar, raf sırasıyla. Panel bunları oynatır ve
    /// sonra <see cref="MarkSeen"/> ile mühürler — her şişe YALNIZCA BİR KEZ.
    /// </summary>
    public static List<string> NewSince()
    {
        List<string> yeni = new List<string>();
        foreach (Slot s in Slots())
        {
            if (s.produced && !IsSeen(s.tileName)) yeni.Add(s.tileName);
        }
        return yeni;
    }

    /// <summary>
    /// Verilen şişeleri "gösterildi" olarak mühürler. Yineleme eklenmez
    /// (liste bir kümedir); koleksiyonda olmayan ad yazılmaz.
    /// </summary>
    public static void MarkSeen(IEnumerable<string> tileNames)
    {
        if (tileNames == null) return;

        List<string> kayit = SaveService.Data.seenCompounds;
        bool degisti = false;

        foreach (string ad in tileNames)
        {
            if (string.IsNullOrEmpty(ad) || kayit.Contains(ad)) continue;
            if (Find(ad) == null) continue;      // koleksiyonda olmayan ad
            kayit.Add(ad);
            degisti = true;
        }

        if (degisti) SaveService.MarkDirty();
    }

    /// <summary>
    /// GERİYE DÖNÜK DOLDURMA, bir kez: kaydın bugünkü hâlinde ÜRETİLMİŞ olan
    /// her bileşik "gösterildi" sayılır. Mevcut oyuncu paneli ilk açtığında
    /// 18 şişenin birden oynamasını (animasyon yağmuru) bu engeller.
    ///
    /// Defterin kendi doldurmasından SONRA çağrılmalı — sıra
    /// <c>ProgressionBootstrap</c>'ta kurulu. Bayrak kayıt katmanında
    /// (<c>seenBackfillDone</c>); tarif defteri, XP ve yıldızlarla aynı desen.
    /// </summary>
    public static void RunSeenBackfillOnce()
    {
        if (SaveService.Data.seenBackfillDone != 0) return;

        List<string> uretilmis = new List<string>();
        foreach (Slot s in Slots())
        {
            if (s.produced) uretilmis.Add(s.tileName);
        }

        MarkSeen(uretilmis);
        SaveService.Data.seenBackfillDone = 1;
        SaveService.MarkDirty();

        UnityEngine.Debug.Log($"NEXUM_LAB: goruldu kaydi dolduruldu -> " +
                              $"{uretilmis.Count} bilesik");
    }

    /// <summary>
    /// Görüldü kaydını sıfırlar (geliştirici paneli). Bayrak AÇIK kalır:
    /// doldurma tekrar koşup kaydı hemen geri yazmasın, yoksa düğme
    /// hiçbir şey yapmıyor gibi görünürdü.
    /// </summary>
    public static void ResetSeen()
    {
        SaveService.Data.seenCompounds.Clear();
        SaveService.Data.seenBackfillDone = 1;
        SaveService.MarkDirty();
    }

    /// <summary>Taş adından yuva (test ve tanı için); yoksa null.</summary>
    public static Slot Find(string tileName)
    {
        foreach (Slot s in Slots())
        {
            if (s.tileName == tileName) return s;
        }
        return null;
    }
}
