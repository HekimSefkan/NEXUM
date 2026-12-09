/// <summary>
/// HAMLE SAYACININ TEK BİÇİMİ (Faz 2 / 2.5).
///
/// Kural: <b>her yerde "kullandığın / sınır"</b>, bu sırayla. Sayaç üç
/// yerde görünüyor — sonuç kartının hamle kutusu, sonuç kartının yıldız
/// yönlendirme satırı ve bölüm haritasının önizleme kartındaki en iyi
/// sonuç — ve üçü de buradan geçer.
///
/// <b>Neden tek yer gerekti:</b> 2.2'de kutu "{0}/{1}" kalıbıyla
/// kullandığın/sınır yazarken, aynı kartın yönlendirme satırı
/// "Hamle sınırı 33 — sen 37 hamlede bitirdin" diyordu; yani AYNI iki
/// sayı aynı kartta TERS SIRADA okunuyordu. İki kalıp iki yerde
/// durduğu sürece bu fark hiçbir ölçüme takılmıyordu.
///
/// <b>Sıra ve birim AYRI.</b> <see cref="UsedOfLimit"/> yalnızca çiftin
/// sırasını ve ayırıcısını tanımlar (kutuda zaten "HAMLE" etiketi var,
/// birimi tekrar yazmak kutuyu şişiriyor); birim gereken yerde
/// <see cref="WithUnit"/> ile sarılır. Böylece sırayı tanımlayan tek bir
/// işlev var ve birim ondan türüyor.
///
/// Ölçüm: <c>Assets/Tests/PlayMode/MoveFormatTests.cs</c> — hem sıranın
/// doğruluğu hem "başka hiçbir dosya kendi hamle kalıbını kurmuyor"
/// taraması.
/// </summary>
public static class MoveCount
{
    /// <summary>"37 / 33" — KULLANDIĞIN önce, sınır sonra.</summary>
    public static string UsedOfLimit(int used, int limit)
    {
        return Loc.Format(CodeStrings.MovesUsedOfLimit, used, limit);
    }

    /// <summary>"37 hamle" — sınırı olmayan bölüm.</summary>
    public static string Used(int used)
    {
        return WithUnit(used.ToString());
    }

    /// <summary>"27 / 37 hamle" — çift + birim.</summary>
    public static string UsedOfLimitWithUnit(int used, int limit)
    {
        return WithUnit(UsedOfLimit(used, limit));
    }

    /// <summary>Birim sarmalayıcı; sayı biçimini DEĞİŞTİRMEZ.</summary>
    public static string WithUnit(string counter)
    {
        return Loc.Format(CodeStrings.MovesUnit, counter);
    }

    /// <summary>
    /// Bölümün hamle sınırı varsa çifti, yoksa yalnız sayıyı yazar.
    /// Sınır tek kaynaktan (<c>StarRules.MoveLimit</c>); burada tablo
    /// yoktur.
    /// </summary>
    public static string ForLevel(int levelIndex, int used, bool withUnit)
    {
        int limit = StarRules.MoveLimit(levelIndex);
        if (limit <= 0) return withUnit ? Used(used) : used.ToString();

        return withUnit ? UsedOfLimitWithUnit(used, limit) : UsedOfLimit(used, limit);
    }
}
