public static class UpgradeTable
{
    public const int BaseHintCost = 25;
    public const int MaxHints = 3;
    public const int BaseCatalystLimit = 5;
    public const int BaseUndoFloor = 2;
    public static readonly int[] AssistantPrices = { 1, 1, 1 };
    public static readonly int[] AssistantValues = { 1000, 15, 1 };
    public static readonly int[] SparePrices = { 1, 1, 1 };
    public static readonly int[] SpareValues = { -10, 3, 20 };
    public static readonly int[] CatalystPrices = { 80 };
    public static readonly int[] CatalystValues = { 4 };
    public static readonly int[] ReagentPrices = { 65 };
    public static readonly int[] ReagentValues = { 1 };
    public static readonly int[] SignaturePrices = { 40 };
}
