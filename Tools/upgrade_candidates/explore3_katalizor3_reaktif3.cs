public static class UpgradeTable
{
    public const int BaseHintCost = 25;
    public const int MaxHints = 3;
    public const int BaseCatalystLimit = 5;
    public const int BaseUndoFloor = 2;
    public static readonly int[] AssistantPrices = { 1 };
    public static readonly int[] AssistantValues = { 25 };
    public static readonly int[] SparePrices = { 1 };
    public static readonly int[] SpareValues = { 0 };
    public static readonly int[] CatalystPrices = { 1, 1, 1 };
    public static readonly int[] CatalystValues = { 4, 3, 2 };
    public static readonly int[] ReagentPrices = { 1, 1, 1 };
    public static readonly int[] ReagentValues = { 1, 2, 3 };
    public static readonly int[] SignaturePrices = { 40 };
}
