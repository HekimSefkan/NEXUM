using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Denge turunun (L4-L7 zincir disi dogma agirliklari) koruma testleri.
//
// Neden gerekli: agirliklar tek kaynaktan gelmiyor. Oyun degerleri
// Game.unity icinde, olcum araci (Tools/sim_balance.py) onlari OKUYOR --
// yani araç tarafi guvende. Kirilgan olan ters yon: sahnedeki degerin
// SESSIZCE degismesi.
//   * L7'nin dort sifir agirligi, SpawnElement.spawnWeight uzerindeki
//     [Range] alt siniri 1 kalsaydi Inspector'da dokunan ilk kisi
//     tarafindan 1'e cekilirdi ve kimse farketmezdi.
//   * Bir agirlik 0'a inerse o bolumun hedefi uretilemez hale gelebilir
//     ya da bir tarif hicbir bolumde erisilemez kalabilir.
//
// Test derlemesi Assembly-CSharp'i referans alamadigi icin her seye
// yansimayla erisilir.
public class SpawnPoolTests : NexumTestBase
{
    private MonoBehaviour grid;
    private MonoBehaviour levelManager;
    private IList levels;
    private IList recipes;
    private int eskiIndeks;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        SaveService.Data.selectedLevel = 0;
        SaveService.SetTutorialRead(0);

        SceneManager.LoadScene("Game");
        yield return null;
        yield return new WaitForSeconds(1f);

        grid = Object.FindObjectsOfType<MonoBehaviour>()
                     .FirstOrDefault(m => m.GetType().Name == "GridManager");
        levelManager = Object.FindObjectsOfType<MonoBehaviour>()
                             .FirstOrDefault(m => m.GetType().Name == "LevelManager");
        Assert.IsNotNull(grid, "GridManager yok");
        Assert.IsNotNull(levelManager, "LevelManager yok");

        levels = (IList)Get(levelManager, "levels");
        recipes = (IList)Get(grid, "recipes");
        eskiIndeks = (int)Get(levelManager, "currentLevelIndex");
        Assert.Greater(levels.Count, 0, "bolum listesi bos");
        Assert.Greater(recipes.Count, 0, "tarif listesi bos");
    }

    [TearDown]
    public void TearDown()
    {
        if (levelManager != null) Set(levelManager, "currentLevelIndex", eskiIndeks);
    }

    // ------------------------------------------------------------ yardimcilar

    private static FieldInfo Field(object target, string name)
    {
        FieldInfo f = target.GetType().GetField(name,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(f, "alan yok: " + target.GetType().Name + "." + name);
        return f;
    }

    private static object Get(object target, string name)
    {
        return Field(target, name).GetValue(target);
    }

    private static void Set(object target, string name, object value)
    {
        Field(target, name).SetValue(target, value);
    }

    /// <summary>Bir bolumun dogma havuzu: (prefab, agirlik) ciftleri.</summary>
    private static List<KeyValuePair<GameObject, int>> Havuz(object level)
    {
        var cikti = new List<KeyValuePair<GameObject, int>>();
        foreach (object girdi in (IList)Get(level, "spawnPool"))
        {
            cikti.Add(new KeyValuePair<GameObject, int>(
                (GameObject)Get(girdi, "elementPrefab"), (int)Get(girdi, "spawnWeight")));
        }
        return cikti;
    }

    private static List<GameObject> Hedefler(object level)
    {
        var cikti = new List<GameObject>();
        foreach (object g in (IList)Get(level, "levelGoals"))
            cikti.Add((GameObject)Get(g, "targetPrefab"));
        return cikti;
    }

    private static string Ad(GameObject go)
    {
        return go == null ? "<null>" : go.name;
    }

    /// <summary>Verilen baslangic kumesinden tarifler kapanana kadar uretilebilenler.</summary>
    private HashSet<GameObject> Kapanis(IEnumerable<GameObject> baslangic)
    {
        var var_olan = new HashSet<GameObject>(baslangic);
        bool buyudu = true;
        int tur = 0;
        while (buyudu && tur++ < 64)
        {
            buyudu = false;
            foreach (object t in recipes)
            {
                GameObject a = (GameObject)Get(t, "element1");
                GameObject b = (GameObject)Get(t, "element2");
                GameObject sonuc = (GameObject)Get(t, "resultPrefab");
                if (a == null || b == null || sonuc == null) continue;
                if (var_olan.Contains(a) && var_olan.Contains(b) && var_olan.Add(sonuc))
                    buyudu = true;
            }
        }
        return var_olan;
    }

    /// <summary>Agirligi 0'dan buyuk girdiler (oyunda dogabilenler).</summary>
    private static List<GameObject> Dogabilenler(object level)
    {
        return Havuz(level).Where(p => p.Value > 0 && p.Key != null)
                           .Select(p => p.Key).Distinct().ToList();
    }

    // ------------------------------------------------------------------ testler

    /// <summary>Agirliklar gecerli; sifir agirlikli girdi SAHNEDE KALIYOR.</summary>
    [Test]
    public void AgirliklarGecerliVeSifirlarKoruniyor()
    {
        int sifirSayisi = 0;
        for (int li = 0; li < levels.Count; li++)
        {
            var havuz = Havuz(levels[li]);
            Assert.Greater(havuz.Count, 0, "L" + (li + 1) + ": dogma havuzu bos");

            int toplam = 0;
            foreach (var p in havuz)
            {
                Assert.IsNotNull(p.Key, "L" + (li + 1) + ": havuzda prefab'i olmayan girdi");
                Assert.GreaterOrEqual(p.Value, 0,
                    "L" + (li + 1) + " " + Ad(p.Key) + ": negatif agirlik");
                if (p.Value == 0) sifirSayisi++;
                toplam += p.Value;
            }

            // LevelManager.GetRandomElementForCurrentLevel Random.Range(0, toplam)
            // kullaniyor; toplam 0 olursa havuzun ilk girdisi doner, yani
            // agirliklar tamamen anlamsizlasir.
            Assert.Greater(toplam, 0, "L" + (li + 1) + ": toplam agirlik 0");
        }

        // Denge karari: son bolumde zincir disi elementler f=0 ile havuzdan
        // cikti (agirlik 0). Bu sayi 0'a duserse [Range] alt siniri 1'e geri
        // donmus ya da biri Inspector'da sifirlari ezmis demektir.
        Assert.Greater(sifirSayisi, 0,
            "Sahnede hic 0 agirlikli girdi kalmamis. L7'nin f=0 karari " +
            "(Na/Cl/Fe/N havuzdan cikar) silinmis olabilir; SpawnElement." +
            "spawnWeight uzerindeki [Range(0,100)] alt sinirini kontrol et.");
    }

    /// <summary>0 agirlikli tas HICBIR ZAMAN dogmaz (kumulatif dongu kaniti).</summary>
    [Test]
    public void SifirAgirlikliTasDogmaz()
    {
        MethodInfo cek = levelManager.GetType().GetMethod("GetRandomElementForCurrentLevel",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(cek, "GetRandomElementForCurrentLevel yok");

        for (int li = 0; li < levels.Count; li++)
        {
            var yasakli = new HashSet<GameObject>(
                Havuz(levels[li]).Where(p => p.Value == 0 && p.Key != null).Select(p => p.Key));
            if (yasakli.Count == 0) continue;

            Set(levelManager, "currentLevelIndex", li);
            for (int i = 0; i < 4000; i++)
            {
                GameObject secilen = (GameObject)cek.Invoke(levelManager, null);
                Assert.IsFalse(yasakli.Contains(secilen),
                    "L" + (li + 1) + ": 0 agirlikli " + Ad(secilen) +
                    " dogdu (deneme " + i + ")");
            }
        }
    }

    /// <summary>Her bolumun her hedefi, O BOLUMUN havuzundan uretilebilir.</summary>
    [Test]
    public void HerBolumunHedefiUretilebilir()
    {
        for (int li = 0; li < levels.Count; li++)
        {
            var uretilebilir = Kapanis(Dogabilenler(levels[li]));
            foreach (GameObject hedef in Hedefler(levels[li]))
            {
                Assert.IsNotNull(hedef, "L" + (li + 1) + ": hedefi olmayan satir");
                Assert.IsTrue(uretilebilir.Contains(hedef),
                    "L" + (li + 1) + ": hedef " + Ad(hedef) + " bu bolumun dogma " +
                    "havuzundan URETILEMEZ. Havuz: " +
                    string.Join(", ", Dogabilenler(levels[li]).Select(Ad)));
            }
        }
    }

    /// <summary>Hicbir tarif erisilemez kalmadi: her tarif en az bir bolumde yapilabilir.</summary>
    [Test]
    public void HicbirTarifErisilemezDegil()
    {
        var kapanislar = new List<HashSet<GameObject>>();
        for (int li = 0; li < levels.Count; li++)
            kapanislar.Add(Kapanis(Dogabilenler(levels[li])));

        var erisilemez = new List<string>();
        foreach (object t in recipes)
        {
            GameObject a = (GameObject)Get(t, "element1");
            GameObject b = (GameObject)Get(t, "element2");
            GameObject sonuc = (GameObject)Get(t, "resultPrefab");
            if (a == null || b == null || sonuc == null) continue;

            bool bulundu = false;
            for (int li = 0; li < kapanislar.Count && !bulundu; li++)
                if (kapanislar[li].Contains(a) && kapanislar[li].Contains(b))
                    bulundu = true;

            if (!bulundu)
                erisilemez.Add(Ad(a) + " + " + Ad(b) + " -> " + Ad(sonuc));
        }

        Assert.IsEmpty(erisilemez,
            "Su tarifler hicbir bolumde yapilamiyor (dogma agirliklari " +
            "degistirilirken bir girdi butun havuzlardan dusmus olabilir):\n  " +
            string.Join("\n  ", erisilemez));
    }
}
