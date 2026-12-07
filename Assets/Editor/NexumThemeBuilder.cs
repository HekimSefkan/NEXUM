using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tema asset'ini üretir / günceller. Değerler <see cref="NexumTheme"/> alan
/// varsayılanlarından gelir (sahnelerden sayılarak çıkarılmış gerçek değerler);
/// bu script yalnızca asset'i oluşturur ve font referanslarını bağlar.
///
/// IDEMPOTENT: asset varsa yeniden oluşturmaz, yalnızca eksik font bağlarını
/// tamamlar.
///
/// Menüden: NEXUM → Tema Asset'ini Kur
/// Batch mode: -executeMethod NexumThemeBuilder.Run
/// </summary>
public static class NexumThemeBuilder
{
    private const string Tag = "NEXUM_THEME";

    // ======================================================== ROL -> FONT
    // TEK AİLE: OXANIUM. Orbitron metin rollerinden ÇEKİLDİ (2d-1'de
    // kararlaştı, 2.3 ekinde uygulandı): Orbitron'un TTF'inde `ş Ş ğ Ğ İ`
    // KARAKTERLERİ YOK, yani atlası yeniden üretmek çözmez. Orbitron'a
    // bağlı bir başlıkta "TARİF DEFTERİ" / "DENEYİ BAŞLAT" / "TEBRİKLER!"
    // metinlerinin Türkçe harfleri TMP'nin dinamik fallback'inden
    // (LiberationSans) çiziliyordu — tek kelimede iki font.
    //
    // AĞIRLIK KORUNUR, aile değişir. Oxanium'da Bold yok; en kalın
    // ağırlık SemiBold olduğu için Bold ve SemiBold aynı yere düşer:
    //   Orbitron-Bold     -> Oxanium-SemiBold   (display, value)
    //   Orbitron-SemiBold -> Oxanium-SemiBold   (title)
    //
    // KALICI KAPI: NexumValidation "Oxanium dışı font" kuralı. Bu
    // sabitlerden birine Orbitron yazmak FAIL'dir; rolü tek tek düzeltmek
    // yetmez, kural hem tema rolünü hem sahnedeki bileşeni denetler.
    private const string FontDisplay = "Oxanium-SemiBold SDF";
    private const string FontTitle = "Oxanium-SemiBold SDF";
    private const string FontSubtitle = "Oxanium-SemiBold SDF";
    private const string FontBody = "Oxanium-Regular SDF";
    private const string FontLabel = "Oxanium-Medium SDF";
    private const string FontValue = "Oxanium-SemiBold SDF";

    [MenuItem("NEXUM/Tema Asset'ini Kur")]
    public static void Run()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(NexumTheme.AssetPath));

        NexumTheme theme = AssetDatabase.LoadAssetAtPath<NexumTheme>(NexumTheme.AssetPath);
        bool created = false;

        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<NexumTheme>();
            AssetDatabase.CreateAsset(theme, NexumTheme.AssetPath);
            created = true;
        }

        int bound = 0;
        bound += Bind(theme.typography.display, FontDisplay);
        bound += Bind(theme.typography.title, FontTitle);
        bound += Bind(theme.typography.subtitle, FontSubtitle);
        bound += Bind(theme.typography.body, FontBody);
        bound += Bind(theme.typography.label, FontLabel);
        bound += Bind(theme.typography.value, FontValue);

        if (created || bound > 0)
        {
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        Debug.Log($"{Tag}: asset {(created ? "oluşturuldu" : "zaten vardı")}, font bağı +{bound}");
        Debug.Log($"{Tag}: renk {theme.AllColors.Length}, punto {theme.typography.All.Length}, " +
                  $"boşluk {theme.spacing.All.Length}");
        Debug.Log($"{Tag}: OK");
    }

    /// <summary>
    /// Rolün fontunu tablodaki değere getirir; zaten öyleyse 0 döner.
    ///
    /// ESKİDEN "yalnızca boşsa yaz" idi ve bu sessiz bir tuzaktı: tablo
    /// değişse bile asset'te duran eski bağ olduğu gibi kalıyordu, yani
    /// kurucu kaynak olmaktan çıkıyordu (2d-1'in "Orbitron çekilir"
    /// kararı tam bu yüzden asset'e hiç ulaşmadı). Artık tablo tek
    /// kaynak: bağ farklıysa ÜSTÜNE yazılır.
    /// </summary>
    private static int Bind(NexumTheme.TypeStyle style, string fontName)
    {
        if (style.font != null && style.font.name == fontName) return 0;

        string guid = AssetDatabase.FindAssets($"t:TMP_FontAsset {fontName}").FirstOrDefault();
        if (guid == null)
        {
            Debug.LogWarning($"{Tag}: font bulunamadı -> {fontName}");
            return 0;
        }

        TMP_FontAsset yeni = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            AssetDatabase.GUIDToAssetPath(guid));
        if (yeni == null) return 0;

        string eski = style.font != null ? style.font.name : "(yok)";
        style.font = yeni;
        Debug.Log($"{Tag}: {style.role} fontu {eski} -> {yeni.name}");
        return 1;
    }
}
