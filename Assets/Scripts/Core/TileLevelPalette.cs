using UnityEngine;

/// <summary>
/// TAŞ SEVİYESİNİN RENGİ — tek kaynak.
///
/// Seviye merdiveninin rengi 2d-2b'de <c>Tools/generate_ui_kit.py</c> içine
/// yazılmıştı (<c>TILE_LEVELS[n]["hue"]</c>). Orada durduğu sürece
/// ÇALIŞMA ZAMANI o merdiveni okuyamaz: üreteç Assets dışında ve Python.
/// 2.4'te laboratuvar vitrinindeki şişenin sıvısı taşın seviye rengini
/// taşıyor, yani renk artık iki yerde gerekiyor — ikinci bir tablo yazmak
/// yerine tablo buraya taşındı ve <b>üreteç bu dosyayı okuyor</b>
/// (<c>load_tile_level_roles</c>). Palet rollerini okuma yönü
/// <c>NexumTheme.cs</c> için zaten böyleydi.
///
/// Değer DEĞİŞMEDİ, yeri değişti: taşıma sonrası kit yeniden üretildi ve
/// 93 taş sprite'ı birebir aynı çıktı (<c>git status</c> boş).
///
/// Renk TEK BAŞINA seviyeyi anlatmaz — taşta çentik sayısı, çerçeve
/// kalınlığı ve malzeme de ayrışır (bkz. generate_ui_kit.py "SEVIYE
/// MERDIVENI"). Vitrinde ikinci sinyal formül etiketinin kendisidir.
/// </summary>
public static class TileLevelPalette
{
    /// <summary>
    /// Seviye → palet rolü. Sıra seviye sırasıdır (ilk satır = seviye 1).
    /// Beşinci seviye tabloya tek satır eklenerek gelir; ne kod ne üreteç
    /// değişir.
    ///
    /// ÜRETEÇ BU DİZİYİ AYRIŞTIRIR: satırları tırnaklı rol adı olarak
    /// yazmak biçim değil sözleşmedir.
    /// </summary>
    private static readonly string[] Roles =
    {
        "textSecondary",
        "primary",
        "secondary",
        "warning",
    };

    /// <summary>Tabloda kaç seviye var.</summary>
    public static int Count { get { return Roles.Length; } }

    /// <summary>
    /// Seviyenin palet rolü. Seviye tablonun dışındaysa KIRPILIR, hata
    /// verilmez: seviye tarif grafiğinden türetiliyor
    /// (<see cref="TileLevels"/>) ve tarif tablosu değişince beşinci bir
    /// seviye doğabilir. Ekranda renksiz bir yuva bırakmak yerine en üst
    /// basamağın rengi kullanılır; kırpılma olursa <see cref="IsInRange"/>
    /// ile ölçülebilir.
    /// </summary>
    public static string Role(int level)
    {
        return Roles[Mathf.Clamp(level, 1, Roles.Length) - 1];
    }

    /// <summary>Seviye tabloda var mı? (test ve tanı için)</summary>
    public static bool IsInRange(int level)
    {
        return level >= 1 && level <= Roles.Length;
    }

    /// <summary>Seviyenin rengi (palet rolünden; literal hex yazılmaz).</summary>
    public static Color Of(int level)
    {
        return NexumPalette.ByRole(Role(level));
    }
}
