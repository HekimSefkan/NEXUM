using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LABORATUVAR DONANIMI MUHASEBESİ (Faz 2 / 2.6). Fiyat ve değerler
/// <see cref="UpgradeTable"/>'da; oyun tarafı değerleri buradan okur.
///
/// <b>Sınav modunda hiçbir yükseltme etkin değildir</b>
/// (<see cref="ActiveFor"/>). Satın alma sınav modundan bağımsızdır —
/// yükseltme ana menüden alınır, mod oyun başında okunur.
/// </summary>
public static class UpgradeService
{
    private const string Tag = "NEXUM_UPG";

    public enum PurchaseResult { Ok, NotEnoughRp, MaxTier, UnknownId }

    // ============================================================ DURUM

    /// <summary>Alınan basamak; tablo sınırına kırpılır (bozuk veri).</summary>
    public static int TierOf(int id)
    {
        if (id < 0 || id >= UpgradeTable.Count) return 0;

        List<int> list = SaveService.Data.upgradeTiers;
        if (list == null || id >= list.Count) return 0;
        return Mathf.Clamp(list[id], 0, UpgradeTable.MaxTier(id));
    }

    /// <summary>Sonraki basamağın fiyatı; son basamaktaysa -1.</summary>
    public static int NextPrice(int id)
    {
        int tier = TierOf(id);
        int[] fiyat = UpgradeTable.Prices(id);
        return tier < fiyat.Length ? fiyat[tier] : -1;
    }

    /// <summary>Harcanan toplam: alınan basamakların fiyat toplamı. Defter değil, TÜREV.</summary>
    public static int SpentTotal()
    {
        int toplam = 0;
        for (int id = 0; id < UpgradeTable.Count; id++)
        {
            int[] fiyat = UpgradeTable.Prices(id);
            int tier = TierOf(id);
            for (int i = 0; i < tier && i < fiyat.Length; i++) toplam += fiyat[i];
        }
        return toplam;
    }

    // ======================================================== OYUN ETKİSİ

    /// <summary>Sınav modunda yükseltmeler kapalıdır.</summary>
    public static bool ActiveFor(int gameMode)
    {
        return gameMode != UpgradeTable.ExamGameMode;
    }

    /// <summary>Bedava Joker için katalizör eşiği (taban 5).</summary>
    public static int CatalystLimit(int gameMode)
    {
        int tier = ActiveFor(gameMode) ? TierOf(UpgradeTable.CatalystId) : 0;
        return tier > 0 ? UpgradeTable.CatalystValues[tier - 1] : UpgradeTable.BaseCatalystLimit;
    }

    /// <summary>Başlangıç taşı sayısına eklenen taş.</summary>
    public static int ExtraStartingTiles(int gameMode)
    {
        int tier = ActiveFor(gameMode) ? TierOf(UpgradeTable.ReagentId) : 0;
        return tier > 0 ? UpgradeTable.ReagentValues[tier - 1] : 0;
    }

    /// <summary>
    /// İpucu birim bedeli (ipucu bedeli = (kullanılan + 1) × bu). Asistan
    /// ödeneği basamağı bedeli düşürür (taban 25); sınav modunda taban.
    /// </summary>
    public static int HintBaseCost(int gameMode)
    {
        int tier = ActiveFor(gameMode) ? TierOf(UpgradeTable.AssistantId) : 0;
        return tier > 0 ? UpgradeTable.AssistantValues[tier - 1] : UpgradeTable.BaseHintCost;
    }

    /// <summary>Bölüm başına geri alma hakkı (taban formül tek yerde).</summary>
    public static int UndoLimit(int levelIndex)
    {
        return UpgradeTable.BaseUndoFloor + Mathf.Max(0, levelIndex) / 2;
    }

    /// <summary>Defter imzası alındı mı? (Kozmetik; sınav modundan bağımsız.)</summary>
    public static bool SignatureOwned
    {
        get { return TierOf(UpgradeTable.SignatureId) > 0; }
    }

    // ========================================================= SATIN ALMA

    /// <summary>
    /// Bir sonraki basamağı alır. İADE YOK. Onay adımı arayüzdedir; bu
    /// çağrı yalnızca onaydan sonra yapılır (<c>UpgradeConfirmCard</c>).
    /// </summary>
    public static PurchaseResult TryPurchase(int id)
    {
        if (id < 0 || id >= UpgradeTable.Count) return PurchaseResult.UnknownId;

        int fiyat = NextPrice(id);
        if (fiyat < 0) return PurchaseResult.MaxTier;
        if (ResearchService.Balance < fiyat) return PurchaseResult.NotEnoughRp;

        List<int> list = SaveService.Data.upgradeTiers;
        if (list == null)
        {
            list = new List<int>();
            SaveService.Data.upgradeTiers = list;
        }
        while (list.Count < UpgradeTable.Count) list.Add(0);

        if (!ResearchService.Debit(fiyat)) return PurchaseResult.NotEnoughRp;
        list[id] = TierOf(id) + 1;
        SaveService.SaveNow();

        Debug.Log($"{Tag}: id {id} -> basamak {list[id]}, -{fiyat} RP, bakiye {ResearchService.Balance}");
        return PurchaseResult.Ok;
    }

    /// <summary>GELİŞTİRİCİ: tüm basamakları sıfırlar; bakiye defterlerden yeniden kurulur.</summary>
    public static void ResetAll(int recipeCount)
    {
        List<int> list = SaveService.Data.upgradeTiers;
        if (list != null) for (int i = 0; i < list.Count; i++) list[i] = 0;
        ResearchService.Reconcile(recipeCount);
        SaveService.SaveNow();
    }
}
