using System;
using System.Collections.Generic;
using System.Text;

namespace Nexum.Daily
{
    /// <summary>Katalogdan okunan ham taş kaydı (oyun tipine bağlı değil).</summary>
    public sealed class DailyTileSpec
    {
        public string Name;          // Tile_H2O
        public string Symbol;        // H<sub>2</sub>O
        public string DisplayName;   // Su (yalnızca gösterim; üretimi etkilemez)
        public bool Unstable;        // kararsız ara ürün (NH, C2, Fe2)
    }

    /// <summary>Katalogdan okunan ham tarif kaydı.</summary>
    public sealed class DailyRecipeSpec
    {
        public string Key;           // RecipeCatalog.Entry.key
        public string A;
        public string B;
        public string Product;
    }

    public sealed class DailyTile
    {
        public int Id;               // 1..N (ad sırasına göre; 0 = boş hücre)
        public string Name;
        public string Symbol;
        public string DisplayName;
        public bool Unstable;
        public int Depth;            // üretim derinliği (temel element 0)
        public int[] Atoms;          // Elements dizisiyle aynı sırada atom sayıları
        internal List<DailyRecipe> producers = new List<DailyRecipe>();

        public bool IsBasic { get { return Depth == 0; } }
    }

    public sealed class DailyRecipe
    {
        public string Key;
        public int A;
        public int B;
        public int Product;
        public bool Unstable;        // girdilerden ya da üründen biri kararsız
        public bool Conserves;       // atom sayıları girdiler = ürün
        /// <summary>Bilgi türlerinde kullanılabilir: kararsız tür yok ve atomlar korunuyor.</summary>
        public bool KnowledgeSafe { get { return !Unstable && Conserves; } }
    }

    /// <summary>
    /// Üreteç için tarif/taş kataloğu — OYUN TİPİNDEN BAĞIMSIZ düz veri.
    /// Oyun tarafındaki <c>DailyCatalogSource</c> <c>RecipeCatalog</c>
    /// asset'inden doldurur; başka bir yerde kimya bilgisi YAZILMAZ.
    ///
    /// Sıra kararlılığı: taşlar ve tarifler ad/anahtar sırasıyla (ordinal)
    /// yeniden dizilir; katalogdaki liste sırasının değişmesi bulmacayı
    /// değiştirmez.
    ///
    /// Atomlar formül metninden ayrıştırılır (<c>H&lt;sub&gt;2&lt;/sub&gt;O</c>
    /// → H:2, O:1). Atom korunumu ve "girdilerde olmayan element" kontrolleri
    /// bu sayımdan türer; atom kütlesi ya da başka bir bilgi gerekmez.
    /// </summary>
    public sealed class DailyCatalog
    {
        /// <summary>Durum anahtarı taş kimliğini 5 bite sığdırır.</summary>
        public const int MaxTiles = 31;

        private readonly List<DailyTile> tiles = new List<DailyTile>();
        private readonly List<DailyRecipe> recipes = new List<DailyRecipe>();
        private readonly List<string> elements = new List<string>();
        private readonly DailyRecipe[] pairTable = new DailyRecipe[(MaxTiles + 1) * (MaxTiles + 1)];
        private readonly Dictionary<string, int> idByName = new Dictionary<string, int>();

        public IList<DailyTile> Tiles { get { return tiles; } }
        public IList<DailyRecipe> Recipes { get { return recipes; } }
        public IList<string> Elements { get { return elements; } }
        public string Fingerprint { get; private set; }

        public DailyCatalog(IList<DailyTileSpec> tileSpecs, IList<DailyRecipeSpec> recipeSpecs)
        {
            if (tileSpecs.Count == 0) throw new ArgumentException("katalog boş");
            if (tileSpecs.Count > MaxTiles)
            {
                throw new ArgumentException("taş sayısı " + tileSpecs.Count + " > " + MaxTiles +
                                            ": durum anahtarı kodlaması genişletilmeli");
            }

            // 1) Taşlar ad sırasıyla (ordinal) — kimlik bu sırayla atanır.
            List<DailyTileSpec> sirali = new List<DailyTileSpec>(tileSpecs);
            sirali.Sort(delegate (DailyTileSpec x, DailyTileSpec y) { return string.CompareOrdinal(x.Name, y.Name); });

            List<List<KeyValuePair<string, int>>> ayrisan = new List<List<KeyValuePair<string, int>>>();
            SortedElementSet set = new SortedElementSet();

            for (int i = 0; i < sirali.Count; i++)
            {
                DailyTileSpec s = sirali[i];
                if (idByName.ContainsKey(s.Name)) throw new ArgumentException("yinelenen taş: " + s.Name);

                DailyTile t = new DailyTile();
                t.Id = i + 1;
                t.Name = s.Name;
                t.Symbol = s.Symbol;
                t.DisplayName = s.DisplayName ?? "";
                t.Unstable = s.Unstable;
                tiles.Add(t);
                idByName[t.Name] = t.Id;

                List<KeyValuePair<string, int>> atomlar = ParseFormula(s.Symbol, s.Name);
                ayrisan.Add(atomlar);
                for (int k = 0; k < atomlar.Count; k++) set.Add(atomlar[k].Key);
            }

            elements.AddRange(set.Sorted());
            for (int i = 0; i < tiles.Count; i++)
            {
                int[] v = new int[elements.Count];
                foreach (KeyValuePair<string, int> a in ayrisan[i])
                {
                    v[elements.IndexOf(a.Key)] += a.Value;
                }
                tiles[i].Atoms = v;
            }

            // 2) Tarifler anahtar sırasıyla.
            List<DailyRecipeSpec> tarifler = new List<DailyRecipeSpec>(recipeSpecs);
            tarifler.Sort(delegate (DailyRecipeSpec x, DailyRecipeSpec y) { return string.CompareOrdinal(x.Key, y.Key); });

            HashSet<string> gorulen = new HashSet<string>();
            foreach (DailyRecipeSpec r in tarifler)
            {
                if (!gorulen.Add(r.Key)) throw new ArgumentException("yinelenen tarif anahtarı: " + r.Key);

                DailyRecipe rec = new DailyRecipe();
                rec.Key = r.Key;
                rec.A = IdOf(r.A);
                rec.B = IdOf(r.B);
                rec.Product = IdOf(r.Product);
                rec.Unstable = tiles[rec.A - 1].Unstable || tiles[rec.B - 1].Unstable || tiles[rec.Product - 1].Unstable;
                rec.Conserves = true;
                for (int e = 0; e < elements.Count; e++)
                {
                    if (tiles[rec.A - 1].Atoms[e] + tiles[rec.B - 1].Atoms[e] != tiles[rec.Product - 1].Atoms[e])
                    {
                        rec.Conserves = false;
                        break;
                    }
                }

                int p1 = rec.A * (MaxTiles + 1) + rec.B;
                int p2 = rec.B * (MaxTiles + 1) + rec.A;
                if (pairTable[p1] != null) throw new ArgumentException("aynı girdi çiftinden ikinci tarif: " + r.Key);
                pairTable[p1] = rec;
                pairTable[p2] = rec;

                recipes.Add(rec);
                tiles[rec.Product - 1].producers.Add(rec);
            }

            ComputeDepths();
            Fingerprint = ComputeFingerprint();
        }

        // ---------------------------------------------------------- sorgular

        public int IdOf(string name)
        {
            int id;
            if (!idByName.TryGetValue(name, out id)) throw new ArgumentException("katalogda taş yok: " + name);
            return id;
        }

        public bool TryIdOf(string name, out int id)
        {
            return idByName.TryGetValue(name, out id);
        }

        public DailyTile Tile(int id)
        {
            return tiles[id - 1];
        }

        public string NameOf(int id)
        {
            return id == 0 ? "" : tiles[id - 1].Name;
        }

        /// <summary>İki taşın tarifi (sıra önemsiz); yoksa null.</summary>
        public DailyRecipe RecipeFor(int a, int b)
        {
            return pairTable[a * (MaxTiles + 1) + b];
        }

        public DailyRecipe RecipeByKey(string key)
        {
            foreach (DailyRecipe r in recipes) if (r.Key == key) return r;
            return null;
        }

        public IList<DailyRecipe> ProducersOf(int tileId)
        {
            return tiles[tileId - 1].producers;
        }

        /// <summary>Taşın atom kümesi (element adları).</summary>
        public List<string> ElementsOf(int tileId)
        {
            List<string> sonuc = new List<string>();
            int[] v = tiles[tileId - 1].Atoms;
            for (int e = 0; e < v.Length; e++) if (v[e] > 0) sonuc.Add(elements[e]);
            return sonuc;
        }

        /// <summary>İki taşın atom kümelerinin birleşiminde element var mı?</summary>
        public bool InputsHaveElement(int a, int b, int element)
        {
            return tiles[a - 1].Atoms[element] > 0 || tiles[b - 1].Atoms[element] > 0;
        }

        // ---------------------------------------------------------- derinlik

        private void ComputeDepths()
        {
            const int Bilinmiyor = int.MaxValue;
            foreach (DailyTile t in tiles) t.Depth = t.producers.Count == 0 ? 0 : Bilinmiyor;

            for (int tur = 0; tur <= recipes.Count + 1; tur++)
            {
                bool degisti = false;
                foreach (DailyRecipe r in recipes)
                {
                    int a = tiles[r.A - 1].Depth;
                    int b = tiles[r.B - 1].Depth;
                    if (a == Bilinmiyor || b == Bilinmiyor) continue;

                    int aday = 1 + Math.Max(a, b);
                    if (aday < tiles[r.Product - 1].Depth)
                    {
                        tiles[r.Product - 1].Depth = aday;
                        degisti = true;
                    }
                }
                if (!degisti) break;
            }

            foreach (DailyTile t in tiles)
            {
                if (t.Depth == Bilinmiyor) throw new ArgumentException("üretilemeyen taş (döngü?): " + t.Name);
            }
        }

        // -------------------------------------------------- formül ayrıştırma

        /// <summary>
        /// "H&lt;sub&gt;2&lt;/sub&gt;CO&lt;sub&gt;3&lt;/sub&gt;" → (H,2) (C,1) (O,3).
        /// Alt simge yalnızca TMP etiketiyle; düz rakam da kabul edilir.
        /// Tanımadığı karakterde hata verir (sessizce yanlış sayım yapmaz).
        /// </summary>
        public static List<KeyValuePair<string, int>> ParseFormula(string symbol, string context)
        {
            List<KeyValuePair<string, int>> sonuc = new List<KeyValuePair<string, int>>();
            int i = 0;

            while (i < symbol.Length)
            {
                char c = symbol[i];
                if (c < 'A' || c > 'Z') throw new ArgumentException("formülde beklenmeyen karakter '" + c + "': " + context);

                StringBuilder el = new StringBuilder();
                el.Append(c);
                i++;
                while (i < symbol.Length && symbol[i] >= 'a' && symbol[i] <= 'z')
                {
                    el.Append(symbol[i]);
                    i++;
                }

                int sayi = 1;
                if (StartsWithAt(symbol, i, "<sub>"))
                {
                    i += 5;
                    int bas = i;
                    while (i < symbol.Length && symbol[i] >= '0' && symbol[i] <= '9') i++;
                    if (i == bas || !StartsWithAt(symbol, i, "</sub>"))
                    {
                        throw new ArgumentException("bozuk alt simge: " + context);
                    }
                    sayi = int.Parse(symbol.Substring(bas, i - bas), System.Globalization.CultureInfo.InvariantCulture);
                    i += 6;
                }
                else if (i < symbol.Length && symbol[i] >= '0' && symbol[i] <= '9')
                {
                    int bas = i;
                    while (i < symbol.Length && symbol[i] >= '0' && symbol[i] <= '9') i++;
                    sayi = int.Parse(symbol.Substring(bas, i - bas), System.Globalization.CultureInfo.InvariantCulture);
                }

                if (sayi < 1) throw new ArgumentException("atom sayısı < 1: " + context);
                sonuc.Add(new KeyValuePair<string, int>(el.ToString(), sayi));
            }

            if (sonuc.Count == 0) throw new ArgumentException("boş formül: " + context);
            return sonuc;
        }

        private static bool StartsWithAt(string s, int index, string prefix)
        {
            return string.CompareOrdinal(s, index, prefix, 0, prefix.Length) == 0;
        }

        // --------------------------------------------------------- parmak izi

        /// <summary>
        /// Üretimin BAĞIMLI OLDUĞU her şeyin karması: taş adı, formül, kararsız
        /// bayrağı, tarifler. Gösterim adı dışarıda. Katalog değişirse altın
        /// dosya testi bunu ilk söyler ("üreteç sürümünü artır").
        /// </summary>
        private string ComputeFingerprint()
        {
            StringBuilder sb = new StringBuilder();
            foreach (DailyTile t in tiles)
            {
                sb.Append("T|").Append(t.Name).Append('|').Append(t.Symbol).Append('|').Append(t.Unstable ? '1' : '0').Append('\n');
            }
            foreach (DailyRecipe r in recipes)
            {
                sb.Append("R|").Append(r.Key).Append('|').Append(tiles[r.A - 1].Name).Append('|')
                  .Append(tiles[r.B - 1].Name).Append('|').Append(tiles[r.Product - 1].Name).Append('\n');
            }
            return DailyHash.Hex(DailyHash.Fnv1a64(sb.ToString()));
        }

        // Sıralı, tekrarsız küme (HashSet sırasına GÜVENİLMEZ).
        private sealed class SortedElementSet
        {
            private readonly List<string> items = new List<string>();

            public void Add(string s)
            {
                if (!items.Contains(s)) items.Add(s);
            }

            public List<string> Sorted()
            {
                List<string> kopya = new List<string>(items);
                kopya.Sort(string.CompareOrdinal);
                return kopya;
            }
        }
    }
}
