using UnityEngine;

/// <summary>
/// Laboratuvar donanımının EKRAN METİNLERİ (2.6) — tek yer. Etki cümlesi
/// MEVCUT değeri ve bir sonraki basamağın değerini yazar ("5 → 4"); ok,
/// denklem gösterimiyle aynı sprite'tır (<see cref="ReactionText"/>).
/// Sayılar <see cref="UpgradeTable"/>'dan gelir, burada sabit sayı yok.
/// </summary>
public static class UpgradeText
{
    public static string Name(int id)
    {
        switch (id)
        {
            case UpgradeTable.CatalystId: return Loc.Get(CodeStrings.EquipCatalystName);
            case UpgradeTable.AssistantId: return Loc.Get(CodeStrings.EquipAssistantName);
            case UpgradeTable.ReagentId: return Loc.Get(CodeStrings.EquipReagentName);
            case UpgradeTable.SignatureId: return Loc.Get(CodeStrings.EquipSignatureName);
            default: return string.Empty;
        }
    }

    /// <summary>Basamak <paramref name="tier"/> iken geçerli değer (0 = yükseltmesiz taban).</summary>
    public static int ValueAt(int id, int tier)
    {
        int[] v = UpgradeTable.Values(id);
        if (tier > 0 && tier <= v.Length) return v[tier - 1];

        switch (id)
        {
            case UpgradeTable.CatalystId: return UpgradeTable.BaseCatalystLimit;
            case UpgradeTable.AssistantId: return UpgradeTable.BaseHintCost;
            default: return 0;
        }
    }

    /// <summary>
    /// Etki cümlesi: sonraki basamak varsa "mevcut → sonraki", yoksa yalnızca
    /// mevcut değer. İmzada değer yok, sabit cümle.
    /// </summary>
    public static string Effect(int id, int tier)
    {
        if (id == UpgradeTable.SignatureId) return Loc.Get(CodeStrings.EquipSignatureEffect);

        string key;
        switch (id)
        {
            case UpgradeTable.CatalystId: key = CodeStrings.EquipCatalystEffect; break;
            case UpgradeTable.AssistantId: key = CodeStrings.EquipAssistantEffect; break;
            default: key = CodeStrings.EquipReagentEffect; break;
        }
        string simdi = ValueAt(id, tier).ToString();

        if (tier < UpgradeTable.MaxTier(id))
        {
            string sonraki = ValueAt(id, tier + 1).ToString();
            return Loc.Format(key, ReactionText.Equation(simdi, sonraki));
        }
        return Loc.Format(key, simdi);
    }
}
