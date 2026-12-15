using System;
using System.Collections.Generic;
using Nexum.Daily;
using UnityEngine;

/// <summary>
/// Günlük bulmaca üretecinin oyun tarafındaki TEK kapısı (3.1).
///
/// <c>Nexum.Daily</c> derlemesi Unity'ye ve oyun tiplerine bağlı değil
/// (<c>noEngineReferences</c>); bu sınıf iki şeyi köprüler:
///  1. <b>Katalog:</b> <see cref="RecipeCatalog"/> asset'inden düz veriyi
///     çıkarır. Kimya bilgisi başka bir yerde YAZILMAZ — tarifler, formüller
///     ve kararsız bayrağı katalogdan gelir.
///  2. <b>Saat:</b> yerel gün <see cref="Today"/>'den okunur; cihaz saatine
///     dokunan TEK sınıf <see cref="DailyClock"/>'tur. Üreteç yalnızca
///     <see cref="DailyDate"/> alır.
///
/// Bulmaca KAYDEDİLMEZ; her çağrıda tarihten üretilir.
/// </summary>
public static class DailyService
{
    private static DailyCatalog cached;

    /// <summary>
    /// Cihazın yerel takvim günü (saat dilimi: cihazın ayarı). Saat tek
    /// arayüzden gelir (<see cref="DailyClock"/>): testler sahte saat verir.
    /// </summary>
    public static DailyDate Today()
    {
        return DailyClock.LocalToday;
    }

    public static DailyCatalog Catalog()
    {
        if (cached == null) cached = Build(RecipeCatalog.Load());
        return cached;
    }

    /// <summary>Katalog değişince (test, katalog yeniden üretimi) önbelleği boşaltır.</summary>
    public static void ClearCache()
    {
        cached = null;
    }

    public static DailyCatalog Build(RecipeCatalog source)
    {
        if (source == null) throw new ArgumentNullException("source", "RecipeCatalog yok");

        List<DailyTileSpec> taslar = new List<DailyTileSpec>();
        foreach (RecipeCatalog.TileInfo t in source.tiles)
        {
            DailyTileSpec s = new DailyTileSpec();
            s.Name = t.name;
            s.Symbol = t.symbol;
            s.DisplayName = t.data != null ? t.data.elementName : "";
            s.Unstable = t.unstable;
            taslar.Add(s);
        }

        List<DailyRecipeSpec> tarifler = new List<DailyRecipeSpec>();
        foreach (RecipeCatalog.Entry e in source.entries)
        {
            DailyRecipeSpec r = new DailyRecipeSpec();
            r.Key = e.key;
            r.A = e.inputAName;
            r.B = e.inputBName;
            r.Product = e.productName;
            tarifler.Add(r);
        }

        return new DailyCatalog(taslar, tarifler);
    }

    public static DailyResult Generate(DailyDate date)
    {
        return DailyGenerator.Generate(date, Catalog());
    }

    public static DailyResult GenerateToday()
    {
        return Generate(Today());
    }
}
