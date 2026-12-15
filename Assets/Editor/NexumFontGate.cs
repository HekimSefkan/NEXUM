using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// OXANIUM DIŞI FONT YOK (2.3 eki) — KALICI KAPI.
///
/// <b>Neyi koruyor.</b> Orbitron'un TTF'inde <c>ş Ş ğ Ğ İ ı</c> karakterleri
/// YOK; atlası yeniden üretmek çözmez, çünkü eksik olan kaynak font dosyası.
/// Orbitron'a bağlı bir TMP bileşeninde Türkçe bir harf geçtiğinde TMP
/// SESSİZCE dinamik fallback'e düşer ve o harfi LiberationSans ile çizer —
/// tek kelimede iki font, farklı genişlik ve farklı x-yüksekliği.
///
/// <b>Ölçülmüş kanıt (nasıl yakalandı).</b> Depodaki
/// <c>LiberationSans SDF - Fallback.asset</c> dinamik atlasının önbelleğinde
/// tam olarak şu altı karakter duruyordu: U+011E U+011F U+0130 U+0131
/// U+015E U+015F — yani <c>Ğ ğ İ ı Ş ş</c>. Oxanium'da altısı da var
/// (fallback'e düşmez), LiberationSans SDF'in statik atlasında bu altısı
/// yok (bu yüzden dinamiğe iniyor). Yani önbellekteki bu altı karakter
/// Orbitron bileşenlerinin ekranda fallback'e düştüğünün kanıtıdır. O
/// dosyanın git'te sürekli değişmesinin sebebi de buydu.
///
/// <b>Neden kural, neden tek tek düzeltme değil.</b> 2d-1'de "Orbitron metin
/// rollerinden çekilir" kararı verildi (<c>docs/DESIGN_TOKENS.md</c> 6.3) ve
/// karar belgede kaldı: tema asset'i Orbitron'a bağlı kalmaya devam etti,
/// çünkü <c>NexumThemeBuilder.Bind</c> yalnızca BOŞ rolü yazıyordu. Hiçbir
/// kapı bunu söylemedi. Artık kural ölçüyor: ihlal FAIL.
///
/// <b>Kapsam.</b> Hem tema rolleri (<see cref="NexumTheme.Typography"/>) hem
/// de sahnelerdeki/prefab'lardaki her <see cref="TMP_Text"/> bileşeni. İkisi
/// ayrı ayrı denetlenir: rol doğru olup bileşen elle Orbitron'a çevrilmiş
/// olabilir (ya da tersi).
///
/// <b>LiberationSans.</b> TMP Settings'teki genel fallback olarak KALIR —
/// beklenmedik bir glif için son çare. Bir bileşene ya da role ATANMASI
/// yasak; kapı tam olarak bunu ölçer.
///
/// Menüden: NEXUM → Font Kapısını Denetle
/// <c>NexumValidation.Run</c> da çağırır; ihlal FAIL'dir.
/// </summary>
public static class NexumFontGate
{
    public const string Tag = "NEXUM_FONTKAPISI";

    /// <summary>
    /// İzinli aile. TEK aile bilerek: iki aile karıştırmak (Orbitron başlık +
    /// Oxanium gövde) Türkçe metinde üçüncü bir fontu (fallback) devreye
    /// sokuyordu. Yeni bir aile eklenecekse ÖNCE Türkçe kapsamı ölçülür:
    /// <c>ş Ş ğ Ğ İ ı ç Ç ö Ö ü Ü</c> hepsi TTF'te VE statik SDF atlasında
    /// olmalı — yoksa buraya yazılmaz.
    /// </summary>
    private static readonly string[] IzinliAile = { "Oxanium" };

    [MenuItem("NEXUM/Font Kapısını Denetle")]
    public static void Run()
    {
        List<string> sorunlar = new List<string>();
        List<string> dokum = new List<string>();

        DenetleRoller(sorunlar, dokum);
        DenetleSozlukKarakterleri(sorunlar);

        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (!s.enabled || !System.IO.File.Exists(s.path)) continue;
            UnityEngine.SceneManagement.Scene sahne =
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                    s.path, UnityEditor.SceneManagement.OpenSceneMode.Single);

            foreach (GameObject kok in sahne.GetRootGameObjects())
            {
                foreach (TMP_Text t in kok.GetComponentsInChildren<TMP_Text>(true))
                {
                    DenetleBilesen($"{s.path} :: {t.name}", t, sorunlar);
                }
            }
        }

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            if (p == null) continue;

            foreach (TMP_Text t in p.GetComponentsInChildren<TMP_Text>(true))
            {
                DenetleBilesen($"{yol} :: {t.name}", t, sorunlar);
            }
        }

        foreach (string s in dokum) Debug.Log($"{Tag}_SATIR: {s}");
        foreach (string s in sorunlar) Debug.LogError($"{Tag}_SORUN: {s}");
        Debug.Log(sorunlar.Count == 0 ? $"{Tag}: OK" : $"{Tag}: FAIL");
    }

    /// <summary>
    /// SÖZLÜKTEKİ (tr + en) HER KARAKTER OXANIUM ATLASLARINDA OLMALI (3.3).
    ///
    /// Eksik karakter sessizce dinamik fallback'e düşer (ekranda başka bir
    /// fontun harfi ya da kutu). <c>AtlasCoversAllDisplayedTextTests</c> bunu
    /// çalışan sahnede ölçer; bu kapı SAHNE AÇMADAN, batch validator'da ve
    /// metin eklendiği anda yakalar. İhlal FAIL.
    ///
    /// Kural: karakter, üç Oxanium atlasının (Regular/Medium/SemiBold) HER
    /// BİRİNDE bulunmalı — roller üçünü de kullanıyor.
    /// </summary>
    public static void DenetleSozlukKarakterleri(List<string> sorunlar)
    {
        string[] atlasYollari =
        {
            "Assets/Fonts/Oxanium-Regular SDF.asset",
            "Assets/Fonts/Oxanium-Medium SDF.asset",
            "Assets/Fonts/Oxanium-SemiBold SDF.asset",
        };

        List<HashSet<uint>> atlaslar = new List<HashSet<uint>>();
        List<string> adlar = new List<string>();
        foreach (string yol in atlasYollari)
        {
            TMP_FontAsset a = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(yol);
            if (a == null) { sorunlar.Add("font atlası yok: " + yol); continue; }
            atlaslar.Add(new HashSet<uint>(a.characterTable.Select(c => c.unicode)));
            adlar.Add(a.name);
        }
        if (atlaslar.Count == 0) return;

        Dictionary<char, string> eksik = new Dictionary<char, string>();
        foreach (KeyValuePair<string, string> s in NexumTextSources.SozlukMetinleri())
        {
            string temiz = NexumTextSources.EtiketsizMetin(s.Key);
            foreach (char c in temiz)
            {
                if (char.IsControl(c) || c == '\u200B' || c == '\uFEFF') continue;
                // Alt simge karakterleri kuralla yasak (<sub> kullanılır); ayrı kapı
                // onları yakalar, burada çifte rapor üretme.
                if (c >= '\u2080' && c <= '\u2089') continue;
                if (eksik.ContainsKey(c)) continue;

                for (int i = 0; i < atlaslar.Count; i++)
                {
                    if (atlaslar[i].Contains(c)) continue;
                    string kisa = temiz.Length > 40 ? temiz.Substring(0, 40) + "…" : temiz;
                    eksik[c] = $"{adlar[i]} atlasında yok — {s.Value}: \"{kisa}\"";
                    break;
                }
            }
        }

        foreach (KeyValuePair<char, string> kv in eksik)
        {
            sorunlar.Add($"sözlük karakteri '{kv.Key}' (U+{(int)kv.Key:X4}): {kv.Value}. " +
                         "NEXUM → Font Atlaslarını Üret; fontun kendisinde de yoksa metni değiştir.");
        }
    }

    /// <summary>Tema rollerinin fontu izinli aileden mi?</summary>
    public static void DenetleRoller(List<string> sorunlar, List<string> dokum)
    {
        NexumTheme tema = AssetDatabase.LoadAssetAtPath<NexumTheme>(NexumTheme.AssetPath);
        if (tema == null)
        {
            sorunlar.Add($"tema asset'i yok: {NexumTheme.AssetPath}");
            return;
        }

        foreach (NexumTheme.TypeStyle rol in tema.typography.All)
        {
            if (rol.font == null)
            {
                sorunlar.Add($"tema rolü '{rol.role}' fontsuz; NEXUM → Tema Asset'ini Kur");
                continue;
            }

            dokum.Add($"rol {rol.role,-9} {rol.font.name} ({rol.size:0})");

            if (!Izinli(rol.font.name))
            {
                sorunlar.Add($"tema rolü '{rol.role}' -> {rol.font.name}: izinli aile " +
                             $"{string.Join("/", IzinliAile)} değil. Orbitron'da Türkçe " +
                             "harfler YOK; TMP sessizce fallback'e düşer. Rolü " +
                             "NexumThemeBuilder tablosundan düzelt.");
            }
        }
    }

    /// <summary>Bir TMP bileşeninin fontu izinli aileden mi?</summary>
    public static void DenetleBilesen(string nerede, TMP_Text t, List<string> sorunlar)
    {
        if (t == null) return;

        if (t.font == null)
        {
            sorunlar.Add($"{nerede}: TMP bileşeninin fontu yok");
            return;
        }

        if (!Izinli(t.font.name))
        {
            sorunlar.Add($"{nerede}: font {t.font.name} — izinli aile " +
                         $"{string.Join("/", IzinliAile)} değil. Orbitron'da " +
                         "`ş Ş ğ Ğ İ ı` yok; bu bileşende Türkçe bir harf geçerse " +
                         "LiberationSans fallback'i çizer. Fontu temadan al " +
                         "(kurucuda theme.typography.<rol>.font).");
        }
    }

    private static bool Izinli(string fontAdi)
    {
        return IzinliAile.Any(a => fontAdi.StartsWith(a, System.StringComparison.Ordinal));
    }
}
